using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinRarity
{
	public const string Gray = "gray";

	public const string Red = "red";

	public const string Gold = "gold";

	private const int WeightGray = 100;

	private const int WeightRed = 20;

	private const int WeightGold = 4;

	public static string Normalize(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "gray";
		}
		string text = raw.Trim().ToLowerInvariant();
		if (!(text == "red"))
		{
			if (text == "gold")
			{
				return "gold";
			}
			return "gray";
		}
		return "red";
	}

	public static int Weight(string? rarity)
	{
		string text = Normalize(rarity);
		if (!(text == "gold"))
		{
			if (text == "red")
			{
				return 20;
			}
			return 100;
		}
		return 4;
	}

	public static RouletteColor RouletteColor(string? rarity)
	{
		string text = Normalize(rarity);
		if (!(text == "gold"))
		{
			if (text == "red")
			{
				return NeptuneEvo.Chars.Models.RouletteColor.Red;
			}
			return NeptuneEvo.Chars.Models.RouletteColor.Gray;
		}
		return NeptuneEvo.Chars.Models.RouletteColor.Yellow;
	}
}
