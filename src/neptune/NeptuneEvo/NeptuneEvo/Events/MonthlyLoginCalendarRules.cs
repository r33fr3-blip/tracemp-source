using System;
using System.Collections.Generic;
using System.Globalization;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Events;

internal static class MonthlyLoginCalendarRules
{
	internal sealed class Gate
	{
		public int Current;

		public int Target;

		public string Condition = "";

		public bool Met => Current >= Target;

		public double ProgressPercent
		{
			get
			{
				if (Target > 0)
				{
					return Math.Min(100.0, (double)Current / (double)Target * 100.0);
				}
				return 100.0;
			}
		}
	}

	internal const int ResetHour = 7;

	private static readonly (int Id, string Text, int Target)[] DailyPool = new (int, string, int)[8]
	{
		(8, "Совершите 5 покупок одежды", 5),
		(20, "Доставьте 15 посылок, работая почтальоном", 15),
		(22, "Добывайте руду на шахте: завершите 40 добыч", 40),
		(23, "Запустите 5 фейерверков", 5),
		(27, "Помойте транспорт на автомойке 3 раза", 3),
		(64, "Проедьте 30 меток, работая водителем автобуса", 30),
		(12, "Отремонтируйте транспорт гаечным ключом 3 раза", 3),
		(151, "Поймайте 25 рыб", 25)
	};

	internal static DateTime Today => ServerTime.NowMsk.AddHours(-7.0).Date;

	internal static string Color(DateTime date)
	{
		if (date.Month == 12 && date.Day == 31)
		{
			return "unique";
		}
		if (date.Day == DateTime.DaysInMonth(date.Year, date.Month))
		{
			return "red";
		}
		if (date.Day != 7 && date.Day != 14 && date.Day != 21 && date.Day != 28)
		{
			return "gray";
		}
		return "blue";
	}

	internal static Gate Evaluate(DateTime date, Func<DateTime, bool> isOpened)
	{
		date = date.Date;
		Gate gate = new Gate();
		DateTime dateTime;
		string arg;
		switch (Color(date))
		{
		case "blue":
			dateTime = date.AddDays(-6.0);
			gate.Target = 5;
			arg = "за предыдущие 6 дней";
			break;
		case "red":
			dateTime = new DateTime(date.Year, date.Month, 1);
			gate.Target = (int)Math.Ceiling((double)(DateTime.DaysInMonth(date.Year, date.Month) - 1) * 0.7);
			arg = "за предыдущие дни месяца (70%)";
			break;
		case "unique":
			dateTime = new DateTime(date.Year, 1, 1);
			gate.Target = (int)Math.Ceiling((double)(DateTime.IsLeapYear(date.Year) ? 366 : 365) * 0.65);
			arg = "за этот год (65%)";
			break;
		default:
			return gate;
		}
		DateTime dateTime2 = dateTime;
		while (dateTime2 < date)
		{
			if (isOpened(dateTime2))
			{
				gate.Current++;
			}
			dateTime2 = dateTime2.AddDays(1.0);
		}
		gate.Condition = $"Открыто наград: {gate.Current} / {gate.Target} {arg}";
		return gate;
	}

	internal static string DateOf(DateTime date)
	{
		return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	internal static bool TryMonth(string month, out DateTime date)
	{
		return DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
	}

	internal static bool CanView(string month, DateTime today)
	{
		DateTime dateTime = new DateTime(today.Year, today.Month, 1);
		if (TryMonth(month, out var date) && date >= dateTime.AddMonths(-11))
		{
			return date <= dateTime;
		}
		return false;
	}

	internal static List<ClientrewardslistMonthInitA0Requirement> CreateDaily(int uuid, DateTime today, int count = 3)
	{
		(int, string, int)[] array = ((int, string, int)[])DailyPool.Clone();
		Random random = new Random((uuid * 397) ^ (today.Year * 10000 + today.Month * 100 + today.Day));
		for (int num = array.Length - 1; num > 0; num--)
		{
			int num2 = random.Next(num + 1);
			ref(int, string, int) reference = ref array[num];
			ref(int, string, int) reference2 = ref array[num2];
			(int, string, int) tuple = array[num2];
			(int, string, int) tuple2 = array[num];
			reference = tuple;
			reference2 = tuple2;
		}
		List<ClientrewardslistMonthInitA0Requirement> list = new List<ClientrewardslistMonthInitA0Requirement>();
		for (int i = 0; i < Math.Max(1, Math.Min(array.Length, count)); i++)
		{
			list.Add(new ClientrewardslistMonthInitA0Requirement
			{
				id = array[i].Item1,
				text = array[i].Item2,
				target = array[i].Item3
			});
		}
		return list;
	}

	internal static bool IsActivity(int id)
	{
		if (id != 8 && id != 20 && id != 22 && id != 23 && id != 27 && id != 64)
		{
			return id == 12;
		}
		return true;
	}
}
