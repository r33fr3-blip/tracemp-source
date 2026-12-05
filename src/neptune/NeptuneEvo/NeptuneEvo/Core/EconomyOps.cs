using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class EconomyOps
{
	public const string StatusPending = "pending";

	public const string StatusRunning = "running";

	public const string StatusCompleted = "completed";

	public const string StatusFailed = "failed";

	public const string StatusDead = "dead";

	public const string StatusCommitted = "committed";

	public const string StatusProjected = "projected";

	public const string StatusCancelled = "cancelled";

	public const string StatusReserved = "reserved";

	public const string ActiveKeyReceipt = "receipt";

	private static readonly nLog Log = new nLog("Core.EconomyOps");

	public static string HashPayload(string? payloadJson)
	{
		string s = payloadJson ?? "";
		using SHA256 sHA = SHA256.Create();
		byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	public static string? NormalizePayloadJson(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		string json = raw.Trim();
		try
		{
			return JToken.Parse(json).ToString(Formatting.None);
		}
		catch (JsonException)
		{
			return JsonConvert.SerializeObject(new
			{
				note = raw
			});
		}
	}

	public static async Task<EconomyOpRow?> EnsureInTransaction(MySqlConnection conn, MySqlTransaction tx, string opKey, string domain, string opType, string? payloadJson, int actorUuid = 0, int peerUuid = 0, long? externalId = null, string status = "pending", string? activeKey = null)
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			throw new ArgumentException("opKey required", "opKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(opType))
		{
			throw new ArgumentException("opType required", "opType");
		}
		payloadJson = NormalizePayloadJson(payloadJson);
		string payloadHash = HashPayload(payloadJson);
		DateTime nowMsk = ServerTime.NowMsk;
		await using (MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`actor_uuid`,`peer_uuid`,`external_id`,`active_key`,`payload_hash`,`payload_json`,`status`,`created_at`,`updated_at`) VALUES (@k,@d,@t,@au,@pu,@ex,@ak,@h,@p,@st,@now,@now) ON DUPLICATE KEY UPDATE `op_key`=`op_key`", conn, tx))
		{
			insert.Parameters.AddWithValue("@k", opKey);
			insert.Parameters.AddWithValue("@d", domain);
			insert.Parameters.AddWithValue("@t", opType);
			insert.Parameters.AddWithValue("@au", actorUuid);
			insert.Parameters.AddWithValue("@pu", peerUuid);
			insert.Parameters.AddWithValue("@ex", ((object)externalId) ?? DBNull.Value);
			insert.Parameters.AddWithValue("@ak", ((object)activeKey) ?? ((object)DBNull.Value));
			insert.Parameters.AddWithValue("@h", payloadHash);
			insert.Parameters.AddWithValue("@p", ((object)payloadJson) ?? ((object)DBNull.Value));
			insert.Parameters.AddWithValue("@st", status);
			insert.Parameters.AddWithValue("@now", nowMsk);
			await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		EconomyOpRow economyOpRow = await ReadByKeyInTx(conn, tx, opKey).ConfigureAwait(continueOnCapturedContext: false);
		if (economyOpRow == null)
		{
			return null;
		}
		if (!string.Equals(economyOpRow.PayloadHash, payloadHash, StringComparison.Ordinal) || !string.Equals(economyOpRow.Domain, domain, StringComparison.Ordinal) || !string.Equals(economyOpRow.OpType, opType, StringComparison.Ordinal))
		{
			EconomyIntegrityDiagnostics.AlertImpossible("economy_op_payload_mismatch", $"op={economyOpRow.Id}");
			return null;
		}
		return economyOpRow;
	}

	public static async Task<EconomyOpRow?> EnsureAsync(string opKey, string domain, string opType, string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			throw new ArgumentException("opKey required", "opKey");
		}
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(opType))
		{
			throw new ArgumentException("opType required", "opType");
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		EconomyOpRow result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			EconomyOpRow economyOpRow;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					EconomyOpRow row = await EnsureInTransaction(connection, tx, opKey, domain, opType, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
					if (row == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						economyOpRow = null;
					}
					else
					{
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						economyOpRow = row;
					}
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
			result = economyOpRow;
		}
		return result;
	}

	public static async Task<EconomyOpRow?> FindByKeyAsync(string opKey)
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			return null;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`domain`,`op_type`,`payload_hash`,`payload_json`,`status`,`terminal_reason`,`actor_uuid`,`action_token_hash`,`token_expires_at`,`token_consumed_at`,`result_json`,`confirm_attempts` FROM `economy_ops` WHERE `op_key`=@k LIMIT 1");
		cmd.Parameters.AddWithValue("@k", opKey);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return Read(dataTable.Rows[0]);
	}

	public static async Task<bool> MarkStatusAsync(ulong opId, string fromStatus, string toStatus, string? terminalReason = null)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to, `terminal_reason`=@tr, `updated_at`=@now, `completed_at`=IF(@to IN ('completed','failed','dead'), @now, `completed_at`) WHERE `id`=@id AND `status`=@from");
		cmd.Parameters.AddWithValue("@to", toStatus);
		cmd.Parameters.AddWithValue("@tr", ((object)terminalReason) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", opId);
		cmd.Parameters.AddWithValue("@from", fromStatus);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task<bool> MarkStatusByKeyAsync(string opKey, string fromStatus, string toStatus, string? terminalReason = null)
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to, `terminal_reason`=@tr, `updated_at`=@now, `completed_at`=IF(@to IN ('completed','failed','dead'), @now, `completed_at`), `cancelled_at`=IF(@to='cancelled', @now, `cancelled_at`) WHERE `op_key`=@k AND `status`=@from");
		cmd.Parameters.AddWithValue("@to", toStatus);
		cmd.Parameters.AddWithValue("@tr", ((object)terminalReason) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@k", opKey);
		cmd.Parameters.AddWithValue("@from", fromStatus);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static async Task<bool> MarkStatusInTransaction(MySqlConnection conn, MySqlTransaction tx, ulong opId, string fromStatus, string toStatus, string? terminalReason = null)
	{
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@to, `terminal_reason`=@tr, `updated_at`=@now, `completed_at`=IF(@to IN ('completed','failed','dead'), @now, `completed_at`) WHERE `id`=@id AND `status`=@from", conn, tx))
		{
			cmd.Parameters.AddWithValue("@to", toStatus);
			cmd.Parameters.AddWithValue("@tr", ((object)terminalReason) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			cmd.Parameters.AddWithValue("@id", opId);
			cmd.Parameters.AddWithValue("@from", fromStatus);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task<bool> MarkCommittedResultInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId, string? resultJson)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `result_json`=@rj, `updated_at`=@now, `committed_at`=@now WHERE `id`=@id AND `status`=@from", conn, tx))
		{
			cmd.Parameters.AddWithValue("@st", "committed");
			cmd.Parameters.AddWithValue("@rj", ((object)resultJson) ?? ((object)DBNull.Value));
			cmd.Parameters.AddWithValue("@now", nowMsk);
			cmd.Parameters.AddWithValue("@id", opId);
			cmd.Parameters.AddWithValue("@from", "pending");
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static bool IsTerminalSuccess(string status)
	{
		if (!string.Equals(status, "completed", StringComparison.Ordinal) && !string.Equals(status, "committed", StringComparison.Ordinal))
		{
			return string.Equals(status, "projected", StringComparison.Ordinal);
		}
		return true;
	}

	public static bool IsLedgerTerminalFailure(string ledgerStatus)
	{
		switch (ledgerStatus)
		{
		case "rejected":
		case "failed":
		case "dead":
		case "cancelled":
		case "orphaned":
		case "cancelled_by_wipe":
			return true;
		default:
			return false;
		}
	}

	public static async Task<bool> TryCompleteAsync(string opKey, ulong opId = 0uL, string fromStatus = "pending")
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			return false;
		}
		if (string.Equals(fromStatus, "completed", StringComparison.Ordinal))
		{
			return true;
		}
		bool flag = opId != 0;
		if (flag)
		{
			flag = await MarkStatusAsync(opId, fromStatus, "completed").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			return true;
		}
		EconomyOpRow economyOpRow = await FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
		if (economyOpRow == null)
		{
			return false;
		}
		if (string.Equals(economyOpRow.Status, "completed", StringComparison.Ordinal))
		{
			return true;
		}
		if (await MarkStatusAsync(economyOpRow.Id, economyOpRow.Status, "completed").ConfigureAwait(continueOnCapturedContext: false))
		{
			return true;
		}
		economyOpRow = await FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
		return economyOpRow != null && string.Equals(economyOpRow.Status, "completed", StringComparison.Ordinal);
	}

	public static async Task<bool> TryFailPendingAsync(string opKey, string terminalReason)
	{
		if (string.IsNullOrWhiteSpace(opKey))
		{
			return false;
		}
		if (await MarkStatusByKeyAsync(opKey, "pending", "failed", terminalReason).ConfigureAwait(continueOnCapturedContext: false))
		{
			return true;
		}
		EconomyOpRow economyOpRow = await FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
		if (economyOpRow == null)
		{
			return false;
		}
		if (string.Equals(economyOpRow.Status, "failed", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "dead", StringComparison.Ordinal) || string.Equals(economyOpRow.Status, "cancelled", StringComparison.Ordinal))
		{
			return true;
		}
		if (!string.Equals(economyOpRow.Status, "pending", StringComparison.Ordinal))
		{
			return false;
		}
		return await MarkStatusAsync(economyOpRow.Id, "pending", "failed", terminalReason).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<EconomyOpRow?> ReadByKeyForUpdateAsync(MySqlConnection conn, MySqlTransaction tx, string opKey)
	{
		return await ReadByKeyInTx(conn, tx, opKey).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task BindActionTokenInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId, int actorUuid, string actionTokenHash, DateTime tokenExpiresAt)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `actor_uuid`=@au, `action_token_hash`=@th, `token_expires_at`=@te, `token_consumed_at`=NULL, `updated_at`=@now WHERE `id`=@id AND `status` IN ('pending','running') AND `token_consumed_at` IS NULL", conn, tx);
		cmd.Parameters.AddWithValue("@au", actorUuid);
		cmd.Parameters.AddWithValue("@th", actionTokenHash);
		cmd.Parameters.AddWithValue("@te", tokenExpiresAt);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", opId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task MarkCommittedInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId, string? resultJson)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `result_json`=@rj, `token_consumed_at`=@now, `updated_at`=@now, `completed_at`=@now, `confirm_attempts`=`confirm_attempts`+1 WHERE `id`=@id AND `token_consumed_at` IS NULL", conn, tx);
		cmd.Parameters.AddWithValue("@st", "committed");
		cmd.Parameters.AddWithValue("@rj", ((object)resultJson) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@id", opId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task IncrementConfirmAttemptsInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId)
	{
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `confirm_attempts`=`confirm_attempts`+1, `updated_at`=@now WHERE `id`=@id", conn, tx);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", opId);
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> MarkCancelledInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId, int actorUuid, string? reason)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `terminal_reason`=@tr, `cancel_reason`=@cr, `cancelled_at`=@now, `updated_at`=@now, `completed_at`=@now WHERE `id`=@id AND `actor_uuid`=@au AND `status`=@from AND `token_consumed_at` IS NULL", conn, tx))
		{
			cmd.Parameters.AddWithValue("@st", "cancelled");
			cmd.Parameters.AddWithValue("@tr", reason ?? "cancelled");
			cmd.Parameters.AddWithValue("@cr", reason ?? "cancelled");
			cmd.Parameters.AddWithValue("@now", nowMsk);
			cmd.Parameters.AddWithValue("@id", opId);
			cmd.Parameters.AddWithValue("@au", actorUuid);
			cmd.Parameters.AddWithValue("@from", "pending");
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	public static async Task MarkExpiredInTx(MySqlConnection conn, MySqlTransaction tx, ulong opId)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		await using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `terminal_reason`=@tr, `cancel_reason`=@cr, `expired_at`=@now, `cancelled_at`=@now, `updated_at`=@now, `completed_at`=@now, `confirm_attempts`=`confirm_attempts`+1 WHERE `id`=@id AND `status`=@from AND `token_consumed_at` IS NULL", conn, tx);
		cmd.Parameters.AddWithValue("@st", "cancelled");
		cmd.Parameters.AddWithValue("@tr", "token_expired");
		cmd.Parameters.AddWithValue("@cr", "token_expired");
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@id", opId);
		cmd.Parameters.AddWithValue("@from", "pending");
		await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<int> ExpireStalePendingInTx(MySqlConnection conn, MySqlTransaction tx, DateTime now, int limit)
	{
		if (limit <= 0)
		{
			limit = 100;
		}
		int result;
		await using (MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@st, `terminal_reason`=@tr, `cancel_reason`=@cr, `expired_at`=@now, `cancelled_at`=@now, `updated_at`=@now, `completed_at`=@now WHERE `status`=@from AND `token_consumed_at` IS NULL AND `token_expires_at` IS NOT NULL AND `token_expires_at`<@now " + $"ORDER BY `token_expires_at` ASC, `id` ASC LIMIT {limit}", conn, tx))
		{
			cmd.Parameters.AddWithValue("@st", "cancelled");
			cmd.Parameters.AddWithValue("@tr", "token_expired");
			cmd.Parameters.AddWithValue("@cr", "token_expired");
			cmd.Parameters.AddWithValue("@now", now);
			cmd.Parameters.AddWithValue("@from", "pending");
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static async Task<(int Completed, int Failed)> SyncStaleTokenlessPendingAsync(DateTime staleBefore, int limit = 100)
	{
		if (limit <= 0)
		{
			limit = 100;
		}
		List<(ulong Id, string Key)> rows = new List<(ulong, string)>();
		using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key` FROM `economy_ops` WHERE `status`=@st AND `token_consumed_at` IS NULL AND `token_expires_at` IS NULL " + $"AND `updated_at`<=@stale ORDER BY `id` ASC LIMIT {limit}"))
		{
			cmd.Parameters.AddWithValue("@st", "pending");
			cmd.Parameters.AddWithValue("@stale", staleBefore);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable != null)
			{
				foreach (DataRow row in dataTable.Rows)
				{
					if (row != null)
					{
						string text = Convert.ToString(row["op_key"]) ?? "";
						if (!string.IsNullOrWhiteSpace(text))
						{
							rows.Add((Convert.ToUInt64(row["id"]), text));
						}
					}
				}
			}
		}
		int completed = 0;
		int failed = 0;
		foreach (var item in rows)
		{
			ulong id = item.Id;
			string key = item.Key;
			string text2 = await EconomyLedger.ReadStatusByCreditKeyAsync(key).ConfigureAwait(continueOnCapturedContext: false);
			if (string.Equals(text2, "pending", StringComparison.Ordinal))
			{
				continue;
			}
			if (string.Equals(text2, "applied", StringComparison.Ordinal))
			{
				if (await TryCompleteAsync(key, id).ConfigureAwait(continueOnCapturedContext: false))
				{
					completed++;
				}
			}
			else if ((IsLedgerTerminalFailure(text2) || string.Equals(text2, "missing", StringComparison.Ordinal)) && await TryFailPendingAsync(key, "ledger_" + text2).ConfigureAwait(continueOnCapturedContext: false))
			{
				failed++;
			}
		}
		return (Completed: completed, Failed: failed);
	}

	private static async Task<EconomyOpRow?> ReadByKeyInTx(MySqlConnection conn, MySqlTransaction tx, string opKey)
	{
		EconomyOpRow result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT `id`,`op_key`,`domain`,`op_type`,`payload_hash`,`payload_json`,`status`,`terminal_reason`,`actor_uuid`,`action_token_hash`,`token_expires_at`,`token_consumed_at`,`result_json`,`confirm_attempts` FROM `economy_ops` WHERE `op_key`=@k LIMIT 1 FOR UPDATE", conn, tx))
		{
			cmd.Parameters.AddWithValue("@k", opKey);
			EconomyOpRow economyOpRow;
			await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				economyOpRow = ((await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ? ReadReader(reader) : null);
			}
			result = economyOpRow;
		}
		return result;
	}

	private static EconomyOpRow ReadReader(MySqlDataReader reader)
	{
		return new EconomyOpRow
		{
			Id = reader.GetUInt64(0),
			OpKey = reader.GetString(1),
			Domain = reader.GetString(2),
			OpType = reader.GetString(3),
			PayloadHash = (reader.IsDBNull(4) ? "" : reader.GetString(4)),
			PayloadJson = (reader.IsDBNull(5) ? null : reader.GetString(5)),
			Status = reader.GetString(6),
			TerminalReason = (reader.IsDBNull(7) ? null : reader.GetString(7)),
			ActorUuid = ((!reader.IsDBNull(8)) ? reader.GetInt32(8) : 0),
			ActionTokenHash = (reader.IsDBNull(9) ? null : reader.GetString(9)),
			TokenExpiresAt = (reader.IsDBNull(10) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(10))),
			TokenConsumedAt = (reader.IsDBNull(11) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(11))),
			ResultJson = (reader.IsDBNull(12) ? null : reader.GetString(12)),
			ConfirmAttempts = ((!reader.IsDBNull(13)) ? reader.GetInt32(13) : 0)
		};
	}

	private static EconomyOpRow Read(DataRow row)
	{
		return new EconomyOpRow
		{
			Id = Convert.ToUInt64(row["id"]),
			OpKey = (Convert.ToString(row["op_key"]) ?? ""),
			Domain = (Convert.ToString(row["domain"]) ?? ""),
			OpType = (Convert.ToString(row["op_type"]) ?? ""),
			PayloadHash = (Convert.ToString(row["payload_hash"]) ?? ""),
			PayloadJson = ((row["payload_json"] == DBNull.Value) ? null : Convert.ToString(row["payload_json"])),
			Status = (Convert.ToString(row["status"]) ?? ""),
			TerminalReason = ((row["terminal_reason"] == DBNull.Value) ? null : Convert.ToString(row["terminal_reason"])),
			ActorUuid = ((row.Table.Columns.Contains("actor_uuid") && row["actor_uuid"] != DBNull.Value) ? Convert.ToInt32(row["actor_uuid"]) : 0),
			ActionTokenHash = ((row.Table.Columns.Contains("action_token_hash") && row["action_token_hash"] != DBNull.Value) ? Convert.ToString(row["action_token_hash"]) : null),
			TokenExpiresAt = ((row.Table.Columns.Contains("token_expires_at") && row["token_expires_at"] != DBNull.Value) ? new DateTime?(Convert.ToDateTime(row["token_expires_at"])) : ((DateTime?)null)),
			TokenConsumedAt = ((row.Table.Columns.Contains("token_consumed_at") && row["token_consumed_at"] != DBNull.Value) ? new DateTime?(Convert.ToDateTime(row["token_consumed_at"])) : ((DateTime?)null)),
			ResultJson = ((row.Table.Columns.Contains("result_json") && row["result_json"] != DBNull.Value) ? Convert.ToString(row["result_json"]) : null),
			ConfirmAttempts = ((row.Table.Columns.Contains("confirm_attempts") && row["confirm_attempts"] != DBNull.Value) ? Convert.ToInt32(row["confirm_attempts"]) : 0)
		};
	}
}
