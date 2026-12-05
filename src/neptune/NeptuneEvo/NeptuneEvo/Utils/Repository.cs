using System;
using System.Data;
using Newtonsoft.Json;

namespace NeptuneEvo.Utils;

public static class Repository
{
	public static T? Clone<T>(this T obj)
	{
		return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(obj));
	}

	public static int SafeConvertToInt32(DataRow row, string columnName, int defaultValue = 0)
	{
		if (row == null || row.IsNull(columnName))
		{
			return defaultValue;
		}
		try
		{
			object obj = row[columnName];
			if (obj == DBNull.Value)
			{
				return defaultValue;
			}
			if (obj is int result)
			{
				return result;
			}
			if (obj is long num && num >= int.MinValue && num <= int.MaxValue)
			{
				return (int)num;
			}
			if (obj is string s && int.TryParse(s, out var result2))
			{
				return result2;
			}
			return Convert.ToInt32(obj);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static long SafeConvertToInt64(DataRow row, string columnName, long defaultValue = 0L)
	{
		if (row == null || row.IsNull(columnName))
		{
			return defaultValue;
		}
		try
		{
			object obj = row[columnName];
			if (obj == DBNull.Value)
			{
				return defaultValue;
			}
			if (obj is long result)
			{
				return result;
			}
			if (obj is int num)
			{
				return num;
			}
			if (obj is string s && long.TryParse(s, out var result2))
			{
				return result2;
			}
			return Convert.ToInt64(obj);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static bool SafeConvertToBoolean(DataRow row, string columnName, bool defaultValue = false)
	{
		if (row == null || row.IsNull(columnName))
		{
			return defaultValue;
		}
		try
		{
			object obj = row[columnName];
			if (obj == DBNull.Value)
			{
				return defaultValue;
			}
			return SafeConvertToBoolean(obj, defaultValue);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static bool SafeConvertToBoolean(object? value, bool defaultValue = false)
	{
		if (value == null || value == DBNull.Value)
		{
			return defaultValue;
		}
		if (value is bool)
		{
			return (bool)value;
		}
		if (value is byte b)
		{
			return b != 0;
		}
		if (value is sbyte b2)
		{
			return b2 != 0;
		}
		if (value is short num)
		{
			return num != 0;
		}
		if (value is ushort num2)
		{
			return num2 != 0;
		}
		if (value is int num3)
		{
			return num3 != 0;
		}
		if (value is uint num4)
		{
			return num4 != 0;
		}
		if (value is long num5)
		{
			return num5 != 0;
		}
		if (value is ulong num6)
		{
			return num6 != 0;
		}
		if (value is string text)
		{
			if (bool.TryParse(text, out var result))
			{
				return result;
			}
			if (text == "0")
			{
				return false;
			}
			if (text == "1")
			{
				return true;
			}
			return defaultValue;
		}
		try
		{
			return Convert.ToBoolean(value);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static byte SafeConvertToByte(DataRow row, string columnName, byte defaultValue = 0)
	{
		if (row == null || row.IsNull(columnName))
		{
			return defaultValue;
		}
		try
		{
			object obj = row[columnName];
			if (obj == DBNull.Value)
			{
				return defaultValue;
			}
			if (obj is byte result)
			{
				return result;
			}
			if (obj is int num && num >= 0 && num <= 255)
			{
				return (byte)num;
			}
			if (obj is string s && byte.TryParse(s, out var result2))
			{
				return result2;
			}
			return Convert.ToByte(obj);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static DateTime SafeConvertToDateTime(DataRow row, string columnName, DateTime defaultValue = default(DateTime))
	{
		if (defaultValue == default(DateTime))
		{
			defaultValue = DateTime.MinValue;
		}
		if (row == null || row.IsNull(columnName))
		{
			return defaultValue;
		}
		try
		{
			object obj = row[columnName];
			if (obj == DBNull.Value)
			{
				return defaultValue;
			}
			if (obj is DateTime result)
			{
				return result;
			}
			if (obj is string s && DateTime.TryParse(s, out var result2))
			{
				return result2;
			}
			return Convert.ToDateTime(obj);
		}
		catch
		{
			return defaultValue;
		}
	}

	public static bool SafeParseInt(string value, out int result, int defaultValue = 0)
	{
		result = defaultValue;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		return int.TryParse(value, out result);
	}

	public static int SafeParseInt(string value, int defaultValue = 0)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return defaultValue;
		}
		if (int.TryParse(value, out var result))
		{
			return result;
		}
		return defaultValue;
	}

	public static bool SafeParseDouble(string value, out double result, double defaultValue = 0.0)
	{
		result = defaultValue;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		return double.TryParse(value, out result);
	}

	public static double SafeParseDouble(string value, double defaultValue = 0.0)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return defaultValue;
		}
		if (double.TryParse(value, out var result))
		{
			return result;
		}
		return defaultValue;
	}

	public static bool SafeParseFloat(string value, out float result, float defaultValue = 0f)
	{
		result = defaultValue;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		return float.TryParse(value, out result);
	}

	public static float SafeParseFloat(string value, float defaultValue = 0f)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return defaultValue;
		}
		if (float.TryParse(value, out var result))
		{
			return result;
		}
		return defaultValue;
	}

	public static bool SafeParseLong(string value, out long result, long defaultValue = 0L)
	{
		result = defaultValue;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		return long.TryParse(value, out result);
	}

	public static long SafeParseLong(string value, long defaultValue = 0L)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return defaultValue;
		}
		if (long.TryParse(value, out var result))
		{
			return result;
		}
		return defaultValue;
	}

	public static T? SafeConvert<T>(object? value, T? defaultValue = default(T?))
	{
		if (value == null)
		{
			return defaultValue;
		}
		if (value is T)
		{
			return (T)value;
		}
		try
		{
			if (typeof(T) == typeof(int))
			{
				if (value is int num)
				{
					return (T)(object)num;
				}
				if (value is long num2 && num2 >= int.MinValue && num2 <= int.MaxValue)
				{
					return (T)(object)(int)num2;
				}
				if (value is double num3 && num3 >= -2147483648.0 && num3 <= 2147483647.0)
				{
					return (T)(object)(int)num3;
				}
				if (value is float num4 && num4 >= -2.1474836E+09f && num4 <= 2.1474836E+09f)
				{
					return (T)(object)(int)num4;
				}
				if (value is byte b)
				{
					return (T)(object)(int)b;
				}
				if (value is short num5)
				{
					return (T)(object)(int)num5;
				}
				if (value is uint num6 && num6 <= int.MaxValue)
				{
					return (T)(object)(int)num6;
				}
				if (value is string s && int.TryParse(s, out var result))
				{
					return (T)(object)result;
				}
			}
			else if (typeof(T) == typeof(bool))
			{
				if (value is bool flag)
				{
					return (T)(object)flag;
				}
				if (value is int num7)
				{
					return (T)(object)(num7 != 0);
				}
				if (value is string value2 && bool.TryParse(value2, out var result2))
				{
					return (T)(object)result2;
				}
			}
			else if (typeof(T) == typeof(long))
			{
				if (value is long num8)
				{
					return (T)(object)num8;
				}
				if (value is int num9)
				{
					return (T)(object)(long)num9;
				}
				if (value is double num10 && num10 >= -9.223372036854776E+18 && num10 <= 9.223372036854776E+18)
				{
					return (T)(object)(long)num10;
				}
				if (value is float num11 && num11 >= -9.223372E+18f && num11 <= 9.223372E+18f)
				{
					return (T)(object)(long)num11;
				}
				if (value is uint num12)
				{
					return (T)(object)(long)num12;
				}
				if (value is ulong num13 && num13 <= long.MaxValue)
				{
					return (T)(object)(long)num13;
				}
				if (value is string s2 && long.TryParse(s2, out var result3))
				{
					return (T)(object)result3;
				}
			}
			else if (typeof(T) == typeof(double))
			{
				if (value is double num14)
				{
					return (T)(object)num14;
				}
				if (value is int num15)
				{
					return (T)(object)(double)num15;
				}
				if (value is long num16)
				{
					return (T)(object)(double)num16;
				}
				if (value is float num17)
				{
					return (T)(object)(double)num17;
				}
				if (value is string s3 && double.TryParse(s3, out var result4))
				{
					return (T)(object)result4;
				}
			}
			else if (typeof(T) == typeof(float))
			{
				if (value is float num18)
				{
					return (T)(object)num18;
				}
				if (value is int num19)
				{
					return (T)(object)(float)num19;
				}
				if (value is long num20)
				{
					return (T)(object)(float)num20;
				}
				if (value is double num21 && num21 >= -3.4028234663852886E+38 && num21 <= 3.4028234663852886E+38)
				{
					return (T)(object)(float)num21;
				}
				if (value is string s4 && float.TryParse(s4, out var result5))
				{
					return (T)(object)result5;
				}
			}
			else
			{
				if (typeof(T) == typeof(string))
				{
					if (value is string text)
					{
						return (T)(object)text;
					}
					return (T)(object)value.ToString();
				}
				if (typeof(T) == typeof(byte))
				{
					if (value is byte b2)
					{
						return (T)(object)b2;
					}
					if (value is int num22 && num22 >= 0 && num22 <= 255)
					{
						return (T)(object)(byte)num22;
					}
					if (value is long num23 && num23 >= 0 && num23 <= 255)
					{
						return (T)(object)(byte)num23;
					}
					if (value is string s5 && byte.TryParse(s5, out var result6))
					{
						return (T)(object)result6;
					}
				}
				else if (typeof(T) == typeof(short))
				{
					if (value is short num24)
					{
						return (T)(object)num24;
					}
					if (value is int num25 && num25 >= -32768 && num25 <= 32767)
					{
						return (T)(object)(short)num25;
					}
					if (value is long num26 && num26 >= -32768 && num26 <= 32767)
					{
						return (T)(object)(short)num26;
					}
					if (value is string s6 && short.TryParse(s6, out var result7))
					{
						return (T)(object)result7;
					}
				}
				else if (typeof(T) == typeof(uint))
				{
					if (value is uint num27)
					{
						return (T)(object)num27;
					}
					if (value is int num28 && num28 >= 0)
					{
						return (T)(object)(uint)num28;
					}
					if (value is long num29 && num29 >= 0 && num29 <= uint.MaxValue)
					{
						return (T)(object)(uint)num29;
					}
					if (value is string s7 && uint.TryParse(s7, out var result8))
					{
						return (T)(object)result8;
					}
				}
				else if (typeof(T) == typeof(ulong))
				{
					if (value is ulong num30)
					{
						return (T)(object)num30;
					}
					if (value is int num31 && num31 >= 0)
					{
						return (T)(object)(ulong)num31;
					}
					if (value is long num32 && num32 >= 0)
					{
						return (T)(object)(ulong)num32;
					}
					if (value is string s8 && ulong.TryParse(s8, out var result9))
					{
						return (T)(object)result9;
					}
				}
				else if (typeof(T) == typeof(decimal))
				{
					if (value is decimal num33)
					{
						return (T)(object)num33;
					}
					if (value is int num34)
					{
						return (T)(object)(decimal)num34;
					}
					if (value is long num35)
					{
						return (T)(object)(decimal)num35;
					}
					if (value is double num36)
					{
						return (T)(object)(decimal)num36;
					}
					if (value is float num37)
					{
						return (T)(object)(decimal)num37;
					}
					if (value is string s9 && decimal.TryParse(s9, out var result10))
					{
						return (T)(object)result10;
					}
				}
			}
			return defaultValue;
		}
		catch
		{
			return defaultValue;
		}
	}

	public static bool TryDeserializeJson<T>(string json, out T? value, T? defaultValue, out Exception? caught)
	{
		value = defaultValue;
		caught = null;
		try
		{
			T val = JsonConvert.DeserializeObject<T>(json);
			if (val == null)
			{
				return false;
			}
			value = val;
			return true;
		}
		catch (Exception ex)
		{
			caught = ex;
			return false;
		}
	}
}
