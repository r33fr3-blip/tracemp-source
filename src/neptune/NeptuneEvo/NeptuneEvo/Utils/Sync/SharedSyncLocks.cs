using System;
using System.Collections.Concurrent;

namespace NeptuneEvo.Utils.Sync;

public static class SharedSyncLocks
{
	public static readonly object PoliceStateLock = new object();

	public static readonly object AdminQueuesLock = new object();

	public static readonly object ReportsLock = new object();

	public static readonly object PayDayBonusLock = new object();

	public static readonly object ViolationCountsLock = new object();

	public static readonly object NextCarRespawnLock = new object();

	private static readonly ConcurrentDictionary<int, object> BlackjackTableLocks = new ConcurrentDictionary<int, object>();

	public static object GetBlackjackTableLock(int tableIndex)
	{
		return BlackjackTableLocks.GetOrAdd(tableIndex, (int _) => new object());
	}

	public static void RunWithPoliceStateLock(Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (PoliceStateLock)
		{
			action();
		}
	}

	public static void RunWithAdminQueuesLock(Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (AdminQueuesLock)
		{
			action();
		}
	}

	public static void RunWithReportsLock(Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (ReportsLock)
		{
			action();
		}
	}

	public static void RunWithPayDayBonusLock(Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (PayDayBonusLock)
		{
			action();
		}
	}

	public static T? RunWithBlackjackTableLock<T>(int tableIndex, Func<T>? func)
	{
		if (func == null)
		{
			return default;
		}
		lock (GetBlackjackTableLock(tableIndex))
		{
			return func();
		}
	}

	public static void RunWithBlackjackTableLock(int tableIndex, Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (GetBlackjackTableLock(tableIndex))
		{
			action();
		}
	}
}
