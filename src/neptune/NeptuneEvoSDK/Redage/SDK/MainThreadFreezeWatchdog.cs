using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Newtonsoft.Json;

namespace Redage.SDK;

public static class MainThreadFreezeWatchdog
{
	private sealed class HealthPayload
	{
		public string State = "";

		public string Utc = "";

		public long UptimeMs;

		public long MainHeartbeatAgeMs;

		public long LagHeartbeatAgeMs;

		public string CurrentFlight = "";

		public string RecentFlights = "";

		public int TaskQueueDepth;

		public int InventoryDepth;

		public int TaskBusy;

		public int TaskAlive;

		public int FreezeThresholdMs;

		public int ConsecutiveOver;

		public int Pid;

		public int DispCriticalDepth;

		public int DispBackgroundDepth;

		public long DispOldestCriticalAgeMs;

		public long DispOldestBackgroundAgeMs;

		public long DispOverloadAdmissions;

		public long DispBlockedProducers;

		public long DispAbandonedTasks;

		public int DispMaxCriticalDepth;

		public int DispCriticalHardLimit;

		public int DispRecoveryDrain;

		public int DispQueueCount;

		public int DispBulkDepth;

		public int DispReservedDepth;

		public long DispInvariantViolations;

		public long DispBlockedWaitMs;

		public string DispHealth = "";

		public string LagTopQueue = "";

		public string LagTopDuration = "";

		public string LagSummary = "";

		public string DispSummary = "";
	}

	private sealed class FreezeReportPayload
	{
		public string IncidentId = "";

		public string Utc = "";

		public string Detail = "";

		public long MainHeartbeatAgeMs;

		public long SchedulerPulseAgeMs;

		public long ActiveFrameAgeMs;

		public string CurrentFlight = "";

		public string CallerChain = "";

		public string RecentFlights = "";

		public string LagSummary = "";

		public int MainPending;

		public int MainRunning;

		public long MainOldestPendingAgeMs;

		public int TaskQueueDepth;

		public int SyncDepth;

		public int AsyncDepth;

		public int SyncRunning;

		public int AsyncInFlight;

		public int AsyncMaxInFlight;

		public long SyncOldestAgeMs;

		public long AsyncOldestAgeMs;

		public string TaskQueueLanes = "";

		public string TaskQueueInFlight = "";

		public int InventoryDepth;

		public int DispCriticalDepth;

		public int DispCriticalHardLimit;

		public long DispBlockedProducers;

		public long DispAbandonedTasks;

		public int DispMaxCriticalDepth;

		public int DispRecoveryDrain;

		public int DispQueueCount;

		public int DispBulkDepth;

		public int DispReservedDepth;

		public long DispInvariantViolations;

		public long DispBlockedWaitMs;

		public string DispHealth = "";

		public int ThreadPoolWorkersAvailable;

		public int ThreadPoolWorkersMax;

		public int ThreadPoolIoAvailable;

		public int ThreadPoolIoMax;

		public long FrozenSinceTick;

		public long NowTick;

		public int Pid;
	}

	private static readonly nLog Log = new nLog("MainFreezeWatchdog");

	private static int _enabled = 1;

	private static int _intervalMs = 1000;

	private static int _freezeThresholdMs = 30000;

	private static int _confirmCount = 3;

	private static int _alertCooldownMs = 60000;

	private static long _startedTick;

	private static int _consecutiveOver;

	private static int _state = 0;

	private static long _frozenSinceTick;

	private static long _lastAlertTick;

	private static int _started;

	private static int _busySuppress;

	private static long _suppressSinceTick;

	private static long _executedSnapshotAtSuppress;

	private static Thread? _thread;

	private static Func<int>? _taskDepth;

	private static Func<int>? _itemDepth;

	private static Action<MainThreadHealthState, MainThreadHealthState, string>? _onTransition;

	private static string _healthPath = "neptuneevo.health.json";

	private static string _freezeReportPath = "neptuneevo.freeze-report.json";

	private const int IncidentRetention = 32;

	private const int SlowMainLogThresholdMs = 250;

