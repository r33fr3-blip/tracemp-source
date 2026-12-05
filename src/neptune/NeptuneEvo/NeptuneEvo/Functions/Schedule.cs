using System;
using System.Collections.Concurrent;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Functions;

public static class Schedule
{
	private static readonly ConcurrentDictionary<string, DateTime> LastFired = new ConcurrentDictionary<string, DateTime>();

	public static bool Due(string key, DateTime planned, int graceMinutes = 5)
	{
		return Due(key, planned, ServerTime.NowMsk, graceMinutes);
	}

	public static bool Due(string key, DateTime planned, DateTime now, int graceMinutes = 5)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		if (now < planned)
		{
			return false;
		}
		if ((now - planned).TotalMinutes > (double)graceMinutes)
		{
			return false;
		}
		if (LastFired.TryGetValue(key, out var value) && value == planned)
		{
			return false;
		}
		LastFired[key] = planned;
		return true;
	}

	public static bool DueDaily(string key, int hour, int minute, int graceMinutes = 5)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime planned = new DateTime(nowMsk.Year, nowMsk.Month, nowMsk.Day, hour, minute, 0);
		return Due(key, planned, nowMsk, graceMinutes);
	}

	public static bool DueHourly(string key, int minute, int graceMinutes = 5)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime dateTime = new DateTime(nowMsk.Year, nowMsk.Month, nowMsk.Day, nowMsk.Hour, minute, 0);
		if (nowMsk < dateTime)
		{
			dateTime = dateTime.AddHours(-1.0);
		}
		return Due(key, dateTime, nowMsk, graceMinutes);
	}

	public static void Remember(string key, DateTime planned)
	{
		if (!string.IsNullOrEmpty(key))
		{
			LastFired[key] = planned;
		}
	}
}
