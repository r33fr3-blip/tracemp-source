using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinInventoryDisplay
{
	private const int DefaultLightCatalogSkinId = 181;

	public static void Apply(InventoryItemData item, CharacterData ch)
	{
		if (item == null)
		{
			return;
		}
		item.SkinItemsPng = null;
		item.ArmorSkinPreviewUrl = null;
		if (ch != null && BodyArmorCatalog.IsBodyArmor(item.ItemId))
		{
			switch (item.ItemId)
			{
			case ItemId.BodyArmorHeavyCriminal:
				item.SkinItemsPng = ResolveHeavyItemsPngSuffix(ch);
				break;
			case ItemId.BodyArmor:
			case ItemId.BodyArmorLightCriminal:
				item.ArmorSkinPreviewUrl = ResolveLightPreviewUrl(ch);
				break;
			}
		}
	}

	private static string ResolveHeavyItemsPngSuffix(CharacterData ch)
	{
		string text = 612.ToString();
		Dictionary<string, int> armorSkinEquippedByDrawableKey = ch.ArmorSkinEquippedByDrawableKey;
		if (armorSkinEquippedByDrawableKey == null || armorSkinEquippedByDrawableKey.Count == 0)
		{
			return text;
		}
		string value = (ch.Gender ? "1:" : "0:");
		foreach (KeyValuePair<string, int> item in armorSkinEquippedByDrawableKey.OrderBy((KeyValuePair<string, int> x) => x.Key ?? string.Empty, StringComparer.Ordinal))
		{
			if (item.Key != null && item.Key.StartsWith(value, StringComparison.Ordinal) && ArmorSkinVestSyntheticRegistry.TryGet(item.Value, out var info))
			{
				if (info.Kind == ArmorSkinSyntheticKind.PlayerHeavyDefault)
				{
					return text;
				}
				if (info.Kind == ArmorSkinSyntheticKind.PlayerHeavyCivilian)
				{
					return info.Texture switch
					{
						0 => text + "_1", 
						1 => text + "_2", 
						_ => text, 
					};
				}
			}
		}
		return text;
	}

	private static string ResolveLightPreviewUrl(CharacterData ch)
	{
		if (TryGetLightEquippedCatalogSkinId(ch, out var skinId))
		{
			return ArmorSkinCase.PreviewUrl(skinId);
		}
		return ArmorSkinCase.PreviewUrl(181);
	}

	private static bool TryGetLightEquippedCatalogSkinId(CharacterData ch, out int skinId)
	{
		skinId = 0;
		Dictionary<string, int> armorSkinEquippedByDrawableKey = ch.ArmorSkinEquippedByDrawableKey;
		if (armorSkinEquippedByDrawableKey == null || armorSkinEquippedByDrawableKey.Count == 0)
		{
			return false;
		}
		string value = (ch.Gender ? "1:" : "0:");
		foreach (KeyValuePair<string, int> item in armorSkinEquippedByDrawableKey.OrderBy((KeyValuePair<string, int> x) => x.Key ?? string.Empty, StringComparer.Ordinal))
		{
			if (item.Key != null && item.Key.StartsWith(value, StringComparison.Ordinal) && !ArmorSkinVestSyntheticRegistry.IsSynthetic(item.Value) && ArmorSkinCatalog.TryGetRow(item.Value, ch.Gender, out ArmorSkinRow row) && row != null && ArmorSkinCatalog.IsPlayerFaction(row))
			{
				skinId = item.Value;
				return true;
			}
		}
		return false;
	}
}
