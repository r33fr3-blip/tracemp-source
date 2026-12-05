using System;

namespace NeptuneEvo.Players.Models;

public class AfkData
{
	public bool IsAfk;

	public DateTime Time = DateTime.Now;

	public int PayDayMinute;
}
