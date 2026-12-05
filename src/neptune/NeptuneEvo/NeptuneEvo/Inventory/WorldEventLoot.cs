using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Inventory;

public static class WorldEventLoot
{
	public static async Task<bool> SeedAsync(string key, string bag, string location, IEnumerable<InventoryDomainService.WarehouseGrantLine> loot, int slots, Func<Task<bool>>? allowed = null)
	{
		bool created = false;
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(key, "world_event_loot", 0, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			bool flag = allowed != null;
			if (flag)
			{
				flag = !(await allowed().ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_event");
			}
			created = true;
			List<ItemLedger.MutationSnap> snaps = await ItemLedger.PurgeBagAsync(connection, tx, bag).ConfigureAwait(continueOnCapturedContext: false);
			HashSet<int> released = new HashSet<int>(from snap in snaps
				where snap.Deleted
				select snap.AutoId);
			foreach (InventoryDomainService.WarehouseGrantLine item in loot)
			{
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, location, item.ItemId, item.Count, item.Data ?? "", slots, stack: true, 0, initializeFoodData: false, released).ConfigureAwait(continueOnCapturedContext: false);
				if (!commitPlanResult.Ok)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
				}
				snaps.AddRange(commitPlanResult.Snaps);
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
		}, null, recordOperation: true, projectViaOutbox: true, refreshProjectionFromSql: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok && executeResult.Error == "stale_event")
		{
			return false;
		}
		if (!executeResult.Ok)
		{
			throw new InvalidOperationException("World event loot " + key + ": " + executeResult.Error);
		}
		if (created)
		{
			await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			Repository.EnsureLoaded(bag);
		}
		return true;
	}
}
