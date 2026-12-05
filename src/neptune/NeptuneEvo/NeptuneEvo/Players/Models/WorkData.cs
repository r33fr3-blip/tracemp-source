using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class WorkData
{
	public bool OnWork { get; set; }

	public bool BusOnStop { get; set; }

	public int Packages { get; set; }

	public int WorkWay { get; set; } = -1;

	public int WorkCheck { get; set; } = -1;

	public int WorkBuyUpgrade { get; set; }

	public bool OnDuty { get; set; }

	public string OnDutyName { get; set; } = string.Empty;

	public ExtPlayer? Player { get; set; }

	public int TimerCount { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public DateTime Time { get; set; } = DateTime.Now;

	public long PointsCount { get; set; }

	public DateTime LastClientTime { get; set; } = DateTime.Now;

	public DateTime? TacShaxtaStageStart { get; set; }

	public int EconomySession { get; set; }

	public int EconomyTick { get; set; }
}
