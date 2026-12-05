using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using NeptuneEvo.Character.Models;
using Redage.SDK;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinCatalog
{
	private static readonly nLog Log = new nLog("ArmorSkinCatalog");

	private static readonly object Sync = new object();

	private static Dictionary<string, List<ArmorSkinRow>> _casePoolsMale = new Dictionary<string, List<ArmorSkinRow>>(StringComparer.OrdinalIgnoreCase);

	private static Dictionary<string, List<ArmorSkinRow>> _casePoolsFemale = new Dictionary<string, List<ArmorSkinRow>>(StringComparer.OrdinalIgnoreCase);

	private static Dictionary<int, ArmorSkinRow> _byIdMale = new Dictionary<int, ArmorSkinRow>();

	private static Dictionary<int, ArmorSkinRow> _byIdFemale = new Dictionary<int, ArmorSkinRow>();

	public static void Reload()
	{
		lock (Sync)
		{
			_casePoolsMale = new Dictionary<string, List<ArmorSkinRow>>(StringComparer.OrdinalIgnoreCase);
			_casePoolsFemale = new Dictionary<string, List<ArmorSkinRow>>(StringComparer.OrdinalIgnoreCase);
			_byIdMale = new Dictionary<int, ArmorSkinRow>();
			_byIdFemale = new Dictionary<int, ArmorSkinRow>();
			List<ArmorSkinsMales> source;
			List<ArmorSkinsFemales> source2;
			try
			{
				using ConfigBD configBD = ServerDb.OpenConfig();
				source = configBD.ArmorSkinsMale.ToList();
				source2 = configBD.ArmorSkinsFemale.ToList();
			}
			catch (Exception arg)
			{
				Log.Write($"ArmorSkins catalog: {arg}", nLog.Type.Error);
				return;
			}
			IngestRows(source.Select(ArmorSkinRow.FromMale), _byIdMale, _casePoolsMale);
			IngestRows(source2.Select(ArmorSkinRow.FromFemale), _byIdFemale, _casePoolsFemale);
		}
	}

	private static void IngestRows(IEnumerable<ArmorSkinRow> rows, Dictionary<int, ArmorSkinRow> byId, Dictionary<string, List<ArmorSkinRow>> casePools)
	{
		foreach (ArmorSkinRow row in rows)
		{
			if (!IsCatalogRow(row))
			{
				continue;
			}
			byId[row.Id] = row;
			if (!IsPlayerFaction(row))
			{
				continue;
			}
			string text = (row.LootCase ?? string.Empty).Trim();
			if (text.Length != 0)
			{
				if (!casePools.TryGetValue(text, out List<ArmorSkinRow> value))
				{
					value = (casePools[text] = new List<ArmorSkinRow>());
				}
				value.Add(row);
			}
		}
		foreach (KeyValuePair<string, List<ArmorSkinRow>> item in casePools.ToList())
		{
			item.Value.Sort((ArmorSkinRow a, ArmorSkinRow b) => a.Id.CompareTo(b.Id));
		}
	}

	public static IReadOnlyList<string> DistinctLootCaseNames()
	{
		lock (Sync)
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string key in _casePoolsMale.Keys)
			{
				hashSet.Add(key);
			}
			foreach (string key2 in _casePoolsFemale.Keys)
			{
				hashSet.Add(key2);
			}
			return hashSet.OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase).ToList();
		}
	}

	public static IReadOnlyList<ArmorSkinRow> CasePoolFor(string lootCaseName, bool genderMale)
	{
		lock (Sync)
		{
			Dictionary<string, List<ArmorSkinRow>> dictionary = (genderMale ? _casePoolsMale : _casePoolsFemale);
			if (lootCaseName != null && dictionary.TryGetValue(lootCaseName.Trim(), out var value))
			{
				return value;
			}
			return Array.Empty<ArmorSkinRow>();
		}
	}

	public static List<ArmorSkinRow> GetAllRows(bool genderMale)
	{
		lock (Sync)
		{
			return (genderMale ? _byIdMale : _byIdFemale).Values.ToList();
		}
	}

	public static bool TryGetRow(int id, bool genderMale, out ArmorSkinRow? row)
	{
		lock (Sync)
		{
			return (genderMale ? _byIdMale : _byIdFemale).TryGetValue(id, out row);
		}
	}

	public static bool IsFreeStandardSkin(ArmorSkinRow r)
	{
		if (r == null)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace((r.LootCase ?? string.Empty).Trim()))
		{
			return false;
		}
		return string.Equals((r.Title ?? string.Empty).Trim(), "Стандартный скин", StringComparison.OrdinalIgnoreCase);
	}

	public static bool IsPlayerLightDefaultArmorSkin(ArmorSkinRow r)
	{
		if (r != null && IsPlayerFaction(r) && IsFreeStandardSkin(r))
		{
			return r.Id == 181;
		}
		return false;
	}

	public static bool IsUnlocked(CharacterData ch, int skinId)
	{
		if (ArmorSkinVestSyntheticRegistry.IsSynthetic(skinId))
		{
			return false;
		}
		if (ch != null && TryGetRow(skinId, ch.Gender, out ArmorSkinRow row) && row != null && IsFreeStandardSkin(row))
		{
			return true;
		}
		if (ch != null && ch.ArmorSkinUnlockIds != null)
		{
			return ch.ArmorSkinUnlockIds.Contains(skinId);
		}
		return false;
	}

	public static bool IsPlayerFaction(ArmorSkinRow s)
	{
		if (s != null)
		{
			return string.Equals((s.Faction ?? string.Empty).Trim(), "player", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool TryGetCivilianPlayerDefaultTextureForDrawable(int drawable, bool genderMale, out int texture)
	{
		texture = 0;
		lock (Sync)
		{
			Dictionary<int, ArmorSkinRow> dictionary = (genderMale ? _byIdMale : _byIdFemale);
			foreach (ArmorSkinRow value in dictionary.Values)
			{
				if (IsPlayerFaction(value) && IsFreeStandardSkin(value) && value.Variation == drawable && value.Texture.HasValue && IsPlayerLightDefaultArmorSkin(value))
				{
					texture = value.Texture.Value;
					return true;
				}
			}
			ArmorSkinRow armorSkinRow = null;
			foreach (ArmorSkinRow value2 in dictionary.Values)
			{
				if (IsPlayerFaction(value2) && IsFreeStandardSkin(value2) && value2.Variation == drawable && value2.Texture.HasValue && (armorSkinRow == null || value2.Texture.Value < armorSkinRow.Texture.Value))
				{
					armorSkinRow = value2;
				}
			}
			if (armorSkinRow == null || !armorSkinRow.Texture.HasValue)
			{
				return false;
			}
			texture = armorSkinRow.Texture.Value;
			return true;
		}
	}

	private static bool IsCatalogRow(ArmorSkinRow s)
	{
		if (s != null && s.Variation.HasValue)
		{
			return s.Texture.HasValue;
		}
		return false;
	}
}
