using System;
using System.Collections.Generic;

namespace NeptuneEvo.NewCasino;

public class BlackjackPlayerInfo
{
	public int Index;

	public int SlotId;

	public List<string> Hand = new List<string>();

	public List<string> SplitHand = new List<string>();

	public bool Join;

	public long Rate;

	public long InitialRate;

	public string? Move;

	public bool Doubled;

	public bool Settled;

	public Guid HoldId;

	public Guid ExtraHoldId;

	public bool ExtraHoldPending;

	public long RoundId;

	public BlackjackPlayerInfo(int TableId, int SlotId)
	{
		Index = TableId;
		this.SlotId = SlotId;
	}
}
