using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Accounts;

public static class AccountJsonCodec
{
	private static readonly List<string> DefaultNorefPromo = new List<string> { "noref" };

	private static bool IsEmptyWire(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return true;
		}
		string text = json.Trim();
		if (!text.Equals("null", StringComparison.OrdinalIgnoreCase) && !text.Equals("undefined", StringComparison.OrdinalIgnoreCase) && !(text == "{}"))
		{
			return text == "[]";
		}
		return true;
	}

	public static string? NullIfEmpty(string? value)
	{
		if (!string.IsNullOrWhiteSpace(value))
		{
			return value.Trim();
		}
		return null;
	}

	public static string CoalesceEmpty(string? value)
	{
		return value ?? "";
	}

	public static bool IsNorefOnly(IList<string>? list)
	{
		if (list == null || list.Count == 0)
		{
			return true;
		}
		if (list.Count != 1)
		{
			return false;
		}
		return string.Equals(list[0]?.Trim(), "noref", StringComparison.OrdinalIgnoreCase);
	}

	public static string? SerializeStringList(IList<string>? list)
	{
		if (IsNorefOnly(list))
		{
			return null;
		}
		return JsonConvert.SerializeObject(list);
	}

	public static List<string> DeserializeStringList(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new List<string>(DefaultNorefPromo);
		}
		try
		{
			List<string> list = JsonConvert.DeserializeObject<List<string>>(json ?? "");
			if (list == null || list.Count == 0 || IsNorefOnly(list))
			{
				return new List<string>(DefaultNorefPromo);
			}
			return list;
		}
		catch
		{
			return new List<string>(DefaultNorefPromo);
		}
	}

	public static string? SerializeIntList(IList<int>? list)
	{
		if (list == null || list.Count == 0)
		{
			return null;
		}
		return JsonConvert.SerializeObject(list);
	}

	public static List<int> DeserializeIntList(string? json)
	{
		if (IsEmptyWire(json))
		{
			return new List<int>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<int>>(json ?? "") ?? new List<int>();
		}
		catch
		{
			return new List<int>();
		}
	}
}
