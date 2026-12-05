using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.Containers.Settlement;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Chars;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyReconciliation
{
	private static readonly nLog Log = new nLog("Core.EconomyReconciliation");

	private static readonly TimeSpan StaleAge = TimeSpan.FromMinutes(5.0);

	private static int _started;

	private static int _running;

	private static readonly (string Code, string Remediation, string Sql)[] ImpossibleConservationChecks = new (string, string, string)[3]
	{
		("conservation_item_ground_and_inventory", "item_drop_reconcile", "SELECT COUNT(*) FROM `item_drops` d JOIN `items_data` i ON i.`auto_id`=d.`active_item_sql_id` WHERE d.`status`='ground' AND NOT (i.`location`='ground' AND i.`data_id`=CONCAT('drop_', d.`id`))"),
		("conservation_trade_effect_unapplied", "trade_sessions_resume", "SELECT COUNT(*) FROM `economy_effects` e JOIN `economy_ops` s ON s.`id`=e.`op_id` WHERE s.`domain`='trade' AND e.`status`<>'applied' AND s.`status`='completed' AND e.`effect_type` IN ('money','items')"),
		("conservation_trade_leg_foreign_owner", "trade_sessions_audit", "SELECT COUNT(*) FROM `economy_ops` s WHERE s.`domain`='trade' AND s.`status` IN ('open','committed','projected','completed') AND s.`actor_uuid`>0 AND s.`peer_uuid`>0 AND s.`actor_uuid`=s.`peer_uuid`")
	};

	private static readonly (string Code, string Remediation, string Sql)[] StaleConservationChecks = new (string, string, string)[1] { ("conservation_unapplied_credits", "credit_ledger_drain", "SELECT COUNT(*) FROM `economy_ledger` WHERE `status`='pending' AND `created_at`<=@stale") };

	private const string PropertyCommittedCountSql = "SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='property' AND `status`='committed' AND `updated_at`<=@stale";

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		Timers.Start("economyReconciliation", 300000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _running, 1, 0) == 0)
			{
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						await CheckOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"CheckOnceAsync Exception: {arg}");
					}
					finally
					{
						Interlocked.Exchange(ref _running, 0);
					}
				}, "economy-reconcile", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyReconciliation.cs", 37);
				if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
				{
					Interlocked.Exchange(ref _running, 0);
				}
			}
		});
	}

	public static async Task CheckOnceAsync()
	{
		DateTime now = ServerTime.NowMsk;
		DateTime staleBefore = now - StaleAge;
		await CheckPropertyCommittedAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckMarketplaceSellerCreditAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckContainerRefundPendingAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckBetEscrowRefundPendingAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckExpiredGroundDropsAsync(now).ConfigureAwait(continueOnCapturedContext: false);
		await CheckActiveGroundConflictsAsync().ConfigureAwait(continueOnCapturedContext: false);
		await CheckPendingActionReceiptsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckOrphanMarketplaceListingsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckPropertySqlVsRamAsync().ConfigureAwait(continueOnCapturedContext: false);
		await ResumeCommittedDomainOperationsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await ResumeCommittedTradeSessionsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await ResumePendingTradeSideEffectsAsync().ConfigureAwait(continueOnCapturedContext: false);
		await NeptuneEvo.Chars.Repository.SweepStaleTradeCommitsAsync().ConfigureAwait(continueOnCapturedContext: false);
		await ResumeCommittedMarketplaceListingsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await ExpirePendingOperationsWithoutEffectsAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		await CheckCrossDomainConservationAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task NotifyItemDropCommittedAsync(ulong dropId)
	{
		return Task.CompletedTask;
	}

	private static async Task CheckCrossDomainConservationAsync(DateTime staleBefore)
	{
		await QuarantineNegativeItemCountsAsync().ConfigureAwait(continueOnCapturedContext: false);
		await ClampNegativeBankBalancesAsync().ConfigureAwait(continueOnCapturedContext: false);
		await ClampNegativeCharacterCashAsync().ConfigureAwait(continueOnCapturedContext: false);
		(string Code, string Remediation, string Sql)[] impossibleConservationChecks = ImpossibleConservationChecks;
		for (int i = 0; i < impossibleConservationChecks.Length; i++)
		{
			(string Code, string Remediation, string Sql) check = impossibleConservationChecks[i];
			long count = await CountAsync(check.Sql, staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (count > 0 && check.Remediation == "item_drop_reconcile")
			{
				try
				{
					if (await ItemDropConservationReconcile.ReconcileUnambiguousGroundLinkageAsync().ConfigureAwait(continueOnCapturedContext: false) > 0)
					{
						count = await CountAsync(check.Sql, staleBefore).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception ex)
				{
					EconomyIntegrityDiagnostics.AlertOperational("item_drop_reconcile_failed", ex.Message);
				}
			}
			if (count > 0)
			{
				EconomyIntegrityDiagnostics.AlertImpossible(check.Code, $"count={count} remediation={check.Remediation}");
			}
		}
		impossibleConservationChecks = StaleConservationChecks;
		for (int i = 0; i < impossibleConservationChecks.Length; i++)
		{
			(string Code, string Remediation, string Sql) check = impossibleConservationChecks[i];
			long num = await CountAsync(check.Sql, staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational(check.Code, $"count={num} stale_before={staleBefore:O} remediation={check.Remediation}");
			}
		}
	}

	private static async Task ClampNegativeBankBalancesAsync()
	{
		using MySqlCommand select = new MySqlCommand("SELECT `id`,`type`,`balance` FROM `money` WHERE `balance`<0 ORDER BY `id` ASC LIMIT 64");
		using DataTable table = await MySQL.QueryReadAsync(select).ConfigureAwait(continueOnCapturedContext: false);
		if (table != null)
		{
			foreach (DataRow row in table.Rows)
			{
				if (row != null)
				{
					int bankId = Convert.ToInt32(row["id"]);
					int num = Convert.ToInt32(row["type"]);
					long num2 = Convert.ToInt64(row["balance"]);
					EconomyIntegrityDiagnostics.AlertImpossible("conservation_negative_bank_balance", $"bankId={bankId} type={num} oldBalance={num2} remediation=bank_clamp_negative");
					using MySqlCommand upd = new MySqlCommand("UPDATE `money` SET `balance`=0 WHERE `id`=@id AND `balance`<0");
					upd.Parameters.AddWithValue("@id", bankId);
					await MySQL.QueryAsync(upd).ConfigureAwait(continueOnCapturedContext: false);
					Bank.SyncBalanceFromSql(bankId, 0L);
				}
			}
		}
		long num3 = await CountAsync("SELECT COUNT(*) FROM `money` WHERE `balance`<0", DateTime.MinValue).ConfigureAwait(continueOnCapturedContext: false);
		if (num3 > 0)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("conservation_negative_bank_balance", $"count={num3} remediation=bank_clamp_negative");
		}
	}

	private static async Task ClampNegativeCharacterCashAsync()
	{
		using MySqlCommand select = new MySqlCommand("SELECT `uuid`,`money` FROM `characters` WHERE `money`<0 ORDER BY `uuid` ASC LIMIT 64");
		using DataTable table = await MySQL.QueryReadAsync(select).ConfigureAwait(continueOnCapturedContext: false);
		if (table != null)
		{
			foreach (DataRow row in table.Rows)
			{
				if (row == null)
				{
					continue;
				}
				int uuid = Convert.ToInt32(row["uuid"]);
				long num = Convert.ToInt64(row["money"]);
				EconomyIntegrityDiagnostics.AlertImpossible("conservation_negative_character_cash", $"uuid={uuid} oldMoney={num} remediation=money_clamp_negative");
				using MySqlCommand upd = new MySqlCommand("UPDATE `characters` SET `money`=0 WHERE `uuid`=@u AND `money`<0");
				upd.Parameters.AddWithValue("@u", uuid);
				await MySQL.QueryAsync(upd).ConfigureAwait(continueOnCapturedContext: false);
				EconomyWriteCoordinator.Run(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () =>
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, 0L);
				});
			}
		}
		long num2 = await CountAsync("SELECT COUNT(*) FROM `characters` WHERE `money`<0", DateTime.MinValue).ConfigureAwait(continueOnCapturedContext: false);
		if (num2 > 0)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("conservation_negative_character_cash", $"count={num2} remediation=money_clamp_negative");
		}
	}

	private static async Task QuarantineNegativeItemCountsAsync()
	{
		using MySqlCommand cmd = new MySqlCommand("UPDATE `items_data` SET `data_id`=CONCAT('quarantine_', `auto_id`), `location`='quarantine', `item_count`=0, `row_version`=`row_version`+1 WHERE `item_count`<0");
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		long num = await CountAsync("SELECT COUNT(*) FROM `items_data` WHERE `item_count`<0", DateTime.MinValue).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("conservation_negative_item_count", $"count={num} remediation=item_quarantine_sweep");
		}
	}

	public static async Task ResumeCommittedDomainOperationsAsync(DateTime staleBefore)
	{
		int resumed = 0;
		foreach (var item in await ReadStaleKeysAsync("SELECT `id`,`op_key` FROM `economy_ops` WHERE `status`='committed' AND `updated_at`<=@stale AND `domain` NOT IN ('trade','inventory') ORDER BY `id` ASC LIMIT 32", staleBefore).ConfigureAwait(continueOnCapturedContext: false))
		{
			var (id, _) = item;
			if (await ResumeOutboxEffectsAsync(item.Item2).ConfigureAwait(continueOnCapturedContext: false) && await EconomyOps.MarkStatusAsync(id, "committed", "projected").ConfigureAwait(continueOnCapturedContext: false))
			{
				resumed++;
			}
		}
		await AlertIfStillStuckAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `status`='committed' AND `updated_at`<=@stale AND `domain` NOT IN ('trade','inventory')", staleBefore, "stuck_economy_operations_committed", "economy_operations_resume", resumed).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task ResumeCommittedTradeSessionsAsync(DateTime staleBefore)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `id` FROM `economy_ops` WHERE `domain`='trade' AND `status`='committed' AND `updated_at`<=@stale ORDER BY `id` ASC LIMIT 32");
		cmd.Parameters.AddWithValue("@stale", staleBefore);
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		int resumed = 0;
		if (table != null)
		{
			foreach (DataRow row in table.Rows)
			{
				if (row != null)
				{
					long num = Convert.ToInt64(row["id"]);
					if (num > 0)
					{
						await TradeSessionStore.MarkProjectedAsync(num).ConfigureAwait(continueOnCapturedContext: false);
						resumed++;
					}
				}
			}
		}
		await AlertIfStillStuckAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='trade' AND `status`='committed' AND `updated_at`<=@stale", staleBefore, "stuck_trade_sessions_committed", "trade_sessions_resume", resumed).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task ResumePendingTradeSideEffectsAsync()
	{
		try
		{
			await TradeSessionStore.ReclaimStaleClaimedSideEffectsAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ResumePendingTradeSideEffectsAsync reclaim Exception: {arg}");
		}
		foreach (int uuid in await TradeSessionStore.ListAllPendingSideEffectUuidsAsync().ConfigureAwait(continueOnCapturedContext: false))
		{
			if (uuid > 0)
			{
				try
				{
					await NeptuneEvo.Chars.Repository.DeliverPendingSideEffectsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"ResumePendingTradeSideEffectsAsync uuid={uuid} Exception: {arg2}");
				}
			}
		}
	}

	public static async Task ResumeCommittedMarketplaceListingsAsync(DateTime staleBefore)
	{
		int resumed = 0;
		foreach (var item in await ReadStaleKeysAsync("SELECT `id`,`op_key` FROM `economy_ops` WHERE `domain`='market_listing' AND `status`='committed' AND `updated_at`<=@stale ORDER BY `id` ASC LIMIT 32", staleBefore).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (await ResumeOutboxEffectsAsync(item.Item2).ConfigureAwait(continueOnCapturedContext: false))
			{
				resumed++;
			}
		}
		await AlertIfStillStuckAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='market_listing' AND `status`='committed' AND `updated_at`<=@stale", staleBefore, "stuck_marketplace_listing_committed", "marketplace_listing_resume", resumed).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task ExpirePendingOperationsWithoutEffectsAsync(DateTime staleBefore)
	{
		int expired = await EconomyDomainTransaction.ExpireStalePendingAsync().ConfigureAwait(continueOnCapturedContext: false);
		(int, int) tuple = await EconomyOps.SyncStaleTokenlessPendingAsync(staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		int item = tuple.Item1;
		int item2 = tuple.Item2;
		int synced = item + item2;
		long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `status`='pending' AND `token_consumed_at` IS NULL AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			EconomyIntegrityDiagnostics.AlertOperational("stuck_economy_operations_pending", $"count={num} expired={expired} synced={synced} stale_before={staleBefore:O} remediation=economy_operations_expire");
		}
	}

	private static async Task<bool> ResumeOutboxEffectsAsync(string operationKey)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			return false;
		}
		await EconomyEffects.DispatchCommittedSafeAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false);
		return await EconomyEffects.CountUnfinishedByEffectKeyAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false) == 0;
	}

	private static async Task<List<(ulong Id, string OperationKey)>> ReadStaleKeysAsync(string sql, DateTime staleBefore)
	{
		List<(ulong, string)> result = new List<(ulong, string)>();
		using MySqlCommand cmd = new MySqlCommand(sql);
		cmd.Parameters.AddWithValue("@stale", staleBefore);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return result;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				string text = Convert.ToString(row[1]) ?? "";
				if (!string.IsNullOrWhiteSpace(text))
				{
					result.Add((Convert.ToUInt64(row[0]), text));
				}
			}
		}
		return result;
	}

	private static async Task AlertIfStillStuckAsync(string countSql, DateTime staleBefore, string code, string remediationKey, int resumed)
	{
		long num = await CountAsync(countSql, staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			EconomyIntegrityDiagnostics.AlertOperational(code, $"count={num} resumed={resumed} stale_before={staleBefore:O} remediation={remediationKey}");
		}
	}

	private static async Task CheckPropertyCommittedAsync(DateTime staleBefore)
	{
		if (await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='property' AND `status`='committed' AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			await PropertyOwnershipRecovery.RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='property' AND `status`='committed' AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational("stuck_property_operations_committed", $"count={num} stale_before={staleBefore:O}");
			}
		}
	}

	private static async Task CheckMarketplaceSellerCreditAsync(DateTime staleBefore)
	{
		if (await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='market_purchase' AND `status` IN ('seller_credit_pending','delivered') AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			await MarketplacePurchaseStore.RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='market_purchase' AND `status` IN ('seller_credit_pending','delivered') AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational("stuck_marketplace_seller_credit_pending", $"count={num} stale_before={staleBefore:O}");
			}
		}
	}

	private static async Task CheckContainerRefundPendingAsync(DateTime staleBefore)
	{
		if (await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='container_auction' AND `updated_at`<=@stale AND JSON_SEARCH(`payload_json`,'one','refund_pending',NULL,'$.bets[*].status') IS NOT NULL", staleBefore).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			await ContainerAuctionStore.RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='container_auction' AND `updated_at`<=@stale AND JSON_SEARCH(`payload_json`,'one','refund_pending',NULL,'$.bets[*].status') IS NOT NULL", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational("stuck_container_refund_pending", $"count={num} stale_before={staleBefore:O}");
			}
		}
	}

	private static async Task CheckBetEscrowRefundPendingAsync(DateTime staleBefore)
	{
		if (await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='bet' AND `status`='refund_pending' AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			await BetEscrow.RecoverOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='bet' AND `status`='refund_pending' AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational("stuck_bet_escrow_refund_pending", $"count={num} stale_before={staleBefore:O}");
			}
		}
	}

	private static async Task CheckExpiredGroundDropsAsync(DateTime now)
	{
		if (await CountAsync("SELECT COUNT(*) FROM `item_drops` WHERE `status`='ground' AND `expires_at`<=@stale", now).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			try
			{
				await ItemDropStore.ExpirePastDueStandaloneAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ExpirePastDue Exception: {arg}");
			}
			long num = await CountAsync("SELECT COUNT(*) FROM `item_drops` WHERE `status`='ground' AND `expires_at`<=@stale", now).ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				EconomyIntegrityDiagnostics.AlertOperational("stuck_item_drops_past_expires", $"count={num}");
			}
		}
	}

	private static async Task CheckActiveGroundConflictsAsync()
	{
		long num = await CountAsync("SELECT COUNT(*) FROM (SELECT `active_item_sql_id` FROM `item_drops` WHERE `active_item_sql_id` IS NOT NULL GROUP BY `active_item_sql_id` HAVING COUNT(*)>1) d", DateTime.MinValue).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			EconomyIntegrityDiagnostics.AlertImpossible("item_drops_active_ground_conflict", $"duplicate_active_keys={num}");
		}
	}

	private static async Task CheckPendingActionReceiptsAsync(DateTime staleBefore)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT `op_key`,`domain`,`op_type`,`actor_uuid`,`peer_uuid`,`external_id`,JSON_UNQUOTE(JSON_EXTRACT(`payload_json`,'$.amount')) AS `amount` FROM `economy_ops` WHERE `status`='reserved' AND `active_key`='receipt' AND `updated_at`<=@stale ORDER BY `id` ASC LIMIT 32");
		cmd.Parameters.AddWithValue("@stale", staleBefore);
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null || table.Rows.Count == 0)
		{
			return;
		}
		int resumed = 0;
		int cancelled = 0;
		foreach (DataRow row in table.Rows)
		{
			if (row == null)
			{
				continue;
			}
			string receiptKey = Convert.ToString(row["op_key"]) ?? "";
			if (string.IsNullOrWhiteSpace(receiptKey))
			{
				continue;
			}
			string text = await ReadLinkedOperationStatusAsync((row["external_id"] == DBNull.Value) ? ((ulong?)null) : new ulong?(Convert.ToUInt64(row["external_id"]))).ConfigureAwait(continueOnCapturedContext: false);
			if (text != null && (string.Equals(text, "failed", StringComparison.Ordinal) || string.Equals(text, "dead", StringComparison.Ordinal) || string.Equals(text, "cancelled", StringComparison.Ordinal)))
			{
				await EconomyRewardTicks.CancelAsync(receiptKey).ConfigureAwait(continueOnCapturedContext: false);
				cancelled++;
			}
			else if (text == null || EconomyOps.IsTerminalSuccess(text) || string.Equals(text, "projected", StringComparison.Ordinal))
			{
				string domain = Convert.ToString(row["domain"]) ?? "recovery";
				string operationType = Convert.ToString(row["op_type"]) ?? "resume";
				int num = Convert.ToInt32(row["actor_uuid"]);
				int num2 = Convert.ToInt32(row["peer_uuid"]);
				int num3 = ((num2 > 0) ? num2 : num);
				long.TryParse(Convert.ToString(row["amount"]), out var result);
				if (num3 <= 0 || result <= 0)
				{
					await EconomyRewardTicks.CancelAsync(receiptKey).ConfigureAwait(continueOnCapturedContext: false);
					cancelled++;
				}
				else if (await EconomyGrants.CreditCharacterAsync(receiptKey, domain, operationType, num3, result, "receipt_resume", PeerTransferStore.ReceiptPayload(num, num2, result)).ConfigureAwait(continueOnCapturedContext: false))
				{
					await EconomyRewardTicks.ClaimAsync(receiptKey).ConfigureAwait(continueOnCapturedContext: false);
					resumed++;
				}
			}
		}
		long num4 = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `status`='reserved' AND `active_key`='receipt' AND `updated_at`<=@stale", staleBefore).ConfigureAwait(continueOnCapturedContext: false);
		if (num4 > 0)
		{
			EconomyIntegrityDiagnostics.AlertOperational("stuck_economy_action_receipts_reserved", $"count={num4} resumed={resumed} cancelled={cancelled} stale_before={staleBefore:O}");
		}
	}

	private static async Task<string?> ReadLinkedOperationStatusAsync(ulong? operationId)
	{
		if (!operationId.HasValue || operationId.Value == 0L)
		{
			return null;
		}
		using MySqlCommand byId = new MySqlCommand("SELECT `status` FROM `economy_ops` WHERE `id`=@id LIMIT 1");
		byId.Parameters.AddWithValue("@id", operationId.Value);
		using DataTable dataTable = await MySQL.QueryReadAsync(byId).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			return Convert.ToString(dataTable.Rows[0][0]);
		}
		return null;
	}

	private static async Task CheckOrphanMarketplaceListingsAsync(DateTime staleBefore)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT JSON_UNQUOTE(JSON_EXTRACT(`payload_json`,'$.property_type')) AS `property_type`,`external_id` AS `property_id`,`actor_uuid` AS `from_owner` FROM `economy_ops` WHERE `domain`='property' AND `op_type`='market_list' AND `status`='committed' AND `peer_uuid`=0 AND `updated_at`<=@stale ORDER BY `id` ASC LIMIT 32");
		cmd.Parameters.AddWithValue("@stale", staleBefore);
		using DataTable table = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (table == null || table.Rows.Count == 0)
		{
			return;
		}
		int unresolved = 0;
		foreach (DataRow row in table.Rows)
		{
			if (row != null)
			{
				string propertyType = Convert.ToString(row["property_type"]) ?? "";
				int propertyId = Convert.ToInt32(row["property_id"]);
				int sellerUuid = Convert.ToInt32(row["from_owner"]);
				if (!(await HasActiveEstateLotAsync(propertyType, propertyId).ConfigureAwait(continueOnCapturedContext: false)) && !(await MarketplaceListingStore.TryForwardCompleteOrphanAsync(propertyType, propertyId, sellerUuid).ConfigureAwait(continueOnCapturedContext: false)))
				{
					unresolved++;
				}
			}
		}
		if (unresolved > 0)
		{
			EconomyIntegrityDiagnostics.AlertOperational("orphan_marketplace_list_committed", $"count={unresolved} stale_before={staleBefore:O} recovery=forward_or_alert");
		}
	}

	private static async Task<bool> HasActiveEstateLotAsync(string propertyType, int propertyId)
	{
		if (!Enum.TryParse<OwnershipAssetKind>(propertyType, ignoreCase: true, out var result))
		{
			return false;
		}
		int num = result switch
		{
			OwnershipAssetKind.house => 2, 
			OwnershipAssetKind.business => 3, 
			OwnershipAssetKind.atm => 7, 
			_ => 0, 
		};
		if (num == 0)
		{
			return false;
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-items` WHERE `type`=@t AND `data`=@d LIMIT 1");
		cmd.Parameters.AddWithValue("@t", num);
		cmd.Parameters.AddWithValue("@d", propertyId.ToString());
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		return dataTable != null && dataTable.Rows.Count > 0;
	}

	private static async Task CheckPropertySqlVsRamAsync()
	{
		long num = await CountAsync("SELECT COUNT(*) FROM `economy_ops` WHERE `domain`='property' AND `status`='committed'", DateTime.MinValue).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			EconomyIntegrityDiagnostics.AlertOperational("property_committed_awaiting_projection", $"count={num}");
		}
	}

	private static async Task<long> CountAsync(string sql, DateTime staleBefore)
	{
		using MySqlCommand cmd = new MySqlCommand(sql);
		cmd.Parameters.AddWithValue("@stale", staleBefore);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return 0L;
		}
		return Convert.ToInt64(dataTable.Rows[0][0]);
	}
}
