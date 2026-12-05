using System;
using System.Collections.Concurrent;
using System.Threading;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Chars;

public static class InventoryOpenCoordinator
{
	private sealed class OpenRequest
	{
		public long Sequence;

		public long SessionGeneration;

		public string LocationName = "";

		public Action<ExtPlayer>? Apply;

		public int PlayerId;
	}

	private static readonly ConcurrentDictionary<int, OpenRequest> Latest = new ConcurrentDictionary<int, OpenRequest>();

	private static long _seq;

	public static long Begin(ExtPlayer player, string locationName, Action<ExtPlayer> apply)
	{
		if (player == null || apply == null)
		{
			return 0L;
		}
		int value = player.Value;
		int num = player.SessionData?.SessionGeneration ?? 0;
		long num2 = Interlocked.Increment(ref _seq);
		OpenRequest value2 = new OpenRequest
		{
			Sequence = num2,
			SessionGeneration = num,
			LocationName = (locationName ?? ""),
			Apply = apply,
			PlayerId = value
		};
		Latest[value] = value2;
		return num2;
	}

	public static void Cancel(int playerId)
	{
		if (Latest.TryRemove(playerId, out OpenRequest _))
		{
			LocationHydrationFlight.NoteOpenStaleCancelled();
		}
	}

	public static bool TryPublish(int playerId, long sequence, string locationName)
	{
		if (!Latest.TryGetValue(playerId, out OpenRequest value))
		{
			return false;
		}
		if (value.Sequence != sequence)
		{
			LocationHydrationFlight.NoteOpenStaleCancelled();
			return false;
		}
		if (!string.Equals(value.LocationName, locationName, StringComparison.Ordinal))
		{
			return false;
		}
		OpenRequest value2;
		if (!Trigger.TryGetPlayerGeneration(playerId, value.SessionGeneration, out ExtPlayer player))
		{
			Latest.TryRemove(playerId, out value2);
			LocationHydrationFlight.NoteOpenStaleCancelled();
			return false;
		}
		Action<ExtPlayer> apply = value.Apply;
		if (apply == null)
		{
			return false;
		}
		Latest.TryRemove(playerId, out value2);
		apply(player);
		return true;
	}
}
