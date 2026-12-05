using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.Containers.Settlement;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Functions;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class CharacterWipeJobs
{
	public sealed class WipeJob
	{
		public ulong Id;

		public int TargetUuid;

		public string TargetName = "";

		public int AdminUuid;

		public string AdminName = "";

		public int AdminLvl;

		public string Reason = "";

		public string Phase = "snapshot";

		public string Status = "pending";

		public string? PayloadJson;

		public string? LastError;
	}

	public sealed class WipePayload
	{
		public int PersonalBankId;

		public List<int> PropertyBankIds = new List<int>();

		public List<int> HouseIds = new List<int>();

		public List<int> BusinessIds = new List<int>();

		public List<int> AtmIds = new List<int>();

		public List<int> VehicleIds = new List<int>();

		public List<int> OwnBidAuctionIds = new List<int>();

		public List<int> AssetAuctionIds = new List<int>();

		public int Sim = -1;

		public int WeddingPartnerUuid;

		public long CashAfter;
	}

	public const string Domain = "wipe";

	public const string StatusPending = "pending";

	public const string StatusRunning = "running";

	public const string StatusCompleted = "completed";

	public const string StatusFailed = "failed";

	public const string StatusDead = "dead";

	public const string PhaseSnapshot = "snapshot";

	public const string PhasePurchaseDrain = "purchase_drain";

	public const string PhaseAuctionPrepare = "auction_prepare";

	public const string PhaseBetEscrowDrain = "bet_escrow_drain";

	public const string PhaseContainerDrain = "container_drain";

	public const string PhaseMoneyBarrier = "money_barrier";

	public const string PhaseMarketplace = "marketplace";

	public const string PhaseProperties = "properties";

	public const string PhaseInventories = "inventories";

	public const string PhaseFinalize = "finalize";

	private const int MaxAttempts = 20;

	private const int LeaseSeconds = 120;

	private static readonly nLog Log = new nLog("Core.CharacterWipeJobs");

	private static readonly string ProcessOwner = $"{Environment.MachineName}:{Process.GetCurrentProcess().Id}:{Guid.NewGuid():N}";

	private static int _started;

	private static int _draining;

	private static readonly ConcurrentDictionary<int, byte> BlockedUuids = new ConcurrentDictionary<int, byte>();

	private const string JobColumns = "SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` ";

	public static Func<WipeJob, CancellationToken, Task>? ExecutePhasesAsync { get; set; }

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		Timers.Start("characterWipeJobs", 3000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _draining, 1, 0) == 0)
			{
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						await DrainOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"DrainOnceAsync: {arg}");
					}
					finally
					{
						Interlocked.Exchange(ref _draining, 0);
					}
				}, "characterWipeJobs", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\CharacterWipeJobs.cs", 89);
				if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
				{
					Interlocked.Exchange(ref _draining, 0);
				}
			}
		});
	}

	public static async Task<(bool Created, bool Retried, WipeJob? Job, string? Error)> EnqueueOrGetAsync(string adminName, int adminUuid, int adminLvl, string targetName, int targetUuid, string reason)
	{
		if (targetUuid <= 0 || string.IsNullOrEmpty(targetName))
		{
			return (Created: false, Retried: false, Job: null, Error: "invalid_target");
		}
		(bool, bool, WipeJob, string) result = await EnqueueOrGetSqlAsync(MySQL.GetMainConnectionString(), adminName, adminUuid, adminLvl, targetName, targetUuid, reason, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if ((result.Item1 || result.Item2) && result.Item3 != null)
		{
			MarkBlocked(result.Item3);
		}
		if (result.Item2)
		{
			EconomyIntegrityDiagnostics.AlertOperational("wipe_retry", $"wipe={result.Item3.Id}");
		}
		return result;
	}

	private static async Task<(bool Created, bool Retried, WipeJob? Job, string? Error)> EnqueueOrGetSqlAsync(string connectionString, string adminName, int adminUuid, int adminLvl, string targetName, int targetUuid, string reason, CancellationToken cancellationToken)
	{
		if (targetUuid <= 0 || string.IsNullOrEmpty(targetName))
		{
			return (Created: false, Retried: false, Job: null, Error: "invalid_target");
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(targetUuid) }, async () =>
				{
					(bool Created, bool Retried, WipeJob? Job, string? Error) result2;
					await using (MySqlConnection connection = new MySqlConnection(connectionString))
					{
						await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						(bool Created, bool Retried, WipeJob? Job, string? Error) tuple;
						await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								(bool Created, bool Retried, WipeJob? Job, string? Error) result = await EnqueueOrGetInTransactionAsync(connection, transaction, adminName, adminUuid, adminLvl, targetName, targetUuid, reason, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								tuple = result;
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
						result2 = tuple;
					}
					return result2;
				}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task<(bool Created, bool Retried, WipeJob? Job, string? Error)> EnqueueOrGetInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, string adminName, int adminUuid, int adminLvl, string targetName, int targetUuid, string reason, CancellationToken ct)
	{
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(targetUuid));
		await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "economy_ops").ConfigureAwait(continueOnCapturedContext: false);
		bool targetExists;
		await using (MySqlCommand actor = new MySqlCommand("SELECT `uuid` FROM `characters` WHERE `uuid`=@u FOR UPDATE", connection, transaction))
		{
			actor.Parameters.AddWithValue("@u", targetUuid);
			targetExists = await actor.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null;
		}
		WipeJob wipeJob = await ReadActiveInTransactionAsync(connection, transaction, targetUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (wipeJob != null)
		{
			return await ReuseOrRetryInTransactionAsync(connection, transaction, wipeJob, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!targetExists)
		{
			return (Created: false, Retried: false, Job: null, Error: "target_not_found");
		}
		DateTime nowMsk = ServerTime.NowMsk;
		string text = MetaPayload(targetName, adminName, adminLvl, reason);
		using MySqlCommand insert = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`active_key`,`actor_uuid`,`peer_uuid`,`external_id`,`payload_hash`,`payload_json`,`result_json`,`attempts`,`created_at`,`updated_at`,`next_attempt_at`) VALUES (@k,@dom,@phase,@st,'active',@au,@tu,@tu,@h,@meta,NULL,0,@now,@now,@now)", connection, transaction);
		insert.Parameters.AddWithValue("@k", $"wipe:{targetUuid}:{nowMsk.Ticks:x}");
		insert.Parameters.AddWithValue("@dom", "wipe");
		insert.Parameters.AddWithValue("@tu", targetUuid);
		insert.Parameters.AddWithValue("@au", adminUuid);
		insert.Parameters.AddWithValue("@h", EconomyOps.HashPayload(text));
		insert.Parameters.AddWithValue("@meta", text);
		insert.Parameters.AddWithValue("@phase", "snapshot");
		insert.Parameters.AddWithValue("@st", "pending");
		insert.Parameters.AddWithValue("@now", nowMsk);
		try
		{
			await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (MySqlException ex) when (ex.Number == 1062)
		{
			wipeJob = await ReadActiveInTransactionAsync(connection, transaction, targetUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (wipeJob != null)
			{
				return await ReuseOrRetryInTransactionAsync(connection, transaction, wipeJob, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			return (Created: false, Retried: false, Job: null, Error: "duplicate");
		}
		wipeJob = await ReadActiveInTransactionAsync(connection, transaction, targetUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (wipeJob == null)
		{
			return (Created: false, Retried: false, Job: null, Error: "enqueue_not_confirmed");
		}
		return (Created: true, Retried: false, Job: wipeJob, Error: null);
	}

	private static async Task<(bool Created, bool Retried, WipeJob? Job, string? Error)> ReuseOrRetryInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, WipeJob existing, CancellationToken ct)
	{
		if (existing.Status != "dead")
		{
			return (Created: false, Retried: false, Job: existing, Error: null);
		}
		(bool Created, bool Retried, WipeJob? Job, string? Error) result;
		await using (MySqlCommand retry = new MySqlCommand("UPDATE `economy_ops` SET `status`=@pending,`attempts`=0,`next_attempt_at`=@now,`lease_owner`=NULL,`lease_until`=NULL,`last_error`=NULL,`updated_at`=@now,`active_key`='active' WHERE `id`=@id AND `domain`='wipe' AND `status`=@dead", connection, transaction))
		{
			retry.Parameters.AddWithValue("@pending", "pending");
			retry.Parameters.AddWithValue("@dead", "dead");
			retry.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			retry.Parameters.AddWithValue("@id", existing.Id);
			result = ((await retry.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == 1) ? (Created: false, Retried: true, Job: existing, Error: null) : (Created: false, Retried: false, Job: existing, Error: "retry_failed"));
		}
		return result;
	}

	private static async Task<WipeJob?> ReadActiveInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, int targetUuid, CancellationToken ct)
	{
		WipeJob result;
		await using (MySqlCommand command = new MySqlCommand("SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` FROM `economy_ops` WHERE `domain`='wipe' AND `external_id`=@u AND `status` IN (@p,@r,@f,@d) ORDER BY `id` DESC LIMIT 1 FOR UPDATE", connection, transaction))
		{
			command.Parameters.AddWithValue("@u", targetUuid);
			command.Parameters.AddWithValue("@p", "pending");
			command.Parameters.AddWithValue("@r", "running");
			command.Parameters.AddWithValue("@f", "failed");
			command.Parameters.AddWithValue("@d", "dead");
			WipeJob wipeJob;
			await using (MySqlDataReader reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					wipeJob = null;
				}
				else
				{
					using DataTable dataTable = new DataTable();
					for (int i = 0; i < reader.FieldCount; i++)
					{
						dataTable.Columns.Add(reader.GetName(i), typeof(object));
					}
					object[] values = new object[reader.FieldCount];
					reader.GetValues(values);
					wipeJob = ReadJob(dataTable.Rows.Add(values));
				}
			}
			result = wipeJob;
		}
		return result;
	}

	public static async Task<bool> RetryDeadAsync(ulong jobId)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@pending, `attempts`=0, `next_attempt_at`=@now, `lease_owner`=NULL, `lease_until`=NULL, `last_error`=NULL, `updated_at`=@now, `active_key`='active' WHERE `id`=@id AND `domain`='wipe' AND `status`=@dead");
		cmd.Parameters.AddWithValue("@pending", "pending");
		cmd.Parameters.AddWithValue("@dead", "dead");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", jobId);
		bool ok = await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
		if (ok)
		{
			EconomyIntegrityDiagnostics.AlertOperational("wipe_retry", $"wipe={jobId}");
			WipeJob wipeJob = await ReadByIdAsync(jobId).ConfigureAwait(continueOnCapturedContext: false);
			if (wipeJob != null)
			{
				MarkBlocked(wipeJob);
			}
		}
		return ok;
	}

	public static async Task<(bool Ok, string? Error)> AbortDeadAsync(ulong jobId, int adminUuid)
	{
		WipeJob job = await ReadByIdAsync(jobId).ConfigureAwait(continueOnCapturedContext: false);
		if (job == null)
		{
			return (Ok: false, Error: "missing");
		}
		if (job.Status != "dead")
		{
			return (Ok: false, Error: "not_dead");
		}
		if (await MarketplacePurchaseStoreHasInFlight(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
		{
			return (Ok: false, Error: "purchases_inflight");
		}
		if (await HasSettlingAuctionsForUuidAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
		{
			return (Ok: false, Error: "auctions_settling");
		}
		if (await BetEscrow.HasInFlightForUuidAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
		{
			return (Ok: false, Error: "escrows_inflight");
		}
		if (await ContainerAuctionStore.HasInFlightForUuidAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
		{
			return (Ok: false, Error: "container_bets_inflight");
		}
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `status`=@completed, `op_type`=@phase, `completed_at`=@now, `updated_at`=@now, `last_error`=@err, `lease_owner`=NULL, `lease_until`=NULL, `active_key`=NULL, `next_attempt_at`=NULL WHERE `id`=@id AND `domain`='wipe' AND `status`=@dead AND `active_key`='active'");
		cmd.Parameters.AddWithValue("@completed", "completed");
		cmd.Parameters.AddWithValue("@phase", "finalize");
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@err", $"aborted_by_admin:{adminUuid}");
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@dead", "dead");
		if (await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			return (Ok: false, Error: "cas_miss");
		}
		ClearBlocked(job.TargetUuid);
		EconomyWipeBarrier.ClearWalletBlock(job.TargetUuid);
		EconomyIntegrityDiagnostics.AlertOperational("wipe_abort", $"wipe={jobId} admin={adminUuid}");
		return (Ok: true, Error: null);
	}

	public static async Task<WipeJob?> ReadByIdAsync(ulong jobId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` FROM `economy_ops` WHERE `id`=@id AND `domain`='wipe' LIMIT 1");
		cmd.Parameters.AddWithValue("@id", jobId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return ReadJob(dataTable.Rows[0]);
	}

	public static async Task<bool> UpdatePayloadAsync(ulong jobId, string payloadJson)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `result_json`=@pj, `updated_at`=@now WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now");
		cmd.Parameters.AddWithValue("@pj", payloadJson);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@owner", ProcessOwner);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	public static bool IsMutationBlocked(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		if (!HasActiveWipeSync(uuid))
		{
			BlockedUuids.TryRemove(uuid, out var _);
			return false;
		}
		BlockedUuids[uuid] = 1;
		return true;
	}

	public static bool IsWalletPhaseBlockedSync(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		using MySqlCommand command = WalletPhaseBlockedCommand(uuid);
		using DataTable dataTable = MySQL.QueryRead(command);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	public static async Task<bool> IsWalletPhaseBlockedInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, CancellationToken cancellationToken)
	{
		if (uuid <= 0)
		{
			return false;
		}
		using MySqlCommand cmd = WalletPhaseBlockedCommand(uuid, connection, transaction);
		return await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false) != null;
	}

	private static MySqlCommand WalletPhaseBlockedCommand(int uuid, MySqlConnection? connection = null, MySqlTransaction? transaction = null)
	{
		MySqlCommand mySqlCommand = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `domain`='wipe' AND `external_id`=@u AND `status` IN (@p,@r,@f,@d) AND `op_type` IN (@m,@mp,@pr,@inv,@fin) LIMIT 1", connection, transaction);
		mySqlCommand.Parameters.AddWithValue("@u", uuid);
		mySqlCommand.Parameters.AddWithValue("@p", "pending");
		mySqlCommand.Parameters.AddWithValue("@r", "running");
		mySqlCommand.Parameters.AddWithValue("@f", "failed");
		mySqlCommand.Parameters.AddWithValue("@d", "dead");
		mySqlCommand.Parameters.AddWithValue("@m", "money_barrier");
		mySqlCommand.Parameters.AddWithValue("@mp", "marketplace");
		mySqlCommand.Parameters.AddWithValue("@pr", "properties");
		mySqlCommand.Parameters.AddWithValue("@inv", "inventories");
		mySqlCommand.Parameters.AddWithValue("@fin", "finalize");
		return mySqlCommand;
	}

	private static bool HasActiveWipeSync(int uuid)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `domain`='wipe' AND `external_id`=@u AND `status` IN (@p,@r,@f,@d) LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@u", uuid);
		mySqlCommand.Parameters.AddWithValue("@p", "pending");
		mySqlCommand.Parameters.AddWithValue("@r", "running");
		mySqlCommand.Parameters.AddWithValue("@f", "failed");
		mySqlCommand.Parameters.AddWithValue("@d", "dead");
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static void MarkBlocked(int uuid)
	{
		if (uuid > 0)
		{
			BlockedUuids[uuid] = 1;
		}
	}

	private static void MarkBlocked(WipeJob job)
	{
		MarkBlocked(job.TargetUuid);
		if (PhaseHoldsMarketResurrect(job.Phase))
		{
			MarketProfilePersistenceQueue.BlockResurrect(job.TargetUuid, 0L);
		}
	}

	private static bool PhaseHoldsMarketResurrect(string? phase)
	{
		switch (phase)
		{
		default:
			return phase == "finalize";
		case "marketplace":
		case "properties":
		case "inventories":
			return true;
		}
	}

	private static void ClearBlocked(int uuid)
	{
		if (uuid > 0)
		{
			BlockedUuids.TryRemove(uuid, out var _);
		}
		MarketProfilePersistenceQueue.ClearResurrectBlock(uuid);
	}

	private static async Task<bool> MarketplacePurchaseStoreHasInFlight(int uuid)
	{
		return await MarketplacePurchaseStore.HasInFlightForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> HasSettlingAuctionsForUuidAsync(int uuid)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-auction` WHERE `settlement_status`=@st AND CAST(JSON_EXTRACT(`settlement_payload_json`,'$.WinnerUuid') AS UNSIGNED)=@u LIMIT 1");
		cmd.Parameters.AddWithValue("@st", "settling");
		cmd.Parameters.AddWithValue("@u", uuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	public static async Task<WipeJob?> FindActiveByTargetAsync(int targetUuid)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` FROM `economy_ops` WHERE `domain`='wipe' AND `external_id`=@u AND `status` IN (@p,@r,@f,@d) ORDER BY `id` DESC LIMIT 1");
		cmd.Parameters.AddWithValue("@u", targetUuid);
		cmd.Parameters.AddWithValue("@p", "pending");
		cmd.Parameters.AddWithValue("@r", "running");
		cmd.Parameters.AddWithValue("@f", "failed");
		cmd.Parameters.AddWithValue("@d", "dead");
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return ReadJob(dataTable.Rows[0]);
	}

	public static async Task<bool> IsLoginBlockedAsync(int targetUuid)
	{
		return await FindActiveByTargetAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false) != null;
	}

	private static async Task DrainOnceAsync()
	{
		DateTime now = ServerTime.NowMsk;
		using MySqlCommand claim = new MySqlCommand("SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` ,`attempts` FROM `economy_ops` WHERE `domain`='wipe' AND (  (`status`='pending' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now))  OR (`status`='failed' AND `next_attempt_at` IS NOT NULL AND `next_attempt_at`<=@now)  OR (`status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now))) ORDER BY `id` ASC LIMIT 8");
		claim.Parameters.AddWithValue("@now", now);
		using DataTable rows = await MySQL.QueryReadAsync(claim).ConfigureAwait(continueOnCapturedContext: false);
		if (rows == null || rows.Rows.Count == 0)
		{
			return;
		}
		foreach (DataRow row in rows.Rows)
		{
			if (row == null)
			{
				continue;
			}
			WipeJob job = ReadJob(row);
			Convert.ToUInt32(row["attempts"]);
			DateTime dateTime = now.AddSeconds(120.0);
			using MySqlCommand lockCmd = new MySqlCommand("UPDATE `economy_ops` SET `status`='running', `attempts`=`attempts`+1, `lease_owner`=@owner, `lease_until`=@lease, `updated_at`=@now, `active_key`='active' WHERE `id`=@id AND `domain`='wipe' AND (  (`status`='pending' AND (`next_attempt_at` IS NULL OR `next_attempt_at`<=@now))  OR (`status`='failed' AND `next_attempt_at` IS NOT NULL AND `next_attempt_at`<=@now)  OR (`status`='running' AND (`lease_until` IS NULL OR `lease_until`<=@now)))");
			lockCmd.Parameters.AddWithValue("@owner", ProcessOwner);
			lockCmd.Parameters.AddWithValue("@lease", dateTime);
			lockCmd.Parameters.AddWithValue("@id", job.Id);
			lockCmd.Parameters.AddWithValue("@now", now);
			if (await MySQL.QueryAsyncAffected(lockCmd).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				continue;
			}
			(WipeJob, uint)? tuple = await ReadOwnedAsync(job.Id).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.HasValue)
			{
				continue;
			}
			job = tuple.Value.Item1;
			uint attempts = tuple.Value.Item2;
			MarkBlocked(job);
			try
			{
				Func<WipeJob, CancellationToken, Task> exec = ExecutePhasesAsync;
				if (exec == null)
				{
					throw new InvalidOperationException("wipe phase executor not registered");
				}
				if (!(await RunOwnedAsync(job.Id, (CancellationToken ct) => exec(job, ct)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"wipe job={job.Id} lost lease during phases; skip completion", nLog.Type.Warn);
					EconomyIntegrityDiagnostics.AlertOperational("wipe_lost_lease_before_commit", $"wipe={job.Id}");
					goto end_IL_0387;
				}
				using (MySqlCommand done = new MySqlCommand("UPDATE `economy_ops` SET `status`='completed', `op_type`=@phase, `completed_at`=@now, `updated_at`=@now, `last_error`=NULL, `lease_owner`=NULL, `lease_until`=NULL, `active_key`=NULL WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now"))
				{
					done.Parameters.AddWithValue("@phase", "finalize");
					done.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					done.Parameters.AddWithValue("@id", job.Id);
					done.Parameters.AddWithValue("@owner", ProcessOwner);
					if (await MySQL.QueryAsyncAffected(done).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						Log.Write($"wipe job={job.Id} complete CAS missed; leave reclaimable", nLog.Type.Warn);
						EconomyIntegrityDiagnostics.AlertOperational("wipe_lost_lease_before_commit", $"wipe={job.Id}");
						continue;
					}
					ClearBlocked(job.TargetUuid);
					EconomyWipeBarrier.ClearWalletBlock(job.TargetUuid);
					Trigger.SendPunishment(CommandsAccess.AdminPrefix + job.AdminName + " полностью обнулил персонажа " + job.TargetName + ". Причина: " + job.Reason);
					GameLog.Admin(job.AdminUuid, "aClear(" + job.Reason + ")", job.TargetUuid);
				}
				goto end_IL_01af;
				end_IL_0387:;
			}
			catch (Exception ex)
			{
				if (!(await StillOwnsAsync(job.Id).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"wipe job={job.Id} lost lease after error; skip fail: {ex.Message}", nLog.Type.Warn);
					goto end_IL_071b;
				}
				if (attempts >= 20)
				{
					using (MySqlCommand dead = new MySqlCommand("UPDATE `economy_ops` SET `status`=@dead, `next_attempt_at`=NULL, `last_error`=@err, `lease_owner`=NULL, `lease_until`=NULL, `updated_at`=@now, `active_key`='active' WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now"))
					{
						dead.Parameters.AddWithValue("@dead", "dead");
						dead.Parameters.AddWithValue("@err", Truncate(ex.Message) ?? "");
						dead.Parameters.AddWithValue("@now", ServerTime.NowMsk);
						dead.Parameters.AddWithValue("@id", job.Id);
						dead.Parameters.AddWithValue("@owner", ProcessOwner);
						if (await MySQL.QueryAsyncAffected(dead).ConfigureAwait(continueOnCapturedContext: false) == 1)
						{
							MarkBlocked(job);
							AlertFailed(job, ex.Message);
							EconomyIntegrityDiagnostics.AlertOperational("wipe_dead", $"wipe={job.Id}");
						}
					}
					goto end_IL_071b;
				}
				DateTime dateTime2 = ServerTime.NowMsk.AddSeconds(Math.Min(300.0, 5.0 * Math.Pow(2.0, Math.Min(attempts, 6u))));
				using (MySqlCommand done = new MySqlCommand("UPDATE `economy_ops` SET `status`='failed', `next_attempt_at`=@next, `last_error`=@err, `lease_owner`=NULL, `lease_until`=NULL, `updated_at`=@now, `active_key`='active' WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now"))
				{
					done.Parameters.AddWithValue("@next", dateTime2);
					done.Parameters.AddWithValue("@err", Truncate(ex.Message) ?? "");
					done.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					done.Parameters.AddWithValue("@id", job.Id);
					done.Parameters.AddWithValue("@owner", ProcessOwner);
					await MySQL.QueryAsync(done).ConfigureAwait(continueOnCapturedContext: false);
					Log.Write($"wipe job={job.Id} target={job.TargetUuid}: {ex.Message}");
				}
				goto end_IL_01af;
				end_IL_071b:;
			}
			end_IL_01af:;
		}
	}

	public static async Task<bool> AdvancePhaseAsync(ulong jobId, string phase, string? payloadJson = null)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `op_type`=@phase, `result_json`=COALESCE(@pj, `result_json`), `updated_at`=@now WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now");
		cmd.Parameters.AddWithValue("@phase", phase);
		cmd.Parameters.AddWithValue("@pj", ((object)payloadJson) ?? ((object)DBNull.Value));
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@owner", ProcessOwner);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	private static string MetaPayload(string targetName, string adminName, int adminLvl, string? reason)
	{
		return JsonConvert.SerializeObject(new
		{
			target_name = (targetName ?? ""),
			admin_name = (adminName ?? ""),
			admin_lvl = adminLvl,
			reason = (reason ?? "")
		});
	}

	private static JObject? ReadMeta(string? payloadJson)
	{
		if (string.IsNullOrWhiteSpace(payloadJson))
		{
			return null;
		}
		try
		{
			return JObject.Parse(payloadJson);
		}
		catch (Exception ex)
		{
			Log.Write("ReadMeta Exception: " + ex.Message);
			return null;
		}
	}

	private static WipeJob ReadJob(DataRow row)
	{
		JObject jObject = ReadMeta((row["payload_json"] == DBNull.Value) ? null : row["payload_json"]?.ToString());
		return new WipeJob
		{
			Id = Convert.ToUInt64(row["id"]),
			TargetUuid = Convert.ToInt32(row["peer_uuid"]),
			TargetName = (jObject?.Value<string>("target_name") ?? ""),
			AdminUuid = Convert.ToInt32(row["actor_uuid"]),
			AdminName = (jObject?.Value<string>("admin_name") ?? ""),
			AdminLvl = (jObject?.Value<int?>("admin_lvl")).GetValueOrDefault(),
			Reason = (jObject?.Value<string>("reason") ?? ""),
			Phase = (row["op_type"]?.ToString() ?? "snapshot"),
			Status = (row["status"]?.ToString() ?? "pending"),
			PayloadJson = ((row["result_json"] == DBNull.Value) ? null : row["result_json"]?.ToString()),
			LastError = ((row["last_error"] == DBNull.Value) ? null : row["last_error"]?.ToString())
		};
	}

	public static async Task EnsureOwnsOrThrowAsync(ulong jobId, CancellationToken ct = default(CancellationToken))
	{
		ct.ThrowIfCancellationRequested();
		if (!(await StillOwnsAsync(jobId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new OperationCanceledException($"wipe job={jobId} lost lease");
		}
	}

	private static async Task<bool> RunOwnedAsync(ulong jobId, Func<CancellationToken, Task> work)
	{
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { SqlExecutionScope.CurrentToken });
		using (SqlExecutionScope.Enter(cts.Token))
		{
			Task task = work(cts.Token);
			TimeSpan renewEvery = TimeSpan.FromSeconds((double)Math.Max(15, 30));
			while (!task.IsCompleted)
			{
				Task task2 = Task.Delay(renewEvery);
				if (await Task.WhenAny(new Task[2] { task, task2 }).ConfigureAwait(continueOnCapturedContext: false) == task)
				{
					break;
				}
				if (await TryRenewLeaseAsync(jobId).ConfigureAwait(continueOnCapturedContext: false))
				{
					continue;
				}
				try
				{
					cts.Cancel();
				}
				catch
				{
				}
				try
				{
					if (await Task.WhenAny(new Task[2]
					{
						task,
						Task.Delay(TimeSpan.FromSeconds(30.0))
					}).ConfigureAwait(continueOnCapturedContext: false) == task)
					{
						await task.ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						Log.Write($"wipe job={jobId} abandoned after lease loss; executor still running", nLog.Type.Warn);
					}
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex2)
				{
					Log.Write($"wipe job={jobId} post-lease-loss Exception: {ex2.Message}", nLog.Type.Warn);
				}
				return false;
			}
			try
			{
				await task.ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				return false;
			}
			return await StillOwnsAsync(jobId).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<bool> TryRenewLeaseAsync(ulong jobId)
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `economy_ops` SET `lease_until`=@lease, `updated_at`=@now WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now");
		DateTime nowMsk = ServerTime.NowMsk;
		cmd.Parameters.AddWithValue("@lease", nowMsk.AddSeconds(120.0));
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@owner", ProcessOwner);
		return await MySQL.QueryAsyncAffected(cmd).ConfigureAwait(continueOnCapturedContext: false) == 1;
	}

	private static async Task<bool> StillOwnsAsync(ulong jobId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `economy_ops` WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now LIMIT 1");
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@owner", ProcessOwner);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static async Task<(WipeJob Job, uint Attempts)?> ReadOwnedAsync(ulong jobId)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id`,`peer_uuid`,`actor_uuid`,`op_type`,`status`,`payload_json`,`result_json`,`last_error` ,`attempts` FROM `economy_ops` WHERE `id`=@id AND `domain`='wipe' AND `lease_owner`=@owner AND `status`='running' AND `lease_until`>@now LIMIT 1");
		cmd.Parameters.AddWithValue("@id", jobId);
		cmd.Parameters.AddWithValue("@owner", ProcessOwner);
		cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		DataRow dataRow = dataTable.Rows[0];
		return (ReadJob(dataRow), Convert.ToUInt32(dataRow["attempts"]));
	}

	private static void AlertFailed(WipeJob job, string error)
	{
		string text = $"wipe #{job.Id} dead target={job.TargetName}({job.TargetUuid}) after {20}: {error}";
		Log.Write(text, nLog.Type.Error);
		Main.SendDiscordAlert("[CharacterWipe] " + text);
		try
		{
			Trigger.SendToAdmins(1, "!{#FF0000}[A][Wipe] " + text, 0);
		}
		catch (Exception ex)
		{
			Log.Write("AlertFailed: " + ex.Message);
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
