using System;
using System.Collections.Generic;

namespace NeptuneEvo.Character.Models;

public class TimeInfo
{
	public ulong TotalTime { get; set; }

	public Dictionary<long, bool> PayDayProgressHours { get; set; } = new Dictionary<long, bool>();

	public Dictionary<string, bool> SmsBattlePassOperations { get; set; } = new Dictionary<string, bool>();

	public long SmsBattlePassWipeVersion { get; set; }

	public DateTime StylingUntilUtc { get; set; }

	public DateTime IdentityCreamUntilUtc { get; set; }

	public DateTime GovernorAppreciationUntilUtc { get; set; }

	public long LuckyPennySpinsGranted { get; set; }

	public DateTime SignoraPicUntilUtc { get; set; }

	public DateTime AirHornNextUseUtc { get; set; }

	public int SelfReviveCount { get; set; }

	public bool SignoraPicAwarded { get; set; }

	public int Day { get; set; }

	public int TodayTime { get; set; }

	public int Month { get; set; }

	public int MonthTime { get; set; }

	public int Year { get; set; }

	public ulong YearTime { get; set; }

	public int Week { get; set; }

	public int WeekTime { get; set; }

	public int TodayActiveMinutes { get; set; }

	public int FiveHourProgressMinutes { get; set; }
}
