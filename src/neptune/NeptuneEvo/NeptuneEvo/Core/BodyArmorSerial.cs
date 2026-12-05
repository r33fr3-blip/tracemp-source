using System;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Core;

public static class BodyArmorSerial
{
	private static int NextNineDigits()
	{
		return ThreadSafeRandom.Next(100000000, 999999999);
	}

	private static bool IsAllLetters(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		for (int i = 0; i < s.Length; i++)
		{
			if (!char.IsLetter(s[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsNineDigitBlock(string s)
	{
		if (s == null || s.Length != 9)
		{
			return false;
		}
		for (int i = 0; i < s.Length; i++)
		{
			if (!char.IsDigit(s[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsNewSerialFormat(string data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		int num = data.IndexOf('|');
		if (num <= 0)
		{
			return false;
		}
		return IsNewSerialHead(data.Substring(0, num));
	}

	private static bool IsNewSerialHead(string head)
	{
		if (string.IsNullOrEmpty(head))
		{
			return false;
		}
		int num = head.IndexOf('_');
		if (num <= 0 || num >= head.Length - 1)
		{
			return false;
		}
		return IsNineDigitBlock(head.Substring(num + 1));
	}

	public static bool TryGetSerialTagFromItemData(string itemData, out string? tag)
	{
		tag = null;
		if (string.IsNullOrWhiteSpace(itemData))
		{
			return false;
		}
		string text = itemData.Trim();
		int num = text.IndexOf('|');
		string text2 = ((num > 0) ? text.Substring(0, num) : text);
		if (!IsNewSerialHead(text2))
		{
			return false;
		}
		tag = text2[..text2.IndexOf('_')].Trim();
		return tag.Length > 0;
	}

	public static int ParseArmorHpFromItemData(string itemData, int maxHp = 100)
	{
		if (string.IsNullOrWhiteSpace(itemData))
		{
			return -1;
		}
		string text = itemData.Trim();
		if (text.StartsWith("-1_-1_", StringComparison.Ordinal))
		{
			return -1;
		}
		maxHp = Math.Clamp(maxHp, 1, 150);
		string[] array = text.Split('|');
		if (array.Length >= 2)
		{
			for (int num = array.Length - 1; num >= 1; num--)
			{
				if (int.TryParse(array[num].Trim(), out var result))
				{
					return Math.Clamp(result, 0, maxHp);
				}
			}
			return -1;
		}
		if (IsNewSerialHead(text))
		{
			return 0;
		}
		if (int.TryParse(text, out var result2))
		{
			return Math.Clamp(result2, 0, maxHp);
		}
		return -1;
	}

	public static string NormalizeItemData(string itemData, ItemId itemId)
	{
		int maxArmor = BodyArmorCatalog.GetMaxArmor(itemId);
		if (BodyArmorCatalog.IsBodyArmor(itemId))
		{
			itemData = StripArmorSkinFromItemData(itemData, maxArmor);
		}
		if (string.IsNullOrEmpty(itemData))
		{
			return DonatePack(maxArmor, maxArmor);
		}
		if (IsNewSerialFormat(itemData))
		{
			int num = ParseArmorHpFromItemData(itemData, maxArmor);
			if (num < 0)
			{
				num = 0;
			}
			return DataWithArmorHp(itemData, num, maxArmor);
		}
		int num2 = itemData.IndexOf('|');
		string text = ((num2 > 0) ? itemData.Substring(0, num2) : itemData.Trim());
		if (IsNewSerialHead(text))
		{
			int num3 = ParseArmorHpFromItemData(itemData, maxArmor);
			if (num3 < 0)
			{
				num3 = 0;
			}
			return DataWithArmorHp(text, num3, maxArmor);
		}
		int value = 0;
		string[] array = itemData.Split('|');
		if (array.Length >= 2)
		{
			string text2 = array[0].Trim();
			if (IsAllLetters(text2))
			{
				for (int num4 = array.Length - 1; num4 >= 1; num4--)
				{
					if (int.TryParse(array[num4].Trim(), out var result))
					{
						return Format(text2, result, maxArmor);
					}
				}
			}
		}
		if (int.TryParse(array[^1].Trim(), out var result2))
		{
			value = result2;
		}
		value = Math.Clamp(value, 0, maxArmor);
		return DonatePack(value, maxArmor);
	}

	public static string StripArmorSkinFromItemData(string itemData, int maxHpParseGuard = 0)
	{
		string text = (itemData ?? "").Trim();
		if (text.Length == 0)
		{
			return text;
		}
		string[] array = text.Split('|');
		if (array.Length < 3)
		{
			return text;
		}
		string text2 = array[0] + "|" + array[^1];
		if (maxHpParseGuard <= 0)
		{
			return text2;
		}
		int num = ParseArmorHpFromItemData(text, maxHpParseGuard);
		int num2 = ParseArmorHpFromItemData(text2, maxHpParseGuard);
		if (num >= 0 && num2 < 0)
		{
			return text;
		}
		return text2;
	}

	public static string DataWithArmorHpLeavingBodyArmorSlot(string itemData, int armorHp, int maxHp)
	{
		return DataWithArmorHp(StripArmorSkinFromItemData(itemData, maxHp), armorHp, maxHp);
	}

	public static string DataWithArmorHp(string itemData, int armorHp, int maxHp = 100)
	{
		maxHp = Math.Clamp(maxHp, 1, 150);
		armorHp = Math.Clamp(armorHp, 0, maxHp);
		string text = (itemData ?? "").Trim();
		int num = text.LastIndexOf('|');
		if (num > 0)
		{
			return $"{text.Substring(0, num)}|{armorHp}";
		}
		if (text.Length > 0)
		{
			return $"{text}|{armorHp}";
		}
		return DonatePack(armorHp, maxHp);
	}

	public static string Format(string prefix, int hp, int maxHp = 100)
	{
		if (string.IsNullOrEmpty(prefix))
		{
			prefix = "BM";
		}
		maxHp = Math.Clamp(maxHp, 1, 150);
		hp = Math.Clamp(hp, 0, maxHp);
		return $"{prefix}_{NextNineDigits()}|{hp}";
	}

	public static string BlackMarket(int hp, int maxHp = 50)
	{
		return Format("BM", hp, maxHp);
	}

	public static string FamilyMansion(int hp, int maxHp = 100)
	{
		return Format("FAM", hp, maxHp);
	}

	public static string WarehouseCraft(int hp, int maxHp = 50)
	{
		return Format("WH", hp, maxHp);
	}

	public static string HeliCrash(int hp, int maxHp = 100)
	{
		return Format("HC", hp, maxHp);
	}

	public static string MatWar(int hp, int maxHp = 100)
	{
		return Format("VZM", hp, maxHp);
	}

	public static string Cache(int hp, int maxHp = 100)
	{
		return Format("HP", hp, maxHp);
	}

	public static string DonatePack(int hp, int maxHp = 100)
	{
		return Format("DP", hp, maxHp);
	}

	public static string ForFractionWarehouse(int fractionId, int hp, int maxHp = 50)
	{
		switch ((NeptuneEvo.Fractions.Models.Fractions)fractionId)
		{
		case NeptuneEvo.Fractions.Models.Fractions.POLICE:
			return Format("LSPD", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.SHERIFF:
			return Format("LSSD", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.ARMY:
			return Format("SANG", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.CITY:
			return Format("GOV", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.FIB:
			return Format("FIB", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.EMS:
			return Format("EMS", hp, maxHp);
		case NeptuneEvo.Fractions.Models.Fractions.LSNEWS:
			return Format("WN", hp, maxHp);
		default:
		{
			if (Manager.GovTags.TryGetValue(fractionId, out string value) && !string.IsNullOrEmpty(value))
			{
				return Format(value, hp, maxHp);
			}
			return Format("GOV", hp, maxHp);
		}
		}
	}
}
