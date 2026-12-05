using System;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Debugs;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PeriodicZoneWatchHub
{
	private const string TimerId = "zones.periodicWatch";

	private const int IntervalMs = 1500;

	private static readonly object Gate = new object();

	private static readonly List<Action> Watchers = new List<Action>(8);

	private static int _started;

	public static void Register(Action watcher)
	{
		if (watcher == null)
		{
			return;
		}
		lock (Gate)
		{
			if (!Watchers.Contains(watcher))
			{
				Watchers.Add(watcher);
			}
		}
		EnsureStarted();
	}

	private static void EnsureStarted()
	{
		if (Interlocked.CompareExchange(ref _started, 1, 0) == 0)
		{
			Timers.Start("zones.periodicWatch", 1500, Tick, isnapitask: true);
		}
	}

	private static void Tick()
	{
		Action[] array;
		lock (Gate)
		{
			array = Watchers.ToArray();
		}
		for (int i = 0; i < array.Length; i++)
		{
			try
			{
				array[i]();
			}
			catch (Exception e)
			{
				Repository.Exception(e);
			}
		}
	}
}
