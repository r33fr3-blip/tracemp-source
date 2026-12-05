using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Newtonsoft.Json;

namespace NeptuneEvo.Players;

public sealed class CheckedSaveJournal
{
	public readonly DurableOperationJournal Journal;

	private readonly (string Table, string Owner, bool Account)[] watched;

	public CheckedSaveJournal(DurableOperationJournal journal, params (string Table, string Owner, bool Account)[] watched)
	{
		Journal = journal;
		for (int i = 0; i < watched.Length; i++)
		{
			(string, string, bool) tuple = watched[i];
			if (!Regex.IsMatch(tuple.Item1, "^[a-zA-Z0-9_]+$") || !Regex.IsMatch(tuple.Item2, "^[a-zA-Z0-9_]+$"))
			{
				throw new ArgumentException("Invalid checkpoint table identifier");
			}
		}
		this.watched = watched.OrderBy(((string Table, string Owner, bool Account) row) => (!(row.Table == "accounts")) ? ((row.Table == "characters") ? 1 : 2) : 0).ThenBy(((string Table, string Owner, bool Account) row) => row.Table, StringComparer.Ordinal).ToArray();
	}

	private static string Hash(string payload)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
	}

	private static string Key(string id)
	{
		return "disconnect:" + id;
	}

	public static bool MatchesCompletedReceipt(string payload, int uuid, long accountId, string payloadHash, int actorUuid, long receiptAccountId, string status)
	{
		if (uuid >= 0 && accountId >= 0 && (uuid > 0 || accountId > 0) && uuid == actorUuid && accountId == receiptAccountId && status == "completed")
		{
			return string.Equals(Hash(payload), payloadHash, StringComparison.Ordinal);
		}
		return false;
	}

	public async Task<bool> HasCompletedReceiptAsync(MySqlConnection c, string id, int uuid, long accountId, string payload, CancellationToken ct)
	{
		if (!Guid.TryParseExact(id, "N", out var _) || uuid < 0 || accountId < 0 || (uuid == 0 && accountId == 0L))
		{
			return false;
		}
		bool result2;
		await using (MySqlCommand receipt = new MySqlCommand("SELECT payload_hash,actor_uuid,external_id,status FROM economy_ops WHERE op_key=@k", c))
		{
			receipt.Parameters.AddWithValue("@k", Key(id));
			bool flag;
			await using (MySqlDataReader reader = await receipt.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				flag = await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false) && MatchesCompletedReceipt(payload, uuid, accountId, reader.GetString(0), reader.GetInt32(1), reader.GetInt64(2), reader.GetString(3));
			}
			result2 = flag;
		}
		return result2;
	}

	public async Task<bool> PrepareAsync(MySqlConnection c, MySqlTransaction tx, string id, int uuid, long accountId, string payload, CancellationToken ct, Func<CancellationToken, Task<bool>>? maySupersedeBaseline = null)
	{
		if (!Guid.TryParseExact(id, "N", out var _) || uuid < 0 || accountId < 0 || (uuid == 0 && accountId == 0L))
		{
			throw new ArgumentException("Invalid save identity");
		}
		await using (MySqlCommand receipt = new MySqlCommand("SELECT payload_hash,actor_uuid,external_id,status FROM economy_ops WHERE op_key=@k FOR UPDATE", c, tx))
		{
			receipt.Parameters.AddWithValue("@k", Key(id));
			bool result2;
			await using (MySqlDataReader reader = await receipt.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (!MatchesCompletedReceipt(payload, uuid, accountId, reader.GetString(0), reader.GetInt32(1), reader.GetInt64(2), reader.GetString(3)))
					{
						throw new SaveReplayConflict();
					}
					result2 = false;
					goto IL_0342;
				}
			}
			goto end_IL_0104;
			IL_0342:
			return result2;
			end_IL_0104:;
		}
		(string Table, string Owner, bool Account)[] applicable = watched.Where(((string Table, string Owner, bool Account) tuple) => (!tuple.Account) ? (uuid > 0) : (accountId > 0)).ToArray();
		string[] tables = applicable.Select(((string Table, string Owner, bool Account) tuple) => tuple.Table).Concat(new string[1] { "economy_ops" }).Distinct()
			.ToArray();
		await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, tables).ConfigureAwait(continueOnCapturedContext: false);
		Dictionary<string, string> current = new Dictionary<string, string>();
		(string Table, string Owner, bool Account)[] array = applicable;
		for (int num = 0; num < array.Length; num++)
		{
			(string Table, string Owner, bool Account) row = array[num];
			await using MySqlCommand receipt = new MySqlCommand("SELECT * FROM `" + row.Table + "` WHERE `" + row.Owner + "`=@owner FOR UPDATE", c, tx);
			receipt.Parameters.AddWithValue("@owner", row.Account ? accountId : uuid);
			List<string> rows = new List<string>();
			await using MySqlDataReader reader = await receipt.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			while (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (rows.Count >= 2048)
				{
					throw new InvalidOperationException("Save checkpoint row budget exceeded");
				}
				SortedDictionary<string, string> sortedDictionary = new SortedDictionary<string, string>(StringComparer.Ordinal);
				for (int num2 = 0; num2 < reader.FieldCount; num2++)
				{
					object value = reader.GetValue(num2);
					sortedDictionary[reader.GetName(num2)] = ((value == DBNull.Value) ? "null" : ("value:" + ((value is DateTime dateTime) ? dateTime.ToString("O", CultureInfo.InvariantCulture) : ((value is byte[] inArray) ? Convert.ToBase64String(inArray) : (Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")))));
				}
				rows.Add(JsonConvert.SerializeObject(sortedDictionary));
			}
			rows.Sort(StringComparer.Ordinal);
			current[row.Table] = Hash(JsonConvert.SerializeObject(rows));
		}
		JournalOperation journalOperation = await Journal.ReadAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (journalOperation == null)
		{
			SaveCheckpoint value2 = new SaveCheckpoint
			{
				Uuid = uuid,
				AccountId = accountId,
				Payload = payload,
				Baselines = current
			};
			await Journal.PutAsync(id, JsonConvert.SerializeObject(value2), ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			SaveCheckpoint checkpoint = JsonConvert.DeserializeObject<SaveCheckpoint>(journalOperation.PayloadJson);
			if (checkpoint == null || checkpoint.Uuid != uuid || checkpoint.AccountId != accountId || checkpoint.Payload != payload || checkpoint.Baselines == null || checkpoint.Baselines.Count != current.Count)
			{
				throw new SaveReplayConflict();
			}
			bool flag = current.Any((KeyValuePair<string, string> keyValuePair) => !checkpoint.Baselines.TryGetValue(keyValuePair.Key, out string value3) || value3 != keyValuePair.Value);
			if (flag)
			{
				bool flag2 = maySupersedeBaseline == null;
				if (!flag2)
				{
					flag2 = !(await maySupersedeBaseline(ct).ConfigureAwait(continueOnCapturedContext: false));
				}
				flag = flag2;
			}
			if (flag)
			{
				throw new SaveReplayConflict();
			}
		}
		return true;
	}

	public async Task RecordCommitAsync(MySqlConnection c, MySqlTransaction tx, string id, int uuid, long accountId, string payload, CancellationToken ct)
	{
		await using MySqlCommand receipt = new MySqlCommand("INSERT INTO economy_ops (op_key,domain,op_type,payload_hash,status,actor_uuid,peer_uuid,external_id,created_at,updated_at,completed_at) VALUES (@k,'disconnect_save','snapshot',@hash,'completed',@uuid,0,@account,UTC_TIMESTAMP(),UTC_TIMESTAMP(),UTC_TIMESTAMP())", c, tx);
		receipt.Parameters.AddWithValue("@k", Key(id));
		receipt.Parameters.AddWithValue("@hash", Hash(payload));
		receipt.Parameters.AddWithValue("@uuid", uuid);
		receipt.Parameters.AddWithValue("@account", accountId);
		await receipt.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
	}
}
