using System;
using System.Collections.Generic;
using Redage.SDK.Models;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinVestReference
{
	private static readonly object Sync;

	private static ArmorVestDt _maleCivilianLightDefault;

	private static ArmorVestDt _maleCivilianHeavySand;

	private static ArmorVestDt _maleCivilianHeavyGreen;

	private static ArmorVestDt _maleCivilianHeavyBlack;

	private static ArmorVestDt _femaleCivilianLightDefault;

	private static ArmorVestDt _femaleCivilianHeavySand;

	private static ArmorVestDt _femaleCivilianHeavyGreen;

	private static ArmorVestDt _femaleCivilianHeavyBlack;

	private static Dictionary<string, ArmorVestDt> _maleServiceLight;

	private static Dictionary<string, ArmorVestDt> _maleServiceHeavy;

	private static Dictionary<string, ArmorVestDt> _femaleServiceLight;

	private static Dictionary<string, ArmorVestDt> _femaleServiceHeavy;

	private static IReadOnlyList<ArmorVestCard> _maleCards;

	private static IReadOnlyList<ArmorVestCard> _femaleCards;

	public static ArmorVestDt MaleCivilianLightDefault => _maleCivilianLightDefault;

	public static ArmorVestDt MaleCivilianHeavySand => _maleCivilianHeavySand;

	public static ArmorVestDt MaleCivilianHeavyGreen => _maleCivilianHeavyGreen;

	public static ArmorVestDt MaleCivilianHeavyBlack => _maleCivilianHeavyBlack;

	public static ArmorVestDt FemaleCivilianLightDefault => _femaleCivilianLightDefault;

	public static ArmorVestDt FemaleCivilianHeavySand => _femaleCivilianHeavySand;

	public static ArmorVestDt FemaleCivilianHeavyGreen => _femaleCivilianHeavyGreen;

	public static ArmorVestDt FemaleCivilianHeavyBlack => _femaleCivilianHeavyBlack;

	static ArmorSkinVestReference()
	{
		Sync = new object();
		_maleServiceLight = new Dictionary<string, ArmorVestDt>(StringComparer.OrdinalIgnoreCase);
		_maleServiceHeavy = new Dictionary<string, ArmorVestDt>(StringComparer.OrdinalIgnoreCase);
		_femaleServiceLight = new Dictionary<string, ArmorVestDt>(StringComparer.OrdinalIgnoreCase);
		_femaleServiceHeavy = new Dictionary<string, ArmorVestDt>(StringComparer.OrdinalIgnoreCase);
		_maleCards = Array.Empty<ArmorVestCard>();
		_femaleCards = Array.Empty<ArmorVestCard>();
		Reload();
	}

	public static void Reload()
	{
		lock (Sync)
		{
			Apply(ArmorSkinVestLayoutFile.CreateDefault());
		}
	}

	private static void Apply(ArmorSkinVestLayoutFile f)
	{
		ArmorSkinVestLayoutFile armorSkinVestLayoutFile = ArmorSkinVestLayoutFile.CreateDefault();
		ArmorSkinVestGenderLayoutDto armorSkinVestGenderLayoutDto = armorSkinVestLayoutFile.Male ?? new ArmorSkinVestGenderLayoutDto();
		ArmorSkinVestGenderLayoutDto? obj = armorSkinVestLayoutFile.Female ?? new ArmorSkinVestGenderLayoutDto();
		ArmorSkinVestCivilianDto armorSkinVestCivilianDto = armorSkinVestGenderLayoutDto.Civilian ?? new ArmorSkinVestCivilianDto();
		ArmorSkinVestCivilianDto armorSkinVestCivilianDto2 = obj.Civilian ?? new ArmorSkinVestCivilianDto();
		ArmorSkinVestCivilianDto? obj2 = f.Male?.Civilian ?? armorSkinVestCivilianDto;
		ArmorSkinVestCivilianDto armorSkinVestCivilianDto3 = f.Female?.Civilian ?? armorSkinVestCivilianDto2;
		_maleCivilianLightDefault = PairToDt(obj2.LightDefault, armorSkinVestCivilianDto.LightDefault);
		_maleCivilianHeavySand = PairToDt(obj2.HeavySand, armorSkinVestCivilianDto.HeavySand);
		_maleCivilianHeavyGreen = PairToDt(obj2.HeavyGreen, armorSkinVestCivilianDto.HeavyGreen);
		_maleCivilianHeavyBlack = PairToDt(obj2.HeavyBlack, armorSkinVestCivilianDto.HeavyBlack);
		_femaleCivilianLightDefault = PairToDt(armorSkinVestCivilianDto3.LightDefault, armorSkinVestCivilianDto2.LightDefault);
		_femaleCivilianHeavySand = PairToDt(armorSkinVestCivilianDto3.HeavySand, armorSkinVestCivilianDto2.HeavySand);
		_femaleCivilianHeavyGreen = PairToDt(armorSkinVestCivilianDto3.HeavyGreen, armorSkinVestCivilianDto2.HeavyGreen);
		_femaleCivilianHeavyBlack = PairToDt(armorSkinVestCivilianDto3.HeavyBlack, armorSkinVestCivilianDto2.HeavyBlack);
		_maleServiceLight = ToSlugMap(f.Male?.ServiceLight);
		_maleServiceHeavy = ToSlugMap(f.Male?.ServiceHeavy);
		foreach (KeyValuePair<string, ArmorVestDt> item in ToSlugMap(armorSkinVestGenderLayoutDto.ServiceLight))
		{
			if (!_maleServiceLight.ContainsKey(item.Key))
			{
				_maleServiceLight[item.Key] = item.Value;
			}
		}
		foreach (KeyValuePair<string, ArmorVestDt> item2 in ToSlugMap(armorSkinVestGenderLayoutDto.ServiceHeavy))
		{
			if (!_maleServiceHeavy.ContainsKey(item2.Key))
			{
				_maleServiceHeavy[item2.Key] = item2.Value;
			}
		}
		_femaleServiceLight = ToSlugMap(f.Female?.ServiceLight);
		_femaleServiceHeavy = ToSlugMap(f.Female?.ServiceHeavy);
		_maleCards = ToCards(f.Male?.Cards);
		_femaleCards = ToCards(f.Female?.Cards);
		ArmorSkinVestSyntheticRegistry.Rebuild(_maleCivilianHeavySand, _maleCivilianHeavyGreen, _maleCivilianHeavyBlack, _femaleCivilianHeavySand, _femaleCivilianHeavyGreen, _femaleCivilianHeavyBlack, _maleServiceLight, _maleServiceHeavy, _femaleServiceLight, _femaleServiceHeavy, _maleCards, _femaleCards);
	}

	private static ArmorVestDt PairToDt(ArmorSkinVestPair? p, ArmorSkinVestPair? fallback)
	{
		ArmorSkinVestPair armorSkinVestPair = p ?? fallback;
		if (armorSkinVestPair == null)
		{
			return default;
		}
		return new ArmorVestDt(armorSkinVestPair.Drawable, armorSkinVestPair.Texture);
	}

	private static Dictionary<string, ArmorVestDt> ToSlugMap(Dictionary<string, ArmorSkinVestPair>? src)
	{
		Dictionary<string, ArmorVestDt> dictionary = new Dictionary<string, ArmorVestDt>(StringComparer.OrdinalIgnoreCase);
		if (src == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, ArmorSkinVestPair> item in src)
		{
			if (!string.IsNullOrWhiteSpace(item.Key) && item.Value != null)
			{
				dictionary[item.Key.Trim()] = new ArmorVestDt(item.Value.Drawable, item.Value.Texture);
			}
		}
		return dictionary;
	}

	private static IReadOnlyList<ArmorVestCard> ToCards(List<ArmorSkinVestCardDto>? src)
	{
		if (src == null || src.Count == 0)
		{
			return Array.Empty<ArmorVestCard>();
		}
		List<ArmorVestCard> list = new List<ArmorVestCard>(src.Count);
		foreach (ArmorSkinVestCardDto item in src)
		{
			if (item != null)
			{
				list.Add(new ArmorVestCard(item.Drawable, item.Texture, item.FactionTag ?? string.Empty, item.Heavy));
			}
		}
		return list;
	}

	public static bool TryGetMaleServiceDefault(string fractionSlug, bool heavy, out ArmorVestDt dt)
	{
		dt = default;
		if (string.IsNullOrWhiteSpace(fractionSlug))
		{
			return false;
		}
		string key = fractionSlug.Trim();
		return (heavy ? _maleServiceHeavy : _maleServiceLight).TryGetValue(key, out dt);
	}

	public static bool TryGetFemaleServiceDefault(string fractionSlug, bool heavy, out ArmorVestDt dt)
	{
		dt = default;
		if (string.IsNullOrWhiteSpace(fractionSlug))
		{
			return false;
		}
		string key = fractionSlug.Trim();
		return (heavy ? _femaleServiceHeavy : _femaleServiceLight).TryGetValue(key, out dt);
	}

	public static bool TryGetServiceDefaultForGender(bool genderMale, string fractionSlug, bool heavy, out ArmorVestDt dt)
	{
		if (genderMale)
		{
			return TryGetMaleServiceDefault(fractionSlug, heavy, out dt);
		}
		if (TryGetFemaleServiceDefault(fractionSlug, heavy, out dt))
		{
			return true;
		}
		return TryGetMaleServiceDefault(fractionSlug, heavy, out dt);
	}

	public static IReadOnlyList<ArmorVestCard> GetMaleVestCards()
	{
		return _maleCards;
	}

	public static IReadOnlyList<ArmorVestCard> GetFemaleVestCards()
	{
		return _femaleCards;
	}

	public static bool CardMatchesFraction(ArmorVestCard card, int fractionId)
	{
		if (card == null)
		{
			return false;
		}
		switch (card.FactionTag.Trim().ToUpperInvariant())
		{
		case "LSPD":
			return fractionId == 7;
		case "SHERIFF":
			return fractionId == 18;
		case "FIB":
			return fractionId == 9;
		case "SANG":
			return fractionId == 14;
		case "EMS":
			return fractionId == 8;
		case "LSNEWS":
			return fractionId == 15;
		case "CITY":
		case "GOV":
			return fractionId == 6;
		default:
			return false;
		}
	}

	public static IEnumerable<ArmorVestCard> EnumerateMaleCardsForFraction(int fractionId, bool heavy)
	{
		foreach (ArmorVestCard maleCard in _maleCards)
		{
			if (maleCard.Heavy == heavy && CardMatchesFraction(maleCard, fractionId))
			{
				yield return maleCard;
			}
		}
	}

	public static IEnumerable<ArmorVestCard> EnumerateFemaleCardsForFraction(int fractionId, bool heavy)
	{
		foreach (ArmorVestCard femaleCard in _femaleCards)
		{
			if (femaleCard.Heavy == heavy && CardMatchesFraction(femaleCard, fractionId))
			{
				yield return femaleCard;
			}
		}
	}
}
