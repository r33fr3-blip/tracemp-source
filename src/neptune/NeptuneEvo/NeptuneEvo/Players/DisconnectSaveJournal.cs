using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Accounts.Save;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class DisconnectSaveJournal
{
	public sealed class ReviewEntry
	{
		public string Id = "";

		public string Reason = "";

		public int Uuid;

		public long AccountId;
	}

	private sealed class Decision
	{
		public string Id = "";

		public string Choice = "keep_database";

		public int Uuid;

		public int AdminUuid;

		public long AccountId;
	}

	private static readonly DurableOperationJournal Captures = new DurableOperationJournal(Path.Combine(Environment.GetEnvironmentVariable("TRACE_DURABLE_STATE_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "durable-state"), "disconnect-capture"));

	private static readonly CheckedSaveJournal Store = new CheckedSaveJournal(new DurableOperationJournal(Path.Combine(Environment.GetEnvironmentVariable("TRACE_DURABLE_STATE_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "durable-state"), "disconnect-save")), ("accounts", "id", true), ("characters", "uuid", false), ("sessions", "account_id", true), ("customization", "uuid", false), ("questschar", "char_id", false), ("bindcfg", "uuid", false), ("chatcfg", "uuid", false), ("battlepass", "userId", false), ("phoneinfo", "uuid", false));

	private static readonly ConcurrentDictionary<string, ReviewEntry> Reviews = new ConcurrentDictionary<string, ReviewEntry>();

	private static readonly DurableOperationJournal Decisions = new DurableOperationJournal(Path.Combine(Environment.GetEnvironmentVariable("TRACE_DURABLE_STATE_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "durable-state"), "disconnect-review"));

	public static int ReviewCount => Reviews.Count;

	public static Task CaptureAsync(string id, DisconnectPersistenceSnapshot data, CancellationToken ct)
	{
		return Captures.PutAsync(id, JsonConvert.SerializeObject(data), ct);
	}

	public static async Task PersistAsync(ServerBD db, string id, DisconnectPersistenceSnapshot data, CancellationToken ct)
	{
		await CaptureAsync(id, data, ct).ConfigureAwait(continueOnCapturedContext: false);
		if ((data.Character != null && data.Character.Uuid != data.Uuid) || (data.Uuid <= 0 && (data.Account?.AccountId ?? 0) <= 0))
		{
			throw new ArgumentException("Disconnect snapshot identity mismatch");
		}
		long accountId = data.Account?.AccountId ?? 0;
		string payload = JsonConvert.SerializeObject(data);
		await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
		{
			MySqlConnection c = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Save transaction connection is not open"));
			MySqlTransaction tx = (MySqlTransaction)db.Transaction;
			if (await Store.PrepareAsync(c, tx, id, data.Uuid, accountId, payload, token, async (CancellationToken currentToken) =>
			{
				bool flag2 = data.Character != null;
				if (flag2)
				{
					flag2 = !(await NeptuneEvo.Character.Save.Repository.IsSnapshotCurrentAsync(db, data.Character, currentToken).ConfigureAwait(continueOnCapturedContext: false));
				}
				return flag2;
			}).ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag = data.Character != null;
				if (flag)
				{
					flag = !(await NeptuneEvo.Character.Save.Repository.IsSnapshotCurrentAsync(db, data.Character, token).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					await Store.RecordCommitAsync(c, tx, id, data.Uuid, accountId, payload, token).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					if (data.Account != null)
					{
						await NeptuneEvo.Accounts.Save.Repository.SaveSql(db, data.Account).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (data.Character != null)
					{
						await NeptuneEvo.Character.Save.Repository.SaveSql(db, data.Character).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Store.RecordCommitAsync(c, tx, id, data.Uuid, accountId, payload, token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
		await Captures.AcknowledgeAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false);
		await Store.Journal.AcknowledgeAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<PlayerSaveResult> ResolveSupersededAsync(string connectionString, string id, DisconnectPersistenceSnapshot data, CancellationToken ct)
	{
		long accountId = data.Account?.AccountId ?? 0;
		if (data.Uuid < 0 || accountId < 0 || (data.Uuid == 0 && accountId == 0L) || (data.Character != null && data.Character.Uuid != data.Uuid))
		{
			return PlayerSaveResult.Conflict;
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 5000);
		using MySqlConnection connection = new MySqlConnection(connectionString);
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await Store.HasCompletedReceiptAsync(connection, id, data.Uuid, accountId, JsonConvert.SerializeObject(data), budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return PlayerSaveResult.Conflict;
		}
		await Captures.AcknowledgeAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false);
		await Store.Journal.AcknowledgeAsync(id, ct).ConfigureAwait(continueOnCapturedContext: false);
		return PlayerSaveResult.Saved;
	}

	public static async Task RecoverBeforeLoginAsync(CancellationToken ct = default(CancellationToken))
	{
		await RecoverReviewDecisionsAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		while (true)
		{
			List<JournalOperation> list = await Store.Journal.ReadPendingAsync(128, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (list.Count == 0)
			{
				break;
			}
			foreach (JournalOperation record in list.OrderBy((JournalOperation row) => row.SavedAtUtc))
			{
				SaveCheckpoint checkpoint;
				DisconnectPersistenceSnapshot disconnectPersistenceSnapshot;
				try
				{
					checkpoint = JsonConvert.DeserializeObject<SaveCheckpoint>(record.PayloadJson) ?? throw new JsonSerializationException("Invalid disconnect checkpoint");
					if (string.IsNullOrEmpty(checkpoint.Payload))
					{
						throw new JsonSerializationException("Empty disconnect snapshot");
					}
					disconnectPersistenceSnapshot = JsonConvert.DeserializeObject<DisconnectPersistenceSnapshot>(checkpoint.Payload) ?? throw new JsonSerializationException("Invalid disconnect snapshot");
					if (checkpoint.Uuid < 0 || checkpoint.AccountId < 0 || (checkpoint.Uuid == 0 && checkpoint.AccountId == 0L) || checkpoint.Baselines == null || disconnectPersistenceSnapshot.Uuid != checkpoint.Uuid || (disconnectPersistenceSnapshot.Account?.AccountId ?? 0) != checkpoint.AccountId || (disconnectPersistenceSnapshot.Character?.Uuid ?? 0) != checkpoint.Uuid)
					{
						throw new JsonSerializationException("Invalid disconnect identity");
					}
				}
				catch (JsonException)
				{
					await Store.Journal.QuarantineAsync(record.OperationId, ct).ConfigureAwait(continueOnCapturedContext: false);
					new nLog("DisconnectSaveJournal").Write("Malformed disconnect snapshot preserved in disk quarantine", nLog.Type.Warn);
					continue;
				}
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await PersistAsync(db, record.OperationId, disconnectPersistenceSnapshot, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (SaveReplayConflict)
				{
					NoteReview(record.OperationId, checkpoint.Uuid, checkpoint.AccountId, "baseline conflict");
					await Store.Journal.QuarantineAsync(record.OperationId, ct).ConfigureAwait(continueOnCapturedContext: false);
					new nLog("DisconnectSaveJournal").Write($"Snapshot conflict uuid={checkpoint.Uuid}; preserved in disk quarantine", nLog.Type.Warn);
				}
			}
		}
		while (true)
		{
			List<JournalOperation> list2 = await Captures.ReadPendingAsync(128, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (list2.Count == 0)
			{
				break;
			}
			foreach (JournalOperation record in list2)
			{
				DisconnectPersistenceSnapshot data = null;
				try
				{
					data = JsonConvert.DeserializeObject<DisconnectPersistenceSnapshot>(record.PayloadJson);
				}
				catch (JsonException)
				{
				}
				long accountId = (data?.Account?.AccountId).GetValueOrDefault();
				if (data != null && data.Uuid >= 0 && accountId >= 0 && (data.Uuid > 0 || accountId > 0) && (data.Character == null || data.Character.Uuid == data.Uuid))
				{
					using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
					using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
					await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (await Store.HasCompletedReceiptAsync(connection, record.OperationId, data.Uuid, accountId, record.PayloadJson, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						await Captures.AcknowledgeAsync(record.OperationId, ct).ConfigureAwait(continueOnCapturedContext: false);
						continue;
					}
				}
				await Captures.QuarantineAsync(record.OperationId, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (data != null)
				{
					NoteReview(record.OperationId, data.Uuid, data.Account?.AccountId ?? 0, "capture not prepared");
				}
				new nLog("DisconnectSaveJournal").Write($"Unprepared capture requires review id={record.OperationId} uuid={data?.Uuid ?? 0}", nLog.Type.Error);
			}
		}
		foreach (JournalOperation item in await Captures.ReadQuarantinedAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			try
			{
				DisconnectPersistenceSnapshot disconnectPersistenceSnapshot2 = JsonConvert.DeserializeObject<DisconnectPersistenceSnapshot>(item.PayloadJson);
				if (disconnectPersistenceSnapshot2 != null)
				{
					NoteReview(item.OperationId, disconnectPersistenceSnapshot2.Uuid, disconnectPersistenceSnapshot2.Account?.AccountId ?? 0, "capture quarantine");
				}
			}
			catch (JsonException)
			{
			}
		}
		foreach (JournalOperation item2 in await Store.Journal.ReadQuarantinedAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			try
			{
				SaveCheckpoint saveCheckpoint = JsonConvert.DeserializeObject<SaveCheckpoint>(item2.PayloadJson);
				if (saveCheckpoint != null)
				{
					NoteReview(item2.OperationId, saveCheckpoint.Uuid, saveCheckpoint.AccountId, "checkpoint quarantine");
				}
			}
			catch (JsonException)
			{
			}
		}
	}

	public static void NoteReview(string id, int uuid, long accountId, string reason)
	{
		if (Guid.TryParseExact(id, "N", out var _))
		{
			Reviews[id] = new ReviewEntry
			{
				Id = id,
				Uuid = uuid,
				AccountId = accountId,
				Reason = reason
			};
		}
	}

	public static void RequireReviewed(int uuid, long accountId)
	{
		foreach (ReviewEntry value in Reviews.Values)
		{
			if ((uuid > 0 && value.Uuid == uuid) || (accountId > 0 && value.AccountId == accountId))
			{
				throw new InvalidOperationException("Snapshot requires review id=" + value.Id + " reason=" + value.Reason);
			}
		}
	}

	public static ReviewEntry[] GetReviews()
	{
		return Reviews.Values.ToArray();
	}

	private static async Task ArchiveDecisionAsync(Decision decision, CancellationToken ct)
	{
		if (decision.Choice != "keep_database" || !Guid.TryParseExact(decision.Id, "N", out var _))
		{
			throw new InvalidDataException("Invalid save review decision");
		}
		await Store.Journal.ArchiveReviewedAsync(decision.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
		await Captures.ArchiveReviewedAsync(decision.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
		DurableDisconnectSave.AcceptReviewedDatabase(decision.Id);
		Reviews.TryRemove(decision.Id, out ReviewEntry _);
		await Decisions.ArchiveReviewedAsync(decision.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task RecoverReviewDecisionsAsync(CancellationToken ct)
	{
		foreach (JournalOperation item in await Decisions.ReadPendingAsync(8192, ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			Decision decision = JsonConvert.DeserializeObject<Decision>(item.PayloadJson) ?? throw new InvalidDataException("Invalid review decision");
			if (item.OperationId != decision.Id)
			{
				throw new InvalidDataException("Review identity mismatch");
			}
			await ArchiveDecisionAsync(decision, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task<bool> AcceptDatabaseAsync(string id, int adminUuid, CancellationToken ct)
	{
		if (!Reviews.TryGetValue(id, out ReviewEntry row))
		{
			return false;
		}
		Decision decision = new Decision
		{
			Id = id,
			Uuid = row.Uuid,
			AccountId = row.AccountId,
			AdminUuid = adminUuid
		};
		await Decisions.PutAsync(id, JsonConvert.SerializeObject(decision), ct).ConfigureAwait(continueOnCapturedContext: false);
		await ArchiveDecisionAsync(decision, ct).ConfigureAwait(continueOnCapturedContext: false);
		new nLog("SaveReview").Write($"admin={adminUuid} decision=keep_database id={id} uuid={row.Uuid}; snapshot archived", nLog.Type.Warn);
		return true;
	}
}
