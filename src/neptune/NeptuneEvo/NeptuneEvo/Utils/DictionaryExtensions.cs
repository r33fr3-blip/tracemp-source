using System.Collections.Generic;

namespace NeptuneEvo.Utils;

public static class DictionaryExtensions
{
	public static bool TryRemove<TKey, TValue>(this Dictionary<TKey, TValue> dict, TKey key, out TValue value) where TKey : notnull
	{
		if (dict.TryGetValue(key, out value))
		{
			dict.Remove(key);
			return true;
		}
		value = default;
		return false;
	}
}
