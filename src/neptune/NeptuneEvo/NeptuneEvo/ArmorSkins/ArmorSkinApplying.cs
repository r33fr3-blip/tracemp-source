using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinApplying
{
	private static int _contextDepth;

	private static ArmorSkinApplyContext _context;

	public static void BeginApplyContext(in ArmorSkinApplyContext ctx)
	{
		_contextDepth++;
		_context = ctx;
	}

	public static void EndApplyContext()
	{
		if (_contextDepth > 0)
		{
			_contextDepth--;
		}
		if (_contextDepth <= 0)
		{
			_contextDepth = 0;
			_context = default;
		}
	}

	public static void TryApply(CharacterData ch, bool genderMale, ref int drawable, ref int texture)
	{
		if (ch?.ArmorSkinEquippedByDrawableKey == null)
		{
			return;
		}
		string key = ArmorSkinPlayerStore.DrawableKey(genderMale, drawable);
		if (ch.ArmorSkinEquippedByDrawableKey.TryGetValue(key, out var value))
		{
			ArmorSkinRow row;
			if (ArmorSkinVestSyntheticRegistry.IsSynthetic(value))
			{
				if (ArmorSkinVestSyntheticRegistry.TryGet(value, out var info) && info.GenderMale == genderMale && info.Drawable == drawable)
				{
					texture = info.Texture;
				}
			}
			else if (ArmorSkinCatalog.TryGetRow(value, genderMale, out row) && row != null && row.Variation.HasValue && row.Texture.HasValue && row.Variation.Value == drawable && ArmorSkinCatalog.IsUnlocked(ch, value))
			{
				texture = row.Texture.Value;
			}
		}
		else
		{
			TryApplyDefaultVisual(genderMale, ref drawable, ref texture);
		}
	}

	private static void TryApplyDefaultVisual(bool genderMale, ref int drawable, ref int texture)
	{
		if (_contextDepth <= 0)
		{
			return;
		}
		string serviceSerialSlug = _context.ServiceSerialSlug;
		ItemId bodyArmorItemId = _context.BodyArmorItemId;
		if (!string.IsNullOrEmpty(serviceSerialSlug) && (bodyArmorItemId == ItemId.BodyArmorLightService || bodyArmorItemId == ItemId.BodyArmorHeavyService))
		{
			bool flag = BodyArmorCatalog.IsHeavyArmor(bodyArmorItemId);
			string text = (genderMale ? "m" : "f");
			string text2 = (flag ? "H" : "L");
			if (ArmorSkinVestSyntheticRegistry.TryGetId("svc|" + text + "|" + serviceSerialSlug + "|" + text2, out var id) && ArmorSkinVestSyntheticRegistry.TryGet(id, out var info) && info.Drawable == drawable)
			{
				texture = info.Texture;
				return;
			}
		}
		if ((bodyArmorItemId == ItemId.BodyArmorLightCriminal || bodyArmorItemId == ItemId.BodyArmor) && ArmorSkinCatalog.TryGetCivilianPlayerDefaultTextureForDrawable(drawable, genderMale, out var texture2))
		{
			texture = texture2;
		}
		else
		{
			if (bodyArmorItemId != ItemId.BodyArmorHeavyCriminal)
			{
				return;
			}
			string text3 = (genderMale ? "m" : "f");
			if (ArmorSkinVestSyntheticRegistry.TryGetId("ph|" + text3 + "|def", out var id2) && ArmorSkinVestSyntheticRegistry.TryGet(id2, out var info2) && info2.Drawable == drawable)
			{
				texture = info2.Texture;
				return;
			}
			for (int i = 0; i < 3; i++)
			{
				if (ArmorSkinVestSyntheticRegistry.TryGetId("ph|" + text3 + "|" + i, out var id3) && ArmorSkinVestSyntheticRegistry.TryGet(id3, out var info3) && info3.Drawable == drawable)
				{
					texture = info3.Texture;
					break;
				}
			}
		}
	}
}
