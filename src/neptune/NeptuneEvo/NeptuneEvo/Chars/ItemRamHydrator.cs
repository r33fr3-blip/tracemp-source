using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Inventory;
using NeptuneEvo.Organizations;

namespace NeptuneEvo.Chars;

public static class ItemRamHydrator
{
	private const int MaxTrackedVersions = 100000;

	private static readonly ConcurrentDictionary<int, ulong> AppliedVersions = new ConcurrentDictionary<int, ulong>();

	public static void ClearAppliedVersion(int autoId)
	{
		if (autoId > 0)
		{
			AppliedVersions.TryRemove(autoId, out var _);
		}
	}

	public static void ClearAppliedVersions(IEnumerable<int> autoIds)
	{
		if (autoIds == null)
		{
			return;
		}
		foreach (int autoId in autoIds)
		{
			ClearAppliedVersion(autoId);
		}
	}

	public static Task HydrateCommittedAsync(string dataId, string location, IReadOnlyList<ItemLedger.MutationSnap> snaps)
	{
		if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location) || snaps == null || snaps.Count == 0)
		{
			return Task.CompletedTask;
		}
		Repository.RunWithInventoryLock(dataId, () =>
		{
			HydrateBagUnlocked(dataId, location, snaps);
		});
		return Task.CompletedTask;
	}

	public static Task HydrateCommittedAsync(IReadOnlyList<(string DataId, string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps)> bags)
	{
		if (bags == null || bags.Count == 0)
		{
			return Task.CompletedTask;
		}
		Dictionary<string, List<(string, IReadOnlyList<ItemLedger.MutationSnap>)>> dictionary = new Dictionary<string, List<(string, IReadOnlyList<ItemLedger.MutationSnap>)>>(StringComparer.Ordinal);
		foreach (var bag in bags)
		{
			if (!string.IsNullOrEmpty(bag.DataId) && !string.IsNullOrEmpty(bag.Location) && bag.Snaps != null && bag.Snaps.Count != 0)
			{
				if (!dictionary.TryGetValue(bag.DataId, out var value))
				{
					value = new List<(string, IReadOnlyList<ItemLedger.MutationSnap>)>();
					dictionary[bag.DataId] = value;
				}
				value.Add((bag.Location, bag.Snaps));
			}
		}
		foreach (KeyValuePair<string, List<(string, IReadOnlyList<ItemLedger.MutationSnap>)>> item in dictionary)
		{
			string dataId = item.Key;
			List<(string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps)> locations = item.Value;
			locations.Sort(((string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps) a, (string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps) b) => string.CompareOrdinal(a.Location, b.Location));
			Repository.RunWithInventoryLock(dataId, () =>
			{
				foreach (var item2 in locations)
				{
					HydrateBagUnlocked(dataId, item2.Location, item2.Snaps);
				}
			});
		}
		return Task.CompletedTask;
	}

	private static void HydrateBagUnlocked(string dataId, string location, IReadOnlyList<ItemLedger.MutationSnap> snaps)
	{
		Repository.AddInventoryArray(dataId, location);
		if (!Repository.ItemsData.TryGetValue(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null)
		{
			return;
		}
		TrimIfNeeded();
		foreach (ItemLedger.MutationSnap snap in snaps)
		{
			if (snap == null || snap.AutoId <= 0 || !string.Equals(snap.DataId, dataId, StringComparison.Ordinal) || !string.Equals(snap.Location, location, StringComparison.Ordinal))
			{
				continue;
			}
			ItemId itemId = (ItemId)snap.ItemId;
			bool flag = snap.Deleted || InventoryItemRetirement.IsRemoved(itemId) || !MaterialSupplyRules.CanStore(itemId, dataId, location);
			bool flag2 = AppliedVersions.TryGetValue(snap.AutoId, out var value3);
			if (((!flag && snap.RowVersion != 0) & flag2) && value3 > snap.RowVersion)
			{
				continue;
			}
			InventoryItemData value5;
			if (flag)
			{
				if (value2.TryGetValue(snap.SlotId, out var value4) && value4 != null && value4.SqlId == snap.AutoId && (snap.RowVersion == 0L || value4.LedgerRowVersion <= snap.RowVersion))
				{
					value2.TryRemove(snap.SlotId, out value5);
				}
				if (snap.RowVersion != 0)
				{
					AppliedVersions.AddOrUpdate(snap.AutoId, snap.RowVersion, (int _, ulong version) => Math.Max(version, snap.RowVersion));
				}
			}
			else
			{
				if (flag2 && value3 > snap.RowVersion)
				{
					continue;
				}
				int? num = null;
				foreach (KeyValuePair<int, InventoryItemData> item in value2)
				{
					if (item.Key != snap.SlotId && item.Value != null && item.Value.SqlId == snap.AutoId)
					{
						num = item.Key;
						break;
					}
				}
				if (num.HasValue)
				{
					value2.TryRemove(num.Value, out value5);
				}
				value2.TryGetValue(snap.SlotId, out var value6);
				bool flag3 = value6 != null && value6.SqlId == snap.AutoId;
				value2[snap.SlotId] = new InventoryItemData(snap.AutoId, InventoryItemRetirement.Resolve(itemId), snap.Count, snap.Data, snap.SlotId)
				{
					Price = snap.Price,
					LedgerRowVersion = snap.RowVersion,
					Locked = (flag3 && value6.Locked),
					SkinItemsPng = (flag3 ? value6.SkinItemsPng : null),
					ArmorSkinPreviewUrl = (flag3 ? value6.ArmorSkinPreviewUrl : null)
				};
				AppliedVersions[snap.AutoId] = snap.RowVersion;
			}
		}
		Repository.ItemsData.MarkChanged(dataId);
		WeaponComponents.RefreshBag(dataId);
		FamilyWarehouseShelves.RefreshBag(dataId);
	}

	private static void TrimIfNeeded()
	{
		if (AppliedVersions.Count <= 100000)
		{
			return;
		}
		int num = AppliedVersions.Count - 50000;
		foreach (int key in AppliedVersions.Keys)
		{
			if (num <= 0)
			{
				break;
			}
			if (AppliedVersions.TryRemove(key, out var _))
			{
				num--;
			}
		}
	}
}
