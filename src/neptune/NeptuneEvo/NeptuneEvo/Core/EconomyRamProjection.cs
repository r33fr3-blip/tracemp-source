using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Core;

public static class EconomyRamProjection
{
	private static long _nextSessionId = 1L;

	private static readonly ConcurrentDictionary<int, long> LiveSessions = new ConcurrentDictionary<int, long>();

	public static long BeginSession(int uuid, long accountSessionId = 0L)
	{
		if (uuid <= 0)
		{
			return 0L;
		}
		EconomyWriteCoordinator.AssertHeld(EconomyWriteCoordinator.Character(uuid));
		long num = Interlocked.Increment(ref _nextSessionId);
		if (!DurableDisconnectSave.TryReserveSession(uuid, num, accountSessionId))
		{
			throw new InvalidOperationException("Persistence is overloaded; new character sessions are temporarily unavailable");
		}
		LiveSessions[uuid] = num;
		return num;
	}

	public static void EndSession(int uuid, long sessionId, bool releasePersistenceReservation = true)
	{
		if (uuid > 0 && sessionId > 0)
		{
			if (releasePersistenceReservation)
			{
				DurableDisconnectSave.ReleaseSession(uuid, sessionId);
			}
			((ICollection<KeyValuePair<int, long>>)LiveSessions).Remove(new KeyValuePair<int, long>(uuid, sessionId));
		}
	}

	public static long CaptureSession(int uuid)
	{
		if (!LiveSessions.TryGetValue(uuid, out var value))
		{
			return 0L;
		}
		return value;
	}

	public static (LiveMoneyOutcome Outcome, long NewTotal, long SessionId) TryApplyMoneyLive(int uuid, long delta, bool requireFunds)
	{
		if (uuid <= 0 || !LiveSessions.TryGetValue(uuid, out var value))
		{
			return (Outcome: LiveMoneyOutcome.Offline, NewTotal: 0L, SessionId: 0L);
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
		if (playerByUUID == null || characterData == null || characterData.UUID != uuid)
		{
			return (Outcome: LiveMoneyOutcome.Deferred, NewTotal: 0L, SessionId: value);
		}
		long money;
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (!LiveSessions.TryGetValue(uuid, out var value2) || value2 != value)
			{
				return (Outcome: LiveMoneyOutcome.Deferred, NewTotal: 0L, SessionId: value);
			}
			if (requireFunds && characterData.Money + delta < 0)
			{
				return (Outcome: LiveMoneyOutcome.InsufficientFunds, NewTotal: characterData.Money, SessionId: value);
			}
			characterData.Money += delta;
			money = characterData.Money;
			Money.AddMoneyUpdate(uuid, money);
		}
		ClientEvents.client_charStore_Money(playerByUUID, money);
		return (Outcome: LiveMoneyOutcome.Applied, NewTotal: money, SessionId: value);
	}

	public static bool ApplyMoneyDelta(int uuid, long expectedSessionId, long delta)
	{
		long newTotal;
		return ApplyCommittedMoneyDelta(uuid, expectedSessionId, delta, out newTotal);
	}

	public static bool ApplyCommittedMoneyDelta(int uuid, long expectedSessionId, long delta)
	{
		long newTotal;
		return ApplyCommittedMoneyDelta(uuid, expectedSessionId, delta, out newTotal);
	}

	public static bool SyncMoneyFromSqlHeld(int uuid, long money)
	{
		if (uuid <= 0)
		{
			return false;
		}
		bool flag = LiveSessions.TryGetValue(uuid, out var value) && value > 0;
		if (!Main.PlayerUUIDToPlayerId.TryGetValue(uuid, out var value2))
		{
			return true;
		}
		ExtPlayer playerByIDv = PlayerLookup.GetPlayerByIDv2(value2);
		CharacterData characterData = (((object)playerByIDv != null) ? playerByIDv.GetCharacterData() : null);
		if (playerByIDv == null || characterData == null || characterData.UUID != uuid)
		{
			return true;
		}
		if (flag)
		{
			using (PlayerSyncLocks.AcquireCharacterLock(uuid))
			{
				if (!LiveSessions.TryGetValue(uuid, out var value3) || value3 != value)
				{
					return false;
				}
				characterData.Money = money;
			}
		}
		else
		{
			using (PlayerSyncLocks.AcquireCharacterLock(uuid))
			{
				characterData.Money = money;
			}
		}
		Money.AddMoneyUpdate(uuid, money);
		ClientEvents.client_charStore_Money(playerByIDv, money);
		return true;
	}

	private static bool ApplyCommittedMoneyDelta(int uuid, long expectedSessionId, long delta, out long newTotal)
	{
		newTotal = 0L;
		if (uuid <= 0 || delta == 0L || expectedSessionId <= 0)
		{
			return false;
		}
		if (!LiveSessions.TryGetValue(uuid, out var value) || value != expectedSessionId)
		{
			return false;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID == null)
		{
			return false;
		}
		CharacterData characterData = playerByUUID.GetCharacterData();
		if (characterData == null || characterData.UUID != uuid)
		{
			return false;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (!LiveSessions.TryGetValue(uuid, out value) || value != expectedSessionId)
			{
				return false;
			}
			characterData.Money += delta;
			newTotal = characterData.Money;
		}
		Money.AddMoneyUpdate(uuid, newTotal);
		ClientEvents.client_charStore_Money(playerByUUID, newTotal);
		return true;
	}
}
