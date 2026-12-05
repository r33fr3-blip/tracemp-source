using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;

namespace Redage.SDK;

public static class MainThreadDispatcher
{
	private sealed class WorkItem
	{
		public Action? Action;

		public Func<object?>? Func;

		public TaskCompletionSource<object?>? Tcs;

		public string Id = "?";

		public MainThreadFlightTracker.Kind Kind;

		public MainDispatchLane Lane;

		public string? CoalesceKey;

		public long EnqueueTick;

		public bool IsFunc;

		public bool Bulk;

		public int Cancelled;

		public CancellationTokenRegistration CancelReg;
	}

	public readonly struct DispatcherWindowSnapshot
	{
		public int CriticalDepth { get; init; }

		public int BackgroundDepth { get; init; }

		public long OldestCriticalAgeMs { get; init; }

		public long OldestBackgroundAgeMs { get; init; }

		public long CriticalLatencyAvgMs { get; init; }

		public long BackgroundLatencyAvgMs { get; init; }

		public long CriticalLatencyMaxMs { get; init; }

		public long BackgroundLatencyMaxMs { get; init; }

		public long CriticalWindowCount { get; init; }

		public long BackgroundWindowCount { get; init; }

		public long CoalescedTotal { get; init; }

		public long ExecutedCriticalTotal { get; init; }

		public long ExecutedBackgroundTotal { get; init; }

		public long OverloadAdmissionsTotal { get; init; }

		public long ThrottledProducersTotal { get; init; }

		public long OverloadAdmissionsWindow { get; init; }

		public long ThrottledProducersWindow { get; init; }

		public int OverflowDepth { get; init; }

		public long OverflowRejectedWindow { get; init; }

		public long BackgroundRejectedWindow { get; init; }

		public long BlockedProducersTotal { get; init; }

		public long AbandonedTasksTotal { get; init; }

		public int MaxObservedCriticalDepth { get; init; }

		public int CriticalHardLimit { get; init; }

		public int RecoveryDrain { get; init; }

		public int CriticalQueueCount { get; init; }

		public int BulkDepth { get; init; }

		public int ReservedDepth { get; init; }

		public long InvariantViolations { get; init; }

		public long BlockedWaitMs { get; init; }

		public string? Health { get; init; }

		public int ActiveDrains { get; init; }

		public override string ToString()
		{
			return $"dispWin critD={CriticalDepth} queue={CriticalQueueCount} bulk={BulkDepth} reserved={ReservedDepth} bgD={BackgroundDepth} " + $"critAge={OldestCriticalAgeMs} bgAge={OldestBackgroundAgeMs} " + $"critLatAvg={CriticalLatencyAvgMs} max={CriticalLatencyMaxMs} n={CriticalWindowCount} " + $"bgLatAvg={BackgroundLatencyAvgMs} max={BackgroundLatencyMaxMs} n={BackgroundWindowCount} " + $"execC={ExecutedCriticalTotal} execB={ExecutedBackgroundTotal} " + $"coalesce={CoalescedTotal} overload={OverloadAdmissionsTotal} overloadWin={OverloadAdmissionsWindow} throttle={ThrottledProducersTotal} throttleWin={ThrottledProducersWindow} overflow={OverflowDepth}/{4096} rejectedCriticalWin={OverflowRejectedWindow} rejectedBgWin={BackgroundRejectedWindow} blocked={BlockedProducersTotal} blockedMs={BlockedWaitMs} abandoned={AbandonedTasksTotal} maxDepth={MaxObservedCriticalDepth} hard={CriticalHardLimit} invariant={InvariantViolations} health={Health} recovery={RecoveryDrain} draining={ActiveDrains}";
		}
	}

	public const int DefaultBudgetMs = 8;

	public const int DefaultMaxCallbacks = 64;

	public const int DefaultCriticalSoftLimit = 2048;

	public const int DefaultCriticalHardLimit = 4096;

	public const int DefaultCriticalWeight = 3;

	public const int DefaultRecoveryBudgetMs = 32;

	public const int DefaultRecoveryMaxCallbacks = 256;

	public const int AdmissionThrottleMaxMs = 50;

	public const int DefaultReservedSlots = 64;

	private static readonly ConcurrentQueue<WorkItem> Critical = new ConcurrentQueue<WorkItem>();

	private static readonly ConcurrentQueue<WorkItem> Maintenance = new ConcurrentQueue<WorkItem>();

	private static int _criticalTurn;

	private static readonly ConcurrentDictionary<string, WorkItem> BackgroundByKey = new ConcurrentDictionary<string, WorkItem>(StringComparer.Ordinal);

	private static readonly ConcurrentQueue<string> BackgroundOrder = new ConcurrentQueue<string>();

	private static readonly nLog Log = new nLog("MainThreadDispatcher");

	private static int _pumpScheduled;

	private static int _activeDrains;

	private static int _budgetMs = 8;

	private static int _maxCallbacks = 64;

	private static int _criticalSoftLimit = 2048;

