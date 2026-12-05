using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Table.Stock;

public static class GunStockAccessService
{
	public static List<CraftAccessService.CraftCatalogItem> GetFractionCatalog(FractionData fractionData)
	{
		if (fractionData == null)
		{
			return new List<CraftAccessService.CraftCatalogItem>();
		}
		Dictionary<string, CraftAccessService.CraftCatalogItem> dictionary = new Dictionary<string, CraftAccessService.CraftCatalogItem>(StringComparer.OrdinalIgnoreCase);
		foreach (ItemId item in ReadInventoryItemIds($"Fraction_{fractionData.Id}", "Fraction"))
		{
			AddItemId(dictionary, item);
		}
		foreach (ItemId issuanceItemId in IssueCatalogService.GetIssuanceItemIds(fractionData))
		{
			AddItemId(dictionary, issuanceItemId);
		}
		return (from i in dictionary.Values
			orderby i.Category, i.Name
			select i).ToList();
	}

	public static List<CraftAccessService.CraftCatalogItem> GetOrganizationCatalog(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return new List<CraftAccessService.CraftCatalogItem>();
		}
		Dictionary<string, CraftAccessService.CraftCatalogItem> dictionary = new Dictionary<string, CraftAccessService.CraftCatalogItem>(StringComparer.OrdinalIgnoreCase);
		foreach (ItemId item in ReadInventoryItemIds($"Organization_{organizationData.Id}", "Organization"))
		{
			AddItemId(dictionary, item);
		}
		foreach (ItemId issuanceItemId in IssueCatalogService.GetIssuanceItemIds(organizationData))
		{
			AddItemId(dictionary, issuanceItemId);
		}
		return (from i in dictionary.Values
			orderby i.Category, i.Name
			select i).ToList();
	}

	public static int GetMinRank(TableData data, string itemKey)
	{
		if (data?.GunStockAccessMatrix?.Items != null && data.GunStockAccessMatrix.Items.TryGetValue(itemKey, out CraftItemAccessRule value) && value != null && value.MinRank > 0)
		{
			return value.MinRank;
		}
		return 1;
	}

	public static bool CanTakeItem(ExtPlayer player, TableData data, int memberRank, string itemKey)
	{
		if (data == null || !IsGunStockOpen(data))
		{
			return false;
		}
		int uUID = player.GetUUID();
		if (data.GunStockAccessMatrix?.MemberOverrides != null && data.GunStockAccessMatrix.MemberOverrides.TryGetValue(uUID, out Dictionary<string, int> value) && value != null && value.TryGetValue(itemKey, out var value2))
		{
			switch (value2)
			{
			case 2:
				return false;
			case 1:
				return true;
			}
		}
		return memberRank >= GetMinRank(data, itemKey);
	}

	public static bool CanTakeItemId(ExtPlayer player, TableData data, int memberRank, ItemId itemId)
	{
		return CanTakeItem(player, data, memberRank, itemId.ToString());
	}

	public static CraftAccessService.CraftMatrixPayload BuildMatrixPayload(TableData data, List<CraftAccessService.CraftCatalogItem> catalog, Dictionary<int, RankData> ranks)
	{
		CraftAccessService.CraftMatrixPayload craftMatrixPayload = CraftAccessService.BuildMatrixPayload(data, catalog, ranks);
		craftMatrixPayload.ItemMinRanks.Clear();
		foreach (CraftAccessService.CraftCatalogItem item in catalog)
		{
			craftMatrixPayload.ItemMinRanks[item.Key ?? ""] = GetMinRank(data, item.Key ?? "");
		}
		return craftMatrixPayload;
	}

	public static Dictionary<string, int> GetMemberOverrides(TableData data, int memberUuid)
	{
		if (data?.GunStockAccessMatrix?.MemberOverrides != null && data.GunStockAccessMatrix.MemberOverrides.TryGetValue(memberUuid, out Dictionary<string, int> value) && value != null)
		{
			return value.ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
		}
		return new Dictionary<string, int>();
	}

	public static void ApplyMemberOverridesSave(TableData data, int memberUuid, Dictionary<string, int> overrides)
	{
		CraftAccessMatrixData craftAccessMatrixData;
		if (data.GunStockAccessMatrix == null)
		{
			craftAccessMatrixData = (data.GunStockAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.GunStockAccessMatrix;
		if (craftAccessMatrixData.MemberOverrides == null)
		{
			Dictionary<int, Dictionary<string, int>> dictionary = (craftAccessMatrixData.MemberOverrides = new Dictionary<int, Dictionary<string, int>>());
		}
		data.GunStockAccessMatrix.MemberOverrides[memberUuid] = overrides ?? new Dictionary<string, int>();
	}

	public static bool IsGunStockOpen(TableData data)
	{
		if (!(data is FractionData fractionData))
		{
			if (data is OrganizationData organizationData)
			{
				return organizationData.IsOpenStock && organizationData.Stock;
			}
			return false;
		}
		FractionsType value;
		return fractionData.IsOpenStock && ((NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(fractionData.Id, out value) && value != FractionsType.Gov) || fractionData.IsOpenGunStock);
	}

	private static IEnumerable<ItemId> ReadInventoryItemIds(string locationName, string location)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null)
		{
			yield break;
		}
		HashSet<ItemId> seen = new HashSet<ItemId>();
		foreach (InventoryItemData value3 in value2.Values)
		{
			ItemId itemId = CraftProductCrates.Read(value3.ItemId, value3.Data)?.Item ?? value3.ItemId;
			if (itemId != ItemId.Debug && seen.Add(itemId))
			{
				yield return itemId;
			}
		}
	}

	private static void AddItemId(Dictionary<string, CraftAccessService.CraftCatalogItem> merged, ItemId itemId)
	{
		string key = itemId.ToString();
		if (!merged.ContainsKey(key))
		{
			merged[key] = CraftAccessService.ToCatalogItemPublic(key, itemId);
		}
	}

	public static bool TryValidateTake(ExtPlayer player, string locationName, ItemId itemId, string? data = null)
	{
		if (itemId == ItemId.CraftProductCrate)
		{
			CraftProductCrates.Contents contents = CraftProductCrates.Read(itemId, data);
			if (contents == null)
			{
				return false;
			}
			itemId = contents.Item;
		}
		if (string.IsNullOrEmpty(locationName) || itemId == ItemId.Debug)
		{
			return true;
		}
		if (locationName.StartsWith("Fraction_", StringComparison.Ordinal))
		{
			if (!int.TryParse(locationName.Substring("Fraction_".Length), out var result))
			{
				return true;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(result);
			if (fractionData == null || fractionMemberData == null || fractionMemberData.Id != result)
			{
				return true;
			}
			if (!player.IsFractionAccess(RankToAccess.OpenWeaponStock))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
				return false;
			}
			if (!CanTakeItemId(player, fractionData, fractionMemberData.Rank, itemId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostupWeapon), 3000);
				return false;
			}
		}
		else if (locationName.StartsWith("Organization_", StringComparison.Ordinal))
		{
			if (!int.TryParse(locationName.Substring("Organization_".Length), out var result2))
			{
				return true;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(result2);
			if (organizationData == null || organizationMemberData == null || organizationMemberData.Id != result2)
			{
				return false;
			}
			if (organizationData.WarehouseSlot > 0 && !FamilyWarehouses.IsInside(player))
			{
				return false;
			}
			if (!CanTakeItemId(player, organizationData, organizationMemberData.Rank, itemId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostupWeapon), 3000);
				return false;
			}
		}
		return true;
	}
}
