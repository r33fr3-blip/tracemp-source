using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Chars;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class RuntimeQueueDiagnostics
{
	private static readonly SemaphoreSlim RunGate = new SemaphoreSlim(1, 1);

	public static async Task<string> RunAsync(CancellationToken cancellationToken)
	{
		if (Main.ServerNumber != 0 || !TaskQueue.FaultControlsEnabled)
		{
			return "FAIL disabled";
		}
		if (!(await RunGate.WaitAsync(0, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return "FAIL already_running";
		}
		try
		{
			return await RunCoreAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			RunGate.Release();
		}
	}

	private static async Task<string> RunCoreAsync(CancellationToken cancellationToken)
	{
		List<string> results = new List<string>();
		await WaitLaneEmpty(TaskQueueLane.Bulk, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		if (!TaskQueue.HoldFaultLane(TaskQueueLane.Bulk))
		{
			return "FAIL disabled";
		}
		try
		{
			int accepted = 0;
			int rejected = 0;
			Parallel.For(0, TaskQueue.Capacity(TaskQueueLane.Bulk) + 128, new ParallelOptions
			{
				CancellationToken = cancellationToken
			}, (int _) =>
			{
				switch (Trigger.SetBulkTask((CancellationToken ct) => Task.CompletedTask, null, cancellationToken, 0, TaskQueueWorkPolicy.ExecuteAll, "RunCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\RuntimeQueueDiagnostics.cs", 47))
				{
				case TaskQueueAdmitResult.Accepted:
					Interlocked.Increment(ref accepted);
					break;
				case TaskQueueAdmitResult.Rejected:
					Interlocked.Increment(ref rejected);
					break;
				}
			});
			bool passed = TaskQueue.BulkDepth == TaskQueue.Capacity(TaskQueueLane.Bulk) && accepted == TaskQueue.Capacity(TaskQueueLane.Bulk) && rejected == 128;
			results.Add(Result("atomic-cap", passed));
		}
		finally
		{
			TaskQueue.ReleaseFaultLane(TaskQueueLane.Bulk);
		}
		await WaitLaneEmpty(TaskQueueLane.Bulk, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		int deadlineRan = 0;
		if (!TaskQueue.HoldFaultLane(TaskQueueLane.Bulk))
		{
			return "FAIL disabled";
		}
		TaskQueueAdmitResult deadlineAdmit;
		try
		{
			deadlineAdmit = Trigger.SetBulkTask((CancellationToken ct) =>
			{
				Interlocked.Exchange(ref deadlineRan, 1);
				return Task.CompletedTask;
			}, null, cancellationToken, 50, TaskQueueWorkPolicy.ExecuteAll, "RunCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\RuntimeQueueDiagnostics.cs", 74);
			await Task.Delay(100, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			TaskQueue.ReleaseFaultLane(TaskQueueLane.Bulk);
		}
		await WaitLaneEmpty(TaskQueueLane.Bulk, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		results.Add(Result("enqueue-deadline", deadlineAdmit == TaskQueueAdmitResult.Accepted && Volatile.Read(in deadlineRan) == 0));
		string coalesceKey = $"runtime-cross-lane:{Guid.NewGuid():N}";
		TaskCompletionSource<bool> bulkDone = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource<bool> durabilityDone = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskQueueAdmitResult bulkAdmit = Trigger.SetBulkTask((CancellationToken ct) =>
		{
			bulkDone.TrySetResult(result: true);
			return Task.CompletedTask;
		}, coalesceKey, cancellationToken, 0, TaskQueueWorkPolicy.SingleFlightJoin, "RunCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\RuntimeQueueDiagnostics.cs", 97);
		TaskQueueAdmitResult durabilityAdmit = Trigger.SetDurabilityTask((CancellationToken ct) =>
		{
			durabilityDone.TrySetResult(result: true);
			return Task.CompletedTask;
		}, coalesceKey, -1, cancellationToken, 0, TaskQueueWorkPolicy.SingleFlightJoin, "RunCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\RuntimeQueueDiagnostics.cs", 106);
		Task[] tasks = new Task<bool>[2] { bulkDone.Task, durabilityDone.Task };
		bool flag = await WaitAll(tasks, TimeSpan.FromSeconds(5.0), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		results.Add(Result("cross-lane-key", (bulkAdmit == TaskQueueAdmitResult.Accepted && durabilityAdmit == TaskQueueAdmitResult.Accepted) & flag));
		int mainRan = 0;
		using (CancellationTokenSource cancelled = new CancellationTokenSource())
		{
			cancelled.Cancel();
			try
			{
				await Trigger.RunOnMainThreadAsync(() => Interlocked.Exchange(ref mainRan, 1), cancelled.Token, "RunCoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\RuntimeQueueDiagnostics.cs", 131).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
			}
		}
		results.Add(Result("cancel-before-main", Volatile.Read(in mainRan) == 0));
		int durableAttempts = 0;
		DurableWorkRegistry.Enqueue($"runtime-durable:{Guid.NewGuid():N}", (CancellationToken ct) => Task.FromResult(Interlocked.Increment(ref durableAttempts) >= 3));
		results.Add(Result("durability-retry", await DurableWorkRegistry.DrainAllAsync(TimeSpan.FromSeconds(5.0), cancellationToken).ConfigureAwait(continueOnCapturedContext: false) && Volatile.Read(in durableAttempts) == 3));
		int saveUuid = 2147483630;
		long saveGeneration = PlayerSaveCoordinator.Begin(saveUuid);
		PlayerSaveResult playerSaveResult;
		try
		{
			playerSaveResult = await PlayerSaveCoordinator.RunAsync(saveUuid, saveGeneration, (CancellationToken ct) => Task.Delay(1000, ct), cancellationToken, 25, null, null, 0).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			PlayerSaveCoordinator.TryRetire(saveUuid, saveGeneration);
		}
		results.Add(Result("save-timeout", playerSaveResult == PlayerSaveResult.TimedOut));
		int hydrationLoads = 0;
		string locationName = $"runtime-hydration:{Guid.NewGuid():N}";
		Task<bool> task = LocationHydrationFlight.EnsureAsync(locationName, () =>
		{
			Interlocked.Increment(ref hydrationLoads);
			return true;
		});
		Task<bool> task2 = LocationHydrationFlight.EnsureAsync(locationName, () =>
		{
			Interlocked.Increment(ref hydrationLoads);
			return true;
		});
		bool[] array = await Task.WhenAll<bool>(task, task2).ConfigureAwait(continueOnCapturedContext: false);
		cancellationToken.ThrowIfCancellationRequested();
		results.Add(Result("hydration-join", array[0] && array[1] && Volatile.Read(in hydrationLoads) == 1));
		return (results.TrueForAll((string v) => v.StartsWith("PASS", StringComparison.Ordinal)) ? "PASS" : "FAIL") + " " + string.Join(" ", results);
	}

	private static async Task WaitLaneEmpty(TaskQueueLane lane, CancellationToken cancellationToken)
	{
		long deadline = Environment.TickCount64 + 10000;
		while ((LaneDepth(lane) > 0 || LaneInFlight(lane) > 0) && Environment.TickCount64 < deadline)
		{
			await Task.Delay(10, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (LaneDepth(lane) > 0 || LaneInFlight(lane) > 0)
		{
			throw new TimeoutException($"Runtime diagnostics could not drain {lane}");
		}
	}

	private static async Task<bool> WaitAll(Task[] tasks, TimeSpan timeout, CancellationToken cancellationToken)
	{
		Task all = Task.WhenAll(tasks);
		Task task = Task.Delay(timeout, cancellationToken);
		Task task2 = await Task.WhenAny(new Task[2] { all, task }).ConfigureAwait(continueOnCapturedContext: false);
		cancellationToken.ThrowIfCancellationRequested();
		return task2 == all && all.Status == TaskStatus.RanToCompletion;
	}

	private static int LaneDepth(TaskQueueLane lane)
	{
		return lane switch
		{
			TaskQueueLane.Lifecycle => TaskQueue.LifecycleDepth, 
			TaskQueueLane.Durability => TaskQueue.DurabilityDepth, 
			TaskQueueLane.Bulk => TaskQueue.BulkDepth, 
			_ => TaskQueue.DefaultDepth, 
		};
	}

	private static int LaneInFlight(TaskQueueLane lane)
	{
		return lane switch
		{
			TaskQueueLane.Lifecycle => TaskQueue.LifecycleInFlight, 
			TaskQueueLane.Durability => TaskQueue.DurabilityInFlight, 
			TaskQueueLane.Bulk => TaskQueue.BulkInFlight, 
			_ => TaskQueue.DefaultInFlight, 
		};
	}

	private static string Result(string name, bool passed)
	{
		return (passed ? "PASS" : "FAIL") + ":" + name;
	}
}
