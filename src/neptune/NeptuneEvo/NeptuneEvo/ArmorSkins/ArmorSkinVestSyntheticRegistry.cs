using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character.Models;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinVestSyntheticRegistry
{
	public const int MinId = 9200000;

	public const int MaxId = 9299999;

	private static readonly object Sync = new object();

	private static Dictionary<int, ArmorSkinSyntheticVestInfo> _byId = new Dictionary<int, ArmorSkinSyntheticVestInfo>();

	private static Dictionary<string, int> _keyToId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public static bool IsSynthetic(int id)
	{
		if (id >= 9200000)
		{
			return id <= 9299999;
		}
		return false;
	}

	public static bool TryGet(int id, out ArmorSkinSyntheticVestInfo info)
	{
		lock (Sync)
		{
			return _byId.TryGetValue(id, out info);
		}
	}

	public static bool TryGetId(string key, out int id)
	{
		lock (Sync)
		{
			return _keyToId.TryGetValue(key ?? string.Empty, out id);
		}
	}

	public static void Rebuild(ArmorVestDt maleSand, ArmorVestDt maleGreen, ArmorVestDt maleBlack, ArmorVestDt femaleSand, ArmorVestDt femaleGreen, ArmorVestDt femaleBlack, IReadOnlyDictionary<string, ArmorVestDt> maleServiceLight, IReadOnlyDictionary<string, ArmorVestDt> maleServiceHeavy, IReadOnlyDictionary<string, ArmorVestDt> femaleServiceLight, IReadOnlyDictionary<string, ArmorVestDt> femaleServiceHeavy, IReadOnlyList<ArmorVestCard> maleCards, IReadOnlyList<ArmorVestCard> femaleCards)
	{
		lock (Sync)
		{
			_byId = new Dictionary<int, ArmorSkinSyntheticVestInfo>();
			_keyToId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			int next = 9200000;
			Reg("ph|m|0", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: true, maleSand.Drawable, maleSand.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|m|1", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: true, maleGreen.Drawable, maleGreen.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|m|2", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: true, maleBlack.Drawable, maleBlack.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|f|0", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: false, femaleSand.Drawable, femaleSand.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|f|1", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: false, femaleGreen.Drawable, femaleGreen.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|f|2", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyCivilian, genderMale: false, femaleBlack.Drawable, femaleBlack.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|m|def", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyDefault, genderMale: true, maleBlack.Drawable, maleBlack.Texture, string.Empty, string.Empty, heavy: true));
			Reg("ph|f|def", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.PlayerHeavyDefault, genderMale: false, femaleBlack.Drawable, femaleBlack.Texture, string.Empty, string.Empty, heavy: true));
			foreach (string item in DistinctSlugs(maleServiceLight, maleServiceHeavy, femaleServiceLight, femaleServiceHeavy))
			{
				if (maleServiceLight != null && maleServiceLight.TryGetValue(item, out var value))
				{
					Reg("svc|m|" + item + "|L", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionServiceDefault, genderMale: true, value.Drawable, value.Texture, item, string.Empty, heavy: false));
				}
				if (maleServiceHeavy != null && maleServiceHeavy.TryGetValue(item, out var value2))
				{
					Reg("svc|m|" + item + "|H", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionServiceDefault, genderMale: true, value2.Drawable, value2.Texture, item, string.Empty, heavy: true));
				}
				if (femaleServiceLight != null && femaleServiceLight.TryGetValue(item, out var value3))
				{
					Reg("svc|f|" + item + "|L", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionServiceDefault, genderMale: false, value3.Drawable, value3.Texture, item, string.Empty, heavy: false));
				}
				if (femaleServiceHeavy != null && femaleServiceHeavy.TryGetValue(item, out var value4))
				{
					Reg("svc|f|" + item + "|H", new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionServiceDefault, genderMale: false, value4.Drawable, value4.Texture, item, string.Empty, heavy: true));
				}
			}
			if (maleCards != null)
			{
				for (int i = 0; i < maleCards.Count; i++)
				{
					ArmorVestCard armorVestCard = maleCards[i];
					Reg("card|m|" + i + "|" + armorVestCard.Dt.Drawable + "|" + armorVestCard.Dt.Texture + "|" + (armorVestCard.Heavy ? 1 : 0) + "|" + (armorVestCard.FactionTag ?? string.Empty), new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionCard, genderMale: true, armorVestCard.Dt.Drawable, armorVestCard.Dt.Texture, string.Empty, armorVestCard.FactionTag ?? string.Empty, armorVestCard.Heavy));
				}
			}
			if (femaleCards != null)
			{
				for (int j = 0; j < femaleCards.Count; j++)
				{
					ArmorVestCard armorVestCard2 = femaleCards[j];
					Reg("card|f|" + j + "|" + armorVestCard2.Dt.Drawable + "|" + armorVestCard2.Dt.Texture + "|" + (armorVestCard2.Heavy ? 1 : 0) + "|" + (armorVestCard2.FactionTag ?? string.Empty), new ArmorSkinSyntheticVestInfo(ArmorSkinSyntheticKind.FractionCard, genderMale: false, armorVestCard2.Dt.Drawable, armorVestCard2.Dt.Texture, string.Empty, armorVestCard2.FactionTag ?? string.Empty, armorVestCard2.Heavy));
				}
			}
			void Reg(string key, ArmorSkinSyntheticVestInfo info)
			{
				if (!string.IsNullOrEmpty(key) && !_keyToId.ContainsKey(key) && next <= 9299999)
				{
					_keyToId[key] = next;
					_byId[next] = info;
					next++;
				}
			}
		}
	}

	private static IEnumerable<string> DistinctSlugs(IReadOnlyDictionary<string, ArmorVestDt> maleL, IReadOnlyDictionary<string, ArmorVestDt> maleH, IReadOnlyDictionary<string, ArmorVestDt> femL, IReadOnlyDictionary<string, ArmorVestDt> femH)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		IReadOnlyDictionary<string, ArmorVestDt>[] array = new IReadOnlyDictionary<string, ArmorVestDt>[4] { maleL, maleH, femL, femH };
		foreach (IReadOnlyDictionary<string, ArmorVestDt> readOnlyDictionary in array)
		{
			if (readOnlyDictionary == null)
			{
				continue;
			}
			foreach (string key in readOnlyDictionary.Keys)
			{
				hashSet.Add(key);
			}
		}
		return hashSet.OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase);
	}

	public static bool IsSyntheticUnlocked(CharacterData ch, int fractionId, string fractionSlug, string browseMode, ArmorSkinSyntheticVestInfo info)
	{
		if (ch == null)
		{
			return false;
		}
		switch (info.Kind)
		{
		case ArmorSkinSyntheticKind.PlayerHeavyCivilian:
			return true;
		case ArmorSkinSyntheticKind.PlayerHeavyDefault:
			return string.Equals(browseMode, "player_heavy", StringComparison.OrdinalIgnoreCase);
		case ArmorSkinSyntheticKind.FractionServiceDefault:
			if (string.IsNullOrEmpty(fractionSlug))
			{
				return false;
			}
			return string.Equals((info.Slug ?? string.Empty).Trim(), fractionSlug.Trim(), StringComparison.OrdinalIgnoreCase);
		case ArmorSkinSyntheticKind.FractionCard:
		{
			if (browseMode != "fraction_light" && browseMode != "fraction_heavy")
			{
				return false;
			}
			bool flag = browseMode == "fraction_heavy";
			if (info.Heavy != flag)
			{
				return false;
			}
			return ArmorSkinVestReference.CardMatchesFraction(new ArmorVestCard(info.Drawable, info.Texture, info.FactionTag, info.Heavy), fractionId);
		}
		default:
			return false;
		}
	}
}
