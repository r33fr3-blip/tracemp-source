namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinCase
{
	public const string CaseName = "Кейс «Бронежилетный»";

	public const string CaseDesc = "Случайный скин бронежилета для игрока.";

	public const string CaseImage = "0";

	public const int CasePrice = 299;

	public const int DuplicateTc = 2000;

	public const string ItemDataPrefix = "armor_skin|";

	public static int DefaultPriceFor(string lootCaseName)
	{
		return 299;
	}

	public static string CaseDescFor(string lootCaseName)
	{
		return "Случайный скин бронежилета для игрока.";
	}

	public static string ItemData(int skinId)
	{
		return "armor_skin|" + skinId;
	}

	public static bool TryParseItemData(string itemData, out int skinId)
	{
		skinId = -1;
		if (string.IsNullOrEmpty(itemData) || !itemData.StartsWith("armor_skin|"))
		{
			return false;
		}
		if (int.TryParse(itemData.Substring("armor_skin|".Length), out skinId))
		{
			return skinId >= 0;
		}
		return false;
	}

	public static string PreviewUrl(int skinId)
	{
		return $"https://cdn.trace-rp.com/cloud/inventoryItems/armors/{skinId}.png";
	}

	public static string RouletteImageToken(int skinId)
	{
		return PreviewUrl(skinId);
	}
}