	private const int SlowMainLogIntervalMs = 5000;

	private static long _lastSlowMainLogTick;

	public static MainThreadHealthState State => (MainThreadHealthState)Volatile.Read(ref _state);

	public static long FreezeThresholdMs => Volatile.Read(ref _freezeThresholdMs);

	public static string HealthPath => Volatile.Read(ref _healthPath) ?? "neptuneevo.health.json";

	public static string FreezeReportPath => Volatile.Read(ref _freezeReportPath) ?? "neptuneevo.freeze-report.json";

	public static bool BusySuppress => Volatile.Read(ref _busySuppress) != 0;

	public static int AlertCooldownMs => Volatile.Read(ref _alertCooldownMs);

	public static bool ShouldDeferBackgroundTimers => BusySuppress;

	public static void SetBusySuppress(bool suppress)
	{
		if (suppress)
		{
			Volatile.Write(ref _busySuppress, 1);
			Interlocked.Exchange(ref _suppressSinceTick, Environment.TickCount64);
			Interlocked.Exchange(ref _executedSnapshotAtSuppress, MainThreadDispatcher.ExecutedTotal);
			MainThreadFlightTracker.TouchMainHeartbeat();
			Volatile.Write(ref _consecutiveOver, 0);
		}
		else
		{
			Volatile.Write(ref _busySuppress, 0);
			Interlocked.Exchange(ref _suppressSinceTick, 0L);
			MainThreadFlightTracker.TouchMainHeartbeat();
		}
	}

	public static void Configure(bool enabled, int intervalMs, int freezeThresholdMs, int confirmCount, int alertCooldownMs, string? healthPath = null, string? freezeReportPath = null)
	{
		Volatile.Write(ref _enabled, enabled ? 1 : 0);
		if (intervalMs < 200)
		{
			intervalMs = 200;
		}
		if (freezeThresholdMs < 1000)
		{
			freezeThresholdMs = 1000;
		}
		if (confirmCount < 1)
		{
			confirmCount = 1;
		}
		if (alertCooldownMs < 1000)
		{
			alertCooldownMs = 1000;
		}
		Volatile.Write(ref _intervalMs, intervalMs);
		Volatile.Write(ref _freezeThresholdMs, freezeThresholdMs);
		Volatile.Write(ref _confirmCount, confirmCount);
		Volatile.Write(ref _alertCooldownMs, alertCooldownMs);
		if (!string.IsNullOrWhiteSpace(healthPath))
		{
			Volatile.Write(ref _healthPath, healthPath);
		}
		if (!string.IsNullOrWhiteSpace(freezeReportPath))
		{
			Volatile.Write(ref _freezeReportPath, freezeReportPath);
		}
	}

	public static void SetQueueDepthProviders(Func<int>? taskDepth, Func<int>? itemDepth)
	{
		_taskDepth = taskDepth;
		_itemDepth = itemDepth;
	}

