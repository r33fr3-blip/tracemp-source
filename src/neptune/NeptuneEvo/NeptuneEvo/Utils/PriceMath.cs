using System;
using System.Globalization;

namespace NeptuneEvo.Utils;

public static class PriceMath
{
	public static int SafeDoubleToInt32(double value)
	{
		if (double.IsNaN(value) || double.IsPositiveInfinity(value) || value >= 2147483647.0)
		{
			return int.MaxValue;
		}
		if (double.IsNegativeInfinity(value) || value <= -2147483648.0)
		{
			return int.MinValue;
		}
		return Convert.ToInt32(value);
	}

	public static long SafeDoubleToInt64(double value)
	{
		if (double.IsNaN(value) || double.IsPositiveInfinity(value) || value >= 9.223372036854776E+18)
		{
			return long.MaxValue;
		}
		if (double.IsNegativeInfinity(value) || value <= -9.223372036854776E+18)
		{
			return long.MinValue;
		}
		return Convert.ToInt64(value);
	}

	public static int SafeFloatToInt32(float value)
	{
		return SafeDoubleToInt32(value);
	}

	public static int FromRawComponentPrice(object componentPriceRaw)
	{
		if (componentPriceRaw == null)
		{
			return 0;
		}
		if (componentPriceRaw is int)
		{
			return (int)componentPriceRaw;
		}
		if (!(componentPriceRaw is long num))
		{
			if (!(componentPriceRaw is float value))
			{
				if (!(componentPriceRaw is double value2))
				{
					if (!(componentPriceRaw is decimal num2))
					{
						if (componentPriceRaw is string s)
						{
							if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
							{
								return result;
							}
							if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
							{
								if (result2 > int.MaxValue)
								{
									return int.MaxValue;
								}
								if (result2 < int.MinValue)
								{
									return int.MinValue;
								}
								return (int)result2;
							}
							return 0;
						}
						try
						{
							return Convert.ToInt32(componentPriceRaw, CultureInfo.InvariantCulture);
						}
						catch (FormatException)
						{
							return 0;
						}
						catch (InvalidCastException)
						{
							return 0;
						}
						catch (OverflowException)
						{
							try
							{
								long num3 = Convert.ToInt64(componentPriceRaw, CultureInfo.InvariantCulture);
								if (num3 > int.MaxValue)
								{
									return int.MaxValue;
								}
								if (num3 < int.MinValue)
								{
									return int.MinValue;
								}
								return (int)num3;
							}
							catch
							{
								return 0;
							}
						}
					}
					if (num2 > 2147483647m)
					{
						return int.MaxValue;
					}
					if (num2 < -2147483648m)
					{
						return int.MinValue;
					}
					return (int)num2;
				}
				return SafeDoubleToInt32(value2);
			}
			return SafeFloatToInt32(value);
		}
		if (num > int.MaxValue)
		{
			return int.MaxValue;
		}
		if (num < int.MinValue)
		{
			return int.MinValue;
		}
		return (int)num;
	}

	public static int ScaleByBusinessFinalPrice(object catalogPriceRaw, long businessFinalPrice)
	{
		if (businessFinalPrice <= 0)
		{
			return 0;
		}
		int num = FromRawComponentPrice(catalogPriceRaw);
		if (num <= 0)
		{
			return 0;
		}
		return SafeDoubleToInt32((double)num / 100.0 * (double)businessFinalPrice);
	}

	public static int ScaleByBusinessFinalPrice(int catalogPrice, long businessFinalPrice)
	{
		if (catalogPrice <= 0 || businessFinalPrice <= 0)
		{
			return 0;
		}
		return SafeDoubleToInt32((double)catalogPrice / 100.0 * (double)businessFinalPrice);
	}

	public static int SafeMultiply(int a, int b)
	{
		long num = (long)a * (long)b;
		if (num > int.MaxValue)
		{
			return int.MaxValue;
		}
		if (num < int.MinValue)
		{
			return int.MinValue;
		}
		return (int)num;
	}
}
