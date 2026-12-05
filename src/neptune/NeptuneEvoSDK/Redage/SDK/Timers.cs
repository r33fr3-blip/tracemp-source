using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public static class Timers
{
	private readonly struct DueEntry(long dueMs, long seq, string id) : IComparable<DueEntry>
	{
		public readonly long DueMs = dueMs;

		public readonly long Seq = seq;

		public readonly string Id = id;

		public int CompareTo(DueEntry other)
		{
			int num = DueMs.CompareTo(other.DueMs);
			if (num != 0)
			{
				return num;
			}
			num = Seq.CompareTo(other.Seq);
			if (num != 0)
			{
				return num;
			}
			return string.CompareOrdinal(Id, other.Id);
		}
	}

	public static ConcurrentDictionary<string, nTimer> TimersData = new ConcurrentDictionary<string, nTimer>();

	public static nLog Log = new nLog("nTimer");

	public const string SchedulerPulseId = "mainSchedulerPulse";

	private const int DeferredRetryMs = 50;

	private static readonly object Gate = new object();

	private static readonly SortedSet<DueEntry> DueQueue = new SortedSet<DueEntry>();

	private static long _seq;

	private static Thread? thread;

	private static volatile bool _stopping;

	internal static bool ShouldSkipNapiEnqueue(nTimer timer)
	{
		if (timer.ID == "mainSchedulerPulse")
		{
			return false;
		}
		if (MainThreadFreezeWatchdog.BusySuppress)
		{
			return true;
		}
		if (MainThreadDispatcher.Health != MainThreadHealthState.Healthy)
		{
			return true;
		}
		if (MainThreadDispatcher.CriticalDepth > 16)
		{
			return true;
		}
		return MainThreadDispatcher.OldestCriticalAgeMs() > 250;
	}

	internal static void SkipOrDeferNapi(nTimer timer)
	{
		if (timer.isOnce)
		{
			Defer(timer);
		}
		else
		{
			Consume(timer);
		}
	}

	public static void Init()
	{
		TaskQueue.Start();
		_stopping = false;
		thread = new Thread(Logic)
		{
			IsBackground = true,
			Name = "nTimer"
		};
		thread.Start();
	}

	private static void Logic()
	{
		List<nTimer> list = new List<nTimer>(64);
		try
		{
			while (!_stopping)
			{
				try
				{
					list.Clear();
					WaitForDueTimers(list);
					if (list.Count != 0)
					{
						DispatchDue(list);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Logic While Exception: {arg}");
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"Logic Exception: {arg2}");
		}
	}

	private static void WaitForDueTimers(List<nTimer> due)
	{
		lock (Gate)
		{
			while (!_stopping)
			{
				long tickCount = Environment.TickCount64;
				while (DueQueue.Count > 0)
				{
					DueEntry min = DueQueue.Min;
					if (!TimersData.TryGetValue(min.Id, out nTimer value) || value == null || value.isFinished || value.ScheduleSeq != min.Seq)
					{
						DueQueue.Remove(min);
						continue;
					}
					if (min.DueMs > tickCount)
					{
						int millisecondsTimeout = (int)Math.Min(2147483647L, Math.Max(1L, min.DueMs - tickCount));
						Monitor.Wait(Gate, millisecondsTimeout);
						tickCount = Environment.TickCount64;
						break;
					}
					DueQueue.Remove(min);
					due.Add(value);
				}
				if (due.Count > 0)
				{
					break;
				}
				if (DueQueue.Count == 0)
				{
					Monitor.Wait(Gate, 1000);
				}
			}
		}
	}

	private static void DispatchDue(List<nTimer> due)
	{
		List<nTimer> list = null;
		foreach (nTimer item in due)
		{
			try
			{
				if (!IsLive(item))
				{
					continue;
				}
				if (item.isNapiTask)
				{
					if (item.action == null)
					{
						continue;
					}
					if (ShouldSkipNapiEnqueue(item))
					{
						SkipOrDeferNapi(item);
						continue;
					}
					if (list == null)
					{
						list = new List<nTimer>(due.Count);
					}
					list.Add(item);
					continue;
				}
				if (item.isTask)
				{
					if (!TryEnqueueTask(item))
					{
						Defer(item);
					}
				}
				else if (Consume(item))
				{
					InvokeImmediate(item);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"DispatchDue({item.ID}) Exception: {arg}");
			}
		}
		if (list == null || list.Count == 0)
		{
			return;
		}
		List<(Action, string, long)> list2 = new List<(Action, string, long)>(list.Count);
		List<nTimer> list3 = new List<nTimer>(list.Count);
		nTimer nTimer2 = null;
		for (int i = 0; i < list.Count; i++)
		{
			nTimer nTimer3 = list[i];
			if (nTimer3.ID == "mainSchedulerPulse")
			{
				nTimer2 = nTimer3;
				continue;
			}
			list2.Add((nTimer3.action, nTimer3.DiagnosticId, MainThreadLagTracker.BeginEnqueue()));
			list3.Add(nTimer3);
		}
		int num = ((list2.Count != 0) ? MainThreadDispatcher.EnqueueCriticalMany(list2) : 0);
		for (int j = 0; j < num && j < list3.Count; j++)
		{
			Consume(list3[j]);
		}
		for (int k = num; k < list3.Count; k++)
		{
			Defer(list3[k]);
		}
		if (nTimer2 != null)
		{
			if (nTimer2.action != null && MainThreadDispatcher.TryEnqueueCriticalReserved(nTimer2.action, nTimer2.DiagnosticId))
			{
				Consume(nTimer2);
			}
			else
			{
				Defer(nTimer2);
			}
		}
	}

	internal static bool IsLive(nTimer timer)
	{
		if (timer.isFinished)
		{
			return false;
		}
		if (timer.ID != null && TimersData.TryGetValue(timer.ID, out nTimer value))
		{
			return value == timer;
		}
		return false;
	}

	internal static bool Consume(nTimer timer)
	{
		if (!IsLive(timer))
		{
			return false;
		}
		Log.Debug("Timer." + timer.DiagnosticId + ".Invoke");
		if (timer.isOnce)
		{
			timer.isFinished = true;
		}
		timer.AdvanceNext();
		if (!timer.isOnce && !timer.isFinished)
		{
			Schedule(timer);
		}
		else if (timer.isOnce && timer.ID != null)
		{
			TimersData.TryRemove(timer.ID, out nTimer _);
		}
		Log.Debug("Timer." + timer.DiagnosticId + ".Completed", nLog.Type.Success);
		return true;
	}

	internal static void Defer(nTimer timer)
	{
		if (IsLive(timer))
		{
			timer.Postpone(50);
			Schedule(timer);
		}
	}

	internal static bool TryEnqueueTask(nTimer timer)
	{
		string id = timer.DiagnosticId;
		Action action = timer.action;
		if (TaskQueue.EnqueueDefault((CancellationToken _) =>
		{
			try
			{
				action?.Invoke();
			}
			catch (Exception ex)
			{
				Log.Write($"Elapsed({id},MS:{timer.MS},ONCE:{timer.isOnce},From:{action?.Target}) Task Exception: {ex}");
			}
			return Task.CompletedTask;
		}, id, -1, 0L, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryEnqueueTask", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvoSDK\\Timers.cs", 264) != TaskQueueAdmitResult.Accepted)
		{
			return false;
		}
		return Consume(timer);
	}

	private static void InvokeImmediate(nTimer timer)
	{
		try
		{
			timer.action?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Write($"Elapsed({timer.ID},MS:{timer.MS},ONCE:{timer.isOnce},From:{timer.action?.Target}) Exception: {ex}");
		}
	}

	internal static void Schedule(nTimer timer)
	{
		if (timer.ID == null || timer.isFinished)
		{
			return;
		}
		lock (Gate)
		{
			long seq = (timer.ScheduleSeq = ++_seq);
			DueQueue.Add(new DueEntry(timer.NextTickMs, seq, timer.ID));
			Monitor.Pulse(Gate);
		}
	}

	private static string? Register(nTimer timer)
	{
		if (timer.ID == null)
		{
			return null;
		}
		if (!TimersData.TryAdd(timer.ID, timer))
		{
			return null;
		}
		Schedule(timer);
		return timer.ID;
	}

	public static nTimer? Get(string id)
	{
		try
		{
			nTimer value;
			return TimersData.TryGetValue(id, out value) ? value : null;
		}
		catch (Exception arg)
		{
			Log.Write($"Get Exception: {arg}");
			return null;
		}
	}

	public static string? Start(int interval, Action action, bool isnapitask = false, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		try
		{
			string id_ = Guid.NewGuid().ToString();
			return Register(new nTimer(action, id_, interval, isonce_: false, istask_: false, isnapitask, MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine)));
		}
		catch (Exception arg)
		{
			Log.Write($"Start Exception: {arg}");
			return null;
		}
	}

	public static string? Start(string id, int interval, Action action, bool isnapitask = false)
	{
		try
		{
			if (id == null)
			{
				throw new Exception("Id cannot be null");
			}
			if (TimersData.ContainsKey(id))
			{
				Stop(id);
			}
			return Register(new nTimer(action, id, interval, isonce_: false, istask_: false, isnapitask));
		}
		catch (Exception arg)
		{
			Log.Write($"Start({id}) Exception: {arg}");
			return null;
		}
	}

	public static string? StartOnce(int interval, Action action, bool isnapitask = false, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		try
		{
			string id_ = Guid.NewGuid().ToString();
			return Register(new nTimer(action, id_, interval, isonce_: true, istask_: false, isnapitask, MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine)));
		}
		catch (Exception arg)
		{
			Log.Write($"StartOnce Exception: {arg}");
			return null;
		}
	}

	public static string? StartOnce(string id, int interval, Action action, bool isnapitask = false)
	{
		try
		{
			if (id == null)
			{
				throw new Exception("Id cannot be null");
			}
			if (TimersData.ContainsKey(id))
			{
				Stop(id);
			}
			return Register(new nTimer(action, id, interval, isonce_: true, istask_: false, isnapitask));
		}
		catch (Exception arg)
		{
			Log.Write($"StartOnce({id}) Exception: {arg}");
			return null;
		}
	}

	public static string? StartTask(int interval, Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		try
		{
			string id_ = Guid.NewGuid().ToString();
			return Register(new nTimer(action, id_, interval, isonce_: false, istask_: true, isnapitask_: false, MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine)));
		}
		catch (Exception arg)
		{
			Log.Write($"StartTask Exception: {arg}");
			return null;
		}
	}

	public static string? StartTask(string id, int interval, Action action)
	{
		try
		{
			if (id == null)
			{
				throw new Exception("Id cannot be null");
			}
			if (TimersData.ContainsKey(id))
			{
				Stop(id);
			}
			return Register(new nTimer(action, id, interval, isonce_: false, istask_: true));
		}
		catch (Exception arg)
		{
			Log.Write($"StartTask({id}) Exception: {arg}");
			return null;
		}
	}

	public static string? StartOnceTask(int interval, Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		try
		{
			string id_ = Guid.NewGuid().ToString();
			return Register(new nTimer(action, id_, interval, isonce_: true, istask_: true, isnapitask_: false, MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine)));
		}
		catch (Exception arg)
		{
			Log.Write($"StartOnceTask Exception: {arg}");
			return null;
		}
	}

	public static string? StartOnceTask(string id, int interval, Action action)
	{
		try
		{
			if (id == null)
			{
				throw new Exception("Id cannot be null");
			}
			if (TimersData.ContainsKey(id))
			{
				Stop(id);
			}
			return Register(new nTimer(action, id, interval, isonce_: true, istask_: true));
		}
		catch (Exception arg)
		{
			Log.Write($"StartOnceTask({id}) Exception: {arg}");
			return null;
		}
	}

	public static void Stop(string id)
	{
		try
		{
			if (string.IsNullOrEmpty(id) || !TimersData.TryRemove(id, out nTimer value) || value == null)
			{
				return;
			}
			value.isFinished = true;
			lock (Gate)
			{
				Monitor.Pulse(Gate);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Stop Exception: {arg}");
		}
	}

	public static void StopAll()
	{
		foreach (string key in TimersData.Keys)
		{
			Stop(key);
		}
	}

	public static void Stats()
	{
		string text = "";
		foreach (nTimer value in TimersData.Values)
		{
			string text2 = (value.isFinished ? "stopped" : "active");
			text = text + value.ID + ":" + text2 + " ";
		}
		Log.Write("\nThread State = " + thread?.ThreadState.ToString() + $"\nTimers Count = {TimersData.Count}" + "\nTimers = " + text + "\n");
	}
}