	public static void SetTransitionHandler(Action<MainThreadHealthState, MainThreadHealthState, string>? handler)
	{
		_onTransition = handler;
	}

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 1)
		{
			Interlocked.Exchange(ref _startedTick, Environment.TickCount64);
			MainThreadFlightTracker.TouchMainHeartbeat();
			_thread = new Thread(WatchLoop)
			{
				IsBackground = true,
				Name = "MainFreezeWatchdog",
				Priority = ThreadPriority.AboveNormal
			};
			_thread.Start();
			Log.Write($"started enabled={Volatile.Read(ref _enabled)} interval={Volatile.Read(ref _intervalMs)}ms threshold={Volatile.Read(ref _freezeThresholdMs)}ms confirm={Volatile.Read(ref _confirmCount)}");
		}
	}

	public static MainThreadHealthState EvaluateForTests(long mainHeartbeatAgeMs, long nowTick)
	{
		return Evaluate(mainHeartbeatAgeMs, nowTick);
	}

	public static void ResetForTests()
	{
		Volatile.Write(ref _state, 0);
		Volatile.Write(ref _consecutiveOver, 0);
		Volatile.Write(ref _busySuppress, 0);
		Interlocked.Exchange(ref _frozenSinceTick, 0L);
		Interlocked.Exchange(ref _lastAlertTick, 0L);
		Interlocked.Exchange(ref _startedTick, Environment.TickCount64);
		_onTransition = null;
		_taskDepth = null;
		_itemDepth = null;
	}

	public static void FlushHealthMarkerForTests()
	{
		WriteHealthMarker(MainThreadFlightTracker.MainHeartbeatAgeMs(), Environment.TickCount64);
	}

	private static void WatchLoop()
	{
		while (true)
		{
			try
			{
				if (Volatile.Read(ref _enabled) != 0)
				{
					long tickCount = Environment.TickCount64;
					long num = MainThreadFlightTracker.MainHeartbeatAgeMs();
					Evaluate(num, tickCount);
					MaybeLogSlowMainThread(num);
					WriteHealthMarker(num, tickCount);
				}
			}
			catch (Exception ex)
			{
				try
				{
					Log.Write("WatchLoop: " + ex.Message, nLog.Type.Warn);
				}
				catch
				{
				}
			}
			Thread.Sleep(Volatile.Read(ref _intervalMs));
		}
	}

	private static MainThreadHealthState Evaluate(long mainHeartbeatAgeMs, long nowTick)
	{
		if (Volatile.Read(ref _busySuppress) != 0)
		{
			long num = Interlocked.Read(ref _suppressSinceTick);
			long num2 = ((num > 0) ? Math.Max(0L, nowTick - num) : 0);
			long executedTotal = MainThreadDispatcher.ExecutedTotal;
			long num3 = Interlocked.Read(ref _executedSnapshotAtSuppress);
			bool flag = executedTotal > num3;
			long num4 = MainThreadDispatcher.LastDrainAgeMs();
			bool flag2 = num4 >= 0 && num4 < Volatile.Read(ref _freezeThresholdMs);
			if (num2 < 900000 || flag || flag2)
			{
				if (flag | flag2)
				{
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
				Volatile.Write(ref _consecutiveOver, 0);
				MainThreadHealthState mainThreadHealthState = (MainThreadHealthState)Volatile.Read(ref _state);
				if (mainThreadHealthState == MainThreadHealthState.Frozen || mainThreadHealthState == MainThreadHealthState.Suspect || mainThreadHealthState == MainThreadHealthState.Recovered)
				{
					return FinishRecovery(nowTick, "busy-suppress");
				}
				SetState(MainThreadHealthState.Healthy, nowTick, "busy-suppress");
				return MainThreadHealthState.Healthy;
			}
			Log.Write($"busy-suppress fail-closed age={num2}ms executedDelta={executedTotal - num3} drainAge={num4}", nLog.Type.Warn);
			SetBusySuppress(suppress: false);
		}
		int num5 = Volatile.Read(ref _freezeThresholdMs);
		int num6 = Volatile.Read(ref _confirmCount);
		MainThreadHealthState mainThreadHealthState2 = (MainThreadHealthState)Volatile.Read(ref _state);
		if (mainHeartbeatAgeMs >= num5)
		{
			int num7 = Volatile.Read(ref _consecutiveOver) + 1;
			Volatile.Write(ref _consecutiveOver, num7);
			if (num7 >= num6)
			{
				if (mainThreadHealthState2 != MainThreadHealthState.Frozen)
				{
					Interlocked.Exchange(ref _frozenSinceTick, nowTick - mainHeartbeatAgeMs);
				}
				SetState(MainThreadHealthState.Frozen, nowTick, $"mainHbAge={mainHeartbeatAgeMs}ms");
				return MainThreadHealthState.Frozen;
			}
			SetState(MainThreadHealthState.Suspect, nowTick, $"mainHbAge={mainHeartbeatAgeMs}ms confirm={num7}/{num6}");
			return MainThreadHealthState.Suspect;
		}
		Volatile.Write(ref _consecutiveOver, 0);
		if (mainThreadHealthState2 == MainThreadHealthState.Frozen || mainThreadHealthState2 == MainThreadHealthState.Suspect || mainThreadHealthState2 == MainThreadHealthState.Recovered)
		{
			return FinishRecovery(nowTick, $"mainHbAge={mainHeartbeatAgeMs}ms");
		}
		SetState(MainThreadHealthState.Healthy, nowTick, "ok");
		return MainThreadHealthState.Healthy;
	}

	private static MainThreadHealthState FinishRecovery(long nowTick, string detail)
	{
		if (MainThreadDispatcher.CriticalDepth > 16)
		{
			SetState(MainThreadHealthState.Recovered, nowTick, detail);
			return MainThreadHealthState.Recovered;
		}
		SetState(MainThreadHealthState.Healthy, nowTick, "stable");
		return MainThreadHealthState.Healthy;
	}

	private static void SetState(MainThreadHealthState next, long nowTick, string detail)
	{
		MainThreadHealthState mainThreadHealthState = (MainThreadHealthState)Interlocked.Exchange(ref _state, (int)next);
		MainThreadDispatcher.SetHealth(next);
		if (mainThreadHealthState == next)
		{
			return;
		}
		nLog.Type logType = ((next == MainThreadHealthState.Frozen || next == MainThreadHealthState.Suspect || next == MainThreadHealthState.Recovered || mainThreadHealthState == MainThreadHealthState.Frozen) ? nLog.Type.Warn : nLog.Type.Info);
		Log.Write($"state {mainThreadHealthState}->{next} {detail} flight={MainThreadFlightTracker.CurrentFlight()}", logType);
		if (next == MainThreadHealthState.Frozen)
		{
			WriteFreezeReport(nowTick, detail);
		}
		Interlocked.Exchange(ref _lastAlertTick, nowTick);
		try
		{
			_onTransition?.Invoke(mainThreadHealthState, next, detail);
		}
		catch (Exception ex)
		{
			Log.Write("onTransition: " + ex.Message, nLog.Type.Warn);
		}
	}

	private static void MaybeLogSlowMainThread(long mainHeartbeatAgeMs)
	{
		if (mainHeartbeatAgeMs < 250 || Volatile.Read(ref _busySuppress) != 0)
		{
			return;
		}
		string text = MainThreadFlightTracker.CurrentFlight();
		bool flag = !string.IsNullOrEmpty(text) && text != "-";
		if (State != MainThreadHealthState.Healthy || flag || MainThreadLagTracker.LagActive || mainHeartbeatAgeMs >= 1000)
		{
			long tickCount = Environment.TickCount64;
			long num = Interlocked.Read(ref _lastSlowMainLogTick);
			if (tickCount - num >= 5000 && Interlocked.CompareExchange(ref _lastSlowMainLogTick, tickCount, num) == num)
			{
				Log.Write(string.Format("slowMain hbAge={0}ms flight={1} ", mainHeartbeatAgeMs, text ?? "-") + "recent=" + MainThreadFlightTracker.FormatSnapshot() + " " + MainThreadLagTracker.FormatTopDurationSources(3) + " " + MainThreadLagTracker.FormatTopQueueSources(3) + " tasks=" + TaskQueue.FormatTopCallers(3) + " disp=" + MainThreadDispatcher.FormatSummary(), nLog.Type.Warn);
			}
		}
	}

	private static void WriteHealthMarker(long mainHbAgeMs, long nowTick)
	{
		string healthPath = HealthPath;
		string text = healthPath + ".tmp";
		string contents = JsonConvert.SerializeObject(new HealthPayload
		{
			State = State.ToString(),
			Utc = DateTime.UtcNow.ToString("o"),
			UptimeMs = Math.Max(0L, nowTick - Interlocked.Read(ref _startedTick)),
			MainHeartbeatAgeMs = mainHbAgeMs,
			LagHeartbeatAgeMs = MainThreadLagTracker.HeartbeatAgeMs(),
			CurrentFlight = MainThreadFlightTracker.CurrentFlight(),
			RecentFlights = MainThreadFlightTracker.FormatSnapshot(),
			TaskQueueDepth = SafeDepth(_taskDepth),
			InventoryDepth = SafeDepth(_itemDepth),
			TaskBusy = TaskQueue.BusyWorkers,
			TaskAlive = TaskQueue.AliveWorkers,
			FreezeThresholdMs = Volatile.Read(ref _freezeThresholdMs),
			ConsecutiveOver = Volatile.Read(ref _consecutiveOver),
			Pid = Process.GetCurrentProcess().Id,
			DispCriticalDepth = MainThreadDispatcher.CriticalDepth,
			DispBackgroundDepth = MainThreadDispatcher.BackgroundDepth,
			DispOldestCriticalAgeMs = MainThreadDispatcher.OldestCriticalAgeMs(),
			DispOldestBackgroundAgeMs = MainThreadDispatcher.OldestBackgroundAgeMs(),
			DispOverloadAdmissions = MainThreadDispatcher.OverloadAdmissions,
			DispBlockedProducers = MainThreadDispatcher.BlockedProducers,
			DispAbandonedTasks = MainThreadDispatcher.AbandonedTasks,
			DispMaxCriticalDepth = MainThreadDispatcher.MaxObservedCriticalDepth,
			DispCriticalHardLimit = MainThreadDispatcher.CriticalHardLimit,
			DispRecoveryDrain = (MainThreadDispatcher.RecoveryDrainActive ? 1 : 0),
			DispQueueCount = MainThreadDispatcher.CriticalQueueCount,
			DispBulkDepth = MainThreadDispatcher.BulkDepth,
			DispReservedDepth = MainThreadDispatcher.ReservedDepth,
			DispInvariantViolations = MainThreadDispatcher.InvariantViolations,
			DispBlockedWaitMs = MainThreadDispatcher.BlockedWaitMs,
			DispHealth = MainThreadDispatcher.Health.ToString(),
			LagTopQueue = MainThreadLagTracker.FormatTopQueueSources(),
			LagTopDuration = MainThreadLagTracker.FormatTopDurationSources(),
			LagSummary = MainThreadLagTracker.FormatSummary(),
			DispSummary = MainThreadDispatcher.FormatSummary()
		}, Formatting.Indented);
		File.WriteAllText(text, contents, Encoding.UTF8);
		AtomicReplace(text, healthPath);
	}

	private static void WriteFreezeReport(long nowTick, string detail)
	{
		try
		{
			string freezeReportPath = FreezeReportPath;
			string text = IncidentsDirectory(freezeReportPath);
			Directory.CreateDirectory(text);
			string text2 = Guid.NewGuid().ToString("N");
			int id = Process.GetCurrentProcess().Id;
			string arg = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
			string text3 = Path.Combine(text, $"{arg}-{id}-{text2.Substring(0, 8)}.json");
			string contents = JsonConvert.SerializeObject(BuildFreezePayload(nowTick, detail, text2, id), Formatting.Indented);
			string text4 = text3 + ".tmp";
			File.WriteAllText(text4, contents, Encoding.UTF8);
			File.Move(text4, text3);
			string text5 = freezeReportPath + ".tmp";
			File.WriteAllText(text5, contents, Encoding.UTF8);
			AtomicReplace(text5, freezeReportPath);
			RetainIncidents(text);
		}
		catch (Exception ex)
		{
			Log.Write("WriteFreezeReport: " + ex.Message, nLog.Type.Warn);
		}
	}

	private static FreezeReportPayload BuildFreezePayload(long nowTick, string detail, string incidentId, int pid)
	{
		ThreadPool.GetAvailableThreads(out var workerThreads, out var completionPortThreads);
		ThreadPool.GetMaxThreads(out var workerThreads2, out var completionPortThreads2);
		return new FreezeReportPayload
		{
			IncidentId = incidentId,
			Utc = DateTime.UtcNow.ToString("o"),
			Detail = detail,
			MainHeartbeatAgeMs = MainThreadFlightTracker.MainHeartbeatAgeMs(),
			SchedulerPulseAgeMs = MainThreadFlightTracker.SchedulerPulseAgeMs(),
			ActiveFrameAgeMs = MainThreadFlightTracker.ActiveFrameAgeMs(),
			CurrentFlight = MainThreadFlightTracker.CurrentFlight(),
			CallerChain = MainThreadFlightTracker.FormatChain(),
			RecentFlights = MainThreadFlightTracker.FormatSnapshot(16),
			LagSummary = MainThreadLagTracker.FormatSummary(),
			MainPending = MainThreadFlightTracker.MainPending,
			MainRunning = MainThreadFlightTracker.MainRunning,
			MainOldestPendingAgeMs = MainThreadFlightTracker.OldestPendingAgeMs(),
			TaskQueueDepth = SafeDepth(_taskDepth),
			SyncDepth = TaskQueue.SyncDepth,
			AsyncDepth = TaskQueue.AsyncDepth,
			SyncRunning = TaskQueue.SyncRunning,
			AsyncInFlight = TaskQueue.AsyncInFlight,
			AsyncMaxInFlight = TaskQueue.MaxInFlight,
			SyncOldestAgeMs = TaskQueue.SyncOldestAgeMs(),
			AsyncOldestAgeMs = TaskQueue.AsyncOldestAgeMs(),
			TaskQueueLanes = TaskQueue.FormatLaneSummary(),
			TaskQueueInFlight = TaskQueue.FormatInFlightSummary(),
			InventoryDepth = SafeDepth(_itemDepth),
			DispCriticalDepth = MainThreadDispatcher.CriticalDepth,
			DispCriticalHardLimit = MainThreadDispatcher.CriticalHardLimit,
			DispBlockedProducers = MainThreadDispatcher.BlockedProducers,
			DispAbandonedTasks = MainThreadDispatcher.AbandonedTasks,
			DispMaxCriticalDepth = MainThreadDispatcher.MaxObservedCriticalDepth,
			DispRecoveryDrain = (MainThreadDispatcher.RecoveryDrainActive ? 1 : 0),
			DispQueueCount = MainThreadDispatcher.CriticalQueueCount,
			DispBulkDepth = MainThreadDispatcher.BulkDepth,
			DispReservedDepth = MainThreadDispatcher.ReservedDepth,
			DispInvariantViolations = MainThreadDispatcher.InvariantViolations,
			DispBlockedWaitMs = MainThreadDispatcher.BlockedWaitMs,
			DispHealth = MainThreadDispatcher.Health.ToString(),
			ThreadPoolWorkersAvailable = workerThreads,
			ThreadPoolWorkersMax = workerThreads2,
			ThreadPoolIoAvailable = completionPortThreads,
			ThreadPoolIoMax = completionPortThreads2,
			FrozenSinceTick = Interlocked.Read(ref _frozenSinceTick),
			NowTick = nowTick,
			Pid = pid
		};
	}

	private static string IncidentsDirectory(string latestPath)
	{
		string text = Path.GetDirectoryName(latestPath);
		if (string.IsNullOrEmpty(text))
		{
			text = ".";
		}
		return Path.Combine(text, "freeze-reports");
	}

	private static void RetainIncidents(string dir)
	{
		string[] files;
		try
		{
			files = Directory.GetFiles(dir, "*.json");
		}
		catch
		{
			return;
		}
		if (files.Length <= 32)
		{
			return;
		}
		Array.Sort(files, (string a, string b) => File.GetLastWriteTimeUtc(a).CompareTo(File.GetLastWriteTimeUtc(b)));
		int num = files.Length - 32;
		for (int num2 = 0; num2 < num; num2++)
		{
			try
			{
				File.Delete(files[num2]);
			}
			catch
			{
			}
		}
	}

	private static int SafeDepth(Func<int>? f)
	{
		try
		{
			return f?.Invoke() ?? (-1);
		}
		catch
		{
			return -1;
		}
	}

	private static void AtomicReplace(string tmp, string path)
	{
		try
		{
			using FileStream fileStream = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			using FileStream destination = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read | FileShare.Delete);
			fileStream.CopyTo(destination);
		}
		catch
		{
		}
		try
		{
			if (File.Exists(tmp))
			{
				File.Delete(tmp);
			}
		}
		catch
		{
		}
	}
}
