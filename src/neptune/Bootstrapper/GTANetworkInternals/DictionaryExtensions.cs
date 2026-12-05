using System.Collections.Generic;

namespace GTANetworkInternals;

internal static class DictionaryExtensions
{
	internal static void Set<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key, TValue value)
	{
		dict[key] = value;
	}

	internal static TValue Get<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key)
	{
		TValue value = default;
		dict.TryGetValue(key, out value);
		return value;
	}

	internal static int Get(this IDictionary<int, int> dict, int key)
	{
		int value = -1;
		dict.TryGetValue(key, out value);
		return value;
	}
}
