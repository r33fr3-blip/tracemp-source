using System;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB.Data;
using NeptuneEvo.Chars;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyOpsRetention
{
	private static readonly nLog Log = new nLog("Core.EconomyOpsRetention");

	private static readonly TimeSpan InventoryKeep = TimeSpan.FromHours(1.0);

	private static readonly TimeSpan DurableKeep = TimeSpan.FromDays(3.0);

	private static readonly TimeSpan OtherKeep = TimeSpan.FromDays(7.0);

	private const int BatchSize = 2000;

	private const int MaxRoundsPerTick = 20;

	private static int _started;

	private static int _running;

	private const string InventoryTerminal = "'projected','completed','failed','cancelled','dead','committed'";

	private const string DurableDomains = "'trade','payday','market_listing','market_purchase','account','container_auction'";

	private const string OtherTerminal = "'projected','completed','failed','cancelled','dead','closed','settled','refunded'";

	private const string DurableTerminal = "'completed','failed','cancelled','dead','closed','settled','refunded'";

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 0)
		{
			return;
		}
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			try
			{
				await PruneOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"boot prune Exception: {arg}");
			}
		}, "economyOpsRetention:boot", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyOpsRetention.cs", 42) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("EconomyOpsRetention admit rejected");
		}
		Timers.Start("economyOpsRetention", 21600000, () =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _running, 1, 0) == 0)
			{
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						await PruneOnceAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"PruneOnceAsync Exception: {arg}");
					}
					finally
					{
						Interlocked.Exchange(ref _running, 0);
					}
				}, "economyOpsRetention", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\EconomyOpsRetention.cs", 57);
				if (taskQueueAdmitResult == TaskQueueAdmitResult.Rejected || taskQueueAdmitResult == TaskQueueAdmitResult.Coalesced)
				{
					Interlocked.Exchange(ref _running, 0);
				}
			}
		});
	}

	public static async Task PruneOnceAsync()
	{
		DateTime now = ServerTime.NowMsk;
		await using ServerBD db = ServerDb.OpenMain();
		DataConnection conn = db;
		(int Ops, int Effects, int Ledger) inv = await PruneDomainBatchAsync(conn, "`domain`='inventory'", "'projected','completed','failed','cancelled','dead','committed'", now - InventoryKeep).ConfigureAwait(continueOnCapturedContext: false);
		(int Ops, int Effects, int Ledger) durable = await PruneDomainBatchAsync(conn, "`domain` IN ('trade','payday','market_listing','market_purchase','account','container_auction')", "'completed','failed','cancelled','dead','closed','settled','refunded'", now - DurableKeep).ConfigureAwait(continueOnCapturedContext: false);
		(int Ops, int Effects, int Ledger) other = await PruneDomainBatchAsync(conn, "`domain` NOT IN ('inventory','trade','payday','market_listing','market_purchase','account','container_auction')", "'projected','completed','failed','cancelled','dead','closed','settled','refunded'", now - OtherKeep).ConfigureAwait(continueOnCapturedContext: false);
		int orphanLedger = await PruneOrphanLedgerAsync(conn, now - InventoryKeep).ConfigureAwait(continueOnCapturedContext: false);
		int orphanEffects = await PruneOrphanEffectsAsync(conn, now - DurableKeep).ConfigureAwait(continueOnCapturedContext: false);
		int completedAuctions = await PruneCompletedAuctionsAsync(conn, now - DurableKeep).ConfigureAwait(continueOnCapturedContext: false);
		int num = await PruneDomainAcksAsync(conn, now - DurableKeep).ConfigureAwait(continueOnCapturedContext: false);
		if (inv.Ops + inv.Effects + inv.Ledger + durable.Ops + durable.Effects + durable.Ledger + other.Ops + other.Effects + other.Ledger + orphanLedger + orphanEffects + completedAuctions + num > 0)
		{
			Log.Write($"pruned terminal ops inventory(>={InventoryKeep.TotalHours:0}h) " + $"ops={inv.Ops} effects={inv.Effects} ledger={inv.Ledger}; " + $"durable(>={DurableKeep.TotalDays:0}d) " + $"ops={durable.Ops} effects={durable.Effects} ledger={durable.Ledger}; " + $"other(>={OtherKeep.TotalDays:0}d) " + $"ops={other.Ops} effects={other.Effects} ledger={other.Ledger}; " + $"orphan_ledger(>={InventoryKeep.TotalHours:0}h)={orphanLedger}; " + $"orphan_effects(>={DurableKeep.TotalDays:0}d)={orphanEffects}; " + $"completed_auctions(>={DurableKeep.TotalDays:0}d)={completedAuctions}; " + $"domain_acks(>={DurableKeep.TotalDays:0}d)={num}", nLog.Type.Success);
		}
	}

	private static async Task<int> PruneOrphanEffectsAsync(DataConnection conn, DateTime cutoff)
	{
		int total = 0;
		for (int round = 0; round < 20; round++)
		{
			int num = await conn.ExecuteAsync("DELETE FROM `economy_effects` WHERE `op_id`=0 AND `status` IN ('applied','failed','dead') AND COALESCE(`applied_at`,`created_at`) < @cut ORDER BY `id` ASC LIMIT @lim", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num == 0)
			{
				break;
			}
		}
		return total;
	}

	private static async Task<int> PruneDomainAcksAsync(DataConnection conn, DateTime cutoff)
	{
		int total = 0;
		for (int round = 0; round < 20; round++)
		{
			int num = await conn.ExecuteAsync("DELETE FROM `economy_domain_acks` WHERE `status` IN ('applied','failed','skipped') AND COALESCE(`applied_at`,`created_at`) < @cut ORDER BY `ack_key` ASC LIMIT @lim", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num == 0)
			{
				break;
			}
		}
		return total;
	}

	private static async Task<int> PruneCompletedAuctionsAsync(DataConnection conn, DateTime cutoff)
	{
		int total = 0;
		for (int round = 0; round < 20; round++)
		{
			int num = await conn.ExecuteAsync("DELETE FROM `e-dev_marketplace-auction` WHERE `settlement_status`='completed' AND COALESCE(`endDate`, '1970-01-01') < @cut ORDER BY `id` ASC LIMIT @lim", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num == 0)
			{
				break;
			}
		}
		return total;
	}

	private static async Task<int> PruneOrphanLedgerAsync(DataConnection conn, DateTime cutoff)
	{
		int total = 0;
		for (int round = 0; round < 20; round++)
		{
			int num = await conn.ExecuteAsync("DELETE FROM `economy_ledger` WHERE `op_id` IS NULL AND `status` IN ('applied','rejected','orphaned','cancelled_by_wipe','failed','dead') AND `created_at` < @cut ORDER BY `id` ASC LIMIT @lim", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			total += num;
			if (num == 0)
			{
				break;
			}
		}
		return total;
	}

	private static async Task<(int Ops, int Effects, int Ledger)> PruneDomainBatchAsync(DataConnection conn, string domainFilter, string statusList, DateTime cutoff)
	{
		int totalOps = 0;
		int totalEffects = 0;
		int totalLedger = 0;
		string openChildEffects = "EXISTS (SELECT 1 FROM `economy_effects` e WHERE e.`op_id`=`economy_ops`.`id` AND e.`status` NOT IN ('applied','failed','dead'))";
		string openTradeSideEffects = TradeSessionStore.OpenTradeSideEffectsSql;
		string prunableOpsSubquery = "SELECT `id` FROM `economy_ops` WHERE " + domainFilter + " AND `status` IN (" + statusList + ") AND `updated_at` < @cut AND NOT (" + openChildEffects + ") AND NOT (" + openTradeSideEffects + ") ORDER BY `id` ASC LIMIT @lim";
		for (int round = 0; round < 20; round++)
		{
			int effects = await conn.ExecuteAsync("DELETE e FROM `economy_effects` e INNER JOIN (" + prunableOpsSubquery + ") o ON o.`id` = e.`op_id` WHERE e.`status` IN ('applied','failed','dead')", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			int ledger = await conn.ExecuteAsync("DELETE l FROM `economy_ledger` l INNER JOIN (" + prunableOpsSubquery + ") o ON o.`id` = l.`op_id`", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			int num = await conn.ExecuteAsync("DELETE FROM `economy_ops` WHERE " + domainFilter + " AND `status` IN (" + statusList + ") AND `updated_at` < @cut AND NOT (" + openChildEffects + ") AND NOT (" + openTradeSideEffects + ") ORDER BY `id` ASC LIMIT @lim", new
			{
				cut = cutoff,
				lim = 2000
			}).ConfigureAwait(continueOnCapturedContext: false);
			totalEffects += effects;
			totalLedger += ledger;
			totalOps += num;
			if (num == 0 && effects == 0 && ledger == 0)
			{
				break;
			}
		}
		return (Ops: totalOps, Effects: totalEffects, Ledger: totalLedger);
	}
}
