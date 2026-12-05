using System;
using System.Collections.Concurrent;

namespace NeptuneEvo.Utils;

public static class EconomyActionCooldown
{
	private static readonly ConcurrentDictionary<int, long> _lastTicks = new ConcurrentDictionary<int, long>();

	public static bool TryAcquire(int playerId, int cooldownMs)
	{
		if (playerId < 0 || cooldownMs <= 0)
		{
			return true;
		}
		long ticks = ServerTime.NowMsk.Ticks;
		long ticks2 = TimeSpan.FromMilliseconds((double)cooldownMs).Ticks;
		while (true)
		{
			if (_lastTicks.TryGetValue(playerId, out var value))
			{
				if (ticks - value < ticks2)
				{
					return false;
				}
				if (_lastTicks.TryUpdate(playerId, ticks, value))
				{
					return true;
				}
			}
			else if (_lastTicks.TryAdd(playerId, ticks))
			{
				break;
			}
		}
		return true;
	}

	public static void Clear(int playerId)
	{
		_lastTicks.TryRemove(playerId, out var _);
	}
}
