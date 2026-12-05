using System;
using System.Collections.Generic;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinFractionSlug
{
	private static readonly Dictionary<int, string> FractionIdToSlug = new Dictionary<int, string>
	{
		{ 1, "families" },
		{ 2, "ballas" },
		{ 3, "vagos" },
		{ 4, "marabunta" },
		{ 5, "bloods" },
		{ 10, "lcn" },
		{ 11, "russian" },
		{ 12, "yakuza" },
		{ 13, "armenian" },
		{ 6, "cityhall" },
		{ 7, "lspd" },
		{ 8, "ems" },
		{ 9, "fib" },
		{ 14, "army" },
		{ 15, "news" },
		{ 18, "sheriff" }
	};

	private static readonly Dictionary<string, string> SerialTagToVestSlug = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "LSPD", "lspd" },
		{ "LSSD", "sheriff" },
		{ "FIB", "fib" },
		{ "SANG", "army" },
		{ "GOV", "cityhall" },
		{ "EMS", "ems" },
		{ "WN", "news" }
	};

	public static string? TryGetSlug(int fractionId)
	{
		if (!FractionIdToSlug.TryGetValue(fractionId, out string value))
		{
			return null;
		}
		return value;
	}

	public static bool TryGetVestSlugFromSerialTag(string serialTag, out string? slug)
	{
		slug = null;
		if (string.IsNullOrWhiteSpace(serialTag))
		{
			return false;
		}
		return SerialTagToVestSlug.TryGetValue(serialTag.Trim(), out slug);
	}
}
