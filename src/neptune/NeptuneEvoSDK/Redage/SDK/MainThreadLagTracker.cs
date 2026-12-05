using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Redage.SDK;

public static class MainThreadLagTracker
{
	public readonly struct SourceWindowStats
	{
		public string Id { get; init; }

		public long Count { get; init; }

		public long CumulativeCount { get; init; }

		public long DurationP50 { get; init; }

		public long DurationP95 { get; init; }

		public long DurationP99 { get; init; }

		public long DurationMax { get; init; }

		public long QueueP50 { get; init; }

		public long QueueP95 { get; init; }

		public long QueueP99 { get; init; }

		public long QueueMax { get; init; }
	}

	private sealed class TimerStats
	{
		private readonly object _lock = new object();

		private readonly long[] _durations = new long[256];

		private readonly long[] _queues = new long[256];

		private int _index;

		private long _windowCount;

		private long _cumulativeCount;

		private long _maxDuration;

		private long _maxQueue;

		private long _cumulativeMaxDuration;

		private long _cumulativeMaxQueue;

		public long WindowCount => Interlocked.Read(ref _windowCount);

		public long CumulativeCount => Interlocked.Read(ref _cumulativeCount);

		public long MaxDurationMs => Interlocked.Read(ref _maxDuration);

		public long MaxQueueDelayMs => Interlocked.Read(ref _maxQueue);

		public void Observe(long queueDelayMs, long durationMs)
		{
			lock (_lock)
			{
				int num = _index & 0xFF;
				_durations[num] = durationMs;
				_queues[num] = queueDelayMs;
				_index++;
				_windowCount++;
				_cumulativeCount++;
				if (durationMs > _maxDuration)
				{
					_maxDuration = durationMs;
				}
				if (queueDelayMs > _maxQueue)
				{
					_maxQueue = queueDelayMs;
				}
				if (durationMs > _cumulativeMaxDuration)
				{
					_cumulativeMaxDuration = durationMs;
				}
				if (queueDelayMs > _cumulativeMaxQueue)
				{
					_cumulativeMaxQueue = queueDelayMs;
				}
			}
		}

		public void ResetWindow()
		{
			lock (_lock)
			{
				_index = 0;
				_windowCount = 0L;
				_maxDuration = 0L;
				_maxQueue = 0L;
				Array.Clear(_durations, 0, _durations.Length);
				Array.Clear(_queues, 0, _queues.Length);
			}
		}

		public StatsSnapshot Snapshot()
		{
			lock (_lock)
			{
				int num = (int)Math.Min(_windowCount, 256L);
				if (num <= 0)
				{
					return default;
				}
				long[] array = new long[num];
				long[] array2 = new long[num];
				Array.Copy(_durations, array, num);
				Array.Copy(_queues, array2, num);
				Array.Sort(array);
				Array.Sort(array2);
				return new StatsSnapshot
				{
					DurationP50 = Percentile(array, 0.5),
					DurationP95 = Percentile(array, 0.95),
					DurationP99 = Percentile(array, 0.99),
					DurationMax = _maxDuration,
					QueueP50 = Percentile(array2, 0.5),
					QueueP95 = Percentile(array2, 0.95),
					QueueP99 = Percentile(array2, 0.99),
					QueueMax = _maxQueue
				};
			}
		}

		private static long Percentile(long[] sorted, double p)
		{
			if (sorted.Length == 0)
			{
				return 0L;
			}
			int num = (int)Math.Ceiling(p * (double)sorted.Length) - 1;
			if (num < 0)
			{
				num = 0;
			}
			if (num >= sorted.Length)
			{
				num = sorted.Length - 1;
			}
			return sorted[num];
		}
	}

	private struct StatsSnapshot
	{
		public long DurationP50;

		public long DurationP95;

		public long DurationP99;

		public long DurationMax;

		public long QueueP50;

		public long QueueP95;

		public long QueueP99;

		public long QueueMax;
	}

	public const int DefaultWarningMs = 100;

	public const int DefaultCriticalMs = 250;