	private static int _criticalHardLimit = 4096;

	private static int _criticalWeight = 3;

	private static int _recoveryBudgetMs = 32;

	private static int _recoveryMaxCallbacks = 256;

	private static int _recoveryDrain;

	private static int _health = 0;

	private static int _bulkDepth;

	private static int _reservedSlots = 64;

	private static long _blockedWaitMs;

	private static long _invariantViolations;

	private static int _drainBias;

	private static long _coalesced;

	private static long _executed;

	private static long _executedCritical;

	private static long _executedBackground;

	private static long _overloadAdmissions;

	private static long _throttledProducers;

	private static long _blockedProducers;

	private static long _abandonedTasks;

	private static long _overflowParked;

	private static int _maxObservedCriticalDepth;

	private static readonly ConcurrentQueue<WorkItem> CriticalOverflow = new ConcurrentQueue<WorkItem>();

	public const int CriticalOverflowLimit = 4096;

	public const int BackgroundLimit = 1024;

	private static readonly object BackgroundAdmission = new object();

	private static long _backgroundRejected;

	private static int _overflowDepth;

	private static long _overflowRejected;

	private static long _lastOverloadLogTick;

	private static long _lastDrainTick;

	public const int BusySuppressMaxMs = 900000;

	private static readonly object AdmissionGate = new object();

	private static int _criticalDepth;

	private static int _backgroundDepth;

	private static long _oldestCriticalTick;

	private static long _oldestBackgroundTick;

	private static long _windowCritLatencyMax;

	private static long _windowBgLatencyMax;

	private static long _windowCritLatencySum;

	private static long _windowBgLatencySum;

	private static long _windowCritLatencyCount;

	private static long _windowBgLatencyCount;

	private static long _windowOverloadAdmissions;

	private static long _windowThrottledProducers;

	private static long _windowOverflowRejected;

	private static long _windowBackgroundRejected;

	[ThreadStatic]
	private static bool _draining;

	[ThreadStatic]
	private static int _nestedDrain;

	public static int MaintenanceDepth => Maintenance.Count;

	public static long BackgroundRejected => Interlocked.Read(ref _backgroundRejected);

	public static int OverflowDepth => Volatile.Read(ref _overflowDepth);

	public static long OverflowRejected => Interlocked.Read(ref _overflowRejected);

	public static long LastDrainTick => Interlocked.Read(ref _lastDrainTick);

	public static long ExecutedTotal => Interlocked.Read(ref _executed);

	public static bool IsDraining => _draining;

	public static int ActiveDrains => Volatile.Read(ref _activeDrains);

	public static int CriticalDepth => Volatile.Read(ref _criticalDepth);

	public static int BackgroundDepth => Volatile.Read(ref _backgroundDepth);

	public static long CoalescedCount => Interlocked.Read(ref _coalesced);

	public static long ExecutedCount => Interlocked.Read(ref _executed);

	public static long ExecutedCriticalCount => Interlocked.Read(ref _executedCritical);

	public static long ExecutedBackgroundCount => Interlocked.Read(ref _executedBackground);

	public static long OverloadAdmissions => Interlocked.Read(ref _overloadAdmissions);

	public static long ThrottledProducers => Interlocked.Read(ref _throttledProducers);

	public static long BlockedProducers => Interlocked.Read(ref _blockedProducers);

	public static long AbandonedTasks => Interlocked.Read(ref _abandonedTasks);

	public static long OverflowParked => Interlocked.Read(ref _overflowParked);

	public static int MaxObservedCriticalDepth => Volatile.Read(ref _maxObservedCriticalDepth);

	public static int CriticalSoftLimit => Volatile.Read(ref _criticalSoftLimit);

	public static int CriticalHardLimit => Volatile.Read(ref _criticalHardLimit);

	public static bool RecoveryDrainActive => Volatile.Read(ref _recoveryDrain) != 0;

	public static int CriticalQueueCount => Critical.Count + Maintenance.Count;

	public static int BulkDepth => Volatile.Read(ref _bulkDepth);

	public static int ReservedDepth => Math.Max(0, CriticalDepth - BulkDepth);

	public static long InvariantViolations => Interlocked.Read(ref _invariantViolations);

	public static long BlockedWaitMs => Interlocked.Read(ref _blockedWaitMs);

	public static MainThreadHealthState Health => (MainThreadHealthState)Volatile.Read(ref _health);

