using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Stock;

public static class CraftAccessService
{
	public class CraftCatalogItem
	{
		[JsonProperty("key")]
		public string? Key { get; set; }

		[JsonProperty("name")]
		public string? Name { get; set; }

		[JsonProperty("category")]
		public string? Category { get; set; }

		[JsonProperty("itemId")]
		public int ItemId { get; set; }

		[JsonProperty("defaultMinRank")]
		public int DefaultMinRank { get; set; } = 1;
	}

	public class CraftMatrixPayload
	{
		[JsonProperty("catalog")]
		public List<CraftCatalogItem> Catalog { get; set; } = new List<CraftCatalogItem>();

		[JsonProperty("itemMinRanks")]
		public Dictionary<string, int> ItemMinRanks { get; set; } = new Dictionary<string, int>();

		[JsonProperty("ranks")]
		public List<object> Ranks { get; set; } = new List<object>();

		[JsonProperty("members")]
		public List<object> Members { get; set; } = new List<object>();

		[JsonProperty("memberOverrides")]
		public Dictionary<string, int> MemberOverrides { get; set; } = new Dictionary<string, int>();
	}

	private static readonly string[] AmmoAccessKeys = new string[5] { "PistolAmmo", "ShotgunsAmmo", "RiflesAmmo", "SMGAmmo", "SniperAmmo" };

	public static List<CraftCatalogItem> GetFractionCatalog(FractionData fractionData)
	{
		return IssueCatalogService.GetFractionCatalog(fractionData);
	}

	public static List<CraftCatalogItem> GetOrganizationCatalog(OrganizationData organizationData)
	{
		return IssueCatalogService.GetOrganizationCatalog(organizationData);
	}

	public static CraftCatalogItem ToCatalogItemPublic(string key, ItemId itemId)
	{
		return ToCatalogItem(key, itemId);
	}

