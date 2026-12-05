using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.DataProvider;
using LinqToDB.DataProvider.MySql;
using MySqlConnector;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages;

public sealed class SmsBattlePassProgressStore
{
	private readonly Func<string> connectionString;

	public SmsBattlePassProgressStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public static async Task EnqueueInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, SmsBattlePassIntent intent, CancellationToken ct)
	{
		intent.Validate();
		using (SqlExecutionScope.Enter(ct))
		{
			await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
			await using (MySqlCommand character = new MySqlCommand("SELECT time FROM characters WHERE uuid=@uuid AND IsDelete=0 FOR UPDATE", connection, transaction))
			{
				character.Parameters.AddWithValue("@uuid", intent.CharacterUuid);
				if (ReadWipeVersion(await character.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) != intent.WipeVersion)
				{
					return;
				}
			}
			if (!(await HasBlockingWipeAsync(connection, transaction, intent, ct).ConfigureAwait(continueOnCapturedContext: false)))
			{
				string payload = JsonConvert.SerializeObject(intent);
				EconomyOpRow economyOpRow = await EconomyOps.EnsureInTransaction(connection, transaction, intent.Key, "phone", "bp77", payload, intent.CharacterUuid, 0, null, "completed").ConfigureAwait(continueOnCapturedContext: false);
				if (economyOpRow == null)
				{
					throw new InvalidDataException("SMS BattlePass operation payload mismatch");
				}
				await EconomyEffects.EnqueueInTransaction(connection, transaction, economyOpRow.Id, "phone", intent.Key, payload).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	public static async Task CancelCharacterAsync(int uuid, CancellationToken ct)
	{
		if (uuid <= 0)
		{
			throw new ArgumentException("Invalid SMS BattlePass character");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
			await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false);
			await CancelCharacterInTransactionAsync(connection, transaction, uuid, ct).ConfigureAwait(continueOnCapturedContext: false);
			await transaction.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task CancelCharacterInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, CancellationToken ct)
	{
		if (uuid <= 0)
		{
			throw new ArgumentException("Invalid SMS BattlePass character");
		}
		await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
		await using (MySqlCommand character = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@uuid FOR UPDATE", connection, transaction))
		{
			character.Parameters.AddWithValue("@uuid", uuid);
			await character.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		await using (MySqlCommand character = new MySqlCommand("SELECT id FROM economy_ops WHERE domain='phone' AND op_type='bp77' AND actor_uuid=@uuid ORDER BY id FOR UPDATE", connection, transaction))
		{
			character.Parameters.AddWithValue("@uuid", uuid);
			await using MySqlDataReader rows = await character.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			while (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
			}
		}
		await using (MySqlCommand character = new MySqlCommand("UPDATE economy_ops o SET status='cancelled',terminal_reason='character_wipe',updated_at=@now,completed_at=@now WHERE o.domain='phone' AND o.op_type='bp77' AND o.actor_uuid=@uuid AND EXISTS(SELECT 1 FROM economy_effects e WHERE e.op_id=o.id AND e.effect_key=o.op_key AND e.status<>'applied')", connection, transaction))
		{
			character.Parameters.AddWithValue("@uuid", uuid);
			character.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			await character.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		await using MySqlCommand effects = new MySqlCommand("UPDATE economy_effects e JOIN economy_ops o ON o.id=e.op_id SET e.status='applied',e.applied_at=@now,e.last_error='character_wipe',e.lease_owner=NULL,e.lease_until=NULL,e.next_attempt_at=NULL WHERE o.domain='phone' AND o.op_type='bp77' AND o.actor_uuid=@uuid AND o.status='cancelled' AND e.effect_key=o.op_key AND e.status<>'applied'", connection, transaction);
		effects.Parameters.AddWithValue("@uuid", uuid);
		effects.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		await effects.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<bool> IsBlockedAsync(SmsBattlePassIntent intent, CancellationToken ct)
	{
		intent.Validate();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(connectionString()))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = await IsCancelledAsync(connection, null, intent, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			bool flag4;
			await using (MySqlCommand character = new MySqlCommand("SELECT time FROM characters WHERE uuid=@uuid AND IsDelete=0", connection))
			{
				character.Parameters.AddWithValue("@uuid", intent.CharacterUuid);
				bool flag2 = flag;
				if (!flag2)
				{
					flag2 = ReadWipeVersion(await character.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)) != intent.WipeVersion;
				}
				bool flag3 = flag2;
				if (!flag3)
				{
					flag3 = await HasBlockingWipeAsync(connection, null, intent, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				flag4 = flag3;
			}
			result = flag4;
		}
		return result;
	}

	public async Task<bool> IsCompletedAsync(SmsBattlePassIntent intent, CancellationToken ct)
	{
		intent.Validate();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		bool result;
		await using (MySqlConnection connection = new MySqlConnection(connectionString()))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			result = await ReadCompletedAsync(connection, null, intent, locked: false, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public async Task PersistAsync(SmsBattlePassIntent intent, CharacterSaveSnapshot? snapshot, CancellationToken ct)
	{
		intent.Validate();
		TimeInfo timeInfo = ((snapshot == null) ? null : JsonConvert.DeserializeObject<TimeInfo>(snapshot.Time ?? "{}"));
		if (snapshot != null && (snapshot.Uuid != intent.CharacterUuid || snapshot.BattlePass?.SeasonId != intent.Season || timeInfo?.SmsBattlePassWipeVersion != intent.WipeVersion || timeInfo == null || timeInfo.SmsBattlePassOperations?.ContainsKey(intent.OperationId) != true))
		{
			throw new ArgumentException("SMS BattlePass full snapshot and marker required");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			await using MySqlConnection connection = new MySqlConnection(connectionString());
			await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				List<string> list = new List<string> { "economy_domain_acks" };
				if (snapshot != null)
				{
					list.AddRange(new string[6] { "characters", "customization", "questschar", "bindcfg", "chatcfg", "battlepass" });
					if (snapshot.PhoneSettings != null)
					{
						list.Add("phoneinfo");
					}
				}
				await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, list.ToArray()).ConfigureAwait(continueOnCapturedContext: false);
				if (snapshot != null)
				{
					await using MySqlCommand owner = new MySqlCommand("SELECT time FROM characters WHERE uuid=@uuid AND IsDelete=0 FOR UPDATE", connection, transaction);
					owner.Parameters.AddWithValue("@uuid", intent.CharacterUuid);
					if (ReadWipeVersion(await owner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) != intent.WipeVersion)
					{
						snapshot = null;
					}
				}
				bool flag = await IsCancelledAsync(connection, transaction, intent, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (!flag)
				{
					flag = await HasBlockingWipeAsync(connection, transaction, intent, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (flag)
				{
					snapshot = null;
				}
				if (await ReadCompletedAsync(connection, transaction, intent, locked: true, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				if (snapshot != null)
				{
					IDataProvider dataProvider = MySqlTools.GetDataProvider(MySqlVersion.MySql80, MySqlProvider.MySqlConnector);
					await using ServerBD db = new ServerBD(new DataOptions().UseTransaction(dataProvider, transaction));
					await NeptuneEvo.Character.Save.Repository.SaveSql(db, snapshot, markBankDirty: false).ConfigureAwait(continueOnCapturedContext: false);
				}
				await using MySqlCommand ack = new MySqlCommand("INSERT INTO economy_domain_acks(ack_key,domain,status,payload_json,created_at,applied_at,last_error) VALUES(@key,'phone',@status,@payload,UTC_TIMESTAMP(),UTC_TIMESTAMP(),NULL) ON DUPLICATE KEY UPDATE status=@status,payload_json=@payload,applied_at=UTC_TIMESTAMP(),last_error=NULL", connection, transaction);
				ack.Parameters.AddWithValue("@key", intent.Key);
				ack.Parameters.AddWithValue("@status", (snapshot == null) ? "skipped" : "applied");
				ack.Parameters.AddWithValue("@payload", JsonConvert.SerializeObject(intent));
				await ack.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				await transaction.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
				try
				{
					await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				throw;
			}
		}
	}

	private static async Task<bool> IsCancelledAsync(MySqlConnection connection, MySqlTransaction? transaction, SmsBattlePassIntent intent, CancellationToken ct)
	{
		bool result;
		await using (MySqlCommand operation = new MySqlCommand("SELECT status,payload_hash,payload_json FROM economy_ops WHERE op_key=@key AND domain='phone' AND op_type='bp77' AND actor_uuid=@uuid" + ((transaction != null) ? " FOR UPDATE" : ""), connection, transaction))
		{
			operation.Parameters.AddWithValue("@key", intent.Key);
			operation.Parameters.AddWithValue("@uuid", intent.CharacterUuid);
			bool flag;
			await using (MySqlDataReader reader = await operation.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					flag = true;
				}
				else
				{
					string text = EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(intent));
					if (reader.IsDBNull(1) || reader.IsDBNull(2) || reader.GetString(1) != EconomyOps.HashPayload(text) || reader.GetString(2) != text)
					{
						throw new InvalidDataException("SMS BattlePass parent payload mismatch");
					}
					flag = reader.GetString(0) == "cancelled";
				}
			}
			result = flag;
		}
		return result;
	}

	private static async Task<bool> HasBlockingWipeAsync(MySqlConnection connection, MySqlTransaction? transaction, SmsBattlePassIntent intent, CancellationToken ct)
	{
		bool result;
		await using (MySqlCommand wipe = new MySqlCommand("SELECT 1 FROM economy_ops WHERE domain='wipe' AND external_id=@uuid AND status IN (@pending,@running,@failed,@dead) LIMIT 1", connection, transaction))
		{
			wipe.Parameters.AddWithValue("@uuid", intent.CharacterUuid);
			wipe.Parameters.AddWithValue("@pending", "pending");
			wipe.Parameters.AddWithValue("@running", "running");
			wipe.Parameters.AddWithValue("@failed", "failed");
			wipe.Parameters.AddWithValue("@dead", "dead");
			result = await wipe.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null;
		}
		return result;
	}

	private static long? ReadWipeVersion(object? value)
	{
		if (value == null)
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<TimeInfo>((value == DBNull.Value) ? "{}" : (Convert.ToString(value) ?? "{}"))?.SmsBattlePassWipeVersion ?? 0;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static async Task<bool> ReadCompletedAsync(MySqlConnection connection, MySqlTransaction? transaction, SmsBattlePassIntent intent, bool locked, CancellationToken ct)
	{
		bool result;
		await using (MySqlCommand receipt = new MySqlCommand("SELECT status,payload_json FROM economy_domain_acks WHERE ack_key=@key" + (locked ? " FOR UPDATE" : ""), connection, transaction))
		{
			receipt.Parameters.AddWithValue("@key", intent.Key);
			bool flag;
			await using (MySqlDataReader reader = await receipt.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					flag = false;
				}
				else
				{
					if (reader.IsDBNull(1) || reader.GetString(1) != JsonConvert.SerializeObject(intent))
					{
						throw new InvalidDataException("SMS BattlePass receipt payload mismatch");
					}
					flag = reader.GetString(0) == "applied" || reader.GetString(0) == "skipped";
				}
			}
			result = flag;
		}
		return result;
	}
}