	public static long LastDrainAgeMs()
	{
		long num = Interlocked.Read(ref _lastDrainTick);
		if (num <= 0)
		{
			return -1L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static long OldestCriticalAgeMs()
	{
		if (Volatile.Read(ref _criticalDepth) <= 0 && Volatile.Read(ref _overflowDepth) <= 0)
		{
			return 0L;
		}
		WorkItem workItem = PeekOldestCritical();
		if (workItem != null)
		{
			return Math.Max(0L, Environment.TickCount64 - workItem.EnqueueTick);
		}
		return 0L;
	}

	public static long OldestBackgroundAgeMs()
	{
		if (Volatile.Read(ref _backgroundDepth) <= 0)
		{
			return 0L;
		}
		long num = Interlocked.Read(ref _oldestBackgroundTick);
		if (num > 0)
		{
			return Math.Max(0L, Environment.TickCount64 - num);
		}
		return 0L;
	}

	public static void Configure(int budgetMs, int maxCallbacks, int criticalSoftLimit = 0, int criticalWeight = 0, int criticalHardLimit = 0, int recoveryBudgetMs = 0, int recoveryMaxCallbacks = 0)
	{
		if (budgetMs < 1)
		{
			budgetMs = 8;
		}
		if (maxCallbacks < 1)
		{
			maxCallbacks = 64;
		}
		if (criticalSoftLimit < 64)
		{
			criticalSoftLimit = 2048;
		}
		if (criticalHardLimit < criticalSoftLimit)
		{
			criticalHardLimit = criticalSoftLimit * 2;
		}
		if (criticalWeight < 1)
		{
			criticalWeight = 3;
		}
		if (recoveryBudgetMs < budgetMs)
		{
			recoveryBudgetMs = 32;
		}
		if (recoveryMaxCallbacks < maxCallbacks)
		{
			recoveryMaxCallbacks = 256;
		}
		Volatile.Write(ref _budgetMs, budgetMs);
		Volatile.Write(ref _maxCallbacks, maxCallbacks);
		Volatile.Write(ref _criticalSoftLimit, criticalSoftLimit);
		Volatile.Write(ref _criticalHardLimit, criticalHardLimit);
		Volatile.Write(ref _criticalWeight, criticalWeight);
		Volatile.Write(ref _recoveryBudgetMs, recoveryBudgetMs);
		Volatile.Write(ref _recoveryMaxCallbacks, recoveryMaxCallbacks);
	}

	public static void SetHealth(MainThreadHealthState state)
	{
		Volatile.Write(ref _health, (int)state);
		ApplyRecovery(state, Volatile.Read(ref _criticalDepth));
	}

	public static void SetRecoveryDrain(bool active)
	{
		SetHealth(active ? MainThreadHealthState.Recovered : MainThreadHealthState.Healthy);
	}

	private static void ApplyRecovery(MainThreadHealthState state, int depth)
	{
		int num;
		switch (state)
		{
		case MainThreadHealthState.Healthy:
			num = ((depth > 16) ? 1 : 0);
			break;
		default:
			num = 0;
			break;
		case MainThreadHealthState.Suspect:
		case MainThreadHealthState.Frozen:
		case MainThreadHealthState.Recovered:
			num = 1;
			break;
		}
		bool flag = (byte)num != 0;
		Volatile.Write(ref _recoveryDrain, flag ? 1 : 0);
		if (flag)
		{
			EnsurePump();
		}
	}

	public static void EnqueueCritical(Action action, string? id = null, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.SetMainTask)
	{
		if (action != null)
		{
			Enqueue(new WorkItem
			{
				Action = action,
				Id = (string.IsNullOrEmpty(id) ? "?" : id),
				Kind = kind,
				Lane = MainDispatchLane.Critical,
				EnqueueTick = MainThreadLagTracker.BeginEnqueue()
			});
		}
	}

	public static void EnqueueBackground(string key, Action action, string? id = null, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.Timer)
	{
		if (action == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(key))
		{
			EnqueueCritical(action, id, kind);
			return;
		}
		WorkItem workItem = new WorkItem
		{
			Action = action,
			Id = (string.IsNullOrEmpty(id) ? key : id),
			Kind = kind,
			Lane = MainDispatchLane.Background,
			CoalesceKey = key,
			EnqueueTick = MainThreadLagTracker.BeginEnqueue()
		};
		lock (BackgroundAdmission)
		{
			if (BackgroundByKey.TryGetValue(key, out WorkItem value))
			{
				BackgroundByKey[key] = workItem;
				value.CancelReg.Dispose();
				Interlocked.Increment(ref _coalesced);
				MainThreadFlightTracker.AbandonMainQueue();
				MainThreadFlightTracker.EnterMainQueue(workItem.EnqueueTick);
				return;
			}
			if (BackgroundByKey.Count >= 1024)
			{
				Interlocked.Increment(ref _backgroundRejected);
				Interlocked.Increment(ref _windowBackgroundRejected);
				throw new InvalidOperationException("Main background queue full; work was not accepted");
			}
			BackgroundByKey[key] = workItem;
			BackgroundOrder.Enqueue(key);
			Interlocked.Increment(ref _backgroundDepth);
			RememberOldest(ref _oldestBackgroundTick, workItem.EnqueueTick);
			MainThreadFlightTracker.EnterMainQueue(workItem.EnqueueTick);
		}
		EnsurePump();
	}

	public static Task RunCriticalAsync(Action action, string? id = null, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.RunOnMain, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (action == null)
		{
			return Task.CompletedTask;
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return Task.FromCanceled(cancellationToken);
		}
		TaskCompletionSource<object?> tcs = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		WorkItem workItem = new WorkItem
		{
			Action = () =>
			{
				action();
				tcs.TrySetResult(null);
			},
			Tcs = tcs,
			Id = (string.IsNullOrEmpty(id) ? "?" : id),
			Kind = kind,
			Lane = MainDispatchLane.Critical,
			EnqueueTick = MainThreadLagTracker.BeginEnqueue()
		};
		AttachCancel(workItem, cancellationToken);
		Enqueue(workItem, cancellationToken);
		return tcs.Task;
	}

	public static async Task<T> RunCriticalAsync<T>(Func<T> func, string? id = null, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.RunOnMain, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (func == null)
		{
			throw new ArgumentNullException("func");
		}
		cancellationToken.ThrowIfCancellationRequested();
		TaskCompletionSource<object> taskCompletionSource = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		WorkItem workItem = new WorkItem
		{
			Func = () => func(),
			IsFunc = true,
			Tcs = taskCompletionSource,
			Id = (string.IsNullOrEmpty(id) ? "?" : id),
			Kind = kind,
			Lane = MainDispatchLane.Critical,
			EnqueueTick = MainThreadLagTracker.BeginEnqueue()
		};
		AttachCancel(workItem, cancellationToken);
		Enqueue(workItem, cancellationToken);
		return (T)(await taskCompletionSource.Task.ConfigureAwait(continueOnCapturedContext: false));
	}

	private static void AttachCancel(WorkItem work, CancellationToken cancellationToken)
	{
		if (!cancellationToken.CanBeCanceled)
		{
			return;
		}
		work.CancelReg = cancellationToken.Register(() =>
		{
			if (Interlocked.Exchange(ref work.Cancelled, 1) != 0)
			{
				return;
			}
			work.Tcs?.TrySetCanceled(cancellationToken);
			lock (AdmissionGate)
			{
				Monitor.PulseAll(AdmissionGate);
			}
		});
	}

	public static int EnqueueCriticalMany(IReadOnlyList<(Action Action, string? Id, long EnqueueTick)> items, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.Timer)
	{
		if (items == null || items.Count == 0)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			(Action, string, long) tuple = items[i];
			if (tuple.Item1 == null)
			{
				num++;
				continue;
			}
			WorkItem item = new WorkItem
			{
				Action = tuple.Item1,
				Id = (string.IsNullOrEmpty(tuple.Item2) ? "?" : tuple.Item2),
				Kind = kind,
				Lane = MainDispatchLane.Critical,
				EnqueueTick = ((tuple.Item3 > 0) ? tuple.Item3 : MainThreadLagTracker.BeginEnqueue()),
				Bulk = true
			};
			if (!TryReserve(bulk: true, wait: false))
			{
				break;
			}
			Admit(item);
			num++;
		}
		if (num > 0)
		{
			EnsurePump();
		}
		return num;
	}

	public static bool TryEnqueueCriticalReserved(Action action, string? id = null, MainThreadFlightTracker.Kind kind = MainThreadFlightTracker.Kind.Timer)
	{
		if (action == null)
		{
			return false;
		}
		WorkItem item = new WorkItem
		{
			Action = action,
			Id = (string.IsNullOrEmpty(id) ? "?" : id),
			Kind = kind,
			Lane = MainDispatchLane.Critical,
			EnqueueTick = MainThreadLagTracker.BeginEnqueue()
		};
		if (!TryReserve(bulk: false, wait: false))
		{
			return false;
		}
		Admit(item);
		EnsurePump();
		return true;
	}

	private static void Enqueue(WorkItem item, CancellationToken cancellationToken = default(CancellationToken))
	{
		bool flag = TryReserve(bulk: false, !IsMainProducer(), cancellationToken);
		if (cancellationToken.IsCancellationRequested || Volatile.Read(ref item.Cancelled) != 0)
		{
			if (flag)
			{
				ReleaseCriticalReservation(item);
			}
			item.Tcs?.TrySetCanceled(cancellationToken);
			item.CancelReg.Dispose();
			return;
		}
		if (flag)
		{
			Admit(item);
			EnsurePump();
			return;
		}
		int num;
		do
		{
			num = Volatile.Read(ref _overflowDepth);
			if (num >= 4096)
			{
				Interlocked.Increment(ref _overflowRejected);
				Interlocked.Increment(ref _windowOverflowRejected);
				InvalidOperationException ex = new InvalidOperationException("Main critical overflow full; work was not accepted");
				item.CancelReg.Dispose();
				if (item.Tcs != null)
				{
					item.Tcs.TrySetException(ex);
					return;
				}
				throw ex;
			}
		}
		while (Interlocked.CompareExchange(ref _overflowDepth, num + 1, num) != num);
		MainThreadFlightTracker.EnterMainQueue(item.EnqueueTick);
		CriticalOverflow.Enqueue(item);
		Interlocked.Increment(ref _overflowParked);
		EnsurePump();
	}

	private static void AdmitOverflow()
	{
		WorkItem result;
		while (CriticalOverflow.TryPeek(out result) && TryReserve(bulk: false, wait: false))
		{
			if (!CriticalOverflow.TryDequeue(out WorkItem result2) || result2 == null)
			{
				Interlocked.Decrement(ref _criticalDepth);
				break;
			}
			Interlocked.Decrement(ref _overflowDepth);
			Admit(result2, alreadyTracked: true);
		}
	}

	private static void Admit(WorkItem item, bool alreadyTracked = false)
	{
		if (!alreadyTracked)
		{
			MainThreadFlightTracker.EnterMainQueue(item.EnqueueTick);
		}
		if (item.Bulk)
		{
			Maintenance.Enqueue(item);
		}
		else
		{
			Critical.Enqueue(item);
		}
		RememberOldest(ref _oldestCriticalTick, item.EnqueueTick);
		int num = Volatile.Read(ref _criticalDepth);
		int num2 = Volatile.Read(ref _criticalHardLimit);
		if (num < 0 || num > num2 || CriticalQueueCount > num2)
		{
			Interlocked.Increment(ref _invariantViolations);
		}
	}

	private static bool TryReserve(bool bulk, bool wait, CancellationToken cancellationToken = default(CancellationToken))
	{
		int num = Volatile.Read(ref _criticalHardLimit);
		int num2 = Volatile.Read(ref _criticalSoftLimit);
		int num3 = Volatile.Read(ref _reservedSlots);
		if (num3 < 1)
		{
			num3 = 64;
		}
		if (num3 >= num)
		{
			num3 = Math.Max(1, num / 8);
		}
		int num4 = Math.Max(1, Math.Min(256, num - num3));
		bool flag = false;
		long num5 = 0L;
		int num6;
		while (true)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				if (flag)
				{
					Interlocked.Add(ref _blockedWaitMs, Math.Max(0L, Environment.TickCount64 - num5));
				}
				return false;
			}
			num6 = Volatile.Read(ref _criticalDepth);
			int num7 = Volatile.Read(ref _bulkDepth);
			int num8 = (bulk ? num4 : num);
			if ((bulk ? num7 : num6) >= num8 || num6 >= num)
			{
				if (!wait)
				{
					return false;
				}
				lock (AdmissionGate)
				{
					if (cancellationToken.IsCancellationRequested)
					{
						continue;
					}
					num6 = Volatile.Read(ref _criticalDepth);
					num7 = Volatile.Read(ref _bulkDepth);
					if ((bulk ? num7 : num6) >= num8 || num6 >= num)
					{
						if (!flag)
						{
							flag = true;
							num5 = Environment.TickCount64;
							Interlocked.Increment(ref _blockedProducers);
							Interlocked.Increment(ref _throttledProducers);
							Interlocked.Increment(ref _windowThrottledProducers);
							MaybeLogOverload(num6);
						}
						Monitor.Wait(AdmissionGate, 50);
					}
				}
			}
			else if (Interlocked.CompareExchange(ref _criticalDepth, num6 + 1, num6) == num6)
			{
				if (!bulk || Interlocked.Increment(ref _bulkDepth) <= num4)
				{
					break;
				}
				Interlocked.Decrement(ref _bulkDepth);
				Interlocked.Decrement(ref _criticalDepth);
				lock (AdmissionGate)
				{
					Monitor.PulseAll(AdmissionGate);
				}
				if (!wait)
				{
					return false;
				}
			}
		}
		if (flag)
		{
			Interlocked.Add(ref _blockedWaitMs, Math.Max(0L, Environment.TickCount64 - num5));
		}
		ObserveCriticalDepth(num6 + 1);
		if (num6 + 1 >= num2)
		{
			Interlocked.Increment(ref _overloadAdmissions);
			Interlocked.Increment(ref _windowOverloadAdmissions);
			MaybeLogOverload(num6 + 1);
		}
		return true;
	}

	private static void ReleaseCriticalReservation(WorkItem item)
	{
		if (item.Bulk && Interlocked.Decrement(ref _bulkDepth) < 0)
		{
			Interlocked.Increment(ref _invariantViolations);
			Interlocked.Exchange(ref _bulkDepth, 0);
		}
		int num = Interlocked.Decrement(ref _criticalDepth);
		if (num < 0)
		{
			Interlocked.Increment(ref _invariantViolations);
			Interlocked.Exchange(ref _criticalDepth, 0);
			num = 0;
		}
		int num2 = Volatile.Read(ref _criticalHardLimit);
		if (num > num2)
		{
			Interlocked.Increment(ref _invariantViolations);
		}
		RefreshOldestCritical();
		if (num < num2)
		{
			lock (AdmissionGate)
			{
				Monitor.PulseAll(AdmissionGate);
			}
		}
		MainThreadHealthState health = Health;
		if (health == MainThreadHealthState.Healthy)
		{
			ApplyRecovery(health, num);
		}
	}

	private static void RefreshOldestCritical()
	{
		if (Critical.TryPeek(out WorkItem result) && result != null)
		{
			Interlocked.Exchange(ref _oldestCriticalTick, result.EnqueueTick);
		}
		else
		{
			Interlocked.Exchange(ref _oldestCriticalTick, 0L);
		}
	}

	private static bool IsMainProducer()
	{
		if (!_draining)
		{
			return string.Equals(Thread.CurrentThread.Name, "Main", StringComparison.Ordinal);
		}
		return true;
	}

	private static void ObserveCriticalDepth(int depth)
	{
		int num;
		do
		{
			num = Volatile.Read(ref _maxObservedCriticalDepth);
		}
		while (depth > num && Interlocked.CompareExchange(ref _maxObservedCriticalDepth, depth, num) != num);
	}

	private static WorkItem? PeekOldestCritical()
	{
		Critical.TryPeek(out WorkItem result);
		Maintenance.TryPeek(out WorkItem result2);
		CriticalOverflow.TryPeek(out WorkItem result3);
		WorkItem workItem = result;
		if (result2 != null && (workItem == null || result2.EnqueueTick < workItem.EnqueueTick))
		{
			workItem = result2;
		}
		if (result3 != null && (workItem == null || result3.EnqueueTick < workItem.EnqueueTick))
		{
			workItem = result3;
		}
		return workItem;
	}

	private static void MaybeLogOverload(int depth)
	{
		long tickCount = Environment.TickCount64;
		long num = Interlocked.Read(ref _lastOverloadLogTick);
		if (tickCount - num >= 5000 && Interlocked.CompareExchange(ref _lastOverloadLogTick, tickCount, num) == num)
		{
			WorkItem workItem = PeekOldestCritical();
			Log.Write(string.Format("critical overload oldest={0} age_ms={1} depth={2} soft={3} hard={4} bg={5} blocked={6} abandoned={7} admissions={8}", workItem?.Id ?? "?", OldestCriticalAgeMs(), depth, CriticalSoftLimit, CriticalHardLimit, BackgroundDepth, BlockedProducers, AbandonedTasks, OverloadAdmissions), nLog.Type.Warn);
		}
	}

	private static void RememberOldest(ref long slot, long enqueueTick)
	{
		long num;
		do
		{
			num = Interlocked.Read(ref slot);
		}
		while ((num == 0L || enqueueTick - num < 0) && Interlocked.CompareExchange(ref slot, enqueueTick, num) != num);
	}

	private static void EnsurePump()
	{
		if (Interlocked.CompareExchange(ref _pumpScheduled, 1, 0) != 0)
		{
			return;
		}
		try
		{
			NAPI.Task.Run(Drain, 0L);
		}
		catch
		{
			Interlocked.Exchange(ref _pumpScheduled, 0);
			throw;
		}
	}

	public static void PumpFromMain(int budgetMs = 0, int maxCallbacks = 0)
	{
		if (_draining)
		{
			NestedDrainSlice((budgetMs > 0) ? budgetMs : 32, (maxCallbacks > 0) ? maxCallbacks : 64);
			return;
		}
		Interlocked.Exchange(ref _pumpScheduled, 1);
		DrainSlice(budgetMs, maxCallbacks);
	}

	private static void NestedDrainSlice(int budgetMs, int maxCallbacks)
	{
		if (_nestedDrain >= 2)
		{
			return;
		}
		if (budgetMs < 1)
		{
			budgetMs = 8;
		}
		if (maxCallbacks < 1)
		{
			maxCallbacks = 32;
		}
		_nestedDrain++;
		try
		{
			Interlocked.Exchange(ref _lastDrainTick, Environment.TickCount64);
			long num = Environment.TickCount64 + budgetMs;
			int num2 = 0;
			while (num2 < maxCallbacks && Environment.TickCount64 < num)
			{
				AdmitOverflow();
				if (!TryDequeue(out WorkItem item) || item == null)
				{
					break;
				}
				num2++;
				RunOne(item);
			}
		}
		finally
		{
			_nestedDrain--;
		}
	}

	public static void WaitWithPump(Task task, int sliceMs = 50)
	{
		if (task != null)
		{
			if (sliceMs < 10)
			{
				sliceMs = 10;
			}
			while (!task.IsCompleted)
			{
				PumpFromMain(32, 128);
				MainThreadFlightTracker.TouchMainHeartbeat();
				task.Wait(sliceMs);
			}
			task.GetAwaiter().GetResult();
		}
	}

	private static void Drain()
	{
		DrainSlice(0, 0);
	}

	private static void DrainSlice(int budgetMs, int maxCallbacks)
	{
		_draining = true;
		Interlocked.Increment(ref _activeDrains);
		try
		{
			Interlocked.Exchange(ref _lastDrainTick, Environment.TickCount64);
			AdmitOverflow();
			bool flag = Volatile.Read(ref _recoveryDrain) != 0;
			if (budgetMs < 1)
			{
				budgetMs = (flag ? Volatile.Read(ref _recoveryBudgetMs) : Volatile.Read(ref _budgetMs));
			}
			int num;
			if (maxCallbacks > 0)
			{
				num = maxCallbacks;
			}
			else
			{
				num = (flag ? Volatile.Read(ref _recoveryMaxCallbacks) : Volatile.Read(ref _maxCallbacks));
			}
			long num2 = Environment.TickCount64 + budgetMs;
			int num3 = 0;
			while (num3 < num && Environment.TickCount64 < num2)
			{
				AdmitOverflow();
				if (!TryDequeue(out WorkItem item) || item == null)
				{
					break;
				}
				num3++;
				RunOne(item);
			}
		}
		finally
		{
			_draining = false;
			Interlocked.Decrement(ref _activeDrains);
			Interlocked.Exchange(ref _pumpScheduled, 0);
			if (HasPending())
			{
				EnsurePump();
			}
		}
	}

	private static bool HasPending()
	{
		if (Critical.IsEmpty && Maintenance.IsEmpty && BackgroundByKey.IsEmpty)
		{
			return !CriticalOverflow.IsEmpty;
		}
		return true;
	}

	private static bool TryDequeue(out WorkItem? item)
	{
		int num = Volatile.Read(ref _criticalWeight);
		if (num < 1)
		{
			num = 3;
		}
		if (Interlocked.Increment(ref _drainBias) % (num + 1) == 0)
		{
			if (TryDequeueBackground(out item))
			{
				return true;
			}
			return TryDequeueCritical(out item);
		}
		if (TryDequeueCritical(out item))
		{
			return true;
		}
		return TryDequeueBackground(out item);
	}

	private static bool TryDequeueCritical(out WorkItem? item)
	{
		if (Interlocked.Increment(ref _criticalTurn) % 5 == 0)
		{
			if (!Maintenance.TryDequeue(out item) && !Critical.TryDequeue(out item))
			{
				return false;
			}
		}
		else if (!Critical.TryDequeue(out item) && !Maintenance.TryDequeue(out item))
		{
			return false;
		}
		if (item == null)
		{
			return false;
		}
		ReleaseCriticalReservation(item);
		return true;
	}

	private static bool TryDequeueBackground(out WorkItem? item)
	{
		lock (BackgroundAdmission)
		{
			string result;
			while (BackgroundOrder.TryDequeue(out result))
			{
				if (BackgroundByKey.TryRemove(result, out item) && item != null)
				{
					if (Interlocked.Decrement(ref _backgroundDepth) <= 0)
					{
						Interlocked.Exchange(ref _oldestBackgroundTick, 0L);
					}
					return true;
				}
			}
			item = null;
			return false;
		}
	}

	private static void RunOne(WorkItem item)
	{
		item.CancelReg.Dispose();
		if (Volatile.Read(ref item.Cancelled) != 0)
		{
			item.Tcs?.TrySetCanceled();
			Interlocked.Increment(ref _abandonedTasks);
			MainThreadFlightTracker.AbandonMainQueue();
			return;
		}
		MainThreadFlightTracker.EnterMainRun();
		long tickCount = Environment.TickCount64;
		long queueDelayMs = tickCount - item.EnqueueTick;
		long seq = MainThreadFlightTracker.Begin(item.Kind, item.Id, item.EnqueueTick);
		MainThreadGuard.EnterDispatchExecution();
		try
		{
			if (Volatile.Read(ref item.Cancelled) != 0)
			{
				item.Tcs?.TrySetCanceled();
				Interlocked.Increment(ref _abandonedTasks);
				return;
			}
			if (item.IsFunc)
			{
				object result = item.Func?.Invoke();
				item.Tcs?.TrySetResult(result);
			}
			else
			{
				item.Action?.Invoke();
				item.Tcs?.TrySetResult(null);
			}
			Interlocked.Increment(ref _executed);
			if (item.Lane == MainDispatchLane.Background)
			{
				Interlocked.Increment(ref _executedBackground);
			}
			else
			{
				Interlocked.Increment(ref _executedCritical);
			}
		}
		catch (Exception ex)
		{
			if (item.Tcs != null)
			{
				item.Tcs.TrySetException(ex);
			}
			else
			{
				Timers.Log.Write($"MainThreadDispatcher[{item.Id}] Exception: {ex}");
			}
		}
		finally
		{
			MainThreadGuard.LeaveDispatchExecution();
			MainThreadFlightTracker.End(seq, item.Kind, item.Id, item.EnqueueTick);
			long durationMs = Environment.TickCount64 - tickCount;
			MainThreadLagTracker.Heartbeat();
			MainThreadLagTracker.ObserveCallback(item.Id, queueDelayMs, durationMs);
			ObserveLaneLatency(item.Lane, queueDelayMs);
			MainThreadFlightTracker.LeaveMainRun();
		}
	}

	private static void ObserveLaneLatency(MainDispatchLane lane, long queueDelayMs)
	{
		if (queueDelayMs < 0)
		{
			queueDelayMs = 0L;
		}
		if (lane == MainDispatchLane.Background)
		{
			Interlocked.Increment(ref _windowBgLatencyCount);
			Interlocked.Add(ref _windowBgLatencySum, queueDelayMs);
			long num;
			do
			{
				num = Interlocked.Read(ref _windowBgLatencyMax);
			}
			while (queueDelayMs > num && Interlocked.CompareExchange(ref _windowBgLatencyMax, queueDelayMs, num) != num);
		}
		else
		{
			Interlocked.Increment(ref _windowCritLatencyCount);
			Interlocked.Add(ref _windowCritLatencySum, queueDelayMs);
			long num2;
			do
			{
				num2 = Interlocked.Read(ref _windowCritLatencyMax);
			}
			while (queueDelayMs > num2 && Interlocked.CompareExchange(ref _windowCritLatencyMax, queueDelayMs, num2) != num2);
		}
	}

	public static string FormatSummary()
	{
		return $"disp crit={CriticalDepth} queue={CriticalQueueCount} bulk={BulkDepth} reserved={ReservedDepth} bg={BackgroundDepth} " + $"critAge={OldestCriticalAgeMs()}ms bgAge={OldestBackgroundAgeMs()}ms " + $"coalesced={CoalescedCount} executed={ExecutedCount} overflow={OverflowDepth}/{4096} rejectedCritical={OverflowRejected} rejectedBg={BackgroundRejected} " + $"overload={OverloadAdmissions} overloadWin={Interlocked.Read(ref _windowOverloadAdmissions)} throttle={ThrottledProducers} throttleWin={Interlocked.Read(ref _windowThrottledProducers)} blocked={BlockedProducers} blockedMs={BlockedWaitMs} abandoned={AbandonedTasks} maxDepth={MaxObservedCriticalDepth} hard={CriticalHardLimit} invariant={InvariantViolations} health={Health} recovery={(RecoveryDrainActive ? 1 : 0)} draining={ActiveDrains}";
	}

	public static DispatcherWindowSnapshot ExportWindowAndReset()
	{
		long num = Interlocked.Exchange(ref _windowCritLatencyCount, 0L);
		long num2 = Interlocked.Exchange(ref _windowBgLatencyCount, 0L);
		long num3 = Interlocked.Exchange(ref _windowCritLatencySum, 0L);
		long num4 = Interlocked.Exchange(ref _windowBgLatencySum, 0L);
		long criticalLatencyMaxMs = Interlocked.Exchange(ref _windowCritLatencyMax, 0L);
		long backgroundLatencyMaxMs = Interlocked.Exchange(ref _windowBgLatencyMax, 0L);
		return new DispatcherWindowSnapshot
		{
			CriticalDepth = CriticalDepth,
			BackgroundDepth = BackgroundDepth,
			OldestCriticalAgeMs = OldestCriticalAgeMs(),
			OldestBackgroundAgeMs = OldestBackgroundAgeMs(),
			CriticalLatencyAvgMs = ((num > 0) ? (num3 / num) : 0),
			BackgroundLatencyAvgMs = ((num2 > 0) ? (num4 / num2) : 0),
			CriticalLatencyMaxMs = criticalLatencyMaxMs,
			BackgroundLatencyMaxMs = backgroundLatencyMaxMs,
			CriticalWindowCount = num,
			BackgroundWindowCount = num2,
			CoalescedTotal = CoalescedCount,
			ExecutedCriticalTotal = ExecutedCriticalCount,
			ExecutedBackgroundTotal = ExecutedBackgroundCount,
			OverloadAdmissionsTotal = OverloadAdmissions,
			ThrottledProducersTotal = ThrottledProducers,
			OverloadAdmissionsWindow = Interlocked.Exchange(ref _windowOverloadAdmissions, 0L),
			ThrottledProducersWindow = Interlocked.Exchange(ref _windowThrottledProducers, 0L),
			OverflowDepth = OverflowDepth,
			OverflowRejectedWindow = Interlocked.Exchange(ref _windowOverflowRejected, 0L),
			BackgroundRejectedWindow = Interlocked.Exchange(ref _windowBackgroundRejected, 0L),
			BlockedProducersTotal = BlockedProducers,
			AbandonedTasksTotal = AbandonedTasks,
			MaxObservedCriticalDepth = MaxObservedCriticalDepth,
			CriticalHardLimit = CriticalHardLimit,
			RecoveryDrain = (RecoveryDrainActive ? 1 : 0),
			CriticalQueueCount = CriticalQueueCount,
			BulkDepth = BulkDepth,
			ReservedDepth = ReservedDepth,
			InvariantViolations = InvariantViolations,
			BlockedWaitMs = BlockedWaitMs,
			Health = Health.ToString(),
			ActiveDrains = ActiveDrains
		};
	}
}
