using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Chars;

public static class TradeCommitRuntime
{
	public static readonly TimeSpan WatchdogTtl = TimeSpan.FromSeconds(90.0);

	public static readonly TimeSpan GraceTtl = TimeSpan.FromSeconds(90.0);

	public static readonly TimeSpan ForceSettleAge = WatchdogTtl + GraceTtl;

	private static readonly ConcurrentDictionary<long, TradeCommitEntry> Active = new ConcurrentDictionary<long, TradeCommitEntry>();

	public static bool TryRegister(TradeCommitEntry entry)
	{
		if (entry == null || entry.SessionId <= 0)
		{
			return false;
		}
		entry.StartedAtUtc = DateTime.UtcNow;
		entry.WorkerAlive = true;
		entry.PayloadReady = false;
		return Active.TryAdd(entry.SessionId, entry);
	}

	public static bool TryGet(long sessionId, out TradeCommitEntry entry)
	{
		return Active.TryGetValue(sessionId, out entry);
	}

	public static bool TryRemove(long sessionId, out TradeCommitEntry entry)
	{
		return TryClaimFinish(sessionId, out entry);
	}

	public static bool TryClaimFinish(long sessionId, out TradeCommitEntry entry)
	{
		return Active.TryRemove(sessionId, out entry);
	}

	public static bool TryPublishSettlement(long sessionId, bool ok, bool replayed, long moneyPlayer, long moneyTarget, List<(TradeOfferSlot offer, int destSlot)>? movedToTarget, List<(TradeOfferSlot offer, int destSlot)>? movedToPlayer)
	{
		if (!Active.TryGetValue(sessionId, out TradeCommitEntry value))
		{
			return false;
		}
		value.Ok = ok;
		value.Replayed = replayed;
		value.MoneyPlayer = moneyPlayer;
		value.MoneyTarget = moneyTarget;
		value.MovedToTarget = movedToTarget ?? new List<(TradeOfferSlot, int)>();
		value.MovedToPlayer = movedToPlayer ?? new List<(TradeOfferSlot, int)>();
		value.BpItemIdsFirst = value.MovedToTarget.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId).ToList();
		value.BpItemIdsSecond = value.MovedToPlayer.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId).ToList();
		value.PayloadReady = true;
		return true;
	}

	public static void MarkWorkerDone(long sessionId)
	{
		if (Active.TryGetValue(sessionId, out TradeCommitEntry value))
		{
			value.WorkerAlive = false;
		}
	}

	public static List<TradeCommitEntry> SnapshotDueForWatchdog(TimeSpan ttl)
	{
		DateTime cutoff = DateTime.UtcNow - ttl;
		return Active.Values.Where((TradeCommitEntry e) => e.StartedAtUtc <= cutoff).ToList();
	}

	public static List<TradeCommitEntry> SnapshotDueSoft()
	{
		return SnapshotDueForWatchdog(WatchdogTtl);
	}

	public static List<TradeCommitEntry> SnapshotDueForce()
	{
		return SnapshotDueForWatchdog(ForceSettleAge);
	}

	public static List<TradeOfferUnlockRef> BuildUnlockPlan(int ownerUuid, ItemsTrade trade)
	{
		List<TradeOfferUnlockRef> list = new List<TradeOfferUnlockRef>();
		if (trade == null || ownerUuid <= 0)
		{
			return list;
		}
		for (int i = 0; i < 8; i++)
		{
			TradeOfferSlot offer = trade.GetOffer(i);
			if (offer != null)
			{
				list.Add(new TradeOfferUnlockRef
				{
					OwnerUuid = ownerUuid,
					SourceLocation = offer.SourceLocation,
					SourceSlot = offer.SourceSlot,
					SqlId = offer.SqlId
				});
			}
		}
		return list;
	}
}
