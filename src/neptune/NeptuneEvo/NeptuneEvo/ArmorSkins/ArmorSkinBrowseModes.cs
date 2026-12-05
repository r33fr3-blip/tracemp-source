namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinBrowseModes
{
	public const string PlayerLight = "player_light";

	public const string PlayerHeavy = "player_heavy";

	public const string FractionLight = "fraction_light";

	public const string FractionHeavy = "fraction_heavy";

	public static string Normalize(string mode)
	{
		string text = (mode ?? string.Empty).Trim();
		switch (text)
		{
		case "fraction_light":
		case "fraction_heavy":
		case "player_heavy":
			return text;
		default:
			return "player_light";
		}
	}
}
