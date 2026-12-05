using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using Localization;
using NeptuneEvo.Fractions;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Organizations;

public static class OrgNameHelper
{
	private static readonly Regex NamePattern = new Regex("^[а-яА-ЯёЁa-zA-Z0-9_\\-.]+(?: [а-яА-ЯёЁa-zA-Z0-9_\\-.]+)*$", RegexOptions.Compiled);

	private static readonly Regex MultiWhitespace = new Regex("\\s+", RegexOptions.Compiled);

	private static readonly string[] FractionNameAliases = new string[14]
	{
		"lspd", "pd", "police", "fib", "ems", "hospital", "army", "sheriff", "cityhall", "gov",
		"news", "weazel", "merryweather", "mw"
	};

	private static readonly object ReservedLock = new object();

	private static HashSet<string>? _reservedNames;

	private static HashSet<string> ReservedNames
	{
		get
		{
			if (_reservedNames != null)
			{
				return _reservedNames;
			}
			lock (ReservedLock)
			{
				if (_reservedNames != null)
				{
					return _reservedNames;
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (string value in NeptuneEvo.Fractions.Manager.FractionNames.Values)
				{
					if (!string.IsNullOrWhiteSpace(value))
					{
						hashSet.Add(value.Trim());
					}
				}
				string[] fractionNameAliases = FractionNameAliases;
				foreach (string item in fractionNameAliases)
				{
					hashSet.Add(item);
				}
				_reservedNames = hashSet;
				return _reservedNames;
			}
		}
	}

	public static bool TryValidate(string raw, out string normalized, [NotNullWhen(false)] out string? error)
	{
		normalized = Main.BlockSymbols(Main.RainbowExploit(raw ?? "") ?? "") ?? "";
		normalized = MultiWhitespace.Replace(normalized.Trim(), " ");
		if (normalized.Length < 4 || normalized.Length > 20)
		{
			error = $"Название семьи: от {4} до {20} символов.";
			return false;
		}
		if (!NamePattern.IsMatch(normalized))
		{
			error = "Название может состоять из букв (кириллица/латиница), цифр, пробелов и символов ( - _ . ).";
			return false;
		}
		string text = normalized.ToLower();
		if (Main.ServerNumber != 0 && (text.Equals("admins") || text.Equals("admin") || text.Equals("administrator") || text.Equals("administrators")))
		{
			error = "Название недоступно.";
			return false;
		}
		if (ReservedNames.Contains(normalized))
		{
			error = "Название недоступно.";
			return false;
		}
		if (HitsGlobalBlock(normalized))
		{
			error = LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews);
			return false;
		}
		error = null;
		return true;
	}

	public static bool HitsGlobalBlock(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		string testmsg = name.ToLower();
		return Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c));
	}

	public static bool IsNameTaken(string name, int excludeOrgId = -1)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		return Manager.EnumerateOrganizations().Any((OrganizationData p) => p.Status && p.Id != excludeOrgId && !string.IsNullOrEmpty(p.Name) && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
	}
}
