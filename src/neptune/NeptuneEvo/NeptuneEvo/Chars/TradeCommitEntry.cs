using System;
using System.Collections.Generic;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Chars;

public sealed class TradeCommitEntry
{
	public long SessionId;

	public int FirstUuid;

	public int SecondUuid;

	public DateTime StartedAtUtc;

	public List<TradeOfferUnlockRef> UnlockPlan = new List<TradeOfferUnlockRef>();

	public volatile bool WorkerAlive;

	public volatile bool PayloadReady;

	public bool Ok;

	public bool Replayed;

	public long MoneyPlayer;

	public long MoneyTarget;

	public List<(TradeOfferSlot offer, int destSlot)> MovedToTarget = new List<(TradeOfferSlot, int)>();

	public List<(TradeOfferSlot offer, int destSlot)> MovedToPlayer = new List<(TradeOfferSlot, int)>();

	public List<int> BpItemIdsFirst = new List<int>();

	public List<int> BpItemIdsSecond = new List<int>();

	public bool SideEffectsFirstApplied;

	public bool SideEffectsSecondApplied;

	public bool SideEffectsApplied;
}