	private const int LagActiveTtlMs = 2000;

	private const int WarningLogIntervalMs = 5000;

	private const int BacklogLogIntervalMs = 30000;

	private static readonly nLog Log = new nLog("MainThreadLag");

	private static int _warningMs = 100;

	private static int _criticalMs = 250;

	private static int _logEnabled = 1;

	private static long _lastHeartbeatTick;

	private static long _lastCycleQueueDelayMs;

	private static long _lastCycleDurationMs;

	private static int _lagActive;

	private static string? _lagReason;

	private static long _lagActiveUntilTick;

	private static long _criticalEpoch;

	private static int _anticheatCycleSuppress;

	private static int _bootQuiet;

	private static readonly ConcurrentDictionary<string, long> _lastWarningLogTick = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, TimerStats> ByTimer = new ConcurrentDictionary<string, TimerStats>(StringComparer.Ordinal);

	public static int WarningMs => Volatile.Read(ref _warningMs);

	public static int CriticalMs => Volatile.Read(ref _criticalMs);

	public static bool LogEnabled => Volatile.Read(ref _logEnabled) != 0;

	public static bool LagActive
	{
		get
		{
			if (Volatile.Read(ref _lagActive) != 0)
			{
				return Environment.TickCount64 < Interlocked.Read(ref _lagActiveUntilTick);
			}
			return false;
		}
	}

	public static string? LagReason
	{
		get
		{
			if (!LagActive)
			{
				return null;
			}
			return Volatile.Read(ref _lagReason);
		}
	}

	public static long LastCycleQueueDelayMs => Interlocked.Read(ref _lastCycleQueueDelayMs);

	public static long LastCycleDurationMs => Interlocked.Read(ref _lastCycleDurationMs);

	public static long CriticalEpoch => Interlocked.Read(ref _criticalEpoch);

	public static bool BootQuiet => Volatile.Read(ref _bootQuiet) != 0;

	private static bool ShouldQuietAlarms
	{
		get
		{
			if (!BootQuiet)
			{
				return MainThreadFreezeWatchdog.ShouldDeferBackgroundTimers;
			}
			return true;
		}
	}

	public static void Configure(int warningMs, int criticalMs, bool logEnabled = true)
	{
		if (warningMs < 1)
		{
			warningMs = 100;
		}
		if (criticalMs < warningMs)
		{
			criticalMs = warningMs;
		}
		Volatile.Write(ref _warningMs, warningMs);
		Volatile.Write(ref _criticalMs, criticalMs);
		Volatile.Write(ref _logEnabled, logEnabled ? 1 : 0);
	}

	public static void SetBootQuiet(bool quiet)
	{
		int num = (quiet ? 1 : 0);
		if (Interlocked.Exchange(ref _bootQuiet, num) != num)
		{
			ResetWindow();
		}
	}

	public static void Heartbeat()
	{
		Interlocked.Exchange(ref _lastHeartbeatTick, Environment.TickCount64);
	}

