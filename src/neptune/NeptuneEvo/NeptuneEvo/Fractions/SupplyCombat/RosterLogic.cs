using System;
using System.Collections.Generic;

namespace NeptuneEvo.Fractions.SupplyCombat;

public static class RosterLogic
{
	public static bool CanClaim(int currentCount, int limit)
	{
		if (limit > 0)
		{
			return currentCount < limit;
		}
		return true;
	}

	public static bool IsReturnExhausted(int hospitalDeaths, int returnLimit, bool rkEnabled)
	{
		if (!rkEnabled)
		{
			return false;
		}
		return hospitalDeaths > returnLimit;
	}

	public static int EnqueueWaiting(List<int> waiting, int uuid)
	{
		if (waiting == null)
		{
			return 0;
		}
		if (!waiting.Contains(uuid))
		{
			waiting.Add(uuid);
		}
		return waiting.IndexOf(uuid) + 1;
	}

	public static bool TryPromoteFromWaiting(List<int> waiting, List<int> claimed, int limit, Func<int, bool> stillInZone, out int promotedUuid)
	{
		promotedUuid = 0;
		if (waiting == null || claimed == null)
		{
			return false;
		}
		if (!CanClaim(claimed.Count, limit))
		{
			return false;
		}
		while (waiting.Count > 0)
		{
			int num = waiting[0];
			waiting.RemoveAt(0);
			if (stillInZone(num) && !claimed.Contains(num))
			{
				claimed.Add(num);
				promotedUuid = num;
				return true;
			}
		}
		return false;
	}
}
