using System;
using System.Collections.Generic;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Core;

public static class PlayerExtensions
{
	private static readonly Dictionary<string, int> ViolationCounts = new Dictionary<string, int>();

	private static DateTime lastCleanup = DateTime.Now;

	public static int GetViolationCount(this ExtPlayer player, string code)
	{
		lock (SharedSyncLocks.ViolationCountsLock)
		{
			string key = $"{player.Value}_{code}";
			return ViolationCounts.ContainsKey(key) ? ViolationCounts[key] : 0;
		}
	}

	public static void SetViolationCount(this ExtPlayer player, string code, int count)
	{
		lock (SharedSyncLocks.ViolationCountsLock)
		{
			if ((DateTime.Now - lastCleanup).TotalHours >= 24.0)
			{
				ViolationCounts.Clear();
				lastCleanup = DateTime.Now;
			}
			string key = $"{player.Value}_{code}";
			ViolationCounts[key] = count;
		}
	}
}
