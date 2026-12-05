using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class InventoryWriteChannel
{
	private sealed class WorkItem
	{
		public IReadOnlyList<string> Keys = Array.Empty<string>();

		public HashSet<string>? ParentHeld;

		public Func<CancellationToken, Task>? Execute;

		public TaskCompletionSource<bool> Done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

		public CancellationTokenSource? LinkedCts;

		public string? OperationKey;

		public int Started;

		public long EnqueuedAtTick;
	}

	public readonly struct InventoryChannelWindowSnapshot
	{
		public int Depth { get; init; }

		public long WaitAvgMs { get; init; }

		public long WaitMaxMs { get; init; }

		public long WaitCount { get; init; }

		public long ExecAvgMs { get; init; }

		public long ExecMaxMs { get; init; }

		public long ExecCount { get; init; }

		public long TimeoutCount { get; init; }

		public long TimeoutTotal { get; init; }

		public long EnqueueTimeoutTotal { get; init; }

		public override string ToString()
		{
			return $"invWin depth={Depth} waitAvg={WaitAvgMs} max={WaitMaxMs} n={WaitCount} " + $"execAvg={ExecAvgMs} max={ExecMaxMs} n={ExecCount} " + $"timeout={TimeoutCount} totalTimeout={TimeoutTotal} enqTimeout={EnqueueTimeoutTotal}";
		}
	}

	private static readonly nLog Log = new nLog("Chars.InventoryWriteChannel");

	public const int Capacity = 1024;

	public const int Parallelism = 4;

	private static BlockingCollection<WorkItem> Queue = new BlockingCollection<WorkItem>(new ConcurrentQueue<WorkItem>(), 1024);

	private static readonly AsyncLocal<bool> Processing = new AsyncLocal<bool>();

	private static readonly object StartLock = new object();

	private static int _started;

	private static int _stopping;

	private static int _queued;

	private static int _inFlight;

	private static Thread? _worker;

	private static long _waitSumMs;

	private static long _waitCount;

	private static long _waitMaxMs;

	private static long _execSumMs;

	private static long _execCount;

	private static long _execMaxMs;

	private static long _timeoutCount;

	private static long _enqueueTimeoutCount;

	private static long _windowWaitSumMs;

	private static long _windowWaitCount;

	private static long _windowWaitMaxMs;

	private static long _windowExecSumMs;

	private static long _windowExecCount;

	private static long _windowExecMaxMs;

	private static long _windowTimeoutCount;

	public static int Queued => Volatile.Read(in _queued);

	public static int InFlight => Volatile.Read(in _inFlight);

	public static int Depth => Queued + InFlight;

	public static bool IsStopped => Volatile.Read(in _stopping) != 0;

	public static long TimeoutCount => Interlocked.Read(in _timeoutCount);

	public static long EnqueueTimeoutCount => Interlocked.Read(in _enqueueTimeoutCount);

	public static string FormatMetrics()
	{
		long num = Interlocked.Read(in _waitCount);
		long num2 = Interlocked.Read(in _execCount);
		long num3 = ((num > 0) ? (Interlocked.Read(in _waitSumMs) / num) : 0);
		long num4 = ((num2 > 0) ? (Interlocked.Read(in _execSumMs) / num2) : 0);
		return $"invCh depth={Depth} active={InFlight}/{4} waitAvg={num3}ms waitMax={Interlocked.Read(in _waitMaxMs)}ms " + $"execAvg={num4}ms execMax={Interlocked.Read(in _execMaxMs)}ms " + $"timeout={TimeoutCount} enqTimeout={EnqueueTimeoutCount}";
	}

	public static InventoryChannelWindowSnapshot ExportWindowAndReset()
	{
		long num = Interlocked.Exchange(ref _windowWaitCount, 0L);
		long num2 = Interlocked.Exchange(ref _windowExecCount, 0L);
		long num3 = Interlocked.Exchange(ref _windowWaitSumMs, 0L);
		long num4 = Interlocked.Exchange(ref _windowExecSumMs, 0L);
		long waitMaxMs = Interlocked.Exchange(ref _windowWaitMaxMs, 0L);
		long execMaxMs = Interlocked.Exchange(ref _windowExecMaxMs, 0L);
		long timeoutCount = Interlocked.Exchange(ref _windowTimeoutCount, 0L);
		return new InventoryChannelWindowSnapshot
		{
			Depth = Depth,
			WaitAvgMs = ((num > 0) ? (num3 / num) : 0),
			WaitMaxMs = waitMaxMs,
			WaitCount = num,
			ExecAvgMs = ((num2 > 0) ? (num4 / num2) : 0),
			ExecMaxMs = execMaxMs,
			ExecCount = num2,
			TimeoutCount = timeoutCount,
			TimeoutTotal = TimeoutCount,
			EnqueueTimeoutTotal = EnqueueTimeoutCount
		};
	}

	private static void ObserveWait(long waitMs)
	{
		if (waitMs < 0)
		{
			waitMs = 0L;
		}
		Interlocked.Increment(ref _waitCount);
		Interlocked.Add(ref _waitSumMs, waitMs);
		Interlocked.Increment(ref _windowWaitCount);
		Interlocked.Add(ref _windowWaitSumMs, waitMs);
		BumpMax(ref _waitMaxMs, waitMs);
		BumpMax(ref _windowWaitMaxMs, waitMs);
	}

	private static void ObserveExec(long execMs)
	{
		if (execMs < 0)
		{
			execMs = 0L;
		}
		Interlocked.Increment(ref _execCount);
		Interlocked.Add(ref _execSumMs, execMs);
		Interlocked.Increment(ref _windowExecCount);
		Interlocked.Add(ref _windowExecSumMs, execMs);
		BumpMax(ref _execMaxMs, execMs);
		BumpMax(ref _windowExecMaxMs, execMs);
	}

	private static void ObserveTimeout()
	{
		Interlocked.Increment(ref _timeoutCount);
		Interlocked.Increment(ref _windowTimeoutCount);
	}

	private static void BumpMax(ref long slot, long value)
	{
		long num;
		do
		{
			num = Interlocked.Read(in slot);
		}
		while (value > num && Interlocked.CompareExchange(ref slot, value, num) != num);
	}

	public static string BagKey(string? dataId)
	{
		if (!string.IsNullOrEmpty(dataId))
		{
			return "bag:" + dataId;
		}
		return "bag:_empty";
	}

	public static IReadOnlyList<string> OrderedBagKeys(params string?[] dataIds)
	{
		return EconomyWriteCoordinator.OrderedKeys(from d in dataIds ?? Array.Empty<string>()
			where !string.IsNullOrEmpty(d)
			select BagKey(d));
	}

	public static void Start()
	{
		lock (StartLock)
		{
			if (Volatile.Read(in _stopping) != 0)
			{
				return;
			}
			if (_worker != null && _worker.IsAlive && !Queue.IsAddingCompleted)
			{
				Interlocked.Exchange(ref _started, 1);
				return;
			}
			if (Queue.IsAddingCompleted)
			{
				Queue = new BlockingCollection<WorkItem>(new ConcurrentQueue<WorkItem>(), 1024);
			}
			Interlocked.Exchange(ref _started, 1);
			_worker = new Thread(WorkerLoop)
			{
				IsBackground = true,
				Name = "InventoryWriteChannel"
			};
			if (ExecutionContext.IsFlowSuppressed())
			{
				_worker.Start();
			}
			else
			{
				using (ExecutionContext.SuppressFlow())
				{
					_worker.Start();
				}
			}
			Log.Write("InventoryWriteChannel started");
		}
	}

	public static void StopAndDrain(TimeSpan timeout)
	{
		Interlocked.Exchange(ref _stopping, 1);
		try
		{
			Queue.CompleteAdding();
		}
		catch
		{
		}
		long num = Environment.TickCount64 + Math.Max(0L, (long)timeout.TotalMilliseconds);
		while (Depth > 0 && Environment.TickCount64 < num)
		{
			Thread.Sleep(25);
		}
		try
		{
			_worker?.Join((int)Math.Max(0L, Math.Min(2147483647L, num - Environment.TickCount64)));
		}
		catch
		{
		}
		Interlocked.Exchange(ref _started, 0);
		if (Depth > 0)
		{
			Log.Write($"InventoryWriteChannel.StopAndDrain incomplete queued={Queued} inFlight={InFlight}", nLog.Type.Warn);
		}
	}

	public static async Task WaitEmptyAsync(TimeSpan timeout)
	{
		long deadline = Environment.TickCount64 + Math.Max(0L, (long)timeout.TotalMilliseconds);
		while (Depth > 0 && Environment.TickCount64 < deadline)
		{
			await Task.Delay(25).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (Depth > 0)
		{
			throw new InventoryWriteChannelTimeoutException($"InventoryWriteChannel.WaitEmpty timeout queued={Queued} inFlight={InFlight}", null, workMayHaveCommitted: true);
		}
	}

	public static Task<T> RunAsync<T>(IEnumerable<string> bagKeys, Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken = default(CancellationToken), string? operationKey = null)
	{
		if (work == null)
		{
			throw new ArgumentNullException("work");
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return Task.FromCanceled<T>(cancellationToken);
		}
		TaskCompletionSource<T> done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (!TryEnsureAccepting())
		{
			done.TrySetException(new InventoryWriteChannelStoppedException("InventoryWriteChannel is stopped"));
			return done.Task;
		}
		IReadOnlyList<string> keys = EconomyWriteCoordinator.OrderedKeys(bagKeys ?? Array.Empty<string>());
		CancellationTokenSource linkedCts = SqlExecutionScope.CreateBudget(cancellationToken);
		WorkItem workItem = new WorkItem
		{
			Keys = keys,
			ParentHeld = EconomyWriteCoordinator.CaptureHeld(),
			Done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously),
			LinkedCts = linkedCts,
			OperationKey = operationKey,
			Execute = async (CancellationToken ct) =>
			{
				T result = await work(ct).ConfigureAwait(continueOnCapturedContext: false);
				done.TrySetResult(result);
			}
		};
		workItem.Done.Task.ContinueWith((Task<bool> t) =>
		{
			if (t.IsFaulted && t.Exception != null)
			{
				done.TrySetException(t.Exception.GetBaseException());
			}
			else if (t.IsCanceled)
			{
				done.TrySetCanceled();
			}
			else if (!done.Task.IsCompleted)
			{
				done.TrySetException(new InvalidOperationException("InventoryWriteChannel completed without result"));
			}
		}, TaskScheduler.Default);
		if (ShouldRunInline(keys))
		{
			RunInlineAsync(workItem);
			return done.Task;
		}
		if (!TryEnqueue(workItem, cancellationToken, operationKey, out Exception error))
		{
			if (error != null)
			{
				done.TrySetException(error);
			}
			else
			{
				done.TrySetException(new InventoryWriteChannelTimeoutException("InventoryWriteChannel enqueue timeout", operationKey));
			}
		}
		return done.Task;
	}

	private static bool TryEnsureAccepting()
	{
		if (Processing.Value)
		{
			return true;
		}
		if (IsStopped)
		{
			return false;
		}
		if (Volatile.Read(in _started) == 0 || Queue.IsAddingCompleted)
		{
			Start();
		}
		if (!IsStopped)
		{
			return !Queue.IsAddingCompleted;
		}
		return false;
	}

	private static bool TryEnqueue(WorkItem item, CancellationToken cancellationToken, string? operationKey, out Exception? error)
	{
		error = null;
		int num;
		do
		{
			num = Volatile.Read(in _queued);
			if (num >= 1024)
			{
				Interlocked.Increment(ref _enqueueTimeoutCount);
				ObserveTimeout();
				item.LinkedCts?.Dispose();
				error = new InventoryWriteChannelTimeoutException("InventoryWriteChannel queue full", operationKey);
				return false;
			}
		}
		while (Interlocked.CompareExchange(ref _queued, num + 1, num) != num);
		try
		{
			if (IsStopped || Queue.IsAddingCompleted)
			{
				error = new InventoryWriteChannelStoppedException("InventoryWriteChannel stopped before admission");
				Interlocked.Decrement(ref _queued);
				try
				{
					item.LinkedCts?.Dispose();
				}
				catch
				{
				}
				return false;
			}
			item.EnqueuedAtTick = Environment.TickCount64;
			if (!Queue.TryAdd(item, 0, cancellationToken))
			{
				Interlocked.Decrement(ref _queued);
				try
				{
					item.LinkedCts?.Dispose();
				}
				catch
				{
				}
				if (Queue.IsAddingCompleted || IsStopped)
				{
					error = new InventoryWriteChannelStoppedException("InventoryWriteChannel stopped during admission");
					return false;
				}
				Interlocked.Increment(ref _enqueueTimeoutCount);
				ObserveTimeout();
				error = new InventoryWriteChannelTimeoutException($"InventoryWriteChannel queue full (capacity={1024})", operationKey);
				return false;
			}
			return true;
		}
		catch (InvalidOperationException)
		{
			error = new InventoryWriteChannelStoppedException("InventoryWriteChannel admission is closed");
			Interlocked.Decrement(ref _queued);
			try
			{
				item.LinkedCts?.Dispose();
			}
			catch
			{
			}
			return false;
		}
		catch (Exception ex2)
		{
			Interlocked.Decrement(ref _queued);
			try
			{
				item.LinkedCts?.Dispose();
			}
			catch
			{
			}
			error = ex2;
			return false;
		}
	}

	private static bool ShouldRunInline(IReadOnlyList<string> keys)
	{
		if (Processing.Value)
		{
			return true;
		}
		if (EconomyWriteCoordinator.HasAnyHeld())
		{
			return true;
		}
		for (int i = 0; i < keys.Count; i++)
		{
			if (EconomyWriteCoordinator.IsHeld(keys[i]))
			{
				return true;
			}
		}
		return false;
	}

	private static async Task RunInlineAsync(WorkItem item)
	{
		Interlocked.Increment(ref _inFlight);
		try
		{
			await ProcessOne(item).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			Interlocked.Decrement(ref _inFlight);
			try
			{
				item.LinkedCts?.Dispose();
			}
			catch
			{
			}
		}
	}

	private static void WorkerLoop()
	{
		BlockingCollection<WorkItem> queue;
		lock (StartLock)
		{
			queue = Queue;
		}
		List<WorkItem> list = new List<WorkItem>();
		List<(WorkItem, Task)> list2 = new List<(WorkItem, Task)>();
		try
		{
			while (!queue.IsCompleted || list.Count > 0 || list2.Count > 0)
			{
				WorkItem item;
				while (queue.TryTake(out item))
				{
					list.Add(item);
				}
				list2.RemoveAll(((WorkItem Item, Task Task) entry) => entry.Task.IsCompleted);
				HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
				bool flag = list2.Any(((WorkItem Item, Task Task) entry) => entry.Item.Keys.Count == 0);
				int num = 0;
				while (num < list.Count && list2.Count < 4)
				{
					WorkItem item2 = list[num];
					if (item2.Keys.Count == 0)
					{
						if (list2.Count == 0)
						{
							list.RemoveAt(num);
							list2.Add((item2, StartWorkerItem(item2)));
						}
						break;
					}
					if (flag || item2.Keys.Any(hashSet.Contains) || list2.Any(((WorkItem Item, Task Task) entry) => entry.Item.Keys.Any((string key) => item2.Keys.Contains(key))))
					{
						foreach (string key in item2.Keys)
						{
							hashSet.Add(key);
						}
						num++;
					}
					else
					{
						list.RemoveAt(num);
						list2.Add((item2, StartWorkerItem(item2)));
					}
				}
				WorkItem item3;
				if (list2.Count > 0)
				{
					Task.WaitAny(list2.Select(((WorkItem Item, Task Task) entry) => entry.Task).ToArray(), 10);
				}
				else if (queue.TryTake(out item3, 10))
				{
					list.Add(item3);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"InventoryWriteChannel.WorkerLoop Exception: {arg}");
		}
	}

	private static Task StartWorkerItem(WorkItem item)
	{
		Interlocked.Increment(ref _inFlight);
		Interlocked.Decrement(ref _queued);
		return Task.Run(async () =>
		{
			try
			{
				await ProcessOne(item).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception exception)
			{
				item.Done.TrySetException(exception);
			}
			finally
			{
				try
				{
					item.LinkedCts?.Dispose();
				}
				catch
				{
				}
				Interlocked.Decrement(ref _inFlight);
			}
		});
	}

	private static async Task ProcessOne(WorkItem item)
	{
		CancellationTokenSource linkedCts = item.LinkedCts;
		if (linkedCts == null || item.Execute == null)
		{
			item.Done.TrySetException(new InvalidOperationException("InventoryWriteChannel work item incomplete"));
			return;
		}
		Interlocked.Exchange(ref item.Started, 1);
		if (item.EnqueuedAtTick > 0)
		{
			ObserveWait(Environment.TickCount64 - item.EnqueuedAtTick);
		}
		CancellationToken token = linkedCts.Token;
		long execStarted = Environment.TickCount64;
		bool wasProcessing = Processing.Value;
		Processing.Value = true;
		using (SqlExecutionScope.Enter(token))
		{
			try
			{
				await ExecuteUnderCoordinator(item.Keys, item.ParentHeld, token, item.Execute).ConfigureAwait(continueOnCapturedContext: false);
				item.Done.TrySetResult(result: true);
			}
			catch (Exception exception)
			{
				item.Done.TrySetException(exception);
			}
			finally
			{
				Processing.Value = wasProcessing;
				ObserveExec(Environment.TickCount64 - execStarted);
			}
		}
	}

	private static async Task ExecuteUnderCoordinator(IReadOnlyList<string> keys, HashSet<string>? parentHeld, CancellationToken ct, Func<CancellationToken, Task> execute)
	{
		HashSet<string> previous = EconomyWriteCoordinator.InstallHeldOverlay(parentHeld);
		try
		{
			await EconomyWriteCoordinator.RunAsync(keys, async () =>
			{
				if (keys.Count > 0)
				{
					EconomyWriteCoordinator.AssertHeld(keys.ToArray());
				}
				ct.ThrowIfCancellationRequested();
				await execute(ct).ConfigureAwait(continueOnCapturedContext: false);
			}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			EconomyWriteCoordinator.RestoreHeld(previous);
		}
	}
}
