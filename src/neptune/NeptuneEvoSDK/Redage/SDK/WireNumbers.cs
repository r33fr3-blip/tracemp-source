using System;
using System.Globalization;

namespace Redage.SDK;

public static class WireNumbers
{
	public static bool IsFinite(double value)
	{
		if (!double.IsNaN(value))
		{
			return !double.IsInfinity(value);
		}
		return false;
	}

	public static bool TryDouble(object input, out double value)
	{
		value = 0.0;
		if (input is double num)
		{
			value = num;
		}
		else if (input is float num2)
		{
			value = num2;
		}
		else if (input is int num3)
		{
			value = num3;
		}
		else if (input is long num4)
		{
			value = num4;
		}
		else if (input is short num5)
		{
			value = num5;
		}
		else if (input is byte b)
		{
			value = (int)b;
		}
		else if (input is uint num6)
		{
			value = num6;
		}
		else
		{
			if (!(input is string s))
			{
				return false;
			}
			if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
			{
				return false;
			}
		}
		return IsFinite(value);
	}

	public static bool TryFloat(object input, out float value)
	{
		value = 0f;
		if (!TryDouble(input, out var value2) || value2 < -3.4028234663852886E+38 || value2 > 3.4028234663852886E+38)
		{
			return false;
		}
		value = (float)value2;
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}

	public static bool TryInt(object input, out int value)
	{
		value = 0;
		if (input is string s)
		{
			return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
		}
		if (!TryDouble(input, out var value2) || Math.Floor(value2) != value2 || value2 < -2147483648.0 || value2 > 2147483647.0)
		{
			return false;
		}
		value = (int)value2;
		return true;
	}

	public static bool TryLong(object input, out long value)
	{
		value = 0L;
		if (input is long num)
		{
			value = num;
			return true;
		}
		if (input is string s)
		{
			return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
		}
		if (!TryDouble(input, out var value2) || Math.Floor(value2) != value2 || value2 < -9.223372036854776E+18 || value2 >= 9.223372036854776E+18)
		{
			return false;
		}
		value = (long)value2;
		return true;
	}
}
