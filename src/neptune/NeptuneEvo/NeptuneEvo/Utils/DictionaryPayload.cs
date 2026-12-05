using System.Collections.Generic;

namespace NeptuneEvo.Utils;

public static class DictionaryPayload
{
	public static string GetString(IReadOnlyDictionary<string, object> data, string key, string defaultValue = "")
	{
		if (data == null || !data.TryGetValue(key, out object value) || value == null)
		{
			return defaultValue;
		}
		return value.ToString() ?? defaultValue;
	}

	public static string GetString(IReadOnlyDictionary<string, string> data, string key, string defaultValue = "")
	{
		if (data == null || !data.TryGetValue(key, out string value) || value == null)
		{
			return defaultValue;
		}
		return value;
	}

	public static string GetStringTrimmed(IReadOnlyDictionary<string, object> data, string key, string defaultValue = "")
	{
		string text = GetString(data, key, defaultValue);
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim();
		}
		return defaultValue;
	}

	public static string GetStringTrimmed(IReadOnlyDictionary<string, string> data, string key, string defaultValue = "")
	{
		string text = GetString(data, key, defaultValue);
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim();
		}
		return defaultValue;
	}

	public static long GetInt64(IReadOnlyDictionary<string, object> data, string key, long defaultValue = 0L)
	{
		if (data == null || !data.TryGetValue(key, out object value) || value == null)
		{
			return defaultValue;
		}
		object obj = value;
		if (obj is long)
		{
			return (long)obj;
		}
		if (!(obj is int num))
		{
			if (!(obj is byte b))
			{
				if (!(obj is short num2))
				{
					if (!(obj is double num3))
					{
						if (obj is float num4 && num4 >= -9.223372E+18f && num4 <= 9.223372E+18f)
						{
							return (long)num4;
						}
					}
					else if (num3 >= -9.223372036854776E+18 && num3 <= 9.223372036854776E+18)
					{
						return (long)num3;
					}
					if (!long.TryParse(value.ToString(), out var result))
					{
						return defaultValue;
					}
					return result;
				}
				return num2;
			}
			return b;
		}
		return num;
	}

	public static int GetInt32(IReadOnlyDictionary<string, object> data, string key, int defaultValue = 0)
	{
		long @int = GetInt64(data, key, defaultValue);
		if (@int > int.MaxValue)
		{
			return int.MaxValue;
		}
		if (@int < int.MinValue)
		{
			return int.MinValue;
		}
		return (int)@int;
	}
}
