using System;
using System.Collections.Generic;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;

namespace NeptuneEvo.Chars;

public static class InventorySlotPlanner
{
	public const string FailInvalidMaxSlots = "invalid_max_slots";

	public const string FailUnknownItem = "unknown_item";

	public const string FailNoFreeSlot = "no_free_slot";

	public static string NormalizeStackData(ItemId itemId, string? itemData)
	{
		string text = itemData ?? "";
		if (BodyArmorCatalog.IsBodyArmor(itemId))
		{
			return BodyArmorSerial.NormalizeItemData(text, itemId);
		}
		return text;
	}

	public static bool CanStack(ItemId itemId, string? existingData, int existingPrice, string? incomingData, int incomingPrice)
	{
		if (existingPrice != incomingPrice)
		{
			return false;
		}
		return string.Equals(NormalizeStackData(itemId, existingData), NormalizeStackData(itemId, incomingData), StringComparison.Ordinal);
	}

	public static bool CanStackOnto(ItemId slotItemId, string? slotData, int slotPrice, ItemId itemId, string? itemData, int price)
	{
		if (slotItemId == itemId)
		{
			return CanStack(itemId, slotData, slotPrice, itemData, price);
		}
		return false;
	}

	public static bool TryPlan(IReadOnlyList<InventorySlotSnapshot> existing, ItemId itemId, int count, string? itemData, int maxSlots, bool stack = true, int price = 0)
	{
		List<InventorySlotPlanStep> steps;
		string failReason;
		return TryPlan(existing, itemId, count, itemData, maxSlots, stack, price, out steps, out failReason);
	}

	public static bool TryPlan(IReadOnlyList<InventorySlotSnapshot> existing, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price, out List<InventorySlotPlanStep> steps)
	{
		string failReason;
		return TryPlan(existing, itemId, count, itemData, maxSlots, stack, price, out steps, out failReason);
	}

	public static bool TryPlan(IReadOnlyList<InventorySlotSnapshot> existing, ItemId itemId, int count, string? itemData, int maxSlots, bool stack, int price, out List<InventorySlotPlanStep> steps, out string failReason)
	{
		steps = new List<InventorySlotPlanStep>();
		failReason = "";
		if (count <= 0)
		{
			return true;
		}
		if (maxSlots <= 0)
		{
			failReason = "invalid_max_slots";
			return false;
		}
		if (!Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) || value.Stack <= 0)
		{
			failReason = "unknown_item";
			return false;
		}
		int num = count;
		int num2 = Math.Max(1, value.Stack);
		HashSet<int> hashSet = new HashSet<int>();
		List<InventorySlotSnapshot> list = new List<InventorySlotSnapshot>();
		if (existing != null)
		{
			foreach (InventorySlotSnapshot item in existing)
			{
				if (item == null || item.SlotId < 0 || item.ItemId == ItemId.Debug)
				{
					continue;
				}
				if (item.SqlId <= 0)
				{
					hashSet.Add(item.SlotId);
					continue;
				}
				hashSet.Add(item.SlotId);
				if (Enum.IsDefined(typeof(ItemId), item.ItemId))
				{
					list.Add(new InventorySlotSnapshot
					{
						SqlId = item.SqlId,
						SlotId = item.SlotId,
						ItemId = item.ItemId,
						Count = item.Count,
						Data = item.Data,
						Price = item.Price
					});
				}
			}
		}
		if ((value.Stack > 1) & stack)
		{
			foreach (InventorySlotSnapshot item2 in list)
			{
				if (CanStackOnto(item2.ItemId, item2.Data, item2.Price, itemId, itemData, price) && item2.Count < num2)
				{
					int num3 = num2 - item2.Count;
					int num4 = ((num <= num3) ? num : num3);
					item2.Count += num4;
					num -= num4;
					steps.Add(new InventorySlotPlanStep
					{
						IsNew = false,
						SlotId = item2.SlotId,
						SqlId = item2.SqlId,
						CountDelta = num4,
						NewCount = item2.Count,
						ItemData = item2.Data
					});
					if (num == 0)
					{
						return true;
					}
				}
			}
		}
		int num5 = 0;
		while (num > 0 && num5 < maxSlots)
		{
			if (!hashSet.Contains(num5))
			{
				int num6 = ((num > num2) ? num2 : num);
				steps.Add(new InventorySlotPlanStep
				{
					IsNew = true,
					SlotId = num5,
					SqlId = 0,
					CountDelta = num6,
					NewCount = num6,
					ItemData = itemData
				});
				hashSet.Add(num5);
				num -= num6;
			}
			num5++;
		}
		if (num == 0)
		{
			return true;
		}
		failReason = "no_free_slot";
		steps.Clear();
		return false;
	}
}
