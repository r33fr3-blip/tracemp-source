using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinSlot9Resolver
{
	public static void ResolveForAccessoryUse(ExtPlayer player, InventoryItemData item, bool genderMale, int variation, int texture, out int d9, out int t9, out string? serviceSerialSlug)
	{
		serviceSerialSlug = null;
		CharacterData characterData = null;
		if (player != null)
		{
			characterData = ((!player.IsCharacterData()) ? player.GetSessionData()?.ArmorSkinSelectPreview : player.GetCharacterData());
		}
		ConcurrentDictionary<int, ClothesData> concurrentDictionary = (ClothesComponents.TryGetClothesMap(genderMale, ClothesComponent.BodyArmors, out ConcurrentDictionary<int, ClothesData> map) ? map : null);
		int num = variation;
		if (concurrentDictionary != null && concurrentDictionary.ContainsKey(num))
		{
			num = concurrentDictionary[num].Variation;
		}
		string tag;
		string slug;
		ArmorVestDt dt;
		if (item.ItemId == ItemId.Debug)
		{
			d9 = num;
			t9 = texture;
		}
		else if (BodyArmorCatalog.IsBodyArmor(item.ItemId) && (item.ItemId == ItemId.BodyArmorLightService || item.ItemId == ItemId.BodyArmorHeavyService) && BodyArmorSerial.TryGetSerialTagFromItemData(item.Data ?? "", out tag) && !string.IsNullOrEmpty(tag) && ArmorSkinFractionSlug.TryGetVestSlugFromSerialTag(tag, out slug) && slug != null && ArmorSkinVestReference.TryGetServiceDefaultForGender(genderMale, slug, BodyArmorCatalog.IsHeavyArmor(item.ItemId), out dt))
		{
			serviceSerialSlug = slug;
			bool heavy = BodyArmorCatalog.IsHeavyArmor(item.ItemId);
			if (characterData != null && player != null && TryResolveServiceArmorSlot9(player, characterData, genderMale, slug, heavy, out var d10, out var t10))
			{
				d9 = d10;
				t9 = t10;
			}
			else
			{
				d9 = dt.Drawable;
				t9 = dt.Texture;
			}
		}
		else if (num == 0)
		{
			if (item.ItemId == ItemId.BodyArmorLightCriminal || item.ItemId == ItemId.BodyArmor)
			{
				if (TryLightPlayerCatalogDrawableFromEquipped(genderMale, characterData, out var d11, out var t11))
				{
					d9 = d11;
					t9 = t11;
				}
				else
				{
					ArmorVestDt armorVestDt = (genderMale ? ArmorSkinVestReference.MaleCivilianLightDefault : ArmorSkinVestReference.FemaleCivilianLightDefault);
					d9 = armorVestDt.Drawable;
					t9 = armorVestDt.Texture;
				}
				return;
			}
			if (item.ItemId == ItemId.BodyArmorHeavyCriminal)
			{
				ArmorVestDt armorVestDt2 = (genderMale ? ArmorSkinVestReference.MaleCivilianHeavyBlack : ArmorSkinVestReference.FemaleCivilianHeavyBlack);
				d9 = armorVestDt2.Drawable;
				t9 = armorVestDt2.Texture;
				return;
			}
			int num2 = ((player != null && player.IsCharacterData()) ? player.GetFractionId() : ((characterData != null) ? (Manager.GetFractionMemberData(characterData.UUID)?.Id ?? 0) : 0));
			if (genderMale)
			{
				switch (num2)
				{
				case 1:
					d9 = 94;
					t9 = 0;
					break;
				case 2:
					d9 = 94;
					t9 = 3;
					break;
				case 3:
					d9 = 94;
					t9 = 1;
					break;
				case 4:
					d9 = 94;
					t9 = 2;
					break;
				case 5:
					d9 = 94;
					t9 = 4;
					break;
				case 6:
					d9 = 103;
					t9 = 8;
					break;
				case 7:
					d9 = 70;
					t9 = 1;
					break;
				case 8:
					d9 = 114;
					t9 = 2;
					break;
				case 9:
					d9 = 70;
					t9 = 0;
					break;
				case 10:
					d9 = 94;
					t9 = 27;
					break;
				case 11:
					d9 = 94;
					t9 = 35;
					break;
				case 12:
					d9 = 94;
					t9 = 38;
					break;
				case 13:
					d9 = 94;
					t9 = 27;
					break;
				case 14:
					d9 = 70;
					t9 = 2;
					break;
				case 15:
					d9 = 114;
					t9 = 4;
					break;
				case 16:
					d9 = 121;
					t9 = 0;
					break;
				case 17:
					d9 = 114;
					t9 = 3;
					break;
				case 18:
					d9 = 70;
					t9 = 3;
					break;
				default:
					d9 = 72;
					t9 = 0;
					break;
				}
			}
			else
			{
				switch (num2)
				{
				case 1:
					d9 = 93;
					t9 = 0;
					break;
				case 2:
					d9 = 93;
					t9 = 3;
					break;
				case 3:
					d9 = 93;
					t9 = 1;
					break;
				case 4:
					d9 = 93;
					t9 = 2;
					break;
				case 5:
					d9 = 93;
					t9 = 4;
					break;
				case 6:
					d9 = 113;
					t9 = 4;
					break;
				case 7:
					d9 = 70;
					t9 = 1;
					break;
				case 8:
					d9 = 116;
					t9 = 1;
					break;
				case 9:
					d9 = 70;
					t9 = 0;
					break;
				case 10:
					d9 = 93;
					t9 = 27;
					break;
				case 11:
					d9 = 93;
					t9 = 35;
					break;
				case 12:
					d9 = 93;
					t9 = 38;
					break;
				case 13:
					d9 = 93;
					t9 = 27;
					break;
				case 14:
					d9 = 70;
					t9 = 2;
					break;
				case 15:
					d9 = 116;
					t9 = 4;
					break;
				case 16:
					d9 = 124;
					t9 = 0;
					break;
				case 17:
					d9 = 116;
					t9 = 3;
					break;
				case 18:
					d9 = 70;
					t9 = 3;
					break;
				default:
					d9 = 71;
					t9 = 0;
					break;
				}
			}
		}
		else
		{
			d9 = num;
			t9 = texture;
		}
	}

	private static bool TryResolveServiceArmorSlot9(ExtPlayer player, CharacterData ch, bool genderMale, string vestSlug, bool heavy, out int d9, out int t9)
	{
		d9 = 0;
		t9 = 0;
		if (ch == null || player == null)
		{
			return false;
		}
		string browseMode = (heavy ? "fraction_heavy" : "fraction_light");
		int num = (player.IsCharacterData() ? player.GetFractionId() : (Manager.GetFractionMemberData(ch.UUID)?.Id ?? 0));
		string fracSlug = ArmorSkinFractionSlug.TryGetSlug(num) ?? string.Empty;
		Dictionary<string, int> armorSkinEquippedByDrawableKey = ch.ArmorSkinEquippedByDrawableKey;
		if (armorSkinEquippedByDrawableKey == null || armorSkinEquippedByDrawableKey.Count == 0)
		{
			return false;
		}
		string value = (genderMale ? "1:" : "0:");
		if (ArmorSkinRemote.TryGetLastEquippedArmorDrawableKey(ch.UUID, out string drawableKey) && drawableKey != null && drawableKey.StartsWith(value, StringComparison.Ordinal) && armorSkinEquippedByDrawableKey.TryGetValue(drawableKey, out var value2) && ArmorSkinVestSyntheticRegistry.IsSynthetic(value2) && ArmorSkinVestSyntheticRegistry.TryGet(value2, out var info) && ServiceArmorSyntheticMatches(ch, player, info, vestSlug, heavy, genderMale, browseMode, num, fracSlug))
		{
			d9 = info.Drawable;
			t9 = info.Texture;
			return true;
		}
		foreach (KeyValuePair<string, int> item in armorSkinEquippedByDrawableKey.OrderBy((KeyValuePair<string, int> x) => x.Key ?? string.Empty, StringComparer.Ordinal))
		{
			if (item.Key != null && item.Key.StartsWith(value, StringComparison.Ordinal))
			{
				int value3 = item.Value;
				if (ArmorSkinVestSyntheticRegistry.IsSynthetic(value3) && ArmorSkinVestSyntheticRegistry.TryGet(value3, out var info2) && ServiceArmorSyntheticMatches(ch, player, info2, vestSlug, heavy, genderMale, browseMode, num, fracSlug))
				{
					d9 = info2.Drawable;
					t9 = info2.Texture;
					return true;
				}
			}
		}
		return false;
	}

	private static bool ServiceArmorSyntheticMatches(CharacterData ch, ExtPlayer player, ArmorSkinSyntheticVestInfo info, string vestSlug, bool heavy, bool genderMale, string browseMode, int fracId, string fracSlug)
	{
		if (info.GenderMale != genderMale || info.Heavy != heavy)
		{
			return false;
		}
		if (info.Kind == ArmorSkinSyntheticKind.FractionServiceDefault)
		{
			if (!string.Equals((info.Slug ?? string.Empty).Trim(), (vestSlug ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		else if (info.Kind != ArmorSkinSyntheticKind.FractionCard)
		{
			return false;
		}
		return ArmorSkinVestSyntheticRegistry.IsSyntheticUnlocked(ch, fracId, fracSlug, browseMode, info);
	}

	private static bool TryLightPlayerCatalogDrawableFromEquipped(bool genderMale, CharacterData? ch, out int d9, out int t9)
	{
		d9 = 0;
		t9 = 0;
		if (ch == null)
		{
			return false;
		}
		Dictionary<string, int> armorSkinEquippedByDrawableKey = ch.ArmorSkinEquippedByDrawableKey;
		if (armorSkinEquippedByDrawableKey == null || armorSkinEquippedByDrawableKey.Count == 0)
		{
			return false;
		}
		string value = (genderMale ? "1:" : "0:");
		foreach (KeyValuePair<string, int> item in armorSkinEquippedByDrawableKey.OrderBy((KeyValuePair<string, int> x) => x.Key ?? string.Empty, StringComparer.Ordinal))
		{
			string key = item.Key;
			if (key != null && key.StartsWith(value, StringComparison.Ordinal))
			{
				int value2 = item.Value;
				if (!ArmorSkinVestSyntheticRegistry.IsSynthetic(value2) && ArmorSkinCatalog.TryGetRow(value2, genderMale, out ArmorSkinRow row) && row != null && ArmorSkinCatalog.IsPlayerFaction(row) && row.Variation.HasValue && row.Texture.HasValue)
				{
					d9 = row.Variation.Value;
					t9 = row.Texture.Value;
					return true;
				}
			}
		}
		return false;
	}

	public static int ResolveDrawable9ForSync(ExtPlayer player, InventoryItemData item, bool genderMale)
	{
		if (player == null || item == null || !BodyArmorCatalog.IsBodyArmor(item.ItemId))
		{
			return 0;
		}
		int variation = 0;
		int texture = 0;
		int variation3;
		int texture3;
		if (BodyArmorCatalog.IsBodyArmor(item.ItemId))
		{
			if (item.TryGetVariationTexture(out var variation2, out var texture2))
			{
				variation = ((variation2 != -1) ? variation2 : 0);
				texture = ((texture2 != -1) ? texture2 : 0);
			}
		}
		else if (item.TryGetVariationTexture(out variation3, out texture3))
		{
			variation = ((variation3 != -1) ? variation3 : 0);
			texture = ((texture3 != -1) ? texture3 : 0);
		}
		ResolveForAccessoryUse(player, item, genderMale, variation, texture, out int d, out int _, out string _);
		return d;
	}
}
