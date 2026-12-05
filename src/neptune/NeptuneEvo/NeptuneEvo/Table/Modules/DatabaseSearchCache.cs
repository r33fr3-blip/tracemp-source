using System.Collections.Concurrent;
using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Table.Modules;

public static class DatabaseSearchCache
{
	private static readonly ConcurrentDictionary<string, List<object>> Cache = new ConcurrentDictionary<string, List<object>>();

	private static string Key(ExtPlayer player, string? tab = null)
	{
		return $"{player.Value}:{(tab ?? string.Empty).Trim().ToLowerInvariant()}";
	}

	public static List<object> GetRows(ExtPlayer player, string? tab = null)
	{
		if (!Cache.TryGetValue(Key(player, tab), out List<object> value))
		{
			return new List<object>();
		}
		return value;
	}

	public static void SetRows(ExtPlayer player, List<object> rows, string? tab = null)
	{
		Cache[Key(player, tab)] = rows;
	}

	public static void Clear(ExtPlayer player, string? tab = null)
	{
		Cache.TryRemove(Key(player, tab), out List<object> _);
	}
}
