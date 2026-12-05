using System;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class TradePropertyData
{
	public ExtPlayer? Player { get; set; }

	public TradeStage Status { get; set; }

	public string? Number { get; set; }

	public DateTime Time { get; set; } = DateTime.MinValue;

	public TradePropertyData(ExtPlayer player, DateTime Time)
	{
		Player = player;
		this.Time = Time;
	}
}
