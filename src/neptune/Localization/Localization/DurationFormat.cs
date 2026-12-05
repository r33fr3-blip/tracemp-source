using System;
using System.Collections.Generic;

namespace Localization;

public static class DurationFormat
{
	private enum UnitKind
	{
		Day,
		Hour,
		Minute
	}

	public static string FromMinutes(int minutes, LangType lang = LangType.Ru)
	{
		if (minutes <= 0)
		{
			return Unit(0, UnitKind.Minute, lang);
		}
		int days = minutes / 1440;
		int hours = minutes % 1440 / 60;
		int mins = minutes % 60;
		List<string> parts = new List<string>(3);
		if (days > 0)
		{
			parts.Add(Unit(days, UnitKind.Day, lang));
		}
		if (hours > 0)
		{
			parts.Add(Unit(hours, UnitKind.Hour, lang));
		}
		if (mins > 0)
		{
			parts.Add(Unit(mins, UnitKind.Minute, lang));
		}
		if (parts.Count != 0)
		{
			return string.Join(" ", parts);
		}
		return Unit(0, UnitKind.Minute, lang);
	}

	public static string FromSeconds(int seconds, LangType lang = LangType.Ru)
	{
		if (seconds <= 0)
		{
			return FromMinutes(0, lang);
		}
		if (seconds < 60)
		{
			if (lang != LangType.En)
			{
				return "меньше минуты";
			}
			return "less than a minute";
		}
		return FromMinutes(seconds / 60, lang);
	}

	private static string Unit(int value, UnitKind kind, LangType lang)
	{
		if (lang == LangType.En)
		{
			return string.Format("{0} {1}", value, kind switch
			{
				UnitKind.Day => (value == 1) ? "day" : "days", 
				UnitKind.Hour => (value == 1) ? "hour" : "hours", 
				_ => (value == 1) ? "minute" : "minutes", 
			});
		}
		string form = kind switch
		{
			UnitKind.Day => RuPlural(value, "день", "дня", "дней"), 
			UnitKind.Hour => RuPlural(value, "час", "часа", "часов"), 
			_ => RuPlural(value, "минута", "минуты", "минут"), 
		};
		return $"{value} {form}";
	}

	private static string RuPlural(int n, string one, string few, string many)
	{
		n = Math.Abs(n) % 100;
		int n2 = n % 10;
		if (n > 10 && n < 20)
		{
			return many;
		}
		if (n2 > 1 && n2 < 5)
		{
			return few;
		}
		if (n2 == 1)
		{
			return one;
		}
		return many;
	}
}