	public static long HeartbeatAgeMs()
	{
		long num = Interlocked.Read(ref _lastHeartbeatTick);
		if (num == 0L)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static long BeginEnqueue()
	{
		return Environment.TickCount64;
	}

	public static long BeginAnticheatCycle(long heartbeatAgeMs)
	{
		long result = Interlocked.Read(ref _criticalEpoch);
		bool value = heartbeatAgeMs >= CriticalMs;
		Volatile.Write(ref _anticheatCycleSuppress, value ? 1 : 0);
		return result;
	}

	public static bool ShouldSuppressAnticheatThisCycle(long epochAtCycleStart, long heartbeatAgeMs)
	{
		if (Volatile.Read(ref _anticheatCycleSuppress) != 0)
		{
			return true;
		}
		if (heartbeatAgeMs >= CriticalMs)
		{
			return true;
		}
		if (Interlocked.Read(ref _criticalEpoch) > epochAtCycleStart)
		{
			return true;
		}
		return false;
	}

	public static void EndAnticheatCycle(long queueDelayMs, long durationMs)
	{
		if (queueDelayMs < 0)
		{
			queueDelayMs = 0L;
		}
		if (durationMs < 0)
		{
			durationMs = 0L;
		}
		ApplyObservedMetrics("anticheat", queueDelayMs, durationMs);
		if (queueDelayMs >= CriticalMs || durationMs >= CriticalMs)
		{
			Volatile.Write(ref _anticheatCycleSuppress, 1);
		}
		ByTimer.GetOrAdd("anticheat", (string _) => new TimerStats()).Observe(queueDelayMs, durationMs);
	}

	public static void ClearAnticheatCycleSuppress()
	{
		Volatile.Write(ref _anticheatCycleSuppress, 0);
	}

	public static void ObserveCallback(string? timerId, long queueDelayMs, long durationMs)
	{
		if (queueDelayMs < 0)
		{
			queueDelayMs = 0L;
		}
		if (durationMs < 0)
		{
			durationMs = 0L;
		}
		if (!ShouldQuietAlarms)
		{
			string key = (string.IsNullOrEmpty(timerId) ? "anon" : timerId);
			ByTimer.GetOrAdd(key, (string _) => new TimerStats()).Observe(queueDelayMs, durationMs);
			ApplyObservedMetrics(key, queueDelayMs, durationMs);
		}
		else
		{
			Interlocked.Exchange(ref _lastCycleQueueDelayMs, queueDelayMs);
			Interlocked.Exchange(ref _lastCycleDurationMs, durationMs);
		}
	}

	public static void MarkAnticheatCycle(long queueDelayMs, long durationMs)
	{
		EndAnticheatCycle(queueDelayMs, durationMs);
		ClearAnticheatCycleSuppress();
	}

	private static void ApplyObservedMetrics(string key, long queueDelayMs, long durationMs)
	{
		Interlocked.Exchange(ref _lastCycleQueueDelayMs, queueDelayMs);
		Interlocked.Exchange(ref _lastCycleDurationMs, durationMs);
		if (!ShouldQuietAlarms)
		{
			int warningMs = WarningMs;
			int criticalMs = CriticalMs;
			if (durationMs >= criticalMs)
			{
				Interlocked.Increment(ref _criticalEpoch);
				Volatile.Write(ref _lagActive, 1);
				Volatile.Write(ref _lagReason, $"{key}:q={queueDelayMs}ms,d={durationMs}ms");
				Interlocked.Exchange(ref _lagActiveUntilTick, Environment.TickCount64 + 2000);
				MaybeLogWarning(key, queueDelayMs, durationMs);
			}
			else if (queueDelayMs >= criticalMs)
			{
				Volatile.Write(ref _lagActive, 1);
				Volatile.Write(ref _lagReason, $"mainQueueBacklog:q={queueDelayMs}ms,d={durationMs}ms");
				Interlocked.Exchange(ref _lagActiveUntilTick, Environment.TickCount64 + 2000);
				MaybeLogBacklog(key, queueDelayMs, durationMs);
			}
			else if (durationMs >= warningMs)
			{
				MaybeLogWarning(key, queueDelayMs, durationMs);
				MaybeExpireLagActive();
			}
			else if (queueDelayMs >= warningMs)
			{
				MaybeLogInfo(key, queueDelayMs, durationMs, 30000);
				MaybeExpireLagActive();
			}
			else
			{
				MaybeExpireLagActive();
			}
		}
	}

	private static void MaybeLogWarning(string key, long queueDelayMs, long durationMs)
	{
		if (LogEnabled && !ShouldQuietAlarms)
		{
			long tickCount = Environment.TickCount64;
			long orAdd = _lastWarningLogTick.GetOrAdd(key, 0L);
			if (tickCount - orAdd >= 5000 && _lastWarningLogTick.TryUpdate(key, tickCount, orAdd))
			{
				Log.Write($"warn timer={key} q={queueDelayMs}ms d={durationMs}ms", nLog.Type.Warn);
			}
		}
	}

	private static void MaybeLogBacklog(string key, long queueDelayMs, long durationMs)
	{
		if (LogEnabled && !ShouldQuietAlarms)
		{
			long tickCount = Environment.TickCount64;
			string key2 = "backlog:" + key;
			long orAdd = _lastWarningLogTick.GetOrAdd(key2, 0L);
			if (tickCount - orAdd >= 30000 && _lastWarningLogTick.TryUpdate(key2, tickCount, orAdd))
			{
				Log.Write($"timer={key} backlog q={queueDelayMs}ms d={durationMs}ms");
			}
		}
	}

	private static void MaybeLogInfo(string key, long queueDelayMs, long durationMs, int intervalMs)
	{
		if (LogEnabled)
		{
			long tickCount = Environment.TickCount64;
			long orAdd = _lastWarningLogTick.GetOrAdd(key, 0L);
			if (tickCount - orAdd >= intervalMs && _lastWarningLogTick.TryUpdate(key, tickCount, orAdd))
			{
				Log.Write($"timer={key} q={queueDelayMs}ms d={durationMs}ms");
			}
		}
	}

	private static void MaybeExpireLagActive()
	{
		if (Volatile.Read(ref _lagActive) != 0)
		{
			long num = Interlocked.Read(ref _lagActiveUntilTick);
			if (num > 0 && Environment.TickCount64 >= num)
			{
				ClearLagActive();
			}
		}
	}

	private static void ClearLagActive()
	{
		Volatile.Write(ref _lagActive, 0);
		Volatile.Write(ref _lagReason, null);
		Interlocked.Exchange(ref _lagActiveUntilTick, 0L);
	}

	public static string FormatSummary()
	{
		TimerStats timerStats = null;
		string arg = "-";
		TimerStats timerStats2 = null;
		string arg2 = "-";
		long num = 0L;
		foreach (KeyValuePair<string, TimerStats> item in ByTimer)
		{
			num += item.Value.WindowCount;
			if (timerStats == null || item.Value.MaxDurationMs > timerStats.MaxDurationMs || (item.Value.MaxDurationMs == timerStats.MaxDurationMs && item.Value.MaxQueueDelayMs > timerStats.MaxQueueDelayMs))
			{
				timerStats = item.Value;
				arg = item.Key;
			}
			if (timerStats2 == null || item.Value.MaxQueueDelayMs > timerStats2.MaxQueueDelayMs || (item.Value.MaxQueueDelayMs == timerStats2.MaxQueueDelayMs && item.Value.MaxDurationMs > timerStats2.MaxDurationMs))
			{
				timerStats2 = item.Value;
				arg2 = item.Key;
			}
		}
		if (timerStats == null || timerStats.WindowCount == 0L)
		{
			return "samples=0";
		}
		StatsSnapshot statsSnapshot = timerStats.Snapshot();
		StatsSnapshot statsSnapshot2 = timerStats2?.Snapshot() ?? default(StatsSnapshot);
		return $"samples={num} worst={arg} worstQ={arg2} " + $"dur_p50={statsSnapshot.DurationP50} p95={statsSnapshot.DurationP95} p99={statsSnapshot.DurationP99} max={statsSnapshot.DurationMax} " + $"q_p50={statsSnapshot2.QueueP50} p95={statsSnapshot2.QueueP95} p99={statsSnapshot2.QueueP99} max={statsSnapshot2.QueueMax} " + string.Format("lag={0} reason={1} hbAge={2} mainHbAge={3} epoch={4} flight={5}", LagActive ? 1 : 0, LagReason ?? "-", HeartbeatAgeMs(), MainThreadFlightTracker.MainHeartbeatAgeMs(), CriticalEpoch, MainThreadFlightTracker.CurrentFlight());
	}

	public static string FormatTopQueueSources(int topN = 5)
	{
		return FormatTopSources(topN, byQueue: true);
	}

	public static string FormatTopDurationSources(int topN = 5)
	{
		return FormatTopSources(topN, byQueue: false);
	}

	public static string FormatTopSources(int topN, bool byQueue)
	{
		if (topN < 1)
		{
			topN = 5;
		}
		List<SourceWindowStats> list = CollectWindowSources();
		list.Sort((SourceWindowStats a, SourceWindowStats b) =>
		{
			int num3 = (byQueue ? b.QueueMax.CompareTo(a.QueueMax) : b.DurationMax.CompareTo(a.DurationMax));
			if (num3 != 0)
			{
				return num3;
			}
			int num4 = (byQueue ? b.DurationMax.CompareTo(a.DurationMax) : b.QueueMax.CompareTo(a.QueueMax));
			return (num4 != 0) ? num4 : b.Count.CompareTo(a.Count);
		});
		int num = Math.Min(topN, list.Count);
		if (num == 0)
		{
			if (!byQueue)
			{
				return "topD=-";
			}
			return "topQ=-";
		}
		string[] array = new string[num];
		for (int num2 = 0; num2 < num; num2++)
		{
			SourceWindowStats sourceWindowStats = list[num2];
			array[num2] = $"{sourceWindowStats.Id}:q_p50={sourceWindowStats.QueueP50}/p95={sourceWindowStats.QueueP95}/p99={sourceWindowStats.QueueP99}/max={sourceWindowStats.QueueMax}," + $"d_p50={sourceWindowStats.DurationP50}/p95={sourceWindowStats.DurationP95}/p99={sourceWindowStats.DurationP99}/max={sourceWindowStats.DurationMax},n={sourceWindowStats.Count}";
		}
		return (byQueue ? "topQ " : "topD ") + string.Join(" | ", array);
	}

	public static void LogTopQueueDelays(int topN = 5)
	{
		if (LogEnabled && !ShouldQuietAlarms)
		{
			string text = FormatTopQueueSources(topN);
			Log.Write((text == "topQ=-") ? "bootQueueTop empty" : ("bootQueueTop " + text.Substring(5)));
		}
	}

	public static List<SourceWindowStats> ExportWindow(bool resetWindow = false)
	{
		List<SourceWindowStats> list = CollectWindowSources();
		list.Sort((SourceWindowStats a, SourceWindowStats b) =>
		{
			int num = b.DurationMax.CompareTo(a.DurationMax);
			return (num != 0) ? num : b.QueueMax.CompareTo(a.QueueMax);
		});
		if (resetWindow)
		{
			ResetWindow();
		}
		return list;
	}

	public static string ExportWindowSummary(bool resetWindow = true)
	{
		List<SourceWindowStats> list = ExportWindow();
		string text = FormatTopQueueSources();
		string text2 = FormatTopDurationSources();
		long num = 0L;
		for (int i = 0; i < list.Count; i++)
		{
			num += list[i].Count;
		}
		if (resetWindow)
		{
			ResetWindow();
		}
		return $"window samples={num} sources={list.Count} {text} {text2}";
	}

	public static void ResetWindow()
	{
		foreach (KeyValuePair<string, TimerStats> item in ByTimer)
		{
			item.Value.ResetWindow();
		}
	}

	private static List<SourceWindowStats> CollectWindowSources()
	{
		List<SourceWindowStats> list = new List<SourceWindowStats>();
		foreach (KeyValuePair<string, TimerStats> item in ByTimer)
		{
			if (item.Value.WindowCount != 0L)
			{
				StatsSnapshot statsSnapshot = item.Value.Snapshot();
				list.Add(new SourceWindowStats
				{
					Id = item.Key,
					Count = item.Value.WindowCount,
					CumulativeCount = item.Value.CumulativeCount,
					DurationP50 = statsSnapshot.DurationP50,
					DurationP95 = statsSnapshot.DurationP95,
					DurationP99 = statsSnapshot.DurationP99,
					DurationMax = statsSnapshot.DurationMax,
					QueueP50 = statsSnapshot.QueueP50,
					QueueP95 = statsSnapshot.QueueP95,
					QueueP99 = statsSnapshot.QueueP99,
					QueueMax = statsSnapshot.QueueMax
				});
			}
		}
		return list;
	}
}
