using System;

namespace NeptuneEvo.NewCasino;

public class BetData
{
	public long Bet;

	public int Spot;

	public Guid HoldId;

	public BetData(long bet, int spot, Guid holdId = default(Guid))
	{
		Bet = bet;
		Spot = spot;
		HoldId = holdId;
	}
}
