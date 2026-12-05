using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Organizations;

public static class TagHelper
{
	private static readonly Regex TagPattern = new Regex("^[a-zA-Z0-9_\\-.]+$", RegexOptions.Compiled);

	public static bool TryValidate(string raw, out string normalized, [NotNullWhen(false)] out string? error)
	{
		normalized = Main.BlockSymbols(Main.RainbowExploit(raw ?? "") ?? "").ToUpper();
		if (normalized.Length < 2 || normalized.Length > 4)
		{
			error = $"Тэг семьи: от {2} до {4} символов.";
			return false;
		}
		if (!TagPattern.IsMatch(normalized))
		{
			error = "Тэг может состоять из букв латинского алфавита, цифр и символов ( - _ . ).";
			return false;
		}
		string text = normalized.ToLower();
		if (Main.ServerNumber != 0 && (text.Equals("admins") || text.Equals("admin") || text.Equals("administrator") || text.Equals("administrators")))
		{
			error = "Тэг недоступен.";
			return false;
		}
		error = null;
		return true;
	}

	public static bool IsTagTaken(string tag, int excludeOrgId = -1)
	{
		if (string.IsNullOrEmpty(tag))
		{
			return false;
		}
		return Manager.EnumerateOrganizations().Any((OrganizationData p) => p.Status && p.Id != excludeOrgId && !string.IsNullOrEmpty(p.Tag) && p.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));
	}
}
