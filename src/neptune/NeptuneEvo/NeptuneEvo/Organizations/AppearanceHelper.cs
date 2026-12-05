using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Organizations;

public static class AppearanceHelper
{
	private static readonly Regex HexColorPattern = new Regex("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

	public static bool TryValidate(string mainColor, string ipadTheme, string chatColor, [NotNullWhen(true)] out OrgColorSchemaData? schema, [NotNullWhen(false)] out string? error)
	{
		schema = null;
		error = null;
		mainColor = (mainColor ?? "").Trim();
		chatColor = (chatColor ?? "").Trim();
		ipadTheme = (ipadTheme ?? "black").Trim().ToLower();
		if (ipadTheme != "white")
		{
			ipadTheme = "black";
		}
		if (string.IsNullOrWhiteSpace(mainColor) || string.IsNullOrWhiteSpace(chatColor))
		{
			error = "Выберите основной цвет и цвет семейного чата.";
			return false;
		}
		if (!HexColorPattern.IsMatch(mainColor))
		{
			error = "Некорректный основной цвет.";
			return false;
		}
		if (!HexColorPattern.IsMatch(chatColor))
		{
			error = "Некорректный цвет семейного чата.";
			return false;
		}
		schema = new OrgColorSchemaData
		{
			MainColor = mainColor,
			Theme = ipadTheme,
			BackgroundColor = Config.ThemeBackground(ipadTheme),
			ChatColor = chatColor
		};
		return true;
	}
}
