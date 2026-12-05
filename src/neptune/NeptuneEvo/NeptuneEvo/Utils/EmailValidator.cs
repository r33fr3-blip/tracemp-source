using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Localization;

namespace NeptuneEvo.Utils;

public static class EmailValidator
{
	public const int MaxLength = 254;

	private static readonly HashSet<string> ValidDomains = new HashSet<string>(StringComparer.Ordinal)
	{
		"gmail.com", "outlook.com", "icloud.com", "yahoo.com", "mail.com", "mail.ru", "yandex.ru", "ya.ru", "yandex.com", "bk.ru",
		"inbox.ru", "list.ru", "rambler.ru", "internet.ru", "vk.com", "inbox.lv", "ukr.net", "wp.pl", "inbox.eu", "trace-rp.ru"
	};

	private static readonly Dictionary<string, string> DomainAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["googlemail.com"] = "gmail.com",
		["yandex.com"] = "yandex.ru",
		["yandex.kz"] = "yandex.ru",
		["yandex.ua"] = "yandex.ru",
		["ya.ru"] = "yandex.ru"
	};

	private static readonly HashSet<string> DotIgnoreDomains = new HashSet<string>(StringComparer.Ordinal) { "gmail.com" };

	private static readonly Regex LocalPartRegex = new Regex("^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+$", RegexOptions.Compiled);

	private static readonly Regex DomainPartRegex = new Regex("^[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$", RegexOptions.Compiled);

	public static EmailValidationCode Validate(string email)
	{
		string canonical;
		return Validate(email, out canonical);
	}

	public static EmailValidationCode Validate(string email, out string canonical)
	{
		canonical = "";
		if (string.IsNullOrWhiteSpace(email))
		{
			return EmailValidationCode.InvalidFormat;
		}
		string text = email.Trim().ToLowerInvariant();
		if (text.Length > 254)
		{
			return EmailValidationCode.InvalidFormat;
		}
		int num = text.IndexOf('@');
		if (num <= 0 || num != text.LastIndexOf('@'))
		{
			return EmailValidationCode.InvalidFormat;
		}
		string name = text.Substring(0, num);
		string text2 = text.Substring(num + 1);
		if (!IsFormatValid(name, text2))
		{
			return EmailValidationCode.InvalidFormat;
		}
		if (!DomainAliases.TryGetValue(text2, out string value))
		{
			value = text2;
		}
		if (!ValidDomains.Contains(value))
		{
			return EmailValidationCode.DomainNotAllowed;
		}
		string text3 = NormalizeLocal(name, value) + "@" + value;
		if (text3.Length > 254)
		{
			return EmailValidationCode.InvalidFormat;
		}
		canonical = text3;
		if (!string.Equals(text, text3, StringComparison.Ordinal))
		{
			return EmailValidationCode.MustMatchCanonical;
		}
		return EmailValidationCode.Valid;
	}

	private static bool IsFormatValid(string name, string domain)
	{
		if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(domain))
		{
			return false;
		}
		if (name.Length > 64)
		{
			return false;
		}
		if (domain.Length > 255)
		{
			return false;
		}
		if (!LocalPartRegex.IsMatch(name))
		{
			return false;
		}
		if (!DomainPartRegex.IsMatch(domain))
		{
			return false;
		}
		if (domain.StartsWith(".", StringComparison.Ordinal) || domain.EndsWith(".", StringComparison.Ordinal))
		{
			return false;
		}
		if (domain.IndexOf("..", StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		return true;
	}

	private static string NormalizeLocal(string name, string canonicalDomain)
	{
		int num = name.IndexOf('+');
		string text = ((num >= 0) ? name.Substring(0, num) : name);
		if (DotIgnoreDomains.Contains(canonicalDomain))
		{
			text = text.Replace(".", string.Empty);
		}
		return text;
	}

	public static bool IsValid(string email)
	{
		return Validate(email) == EmailValidationCode.Valid;
	}

	public static string FormatMustMatchCanonicalMessage(string? canonical)
	{
		return LangFunc.GetText(DataName.EmailMustMatchCanonical, canonical ?? string.Empty);
	}
}
