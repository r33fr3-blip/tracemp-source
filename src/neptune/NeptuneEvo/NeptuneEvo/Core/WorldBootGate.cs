using System;
using System.Collections.Generic;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class WorldBootGate
{
	private static readonly nLog Log = new nLog("Core.WorldBootGate");

	private static readonly object Sync = new object();

	private static readonly HashSet<string> Pending = new HashSet<string>(StringComparer.Ordinal);

	private static readonly List<int> Waiters = new List<int>();

	private static readonly List<Action> ReadyActions = new List<Action>();

	private static readonly List<Action> AfterBlockingActions = new List<Action>();

	private static int _blockingBoot;

	public static bool IsReady { get; private set; }

	public static string Failure { get; private set; } = "";

	public static bool IsAcceptingPlayers
	{
		get
		{
			if (IsReady)
			{
				return string.IsNullOrEmpty(Failure);
			}
			return false;
		}
	}

	public static bool ShouldPauseBackgroundWorkers
	{
		get
		{
			if (!MainThreadFreezeWatchdog.ShouldDeferBackgroundTimers)
			{
				return !IsReady;
			}
			return true;
		}
	}

	public static bool IsBlockingBoot => _blockingBoot > 0;

	public static void EnterBlockingBoot()
	{
		_blockingBoot++;
		MainThreadFreezeWatchdog.SetBusySuppress(suppress: true);
	}

	public static void ExitBlockingBoot()
	{
		List<Action> list = null;
		if (_blockingBoot > 0)
		{
			_blockingBoot--;
		}
		if (_blockingBoot == 0)
		{
			if (ServerBootCoordinator.Phase == ServerBootPhase.Ready)
			{
				MainThreadFreezeWatchdog.SetBusySuppress(suppress: false);
			}
			lock (Sync)
			{
				if (AfterBlockingActions.Count > 0)
				{
					list = new List<Action>(AfterBlockingActions);
					AfterBlockingActions.Clear();
				}
			}
		}
		MainThreadFlightTracker.TouchMainHeartbeat();
		if (list == null)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			Action action = list[i];
			int num = i * 75;
			if (num <= 0)
			{
				try
				{
					action();
				}
				catch (Exception arg)
				{
					Log.Write($"AfterBlocking Exception: {arg}");
				}
				continue;
			}
			Timers.StartOnce(num, () =>
			{
				try
				{
					action();
				}
				catch (Exception arg2)
				{
					Log.Write($"AfterBlocking Exception: {arg2}");
				}
			}, isnapitask: true, "ExitBlockingBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 71);
		}
	}

	public static void RunAfterBlockingBoot(Action action)
	{
		if (action == null)
		{
			return;
		}
		if (!IsBlockingBoot)
		{
			try
			{
				action();
				return;
			}
			catch (Exception arg)
			{
				Log.Write($"RunAfterBlockingBoot immediate Exception: {arg}");
				return;
			}
		}
		lock (Sync)
		{
			AfterBlockingActions.Add(action);
		}
	}

	public static void Begin(params string[] dependencies)
	{
		lock (Sync)
		{
			IsReady = false;
			Failure = "";
			Pending.Clear();
			Waiters.Clear();
			ReadyActions.Clear();
			if (dependencies == null)
			{
				return;
			}
			foreach (string text in dependencies)
			{
				if (!string.IsNullOrEmpty(text))
				{
					Pending.Add(text);
				}
			}
		}
	}

	public static string[] SnapshotPending()
	{
		lock (Sync)
		{
			if (Pending.Count == 0)
			{
				return Array.Empty<string>();
			}
			string[] array = new string[Pending.Count];
			Pending.CopyTo(array);
			Array.Sort(array, StringComparer.Ordinal);
			return array;
		}
	}

	public static void RunWhenReady(Action action)
	{
		if (action == null)
		{
			return;
		}
		bool flag = false;
		lock (Sync)
		{
			if (IsReady)
			{
				flag = true;
			}
			else
			{
				ReadyActions.Add(action);
			}
		}
		if (!flag)
		{
			return;
		}
		try
		{
			action();
		}
		catch (Exception arg)
		{
			Log.Write($"RunWhenReady immediate Exception: {arg}");
		}
	}

	public static void Signal(string dependency)
	{
		if (string.IsNullOrEmpty(dependency))
		{
			return;
		}
		List<int> drain = null;
		List<Action> list = null;
		lock (Sync)
		{
			if (!string.IsNullOrEmpty(Failure) || IsReady || ServerBootCoordinator.IsCancelled)
			{
				return;
			}
			Pending.Remove(dependency);
			if (Pending.Count > 0)
			{
				return;
			}
			IsReady = true;
			drain = ((Waiters.Count > 0) ? new List<int>(Waiters) : null);
			Waiters.Clear();
			if (ReadyActions.Count > 0)
			{
				list = new List<Action>(ReadyActions);
				ReadyActions.Clear();
			}
		}
		Log.Write("Server started successfully — accepting players.", nLog.Type.Success);
		MemoryProbe.Checkpoint("worldBoot.ready");
		MainThreadFlightTracker.TouchMainHeartbeat();
		if (!IsBlockingBoot)
		{
			Trigger.QueueMainTask(() =>
			{
				try
				{
					Main.StartNapiGameplayTimers();
				}
				catch (Exception arg)
				{
					Log.Write($"StartNapiGameplayTimers Exception: {arg}");
				}
			}, "Signal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 184);
		}
		if (list != null)
		{
			for (int num = 0; num < list.Count; num++)
			{
				Action ready = list[num];
				int num2 = num * 50;
				if (num2 <= 0)
				{
					run();
				}
				else
				{
					Timers.StartOnce(num2, run, isnapitask: true, "Signal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 208);
				}
				void run()
				{
					Trigger.QueueMainTask(() =>
					{
						try
						{
							ready();
						}
						catch (Exception arg)
						{
							Log.Write($"RunWhenReady Exception: {arg}");
						}
					}, "Signal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 199);
				}
			}
		}
		if (drain != null && drain.Count != 0)
		{
			Trigger.QueueMainTask(() =>
			{
				DrainWaiters(drain);
			}, "Signal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 215);
		}
	}

	public static void TryAcceptHeldPlayers()
	{
		List<int> drain = null;
		lock (Sync)
		{
			if (!string.IsNullOrEmpty(Failure) || !IsReady || Waiters.Count == 0)
			{
				return;
			}
			drain = new List<int>(Waiters);
			Waiters.Clear();
		}
		Log.Write("Accepting held players.", nLog.Type.Success);
		Trigger.SetMainTask(() =>
		{
			DrainWaiters(drain);
		}, "TryAcceptHeldPlayers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 234);
	}

	public static bool HasPendingExcept(string dependency)
	{
		lock (Sync)
		{
			foreach (string item in Pending)
			{
				if (!string.Equals(item, dependency, StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}
	}

	public static bool IsWaiting(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		int value = player.Value;
		lock (Sync)
		{
			return Waiters.Contains(value);
		}
	}

	public static bool TryHoldForBoot(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		int value = player.Value;
		string failure;
		lock (Sync)
		{
			failure = Failure;
			if (string.IsNullOrEmpty(failure))
			{
				if (IsReady)
				{
					return false;
				}
				if (!Waiters.Contains(value))
				{
					Waiters.Add(value);
				}
			}
		}
		if (!string.IsNullOrEmpty(failure))
		{
			player.setKick("Сервер не смог завершить загрузку. Перезайдите позже.");
			return true;
		}
		try
		{
			ClientEvents.queue_text(player, false, "Сервер загружается…");
		}
		catch (Exception arg)
		{
			Log.Write($"TryHoldForBoot queue_text Exception: {arg}");
		}
		return true;
	}

	public static void Fail(string failure)
	{
		List<int> waiters;
		lock (Sync)
		{
			if (!string.IsNullOrEmpty(Failure))
			{
				return;
			}
			IsReady = false;
			Failure = (string.IsNullOrEmpty(failure) ? "boot_failed" : failure);
			waiters = ((Waiters.Count > 0) ? new List<int>(Waiters) : null);
			Waiters.Clear();
			ReadyActions.Clear();
		}
		string text = string.Join(",", SnapshotPending());
		ServerBootCoordinator.NotifyExternalFail(Failure);
		Log.Write("World boot failed pending=[" + text + "] reason=" + Failure, nLog.Type.Error);
		if (waiters == null)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			foreach (int item in waiters)
			{
				if (Trigger.TryGetPlayerHandle(item, out ExtPlayer player))
				{
					player.setKick("Сервер не смог завершить загрузку. Перезайдите позже.");
				}
			}
		}, "Fail", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WorldBootGate.cs", 317);
	}

	public static void RemoveWaiter(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int value = player.Value;
		lock (Sync)
		{
			Waiters.Remove(value);
		}
	}

	private static void DrainWaiters(List<int> waiters)
	{
		foreach (int waiter in waiters)
		{
			try
			{
				if (Trigger.TryGetPlayerHandle(waiter, out ExtPlayer player) && player.IsSessionData())
				{
					NeptuneEvo.Players.Connect.Events.ContinueAfterBoot(player);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"DrainWaiters Exception: {arg}");
			}
		}
	}
}
