using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace GTANetworkInternals;

internal class TaskMngr
{
	internal class DelayedTask
	{
		internal Action Callback;

		internal long ExecTime;

		internal DelayedTask(Action callback, long execTime)
		{
			Callback = callback;
			ExecTime = execTime;
		}
	}

	private static List<Action> SimpleTasks;

	private static List<DelayedTask> DelayedTasks;

	private static readonly object SimpleTasksLock = new object();

	private static readonly object DelayedTasksLock = new object();

	internal static void Initialize()
	{
		SimpleTasks = new List<Action>();
		DelayedTasks = new List<DelayedTask>();
	}

	internal static void Run(Action task, long time = 0L)
	{
		if (time == 0L)
		{
			lock (SimpleTasksLock)
			{
				SimpleTasks.Add(task);
				return;
			}
		}
		DelayedTask item = new DelayedTask(task, time * (Stopwatch.Frequency / 1000) + Stopwatch.GetTimestamp());
		lock (DelayedTasksLock)
		{
			DelayedTasks.Add(item);
		}
	}

	private static void PulseSimple()
	{
		List<Action> list = null;
		if (Monitor.TryEnter(SimpleTasksLock))
		{
			if (SimpleTasks.Any())
			{
				list = SimpleTasks;
				SimpleTasks = new List<Action>();
			}
			Monitor.Exit(SimpleTasksLock);
		}
		list?.ForEach((Action task) =>
		{
			task();
		});
	}

	private static void PulseDelayed()
	{
		long timestamp = Stopwatch.GetTimestamp();
		List<Action> list = null;
		if (Monitor.TryEnter(DelayedTasksLock))
		{
			if (DelayedTasks.Any())
			{
				list = new List<Action>();
				int num = 0;
				while (num < DelayedTasks.Count)
				{
					DelayedTask delayedTask = DelayedTasks[num];
					if (timestamp >= delayedTask.ExecTime)
					{
						list.Add(delayedTask.Callback);
						DelayedTasks.RemoveAt(num);
					}
					else
					{
						num++;
					}
				}
			}
			Monitor.Exit(DelayedTasksLock);
		}
		list?.ForEach((Action task) =>
		{
			task();
		});
	}

	internal static void Pulse()
	{
		PulseSimple();
		PulseDelayed();
	}
}