	private static CraftCatalogItem ToCatalogItem(string key, ItemId itemId)
	{
		string name = key;
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			name = value.Name;
		}
		return new CraftCatalogItem
		{
			Key = key,
			Name = name,
			Category = ResolveCategory(itemId),
			ItemId = (int)itemId
		};
	}

	private static string ResolveCategory(ItemId itemId)
	{
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) && value.Type == "Медицина")
		{
			return "Медицина";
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
		if (text.Contains("Drone", StringComparison.OrdinalIgnoreCase))
		{
			return "Инфраструктура";
		}
		return "Оружие";
	}

	public static int GetMinRank(TableData data, string itemKey)
	{
		int num = 1;
		foreach (string accessKey in GetAccessKeys(data, itemKey))
		{
			if (data?.CraftAccessMatrix?.Items != null && data.CraftAccessMatrix.Items.TryGetValue(accessKey, out CraftItemAccessRule value) && value != null)
			{
				num = Math.Max(num, value.MinRank);
			}
		}
		return num;
	}

	private static IEnumerable<string> GetAccessKeys(TableData data, string itemKey)
	{
		yield return itemKey;
		if (data is OrganizationData && Enum.TryParse<ItemId>(itemKey, out var result))
		{
			yield return MajesticCrafts.FamilySchemeKey(result);
		}
		if (data is FractionData fractionData && MajesticCrafts.Applies(fractionData.Id))
		{
			string[] array = itemKey switch
			{
				"PistolAmmo" => new string[1] { "Ammo9mm" }, 
				"ShotgunsAmmo" => new string[2] { "Ammo12gaBuckshot", "Ammo12gaRifled" }, 
				"RiflesAmmo" => new string[2] { "Ammo556", "Ammo762" }, 
				"SMGAmmo" => new string[1] { "Ammo45" }, 
				"SniperAmmo" => new string[1] { "Ammo762" }, 
				_ => Array.Empty<string>(), 
			};
			for (int i = 0; i < array.Length; i++)
			{
				yield return array[i];
			}
		}
	}

	public static bool CanCraftItem(ExtPlayer player, TableData data, int memberRank, string itemKey)
	{
		if (data == null || !data.IsCraftEnabled)
		{
			return false;
		}
		int uUID = player.GetUUID();
		Dictionary<string, int> value = null;
		data.CraftAccessMatrix?.MemberOverrides?.TryGetValue(uUID, out value);
		return GetMemberOverride(data, value, itemKey) switch
		{
			2 => false, 
			1 => true, 
			_ => memberRank >= GetMinRank(data, itemKey), 
		};
	}

	private static int GetMemberOverride(TableData data, Dictionary<string, int>? overrides, string itemKey)
	{
		int result = 0;
		foreach (string accessKey in GetAccessKeys(data, itemKey))
		{
			if (overrides != null && overrides.TryGetValue(accessKey, out var value))
			{
				switch (value)
				{
				case 2:
					return value;
				case 1:
					result = value;
					break;
				}
			}
		}
		return result;
	}

	private static Dictionary<string, int> NormalizeMemberOverrides(TableData data, Dictionary<string, int> overrides, bool preferCurrent)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(overrides);
		if (!(data is FractionData fractionData) || !MajesticCrafts.Applies(fractionData.Id))
		{
			return dictionary;
		}
		Dictionary<string, int> dictionary2 = AmmoAccessKeys.ToDictionary((string key) => key, (string key) => (!preferCurrent || !overrides.TryGetValue(key, out var value)) ? GetMemberOverride(data, overrides, key) : value);
		string[] ammoAccessKeys = AmmoAccessKeys;
		foreach (string text in ammoAccessKeys)
		{
			foreach (string item in GetAccessKeys(data, text).Skip(1))
			{
				dictionary.Remove(item);
			}
			if (dictionary2[text] != 0)
			{
				dictionary[text] = dictionary2[text];
			}
			else
			{
				dictionary.Remove(text);
			}
		}
		return dictionary;
	}

	private static void NormalizeAmmoAccess(TableData data)
	{
		if (!(data is FractionData fractionData) || !MajesticCrafts.Applies(fractionData.Id))
		{
			return;
		}
		TableData tableData = data;
		CraftAccessMatrixData craftAccessMatrixData;
		if (tableData.CraftAccessMatrix == null)
		{
			craftAccessMatrixData = (tableData.CraftAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.CraftAccessMatrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		craftAccessMatrixData = data.CraftAccessMatrix;
		if (craftAccessMatrixData.MemberOverrides == null)
		{
			Dictionary<int, Dictionary<string, int>> dictionary3 = (craftAccessMatrixData.MemberOverrides = new Dictionary<int, Dictionary<string, int>>());
		}
		Dictionary<string, int> dictionary5 = AmmoAccessKeys.ToDictionary((string key) => key, (string key) => GetMinRank(data, key));
		Dictionary<int, Dictionary<string, int>> memberOverrides = data.CraftAccessMatrix.MemberOverrides.ToDictionary((KeyValuePair<int, Dictionary<string, int>> pair) => pair.Key, (KeyValuePair<int, Dictionary<string, int>> pair) => NormalizeMemberOverrides(data, pair.Value ?? new Dictionary<string, int>(), preferCurrent: false));
		string[] ammoAccessKeys = AmmoAccessKeys;
		foreach (string text in ammoAccessKeys)
		{
			foreach (string item in GetAccessKeys(data, text).Skip(1))
			{
				data.CraftAccessMatrix.Items.Remove(item);
			}
			data.CraftAccessMatrix.Items[text] = new CraftItemAccessRule
			{
				MinRank = dictionary5[text]
			};
		}
		data.CraftAccessMatrix.MemberOverrides = memberOverrides;
	}

	public static bool CanCraftItemId(ExtPlayer player, TableData data, int memberRank, ItemId itemId)
	{
		return CanCraftItem(player, data, memberRank, itemId.ToString());
	}

	public static CraftMatrixPayload BuildMatrixPayload(TableData data, List<CraftCatalogItem> catalog, Dictionary<int, RankData> ranks, IEnumerable<object>? members = null)
	{
		CraftMatrixPayload craftMatrixPayload = new CraftMatrixPayload
		{
			Catalog = catalog
		};
		foreach (CraftCatalogItem item in catalog)
		{
			craftMatrixPayload.ItemMinRanks[item.Key ?? ""] = GetMinRank(data, item.Key ?? "");
		}
		foreach (KeyValuePair<int, RankData> item2 in ranks.OrderBy((KeyValuePair<int, RankData> r) => r.Key))
		{
			craftMatrixPayload.Ranks.Add(new
			{
				id = item2.Key,
				name = item2.Value.Name
			});
		}
		if (members != null)
		{
			craftMatrixPayload.Members = members.ToList();
		}
		return craftMatrixPayload;
	}

	public static void ApplyMatrixSave(TableData data, string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return;
		}
		CraftMatrixPayload craftMatrixPayload = JsonConvert.DeserializeObject<CraftMatrixPayload>(json);
		if (craftMatrixPayload == null)
		{
			return;
		}
		NormalizeAmmoAccess(data);
		CraftAccessMatrixData craftAccessMatrixData;
		if (data.CraftAccessMatrix == null)
		{
			craftAccessMatrixData = (data.CraftAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.CraftAccessMatrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		if (craftMatrixPayload.ItemMinRanks == null)
		{
			return;
		}
		foreach (KeyValuePair<string, int> itemMinRank in craftMatrixPayload.ItemMinRanks)
		{
			if (itemMinRank.Value >= 1)
			{
				if (!data.CraftAccessMatrix.Items.ContainsKey(itemMinRank.Key))
				{
					data.CraftAccessMatrix.Items[itemMinRank.Key] = new CraftItemAccessRule();
				}
				data.CraftAccessMatrix.Items[itemMinRank.Key].MinRank = itemMinRank.Value;
			}
		}
	}

	public static void ApplyCraftAccess(TableData data, string itemKey, int minRank)
	{
		if (data != null && !string.IsNullOrWhiteSpace(itemKey) && minRank >= 1)
		{
			NormalizeAmmoAccess(data);
			CraftAccessMatrixData craftAccessMatrixData;
			if (data.CraftAccessMatrix == null)
			{
				craftAccessMatrixData = (data.CraftAccessMatrix = new CraftAccessMatrixData());
			}
			craftAccessMatrixData = data.CraftAccessMatrix;
			if (craftAccessMatrixData.Items == null)
			{
				Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
			}
			if (!data.CraftAccessMatrix.Items.ContainsKey(itemKey))
			{
				data.CraftAccessMatrix.Items[itemKey] = new CraftItemAccessRule();
			}
			data.CraftAccessMatrix.Items[itemKey].MinRank = minRank;
		}
	}

	public static void ApplyMemberOverridesSave(TableData data, int memberUuid, Dictionary<string, int> overrides)
	{
		Dictionary<string, int> value = NormalizeMemberOverrides(data, overrides ?? new Dictionary<string, int>(), preferCurrent: true);
		NormalizeAmmoAccess(data);
		CraftAccessMatrixData craftAccessMatrixData;
		if (data.CraftAccessMatrix == null)
		{
			craftAccessMatrixData = (data.CraftAccessMatrix = new CraftAccessMatrixData());
		}
		craftAccessMatrixData = data.CraftAccessMatrix;
		if (craftAccessMatrixData.MemberOverrides == null)
		{
			Dictionary<int, Dictionary<string, int>> dictionary = (craftAccessMatrixData.MemberOverrides = new Dictionary<int, Dictionary<string, int>>());
		}
		data.CraftAccessMatrix.MemberOverrides[memberUuid] = value;
	}

	public static Dictionary<string, int> GetMemberOverrides(TableData data, int memberUuid)
	{
		if (data?.CraftAccessMatrix?.MemberOverrides != null && data.CraftAccessMatrix.MemberOverrides.TryGetValue(memberUuid, out Dictionary<string, int> value) && value != null)
		{
			return NormalizeMemberOverrides(data, value, preferCurrent: false);
		}
		return new Dictionary<string, int>();
	}
}
