using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class PayDayEffectStore
{
	public const string StatusPending = "pending";

	public const string StatusApplied = "applied";

	public const string StatusFailed = "failed";

	public const string StatusSkipped = "skipped";

	public const string EffectType = "payday";

	public const string AckDomain = "payday";

	private static readonly nLog Log = new nLog("Core.PayDayEffectStore");

	public static string StateKey(string scope, string effectKey)
	{
		return "payday:" + scope + ":" + effectKey;
	}

	public static async Task<(string Status, string? Payload)?> TryGetAsync(string scope, string effectKey)
	{
		string key = StateKey(scope, effectKey);
		using (MySqlCommand cmd = new MySqlCommand("SELECT `status`, `payload_json` FROM `economy_domain_acks` WHERE `ack_key`=@k LIMIT 1"))
		{
			cmd.Parameters.AddWithValue("@k", key);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				return (dataTable.Rows[0]["status"]?.ToString() ?? "pending", (dataTable.Rows[0]["payload_json"] == DBNull.Value) ? null : dataTable.Rows[0]["payload_json"]?.ToString());
			}
		}
		using MySqlCommand legacy = new MySqlCommand("SELECT `status`, `payload_json` FROM `economy_effects` WHERE `effect_key`=@k LIMIT 1");
		legacy.Parameters.AddWithValue("@k", key);
		using DataTable legacyResult = await MySQL.QueryReadAsync(legacy).ConfigureAwait(continueOnCapturedContext: false);
		if (legacyResult == null || legacyResult.Rows.Count == 0)
		{
			return null;
		}
		string dbStatus = legacyResult.Rows[0]["status"]?.ToString() ?? "pending";
		string payloadJson = ((legacyResult.Rows[0]["payload_json"] == DBNull.Value) ? null : legacyResult.Rows[0]["payload_json"]?.ToString());
		(string Status, string? Payload) unwrapped = UnwrapLegacy(dbStatus, payloadJson);
		if (unwrapped.Status == "applied" || unwrapped.Status == "skipped")
		{
			await EnsureAckMirrorAsync(key, unwrapped.Status, unwrapped.Payload).ConfigureAwait(continueOnCapturedContext: false);
		}
		return unwrapped;
	}

	public static async Task<bool> IsAppliedAsync(string scope, string effectKey)
	{
		(string, string)? tuple = await TryGetAsync(scope, effectKey).ConfigureAwait(continueOnCapturedContext: false);
		return tuple.HasValue && (tuple.Value.Item1 == "applied" || tuple.Value.Item1 == "skipped");
	}

	public static async Task<bool> AreAllAppliedAsync(string scope, params string[] effectKeys)
	{
		if (effectKeys == null || effectKeys.Length == 0)
		{
			return true;
		}
		for (int i = 0; i < effectKeys.Length; i++)
		{
			if (!(await IsAppliedAsync(scope, effectKeys[i]).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
		}
		return true;
	}

	public static async Task AcknowledgeAppliedBatchAsync(string scope, IReadOnlyList<string> effectKeys)
	{
		if (string.IsNullOrEmpty(scope) || effectKeys == null || effectKeys.Count == 0)
		{
			return;
		}
		List<string> pending = new List<string>(effectKeys.Count);
		for (int i = 0; i < effectKeys.Count; i++)
		{
			string key = effectKeys[i];
			if (!string.IsNullOrEmpty(key) && !(await IsAppliedAsync(scope, key).ConfigureAwait(continueOnCapturedContext: false)))
			{
				pending.Add(key);
			}
		}
		if (pending.Count == 0)
		{
			return;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			DateTime now = ServerTime.NowMsk;
			for (int j = 0; j < pending.Count; j++)
			{
				await using MySqlCommand cmd = new MySqlCommand("INSERT INTO `economy_domain_acks` (`ack_key`,`domain`,`status`,`payload_json`,`created_at`,`applied_at`,`last_error`) VALUES (@k,@d,'applied',NULL,@now,@now,NULL) ON DUPLICATE KEY UPDATE `status`=IF(`status` IN ('applied','skipped'), `status`, 'applied'), `applied_at`=IF(`status` IN ('applied','skipped'), `applied_at`, @now), `last_error`=NULL", connection, tx);
				cmd.Parameters.AddWithValue("@k", StateKey(scope, pending[j]));
				cmd.Parameters.AddWithValue("@d", "payday");
				cmd.Parameters.AddWithValue("@now", now);
				await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
			try
			{
				await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
			throw;
		}
	}

	public static async Task<EffectExecutionResult> ExecuteAsync(string scope, string effectKey, IEnumerable<string> entityKeys, Func<MySqlConnection, MySqlTransaction, Task<EffectResult>> body)
	{
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		(string Status, string? Payload)? existing = await TryGetAsync(scope, effectKey).ConfigureAwait(continueOnCapturedContext: false);
		if (existing.HasValue && (existing.Value.Status == "applied" || existing.Value.Status == "skipped"))
		{
			return new EffectExecutionResult
			{
				AlreadyApplied = true,
				Status = existing.Value.Status,
				PayloadJson = existing.Value.Payload
			};
		}
		return await EconomyWriteCoordinator.RunAsync(entityKeys, async () =>
		{
			existing = await TryGetAsync(scope, effectKey).ConfigureAwait(continueOnCapturedContext: false);
			if (existing.HasValue && (existing.Value.Status == "applied" || existing.Value.Status == "skipped"))
			{
				return new EffectExecutionResult
				{
					AlreadyApplied = true,
					Status = existing.Value.Status,
					PayloadJson = existing.Value.Payload
				};
			}
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			EffectExecutionResult result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				EffectExecutionResult effectExecutionResult;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						(string? status, string? payload) statusNow = await GetStatusInTx(connection, tx, scope, effectKey).ConfigureAwait(continueOnCapturedContext: false);
						if (statusNow.status == "applied" || statusNow.status == "skipped")
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							effectExecutionResult = new EffectExecutionResult
							{
								AlreadyApplied = true,
								Status = statusNow.status,
								PayloadJson = statusNow.payload
							};
						}
						else
						{
							await UpsertPending(connection, tx, scope, effectKey).ConfigureAwait(continueOnCapturedContext: false);
							EffectResult result = (await body(connection, tx).ConfigureAwait(continueOnCapturedContext: false)) ?? new EffectResult();
							string finalStatus = (string.IsNullOrEmpty(result.Status) ? "applied" : result.Status);
							await MarkStatus(connection, tx, scope, effectKey, finalStatus, result.PayloadJson, null).ConfigureAwait(continueOnCapturedContext: false);
							if (result.OutboxActions != null)
							{
								foreach (EconomyOutboxAction outboxAction in result.OutboxActions)
								{
									if (outboxAction != null && !string.IsNullOrEmpty(outboxAction.ActionKey))
									{
										await EconomyEffects.EnqueueInTransaction(connection, tx, scope, effectKey, outboxAction.ActionKey, outboxAction.PayloadJson).ConfigureAwait(continueOnCapturedContext: false);
									}
								}
							}
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							effectExecutionResult = new EffectExecutionResult
							{
								AlreadyApplied = false,
								Status = finalStatus,
								PayloadJson = result.PayloadJson
							};
						}
					}
					catch (Exception ex)
					{
						Exception e = ex;
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						try
						{
							await MarkFailedOutside(scope, effectKey, e.Message).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"ExecuteAsync mark failed: {arg}");
						}
						Log.Write($"ExecuteAsync {scope}/{effectKey}: {e}");
						ExceptionDispatchInfo.Capture((ex as Exception) ?? throw ex).Throw();
						goto IL_0b2e;
					}
				}
				result2 = effectExecutionResult;
			}
			return result2;
			IL_0b2e:
			throw null;
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<(string? status, string? payload)> GetStatusInTx(MySqlConnection conn, MySqlTransaction tx, string scope, string effectKey)
	{
		(string?, string?) result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `status`, `payload_json` FROM `economy_domain_acks` WHERE `ack_key`=@k LIMIT 1 FOR UPDATE", conn, tx))
		{
			cmd.Parameters.AddWithValue("@k", StateKey(scope, effectKey));
			(string?, string?) tuple;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				tuple = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? (reader.IsDBNull(0) ? null : reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1)) : (null, null));
			}
			result = tuple;
		}
		return result;
	}

	private static async Task UpsertPending(MySqlConnection conn, MySqlTransaction tx, string scope, string effectKey)
	{
		await using MySqlCommand cmd = new MySqlCommand("INSERT INTO `economy_domain_acks` (`ack_key`,`domain`,`status`,`payload_json`,`created_at`,`last_error`) VALUES (@k,@d,'pending',NULL,@now,NULL) ON DUPLICATE KEY UPDATE `status`=IF(`status` IN ('applied','skipped'), `status`, 'pending'), `last_error`=NULL", conn, tx);
		cmd.Parameters.AddWithValue("@k", StateKey(scope, effectKey));
		cmd.Parameters.AddWithValue("@d", "payday");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkStatus(MySqlConnection conn, MySqlTransaction tx, string scope, string effectKey, string status, string? payload, string? error)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_domain_acks` SET `status`=@st, `payload_json`=@p, `applied_at`=@now, `last_error`=@e WHERE `ack_key`=@k", conn, tx);
		cmd.Parameters.AddWithValue("@st", status);
		cmd.Parameters.AddWithValue("@p", ((object)payload) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@e", ((object)Truncate(error)) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@k", StateKey(scope, effectKey));
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task MarkFailedOutside(string scope, string effectKey, string? error)
	{
		using MySqlCommand cmd = new MySqlCommand("INSERT INTO `economy_domain_acks` (`ack_key`,`domain`,`status`,`payload_json`,`created_at`,`applied_at`,`last_error`) VALUES (@k,@d,'failed',NULL,@now,@now,@e) ON DUPLICATE KEY UPDATE `status`=IF(`status` IN ('applied','skipped'), `status`, 'failed'), `last_error`=@e");
		cmd.Parameters.AddWithValue("@k", StateKey(scope, effectKey));
		cmd.Parameters.AddWithValue("@d", "payday");
		cmd.Parameters.AddWithValue("@e", Truncate(error) ?? "");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task EnsureAckMirrorAsync(string ackKey, string status, string? payload)
	{
		using MySqlCommand cmd = new MySqlCommand("INSERT INTO `economy_domain_acks` (`ack_key`,`domain`,`status`,`payload_json`,`created_at`,`applied_at`) VALUES (@k,@d,@st,@p,@now,@now) ON DUPLICATE KEY UPDATE `status`=IF(`status` IN ('applied','skipped'), `status`, VALUES(`status`))");
		cmd.Parameters.AddWithValue("@k", ackKey);
		cmd.Parameters.AddWithValue("@d", "payday");
		cmd.Parameters.AddWithValue("@st", status);
		cmd.Parameters.AddWithValue("@p", ((object)payload) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static (string Status, string? Payload) UnwrapLegacy(string? dbStatus, string? payloadJson)
	{
		string item = dbStatus ?? "pending";
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return (Status: item, Payload: null);
		}
		try
		{
			JObject jObject = JObject.Parse(payloadJson);
			string text = jObject.Value<string>("payday_status");
			if (string.IsNullOrEmpty(text))
			{
				return (Status: item, Payload: payloadJson);
			}
			return (Status: text, Payload: jObject.Value<string>("payload"));
		}
		catch (Exception ex)
		{
			Log.Write("UnwrapLegacy Exception: " + ex.Message);
			return (Status: item, Payload: payloadJson);
		}
	}

	private static string? Truncate(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (value.Length > 512)
		{
			return value.Substring(0, 512);
		}
		return value;
	}
}
