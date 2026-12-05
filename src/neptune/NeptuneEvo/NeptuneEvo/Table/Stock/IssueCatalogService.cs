using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Table.Stock;

public static class IssueCatalogService
{
	private static readonly Dictionary<string, List<int>> IssueMenuIds = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase)
	{
		["fbi"] = new List<int>
		{
			9, 10, 44, 55, 35, 49, 48, 57, 50, 13,
			11, 58, 60, 61, 62, 95, 16, 15, 63, 99,
			33, 100, 96, 32, 1102, 1103, 1104, 19, 20, 21,
			23, 24, 25, 82, 83, 84, 85, 86, 87, 88,
			89, 90, 91, 92, 93, 94
		},
		["gov"] = new List<int>
		{
			9, 10, 44, 37, 35, 11, 58, 13, 16, 14,
			95, 99, 33, 100, 96, 32, 1102, 1103, 1104, 19,
			20, 21, 23, 24, 93
		},
		["polic"] = new List<int>
		{
			8, 9, 44, 37, 10, 35, 34, 49, 64, 48,
			65, 11, 13, 14, 95, 54, 99, 33, 100, 96,
			32, 1102, 1103, 1104, 19, 20, 21, 23, 24, 82,
			83, 84, 85, 86, 87, 88, 89, 90, 91, 92,
			93, 94
		},
		["army"] = new List<int>
		{
			9, 10, 44, 37, 35, 49, 48, 65, 13, 11,
			18, 14, 61, 66, 67, 95, 68, 63, 99, 33,
			100, 96, 32, 1102, 1103, 1104, 1105, 19, 20, 21,
			23, 24
		},
		["medical"] = new List<int> { 1102, 1103, 1104 }
	};

	public static string? GetFractionIssueType(int fracId)
	{
		switch (fracId)
		{
		case 7:
		case 18:
			return "polic";
		case 9:
			return "fbi";
		case 6:
			return "gov";
		case 14:
			return "army";
		case 8:
		case 15:
			return "medical";
		default:
			return null;
		}
	}

	public static List<int> GetFractionIssueMenuIds(int fracId)
	{
		string fractionIssueType = GetFractionIssueType(fracId);
		if (fractionIssueType != null && IssueMenuIds.TryGetValue(fractionIssueType, out List<int> value))
		{
			return value;
		}
		return new List<int>();
	}

	public static List<int> GetFractionIssueMenuIds(string issueType)
	{
		if (!IssueMenuIds.TryGetValue(issueType, out List<int> value))
		{
			return new List<int>();
		}
		return value;
	}

	public static string? IndexToAccessKey(int index)
	{
		switch (index)
		{
		case 8:
			return "Nightstick";
		case 9:
			return "StunGun";
		case 10:
			return "CombatPistol";
		case 11:
			return "SMG";
		case 13:
			return "CombatPDW";
		case 14:
			return "CarbineRifle";
		case 15:
			return "HeavySniper";
		case 16:
			return "AdvancedRifle";
		case 18:
			return "CombatMG";
		case 19:
			return "PistolAmmo";
		case 20:
			return "ShotgunsAmmo";
		case 21:
			return "SMGAmmo";
		case 23:
			return "RiflesAmmo";
		case 24:
			return "SniperAmmo";
		case 25:
			return "FIBB";
		case 32:
			return "Medkits";
		case 1102:
			return ItemId.Epinephrine.ToString();
		case 1103:
			return ItemId.defibrillator.ToString();
		case 1104:
			return ItemId.CodeineTablets.ToString();
		case 1105:
			return ItemId.ArmyRation.ToString();
		case 33:
		case 99:
		case 100:
			return "Armor";
		case 96:
			return "PoliceDrone";
		case 34:
			return "CeramicPistol";
		case 35:
			return "HeavyPistol";
		case 37:
			return "Pistol50";
		case 44:
			return "PistolMk2";
		case 48:
			return "SawnOffShotgun";
		case 49:
			return "PumpShotgunMk2";
		case 50:
			return "SweeperShotgun";
		case 54:
			return "BullpupRifle";
		case 55:
			return "APPistol";
		case 56:
			return "GrenadeLauncherSmoke";
		case 57:
			return "AssaultShotgun";
		case 58:
			return "AssaultSMG";
		case 60:
			return "CombatMGMk2";
		case 61:
			return "CarbineRifleMk2";
		case 62:
			return "BullpupRifleMk2";
		case 63:
			return "MarksmanRifleMk2";
		case 64:
			return "HeavyShotgun";
		case 65:
			return "BullpupShotgun";
		case 66:
			return "SpecialCarbine";
		case 67:
			return "SpecialCarbineMk2";
		case 68:
			return "SniperRifle";
		case 95:
			return "HeavyRifle";
		case 82:
			return ItemId.Konus.ToString();
		case 83:
			return ItemId.Konuss.ToString();
		case 84:
			return ItemId.Otboynik1.ToString();
		case 85:
			return ItemId.Otboynik2.ToString();
		case 86:
			return ItemId.Dontcross.ToString();
		case 87:
			return ItemId.Stop.ToString();
		case 88:
			return ItemId.NetProezda.ToString();
		case 89:
			return ItemId.Kpp.ToString();
		case 90:
			return ItemId.Zabor1.ToString();
		case 91:
			return ItemId.Zabor2.ToString();
		case 92:
			return ItemId.Airlight.ToString();
		case 93:
			return ItemId.CctvSpeedCamera.ToString();
		case 94:
			return ItemId.Camera2.ToString();
		default:
		{
			if (Manager.FractionDataMats.TryGetValue(index, out Manager.FracMatsData value) && value.ItemId > 0)
			{
				return ((ItemId)value.ItemId/*cast due to constrained. prefix*/).ToString();
			}
			return null;
		}
		}
	}

	public static List<CraftAccessService.CraftCatalogItem> BuildCatalogFromMenuIds(IEnumerable<int> menuIds)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<CraftAccessService.CraftCatalogItem> list = new List<CraftAccessService.CraftCatalogItem>();
		foreach (int menuId in menuIds)
		{
			string text = IndexToAccessKey(menuId);
			if (!string.IsNullOrEmpty(text) && hashSet.Add(text) && Manager.FractionDataMats.TryGetValue(menuId, out Manager.FracMatsData value))
			{
				list.Add(ToCatalogItem(text, value.Name, menuId, value.ItemId));
			}
		}
		return list;
	}

	public static List<CraftAccessService.CraftCatalogItem> BuildCatalogFromWeaponKeys(IEnumerable<string> weaponKeys)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<CraftAccessService.CraftCatalogItem> list = new List<CraftAccessService.CraftCatalogItem>();
		foreach (string weaponKey in weaponKeys)
		{
			if (!string.IsNullOrWhiteSpace(weaponKey) && hashSet.Add(weaponKey))
			{
				if (Enum.TryParse<ItemId>(weaponKey, ignoreCase: true, out var result) && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(result, out ItemsInfo value))
				{
					list.Add(new CraftAccessService.CraftCatalogItem
					{
						Key = weaponKey,
						Name = (value.Name ?? string.Empty),
						Category = ResolveCategory(result, value.Type)
					});
				}
				else
				{
					list.Add(new CraftAccessService.CraftCatalogItem
					{
						Key = weaponKey,
						Name = weaponKey,
						Category = "Оружие"
					});
				}
			}
		}
		return list;
	}

	public static List<CraftAccessService.CraftCatalogItem> GetFractionCatalog(FractionData fractionData)
	{
		if (fractionData == null)
		{
			return new List<CraftAccessService.CraftCatalogItem>();
		}
		if (MajesticCrafts.Applies(fractionData.Id))
		{
			return (from recipe in MajesticCrafts.Get(fractionData.Id)
				select CraftAccessService.ToCatalogItemPublic(recipe.ItemId.ToString(), recipe.ItemId) into item
				orderby item.Category, item.Name
				select item).ToList();
		}
		Dictionary<string, CraftAccessService.CraftCatalogItem> merged = new Dictionary<string, CraftAccessService.CraftCatalogItem>(StringComparer.OrdinalIgnoreCase);
		List<int> fractionIssueMenuIds = GetFractionIssueMenuIds(fractionData.Id);
		if (fractionIssueMenuIds.Count > 0)
		{
			AddRange(BuildCatalogFromMenuIds(fractionIssueMenuIds));
		}
		else
		{
			AddRange(BuildCatalogFromWeaponKeys(Manager.GetCraftWeaponKeysForFraction(fractionData.Id)));
		}
		AddRange(BuildCatalogFromWeaponKeys(Manager.GetCraftWeaponKeysForFraction(fractionData.Id)));
		CraftingTable craftingTable = Config.CRAFTING_TABLES.FirstOrDefault((CraftingTable t) => t.FractionId == (NeptuneEvo.Fractions.Models.Fractions)fractionData.Id);
		if (craftingTable?.Items != null)
		{
			foreach (CraftItem item in craftingTable.Items)
			{
				string key = item.ItemId.ToString();
				if (!merged.ContainsKey(key))
				{
					merged[key] = CraftAccessService.ToCatalogItemPublic(key, item.ItemId);
				}
			}
		}
		return (from i in merged.Values
			orderby i.Category, i.Name
			select i).ToList();
		void AddRange(IEnumerable<CraftAccessService.CraftCatalogItem> items)
		{
			foreach (CraftAccessService.CraftCatalogItem item2 in items)
			{
				if (item2 != null && !string.IsNullOrEmpty(item2.Key))
				{
					merged[item2.Key] = item2;
				}
			}
		}
	}

	public static List<CraftAccessService.CraftCatalogItem> GetOrganizationCatalog(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return new List<CraftAccessService.CraftCatalogItem>();
		}
		return (from recipe in MajesticCrafts.GetFamily()
			where MajesticCrafts.HasFamilyScheme(organizationData, recipe.ItemId)
			select CraftAccessService.ToCatalogItemPublic(recipe.ItemId.ToString(), recipe.ItemId) into item
			orderby item.Category, item.Name
			select item).ToList();
	}

	public static IEnumerable<ItemId> GetIssuanceItemIds(FractionData fractionData)
	{
		foreach (CraftAccessService.CraftCatalogItem item in GetFractionCatalog(fractionData))
		{
			if (Enum.TryParse<ItemId>(item.Key, ignoreCase: true, out var result))
			{
				yield return result;
			}
		}
	}

	public static IEnumerable<ItemId> GetIssuanceItemIds(OrganizationData organizationData)
	{
		foreach (CraftAccessService.CraftCatalogItem item in GetOrganizationCatalog(organizationData))
		{
			if (Enum.TryParse<ItemId>(item.Key, ignoreCase: true, out var result))
			{
				yield return result;
			}
		}
	}

	private static CraftAccessService.CraftCatalogItem ToCatalogItem(string key, string? name, int menuId, int itemId)
	{
		string text = "Прочее";
		if (((uint)(menuId - 19) <= 2u || (uint)(menuId - 23) <= 1u) ? true : false)
		{
			text = "Патроны";
		}
		else if ((menuId == 33 || (uint)(menuId - 99) <= 1u) ? true : false)
		{
			text = "Броня";
		}
		else if (menuId == 96)
		{
			text = "Инфраструктура";
		}
		else if (menuId == 32)
		{
			text = "Расходники";
		}
		else if ((uint)(menuId - 1102) <= 2u)
		{
			text = "Медицина";
		}
		else
		{
			switch (menuId)
			{
			case 25:
				text = "Прочее";
				break;
			case 82:
			case 83:
			case 84:
			case 85:
			case 86:
			case 87:
			case 88:
			case 89:
			case 90:
			case 91:
			case 92:
			case 93:
			case 94:
				text = "Расходники";
				break;
			default:
				text = "Оружие";
				break;
			}
		}
		return new CraftAccessService.CraftCatalogItem
		{
			Key = key,
			Name = (name ?? string.Empty),
			Category = text,
			ItemId = itemId
		};
	}

	private static string ResolveCategory(ItemId itemId, string? type)
	{
		if (type == "Медицина")
		{
			return type;
		}
		string text = itemId.ToString();
		if (text.Contains("Ammo", StringComparison.OrdinalIgnoreCase))
		{
			return "Патроны";
		}
		if (text.Contains("Armor", StringComparison.OrdinalIgnoreCase) || text.Contains("BodyArmor", StringComparison.OrdinalIgnoreCase))
		{
			return "Броня";
		}
		if (text.Contains("Kit", StringComparison.OrdinalIgnoreCase) || text.Contains("Health", StringComparison.OrdinalIgnoreCase) || text.Contains("Spank", StringComparison.OrdinalIgnoreCase))
		{
			return "Расходники";
		}
		if (!string.IsNullOrEmpty(type))
		{
			return type;
		}
		return "Оружие";
	}
}
