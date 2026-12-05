using System.Collections.Concurrent;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Inventory;

public static class InventoryBusy
{
	private static readonly ConcurrentDictionary<int, byte> Busy = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> PendingResync = new ConcurrentDictionary<int, byte>();

	public static bool TryEnter(int playerId)
	{
		if (playerId >= 0)
		{
			return Busy.TryAdd(playerId, 0);
		}
		return false;
	}

	public static bool IsBusy(int playerId)
	{
		if (playerId >= 0)
		{
			return Busy.ContainsKey(playerId);
		}
		return false;
	}

	public static void MarkPending(int playerId)
	{
		if (playerId >= 0)
		{
			PendingResync[playerId] = 0;
		}
	}

	public static void Exit(int playerId)
	{
		if (playerId >= 0)
		{
			Busy.TryRemove(playerId, out var value);
			if (PendingResync.TryRemove(playerId, out value))
			{
				Flush(playerId);
			}
		}
	}

	public static void Clear(int playerId)
	{
		if (playerId >= 0)
		{
			Busy.TryRemove(playerId, out var value);
			PendingResync.TryRemove(playerId, out value);
		}
	}

	private static void Flush(int playerId)
	{
		ExtPlayer playerByID = Main.GetPlayerByID(playerId);
		if (!(playerByID == null))
		{
			Repository.ResyncOpenInventoryUi(playerByID);
		}
	}
}
