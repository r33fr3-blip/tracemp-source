using System;

namespace NeptuneEvo.Character.Models;

public class WantedLevel
{
	public const int MinLevel = 0;

	public const int MaxLevel = 5;

	public int Level { get; set; }

	public string? WhoGive { get; set; }

	public DateTime Date { get; set; }

	public string? Reason { get; set; }

	public static bool IsValidLevel(int level)
	{
		if (level >= 0)
		{
			return level <= 5;
		}
		return false;
	}

	public WantedLevel(int level, string whoGive, DateTime date, string reason)
	{
		Level = level;
		WhoGive = whoGive;
		Date = date;
		Reason = reason;
	}
}
