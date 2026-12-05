using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public static class TaskQueue
{
	private sealed class StampedAsync
	{
		public Func<CancellationToken, Task> Work = (CancellationToken _) => Task.CompletedTask;

		public long EnqueueTick;

		public string Id = "?";

		public TaskQueueLane Lane;

		public int PlayerId = -1;

		public long SessionGeneration;

		public string? CoalesceKey;

		public CancellationTokenSource? LinkedCts;

		public CancellationToken ExternalToken;

		public int DeadlineMs;

		public TaskQueueWorkPolicy Policy;
	}

	private sealed class InFlightEntry
	{
		public TaskQueueLane Lane;

		public string Id = "?";

		public long EnqueueTick;

		public long StartTick;

		public int PlayerId = -1;

		public string? StableKey;

		public TaskQueueWorkPolicy Policy;
	}

	private sealed class CallerStats
	{
		public long Accepted;

		public long Coalesced;

		public long Rejected;

		public long Completed;

		public long Faulted;

		public long Cancelled;

		public long TimedOut;
	}

	private static readonly nLog Log = new nLog("TaskQueue");

	private static readonly ConcurrentQueue<StampedAsync>[] AsyncQueues = new ConcurrentQueue<StampedAsync>[4]
	{
		new ConcurrentQueue<StampedAsync>(),
		new ConcurrentQueue<StampedAsync>(),
		new ConcurrentQueue<StampedAsync>(),
		new ConcurrentQueue<StampedAsync>()
	};

	private static readonly SemaphoreSlim[] AsyncSignals = new SemaphoreSlim[4]
	{
		new SemaphoreSlim(0),
		new SemaphoreSlim(0),
		new SemaphoreSlim(0),
		new SemaphoreSlim(0)
	};

	private static readonly object AdmissionGate = new object();

	private static readonly ConcurrentDictionary<string, byte> CoalesceKeys = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<long, InFlightEntry> InFlight = new ConcurrentDictionary<long, InFlightEntry>();

	private static readonly ConcurrentDictionary<string, CallerStats> CallerCounters = new ConcurrentDictionary<string, CallerStats>(StringComparer.Ordinal);

	private const int MaxCallerCounters = 4096;

	private static int _started;

	private static int _maxInFlight = 40;

	private static int _lifecycleBudget = 8;

	private static int _durabilityBudget = 8;

	private static int _defaultBudget = 16;

	private static int _bulkBudget = 8;

	private static int _lifecycleDepthCap = 256;

	private static int _durabilityDepthCap = 512;

	private static int _defaultDepthCap = 2048;

	private static int _bulkDepthCap = 1024;

	private static int _lifecycleReserved;

	private static int _durabilityReserved;

	private static int _defaultReserved;

	private static int _bulkReserved;

	private static int _lifecycleInFlight;

	private static int _durabilityInFlight;

	private static int _defaultInFlight;

	private static int _bulkInFlight;

	private static long _completed;

	private static long _faulted;

	private static long _cancelled;

	private static long _timedOut;

	private static long _rejected;

	private static long _coalesced;

	private static long _lifecycleOldestTick;

	private static long _durabilityOldestTick;

	private static long _defaultOldestTick;

	private static long _bulkOldestTick;

	private static long _inFlightSeq;

	private static long _lastRejectSummaryTick;

	private static long _rejectSinceSummary;

	private static int _acceptState;

	private static int _faultControlsEnabled;

	private static readonly int[] FaultRejectNext = new int[4];

	private static readonly int[] FaultHoldLane = new int[4];

	private static readonly TaskCompletionSource<bool>[] FaultLaneReleased = new TaskCompletionSource<bool>[4]
	{
		CompletedSignal(),
		CompletedSignal(),
		CompletedSignal(),
		CompletedSignal()
	};

	private const int RejectSummaryIntervalMs = 5000;

	private const int DefaultLaneMaxRunMs = 15000;

	private const int BulkLaneMaxRunMs = 120000;

	private static int _orphaned;

	private const int MaxDetachedWork = 16;

	public static int OrphanedWork => Volatile.Read(ref _orphaned);

	public static int SyncDepth => 0;

	public static int AsyncDepth => LifecycleDepth + DefaultDepth + BulkDepth + DurabilityDepth;

	public static int LifecycleDepth => Volatile.Read(ref _lifecycleReserved);

	public static int DefaultDepth => Volatile.Read(ref _defaultReserved);

	public static int BulkDepth => Volatile.Read(ref _bulkReserved);

	public static int DurabilityDepth => Volatile.Read(ref _durabilityReserved);

	public static int Depth => SyncDepth + AsyncDepth;

	public static int AliveWorkers => 0;

	public static int BusyWorkers => 0;

	public static int SyncRunning => 0;

	public static int AsyncInFlight => Volatile.Read(ref _lifecycleInFlight) + Volatile.Read(ref _durabilityInFlight) + Volatile.Read(ref _defaultInFlight) + Volatile.Read(ref _bulkInFlight);

	public static int LifecycleInFlight => Volatile.Read(ref _lifecycleInFlight);

	public static int DurabilityInFlight => Volatile.Read(ref _durabilityInFlight);

	public static int DefaultInFlight => Volatile.Read(ref _defaultInFlight);

	public static int BulkInFlight => Volatile.Read(ref _bulkInFlight);

	public static int MaxInFlight => Volatile.Read(ref _maxInFlight);

	public static long Completed => Interlocked.Read(ref _completed);

	public static long Faulted => Interlocked.Read(ref _faulted);

	public static long Cancelled => Interlocked.Read(ref _cancelled);

	public static long TimedOut => Interlocked.Read(ref _timedOut);

	public static long Rejected => Interlocked.Read(ref _rejected);

	public static long Coalesced => Interlocked.Read(ref _coalesced);

	public static bool IsStopping => Volatile.Read(ref _acceptState) != 0;

	public static bool FaultControlsEnabled => Volatile.Read(ref _faultControlsEnabled) != 0;

	public static int AsyncInFlightWork
	{
		get
		{
			CountInFlightByLane(out var lifecycle, out var durability, out var def, out var bulk, out var _);
			return lifecycle + durability + def + bulk;
		}
	}

	private static async Task ObserveOrphanAsync(Task workTask, StampedAsync item, long flightId, CancellationTokenSource? linked, CancellationTokenSource? deadlineCts)
	{
		try
		{
			await workTask.ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception arg)
		{
			Interlocked.Increment(ref _faulted);
			Log.Write($"TaskQueue orphan finish lane={item.Lane} id={item.Id}: {arg}");
		}
		finally
		{
			ReleaseWork(item, flightId, linked, deadlineCts);
			Interlocked.Decrement(ref _orphaned);
		}
	}

	private static void ReleaseWork(StampedAsync item, long flightId, CancellationTokenSource? linked, CancellationTokenSource? deadlineCts)
	{
		lock (AdmissionGate)
		{
			InFlight.TryRemove(flightId, out InFlightEntry _);
			DecrementInFlight(item.Lane);
			if (!string.IsNullOrEmpty(item.CoalesceKey))
			{
				CoalesceKeys.TryRemove(item.CoalesceKey, out var _);
			}
		}
		linked?.Dispose();
		deadlineCts?.Dispose();
	}

	public static int Capacity(TaskQueueLane lane)
	{
		return lane switch
		{
			TaskQueueLane.Lifecycle => Volatile.Read(ref _lifecycleDepthCap), 
			TaskQueueLane.Durability => Volatile.Read(ref _durabilityDepthCap), 
			TaskQueueLane.Bulk => Volatile.Read(ref _bulkDepthCap), 
			_ => Volatile.Read(ref _defaultDepthCap), 
		};
	}

	public static long SyncOldestAgeMs()
	{
		return 0L;
	}

	public static long AsyncOldestAgeMs()
	{
		long[] array = new long[4]
		{
			QueueOldestAge(AsyncQueues[0]),
			QueueOldestAge(AsyncQueues[3]),
			QueueOldestAge(AsyncQueues[1]),
			QueueOldestAge(AsyncQueues[2])
		};
		long num = 0L;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] > num)
			{
				num = array[i];
			}
		}
		return num;
	}

	public static long LifecycleOldestAgeMs()
	{
		return QueueOldestAge(AsyncQueues[0]);
	}

	public static long DurabilityOldestAgeMs()
	{
		return QueueOldestAge(AsyncQueues[3]);
	}

	public static long DefaultOldestAgeMs()
	{
		return QueueOldestAge(AsyncQueues[1]);
	}

	public static long BulkOldestAgeMs()
	{
		return QueueOldestAge(AsyncQueues[2]);
	}

	public static void ConfigureMaxInFlight(int max)
	{
		if (Volatile.Read(ref _started) == 0)
		{
			if (max < 16)
			{
				max = 16;
			}
			if (max > 256)
			{
				max = 256;
			}
			Interlocked.Exchange(ref _maxInFlight, max);
			int num = Math.Max(4, max / 5);
			int num2 = Math.Max(4, max / 5);
			int num3 = Math.Max(4, max / 5);
			int value = Math.Max(4, max - num - num2 - num3);
			Interlocked.Exchange(ref _lifecycleBudget, num);
			Interlocked.Exchange(ref _durabilityBudget, num2);
			Interlocked.Exchange(ref _defaultBudget, value);
			Interlocked.Exchange(ref _bulkBudget, num3);
		}
	}

	public static void ConfigureFaultControls(bool enabled)
	{
		Interlocked.Exchange(ref _faultControlsEnabled, enabled ? 1 : 0);
		if (!enabled)
		{
			for (int i = 0; i < FaultHoldLane.Length; i++)
			{
				ReleaseFaultLane((TaskQueueLane)i);
			}
		}
	}

	public static bool RejectNext(TaskQueueLane lane, int count)
	{
		if (!FaultControlsEnabled || count < 1)
		{
			return false;
		}
		Interlocked.Add(ref FaultRejectNext[(uint)lane], count);
		return true;
	}

	public static bool HoldFaultLane(TaskQueueLane lane)
	{
		if (!FaultControlsEnabled)
		{
			return false;
		}
		lock (AdmissionGate)
		{
			if (Volatile.Read(ref FaultHoldLane[(uint)lane]) != 0)
			{
				return true;
			}
			FaultLaneReleased[(uint)lane] = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			Volatile.Write(ref FaultHoldLane[(uint)lane], 1);
		}
		return true;
	}

	public static bool ReleaseFaultLane(TaskQueueLane lane)
	{
		TaskCompletionSource<bool> taskCompletionSource;
		lock (AdmissionGate)
		{
			Volatile.Write(ref FaultHoldLane[(uint)lane], 0);
			taskCompletionSource = FaultLaneReleased[(uint)lane];
		}
		taskCompletionSource.TrySetResult(result: true);
		return true;
	}

	public static void Start()
	{
		if (Interlocked.Exchange(ref _started, 1) != 1)
		{
			ThreadPool.GetMinThreads(out var workerThreads, out var completionPortThreads);
			ThreadPool.SetMinThreads(Math.Max(workerThreads, Volatile.Read(ref _maxInFlight) * 2 + 32), Math.Max(completionPortThreads, 64));
			for (int i = 0; i < Volatile.Read(ref _lifecycleBudget); i++)
			{
				AsyncConsumer(TaskQueueLane.Lifecycle);
			}
			for (int j = 0; j < Volatile.Read(ref _durabilityBudget); j++)
			{
				AsyncConsumer(TaskQueueLane.Durability);
			}
			for (int k = 0; k < Volatile.Read(ref _defaultBudget); k++)
			{
				AsyncConsumer(TaskQueueLane.Default);
			}
			for (int l = 0; l < Volatile.Read(ref _bulkBudget); l++)
			{
				AsyncConsumer(TaskQueueLane.Bulk);
			}
			Log.Write($"TaskQueue started lifecycle={_lifecycleBudget} durability={_durabilityBudget} default={_defaultBudget} bulk={_bulkBudget}");
		}
	}

	public static TaskQueueAdmitResult Enqueue(Action action)
	{
		return EnqueueSync(action, "sync", "Enqueue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvoSDK\\TaskQueue.cs", 354);
	}

	public static TaskQueueAdmitResult EnqueueSync(Action action, string? id = null, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return EnqueueDefault((CancellationToken _) =>
		{
			action();
			return Task.CompletedTask;
		}, id, -1, 0L, default, 0, TaskQueueWorkPolicy.ExecuteAll, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult EnqueueLifecycle(Func<CancellationToken, Task> action, string? id = null, int playerId = -1, long sessionGeneration = 0L, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return EnqueueAsync(TaskQueueLane.Lifecycle, action, id ?? FormatCaller(callerMember, callerFile, callerLine), playerId, sessionGeneration, null, cancellationToken, deadlineMs, policy);
	}

	public static TaskQueueAdmitResult EnqueueDurability(Func<CancellationToken, Task> action, string? coalesceKey = null, string? id = null, int playerId = -1, long sessionGeneration = 0L, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.SingleFlightJoin, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return EnqueueAsync(TaskQueueLane.Durability, action, id ?? FormatCaller(callerMember, callerFile, callerLine), playerId, sessionGeneration, coalesceKey, cancellationToken, deadlineMs, policy);
	}

	public static TaskQueueAdmitResult EnqueueDefault(Func<CancellationToken, Task> action, string? id = null, int playerId = -1, long sessionGeneration = 0L, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0, string? coalesceKey = null)
	{
		return EnqueueAsync(TaskQueueLane.Default, action, id ?? FormatCaller(callerMember, callerFile, callerLine), playerId, sessionGeneration, coalesceKey, cancellationToken, deadlineMs, policy);
	}

	public static TaskQueueAdmitResult EnqueueBulk(Func<CancellationToken, Task> action, string? coalesceKey = null, string? id = null, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.SingleFlightJoin, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return EnqueueAsync(TaskQueueLane.Bulk, action, id ?? FormatCaller(callerMember, callerFile, callerLine), -1, 0L, coalesceKey, cancellationToken, deadlineMs, policy);
	}

	public static TaskQueueWorkSnapshot[] SnapshotInFlight(int max = 16)
	{
		if (max < 1)
		{
			max = 1;
		}
		long tickCount = Environment.TickCount64;
		List<TaskQueueWorkSnapshot> list = new List<TaskQueueWorkSnapshot>(Math.Min(max, InFlight.Count));
		foreach (KeyValuePair<long, InFlightEntry> item in InFlight)
		{
			InFlightEntry value = item.Value;
			if (value.Policy != TaskQueueWorkPolicy.DropTelemetry)
			{
				list.Add(new TaskQueueWorkSnapshot(value.Lane, value.Id, Math.Max(0L, tickCount - value.EnqueueTick), Math.Max(0L, tickCount - value.StartTick), value.PlayerId, value.StableKey));
			}
		}
		list.Sort((TaskQueueWorkSnapshot a, TaskQueueWorkSnapshot b) => b.RunAgeMs.CompareTo(a.RunAgeMs));
		if (list.Count > max)
		{
			list.RemoveRange(max, list.Count - max);
		}
		return list.ToArray();
	}

	public static int CountDropTelemetryInFlight()
	{
		int num = 0;
		foreach (KeyValuePair<long, InFlightEntry> item in InFlight)
		{
			if (item.Value.Policy == TaskQueueWorkPolicy.DropTelemetry)
			{
				num++;
			}
		}
		return num;
	}

	public static void CountInFlightByLane(out int lifecycle, out int durability, out int def, out int bulk, out int daemon)
	{
		lifecycle = 0;
		durability = 0;
		def = 0;
		bulk = 0;
		daemon = 0;
		foreach (KeyValuePair<long, InFlightEntry> item in InFlight)
		{
			InFlightEntry value = item.Value;
			if (value.Policy == TaskQueueWorkPolicy.DropTelemetry)
			{
				daemon++;
				continue;
			}
			switch (value.Lane)
			{
			case TaskQueueLane.Lifecycle:
				lifecycle++;
				break;
			case TaskQueueLane.Durability:
				durability++;
				break;
			case TaskQueueLane.Bulk:
				bulk++;
				break;
			default:
				def++;
				break;
			}
		}
	}

	public static string FormatInFlightSummary(int max = 8)
	{
		TaskQueueWorkSnapshot[] array = SnapshotInFlight(max);
		CountInFlightByLane(out var _, out var _, out var _, out var _, out var daemon);
		if (array.Length == 0 && daemon == 0)
		{
			return "inFlight=-";
		}
		StringBuilder stringBuilder = new StringBuilder(160);
		stringBuilder.Append("inFlight=");
		if (array.Length == 0)
		{
			stringBuilder.Append('-');
		}
		for (int i = 0; i < array.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			TaskQueueWorkSnapshot taskQueueWorkSnapshot = array[i];
			stringBuilder.Append(LaneTag(taskQueueWorkSnapshot.Lane)).Append(':').Append(taskQueueWorkSnapshot.Id)
				.Append(":run=")
				.Append(taskQueueWorkSnapshot.RunAgeMs)
				.Append("ms");
			if (taskQueueWorkSnapshot.PlayerId >= 0)
			{
				stringBuilder.Append(":p=").Append(taskQueueWorkSnapshot.PlayerId);
			}
			if (!string.IsNullOrEmpty(taskQueueWorkSnapshot.StableKey))
			{
				stringBuilder.Append(":k=").Append(taskQueueWorkSnapshot.StableKey);
			}
		}
		if (daemon > 0)
		{
			stringBuilder.Append(" daemon=").Append(daemon);
		}
		return stringBuilder.ToString();
	}

	public static string FormatLaneSummary()
	{
		CountInFlightByLane(out var lifecycle, out var durability, out var def, out var bulk, out var _);
		return $"lanes L={LifecycleDepth}/{lifecycle}/{_lifecycleBudget} Q={LifecycleOldestAgeMs()}ms " + $"U={DurabilityDepth}/{durability}/{_durabilityBudget} Q={DurabilityOldestAgeMs()}ms " + $"D={DefaultDepth}/{def}/{_defaultBudget} Q={DefaultOldestAgeMs()}ms " + $"B={BulkDepth}/{bulk}/{_bulkBudget} Q={BulkOldestAgeMs()}ms " + $"rej={Rejected} coal={Coalesced} cancel={Cancelled} to={TimedOut} orphan={OrphanedWork}";
	}

	public static string FormatTopCallers(int max = 6)
	{
		if (max < 1)
		{
			max = 1;
		}
		List<(string, long, long, long)> list = new List<(string, long, long, long)>();
		foreach (KeyValuePair<string, CallerStats> callerCounter in CallerCounters)
		{
			CallerStats value = callerCounter.Value;
			long num = Interlocked.Read(ref value.Rejected);
			long num2 = Interlocked.Read(ref value.Accepted);
			long num3 = Interlocked.Read(ref value.Coalesced);
			if (num != 0L || num2 != 0L || num3 != 0L)
			{
				list.Add((callerCounter.Key, num, num2, num3));
			}
		}
		list.Sort(((string Id, long Rejected, long Accepted, long Coalesced) a, (string Id, long Rejected, long Accepted, long Coalesced) b) =>
		{
			int num6 = b.Rejected.CompareTo(a.Rejected);
			return (num6 == 0) ? b.Accepted.CompareTo(a.Accepted) : num6;
		});
		if (list.Count == 0)
		{
			return "callers=-";
		}
		StringBuilder stringBuilder = new StringBuilder(128);
		stringBuilder.Append("callers=");
		int num4 = Math.Min(max, list.Count);
		for (int num5 = 0; num5 < num4; num5++)
		{
			if (num5 > 0)
			{
				stringBuilder.Append(',');
			}
			(string, long, long, long) tuple = list[num5];
			stringBuilder.Append(tuple.Item1).Append(":a=").Append(tuple.Item3)
				.Append(":c=")
				.Append(tuple.Item4)
				.Append(":r=")
				.Append(tuple.Item2);
		}
		return stringBuilder.ToString();
	}

	private static TaskQueueAdmitResult EnqueueAsync(TaskQueueLane lane, Func<CancellationToken, Task> action, string id, int playerId, long sessionGeneration, string? coalesceKey, CancellationToken cancellationToken, int deadlineMs, TaskQueueWorkPolicy policy)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		EnsureStarted();
		if (ConsumeFaultReject(lane))
		{
			return Reject(lane, id);
		}
		string text = (string.IsNullOrEmpty(coalesceKey) ? null : $"{(byte)lane}:{(byte)policy}:{coalesceKey}");
		bool flag = policy == TaskQueueWorkPolicy.SingleFlightJoin || policy == TaskQueueWorkPolicy.MergePending;
		long tickCount = Environment.TickCount64;
		bool flag2 = false;
		bool flag3 = false;
		lock (AdmissionGate)
		{
			if (Volatile.Read(ref _acceptState) == 2 || (Volatile.Read(ref _acceptState) == 1 && lane != TaskQueueLane.Durability))
			{
				return Reject(lane, id);
			}
			if (((text != null) & flag) && !CoalesceKeys.TryAdd(text, 0))
			{
				flag2 = true;
			}
			else if (TryReserveLane(lane))
			{
				AsyncQueues[(uint)lane].Enqueue(new StampedAsync
				{
					Work = action,
					EnqueueTick = tickCount,
					Id = (string.IsNullOrEmpty(id) ? "?" : id),
					Lane = lane,
					PlayerId = playerId,
					SessionGeneration = sessionGeneration,
					CoalesceKey = text,
					ExternalToken = cancellationToken,
					DeadlineMs = deadlineMs,
					Policy = policy
				});
				flag3 = true;
			}
			else if (text != null)
			{
				CoalesceKeys.TryRemove(text, out var _);
			}
		}
		if (flag2)
		{
			Interlocked.Increment(ref _coalesced);
			NoteCaller(id, (CallerStats s) =>
			{
				Interlocked.Increment(ref s.Coalesced);
			});
			return TaskQueueAdmitResult.Coalesced;
		}
		if (!flag3)
		{
			return Reject(lane, id);
		}
		NoteOldest(ref OldestTickRef(lane), tickCount);
		AsyncSignals[(uint)lane].Release();
		NoteCaller(id, (CallerStats s) =>
		{
			Interlocked.Increment(ref s.Accepted);
		});
		return TaskQueueAdmitResult.Accepted;
	}

	private static void NoteReject(TaskQueueLane lane, string id)
	{
		Interlocked.Increment(ref _rejectSinceSummary);
		long tickCount = Environment.TickCount64;
		long num = Interlocked.Read(ref _lastRejectSummaryTick);
		if ((num == 0L || tickCount - num >= 5000) && Interlocked.CompareExchange(ref _lastRejectSummaryTick, tickCount, num) == num)
		{
			long num2 = Interlocked.Exchange(ref _rejectSinceSummary, 0L);
			Log.Write($"TaskQueue reject lane={lane} id={id} depth={LaneDepth(lane)} sinceSummary={num2} {FormatTopCallers()}", nLog.Type.Warn);
		}
	}

	private static TaskQueueAdmitResult Reject(TaskQueueLane lane, string id)
	{
		Interlocked.Increment(ref _rejected);
		NoteCaller(id, (CallerStats s) =>
		{
			Interlocked.Increment(ref s.Rejected);
		});
		NoteReject(lane, id);
		return TaskQueueAdmitResult.Rejected;
	}

	private static bool TryReserveLane(TaskQueueLane lane)
	{
		int cap = lane switch
		{
			TaskQueueLane.Lifecycle => _lifecycleDepthCap, 
			TaskQueueLane.Durability => _durabilityDepthCap, 
			TaskQueueLane.Bulk => _bulkDepthCap, 
			_ => _defaultDepthCap, 
		};
		return TryReserve(ref ReservedRef(lane), cap);
	}

	private static bool TryReserve(ref int reserved, int cap)
	{
		int num;
		do
		{
			num = Volatile.Read(ref reserved);
			if (num >= cap)
			{
				return false;
			}
		}
		while (Interlocked.CompareExchange(ref reserved, num + 1, num) != num);
		return true;
	}

	private static int LaneDepth(TaskQueueLane lane)
	{
		return Volatile.Read(ref ReservedRef(lane));
	}

	private static ref int ReservedRef(TaskQueueLane lane)
	{
		switch (lane)
		{
		case TaskQueueLane.Lifecycle:
			return ref _lifecycleReserved;
		case TaskQueueLane.Durability:
			return ref _durabilityReserved;
		case TaskQueueLane.Bulk:
			return ref _bulkReserved;
		default:
			return ref _defaultReserved;
		}
	}

	private static ref long OldestTickRef(TaskQueueLane lane)
	{
		switch (lane)
		{
		case TaskQueueLane.Lifecycle:
			return ref _lifecycleOldestTick;
		case TaskQueueLane.Durability:
			return ref _durabilityOldestTick;
		case TaskQueueLane.Bulk:
			return ref _bulkOldestTick;
		default:
			return ref _defaultOldestTick;
		}
	}

	private static void EnsureStarted()
	{
		if (Volatile.Read(ref _started) == 0)
		{
			Start();
		}
	}

	private static async Task AsyncConsumer(TaskQueueLane lane)
	{
		SemaphoreSlim signal = AsyncSignals[(uint)lane];
		ConcurrentQueue<StampedAsync> queue = AsyncQueues[(uint)lane];
		while (true)
		{
			try
			{
				await signal.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				await Volatile.Read(ref FaultLaneReleased[(uint)lane]).Task.ConfigureAwait(continueOnCapturedContext: false);
				StampedAsync item;
				long flightId;
				long tickCount;
				lock (AdmissionGate)
				{
					if (!queue.TryDequeue(out StampedAsync result))
					{
						continue;
					}
					item = result;
					Interlocked.Decrement(ref ReservedRef(lane));
					if (queue.IsEmpty)
					{
						Interlocked.Exchange(ref OldestTickRef(lane), 0L);
					}
					IncrementInFlight(lane);
					flightId = Interlocked.Increment(ref _inFlightSeq);
					tickCount = Environment.TickCount64;
					InFlight[flightId] = new InFlightEntry
					{
						Lane = lane,
						Id = item.Id,
						EnqueueTick = item.EnqueueTick,
						StartTick = tickCount,
						PlayerId = item.PlayerId,
						StableKey = item.CoalesceKey,
						Policy = item.Policy
					};
					goto IL_0244;
				}
				IL_0244:
				CancellationTokenSource linked = null;
				CancellationTokenSource deadlineCts = null;
				bool detached = false;
				try
				{
					if (item.DeadlineMs <= 0)
					{
						goto IL_032d;
					}
					long num = ((item.Policy == TaskQueueWorkPolicy.MustRun) ? item.DeadlineMs : (item.DeadlineMs - Math.Max(0L, tickCount - item.EnqueueTick)));
					if (num <= 0)
					{
						Interlocked.Increment(ref _timedOut);
						NoteCaller(item.Id, (CallerStats s) =>
						{
							Interlocked.Increment(ref s.TimedOut);
						});
						continue;
					}
					deadlineCts = new CancellationTokenSource((int)((num > int.MaxValue) ? int.MaxValue : num));
					goto IL_032d;
					IL_032d:
					if (deadlineCts == null && (lane == TaskQueueLane.Default || lane == TaskQueueLane.Bulk))
					{
						deadlineCts = new CancellationTokenSource((lane == TaskQueueLane.Default) ? 15000 : 120000);
					}
					if (item.ExternalToken.CanBeCanceled && deadlineCts != null)
					{
						linked = CancellationTokenSource.CreateLinkedTokenSource(item.ExternalToken, deadlineCts.Token);
					}
					else if (item.ExternalToken.CanBeCanceled)
					{
						linked = CancellationTokenSource.CreateLinkedTokenSource(item.ExternalToken);
					}
					else if (deadlineCts != null)
					{
						linked = CancellationTokenSource.CreateLinkedTokenSource(deadlineCts.Token);
					}
					item.LinkedCts = linked;
					CancellationToken token = linked?.Token ?? item.ExternalToken;
					if (token.IsCancellationRequested && item.Policy != TaskQueueWorkPolicy.MustRun)
					{
						Interlocked.Increment(ref _cancelled);
						NoteCaller(item.Id, (CallerStats s) =>
						{
							Interlocked.Increment(ref s.Cancelled);
						});
						continue;
					}
					int wallMs = 0;
					if (lane == TaskQueueLane.Default)
					{
						wallMs = ((item.DeadlineMs > 0) ? Math.Min(item.DeadlineMs, 15000) : 15000);
					}
					else if (item.DeadlineMs > 0)
					{
						wallMs = item.DeadlineMs;
					}
					else if (lane == TaskQueueLane.Bulk)
					{
						wallMs = 120000;
					}
					Func<CancellationToken, Task> work = item.Work;
					Task workTask = Task.Run(async () =>
					{
						using (SqlExecutionScope.Enter(token))
						{
							if (MainThreadGuard.IsRageMainThread)
							{
								await Task.Factory.StartNew(() => work(token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap().ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								await work(token).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
					});
					if (wallMs > 0)
					{
						Task task = Task.Delay(wallMs);
						if (await Task.WhenAny(workTask, task).ConfigureAwait(continueOnCapturedContext: false) != workTask)
						{
							try
							{
								linked?.Cancel();
							}
							catch
							{
							}
							Interlocked.Increment(ref _timedOut);
							NoteCaller(item.Id, (CallerStats s) =>
							{
								Interlocked.Increment(ref s.TimedOut);
							});
							Log.Write($"TaskQueue overrun lane={lane} id={item.Id} wall={wallMs}ms player={item.PlayerId}", nLog.Type.Warn);
							if (Interlocked.Increment(ref _orphaned) <= 16)
							{
								detached = true;
								ObserveOrphanAsync(workTask, item, flightId, linked, deadlineCts);
							}
							else
							{
								Interlocked.Decrement(ref _orphaned);
								await workTask.ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						else
						{
							await workTask.ConfigureAwait(continueOnCapturedContext: false);
							Interlocked.Increment(ref _completed);
							NoteCaller(item.Id, (CallerStats s) =>
							{
								Interlocked.Increment(ref s.Completed);
							});
						}
					}
					else
					{
						await workTask.ConfigureAwait(continueOnCapturedContext: false);
						Interlocked.Increment(ref _completed);
						NoteCaller(item.Id, (CallerStats s) =>
						{
							Interlocked.Increment(ref s.Completed);
						});
					}
				}
				catch (OperationCanceledException)
				{
					if (deadlineCts != null && deadlineCts.IsCancellationRequested && (!item.ExternalToken.CanBeCanceled || !item.ExternalToken.IsCancellationRequested))
					{
						Interlocked.Increment(ref _timedOut);
						NoteCaller(item.Id, (CallerStats s) =>
						{
							Interlocked.Increment(ref s.TimedOut);
						});
					}
					else
					{
						Interlocked.Increment(ref _cancelled);
						NoteCaller(item.Id, (CallerStats s) =>
						{
							Interlocked.Increment(ref s.Cancelled);
						});
					}
				}
				catch (Exception arg)
				{
					Interlocked.Increment(ref _faulted);
					NoteCaller(item.Id, (CallerStats s) =>
					{
						Interlocked.Increment(ref s.Faulted);
					});
					Log.Write($"TaskQueue async Exception lane={lane} id={item.Id}: {arg}");
				}
				finally
				{
					if (!detached)
					{
						ReleaseWork(item, flightId, linked, deadlineCts);
					}
				}
				item = null;
			}
			catch (Exception arg2)
			{
				Log.Write($"TaskQueue async consumer Exception lane={lane}: {arg2}");
			}
		}
	}

	private static void IncrementInFlight(TaskQueueLane lane)
	{
		switch (lane)
		{
		case TaskQueueLane.Lifecycle:
			Interlocked.Increment(ref _lifecycleInFlight);
			break;
		case TaskQueueLane.Durability:
			Interlocked.Increment(ref _durabilityInFlight);
			break;
		case TaskQueueLane.Bulk:
			Interlocked.Increment(ref _bulkInFlight);
			break;
		default:
			Interlocked.Increment(ref _defaultInFlight);
			break;
		}
	}

	private static void DecrementInFlight(TaskQueueLane lane)
	{
		switch (lane)
		{
		case TaskQueueLane.Lifecycle:
			Interlocked.Decrement(ref _lifecycleInFlight);
			break;
		case TaskQueueLane.Durability:
			Interlocked.Decrement(ref _durabilityInFlight);
			break;
		case TaskQueueLane.Bulk:
			Interlocked.Decrement(ref _bulkInFlight);
			break;
		default:
			Interlocked.Decrement(ref _defaultInFlight);
			break;
		}
	}

	private static void NoteOldest(ref long slot, long tick)
	{
		long num;
		do
		{
			num = Interlocked.Read(ref slot);
		}
		while ((num == 0L || tick - num < 0) && Interlocked.CompareExchange(ref slot, tick, num) != num);
	}

	private static long OldestAge(long tick, int depth)
	{
		if (depth <= 0 || tick == 0L)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - tick);
	}

	private static long QueueOldestAge(ConcurrentQueue<StampedAsync> queue)
	{
		if (!queue.TryPeek(out StampedAsync result))
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - result.EnqueueTick);
	}

	private static void NoteCaller(string id, Action<CallerStats> mutate)
	{
		if (string.IsNullOrEmpty(id))
		{
			id = "?";
		}
		if (CallerCounters.Count >= 4096 && !CallerCounters.ContainsKey(id))
		{
			id = "other";
		}
		CallerStats orAdd = CallerCounters.GetOrAdd(id, (string _) => new CallerStats());
		mutate(orAdd);
	}

	public static void StopAccepting()
	{
		lock (AdmissionGate)
		{
			Interlocked.CompareExchange(ref _acceptState, 1, 0);
		}
	}

	private static bool IsShutdownWorkDrained()
	{
		CountInFlightByLane(out var lifecycle, out var durability, out var def, out var bulk, out var _);
		if (Depth == 0 && SyncRunning == 0 && lifecycle == 0 && durability == 0 && def == 0)
		{
			return bulk == 0;
		}
		return false;
	}

	public static async Task<bool> DrainAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken), bool closeDurabilityAdmission = true)
	{
		StopAccepting();
		long deadline = Environment.TickCount64 + Math.Max(1L, (long)timeout.TotalMilliseconds);
		while (!cancellationToken.IsCancellationRequested)
		{
			lock (AdmissionGate)
			{
				if (IsShutdownWorkDrained())
				{
					if (closeDurabilityAdmission)
					{
						Interlocked.Exchange(ref _acceptState, 2);
					}
					return true;
				}
			}
			if (Environment.TickCount64 >= deadline)
			{
				return false;
			}
			await Task.Delay(25, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return false;
	}

	private static string LaneTag(TaskQueueLane lane)
	{
		return lane switch
		{
			TaskQueueLane.Lifecycle => "L", 
			TaskQueueLane.Durability => "U", 
			TaskQueueLane.Bulk => "B", 
			_ => "D", 
		};
	}

	private static bool ConsumeFaultReject(TaskQueueLane lane)
	{
		if (!FaultControlsEnabled)
		{
			return false;
		}
		ref int reference = ref FaultRejectNext[(uint)lane];
		int num;
		do
		{
			num = Volatile.Read(ref reference);
			if (num <= 0)
			{
				return false;
			}
		}
		while (Interlocked.CompareExchange(ref reference, num - 1, num) != num);
		return true;
	}

	private static TaskCompletionSource<bool> CompletedSignal()
	{
		TaskCompletionSource<bool> taskCompletionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		taskCompletionSource.TrySetResult(result: true);
		return taskCompletionSource;
	}

	public static string FormatCaller(string? member, string? file, int line)
	{
		if (string.IsNullOrEmpty(file))
		{
			return member ?? "?";
		}
		string text = file;
		int num = Math.Max(text.LastIndexOf('/'), text.LastIndexOf('\\'));
		if (num >= 0 && num + 1 < text.Length)
		{
			text = text.Substring(num + 1);
		}
		return $"{text}:{line}#{member}";
	}
}
