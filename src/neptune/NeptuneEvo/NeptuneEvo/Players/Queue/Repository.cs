using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Queue;

internal class Repository
{
	public static List<ExtPlayer> List = new List<ExtPlayer>();

	private static readonly object QueueSyncLock = new object();

	private static readonly nLog Log = new nLog("Core.Queue");

	private static int _workerStarted;

	private static bool IsInvalidPlayer(ExtPlayer player)
	{
		if (player == null)
		{
			return true;
		}
		try
		{
			return player.GetSessionData() == null;
		}
		catch
		{
			return true;
		}
	}

	private static void Cleanup()
	{
		lock (QueueSyncLock)
		{
			List.RemoveAll(IsInvalidPlayer);
			Main.PlayersOnLogin.RemoveAll(IsInvalidPlayer);
		}
	}

	public static void AddLogin(ExtPlayer player)
	{
		lock (QueueSyncLock)
		{
			List.RemoveAll(IsInvalidPlayer);
			Main.PlayersOnLogin.RemoveAll(IsInvalidPlayer);
			if (!IsInvalidPlayer(player) && Main.ServerSettings.MaxGameSlots > Main.PlayersOnLogin.Count && !Main.PlayersOnLogin.Contains(player))
			{
				Main.PlayersOnLogin.Add(player);
			}
		}
	}

	public static void RemoveOnDisconnect(ExtPlayer player)
	{
		WorldBootGate.RemoveWaiter(player);
		lock (QueueSyncLock)
		{
			if (Main.PlayersOnLogin.Contains(player))
			{
				Main.PlayersOnLogin.Remove(player);
			}
			if (List.Contains(player))
			{
				List.Remove(player);
			}
		}
	}

	public static bool AddQueue(ExtPlayer player)
	{
		lock (QueueSyncLock)
		{
			List.RemoveAll(IsInvalidPlayer);
			Main.PlayersOnLogin.RemoveAll(IsInvalidPlayer);
			if (IsInvalidPlayer(player))
			{
				return true;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return true;
			}
			if (List.Contains(player))
			{
				return true;
			}
			if (Main.PlayersOnLogin.Contains(player))
			{
				return false;
			}
			if (Main.ServerSettings.MaxGameSlots > Main.PlayersOnLogin.Count)
			{
				return false;
			}
			Log.Write(sessionData.Name + " (" + sessionData.SocialClubName + " | " + sessionData.RealSocialClub + ") added to player queue.");
			List.Add(player);
			UpdateListUnsafe();
			return true;
		}
	}

	public static void Start()
	{
		if (Interlocked.CompareExchange(ref _workerStarted, 1, 0) == 0 && Trigger.SetLifecycleTask(QueueWorkerAsync, -1, Admin.LifetimeToken, 0, TaskQueueWorkPolicy.DropTelemetry, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Queue\\Repository.cs", 106) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Queue worker SetLifecycleTask admit rejected");
		}
	}

	private static async Task QueueWorkerAsync(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested && !ServerBootCoordinator.IsCancelled && !TaskQueue.IsStopping)
		{
			bool flag;
			lock (QueueSyncLock)
			{
				flag = List.Count > 0;
			}
			if (!flag)
			{
				try
				{
					await Task.Delay(250, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				continue;
			}
			if (!WorldBootGate.IsAcceptingPlayers)
			{
				try
				{
					await Task.Delay(250, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				continue;
			}
			await CheckQueue();
			try
			{
				await Task.Delay(250, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
	}

	private static async Task CheckQueue()
	{
		_ = 1;
		try
		{
			ExtPlayer extPlayer = null;
			lock (QueueSyncLock)
			{
				List.RemoveAll(IsInvalidPlayer);
				Main.PlayersOnLogin.RemoveAll(IsInvalidPlayer);
				if (List.Count < 1 || !WorldBootGate.IsAcceptingPlayers || Main.ServerSettings.MaxGameSlots <= Main.PlayersOnLogin.Count)
				{
					return;
				}
				extPlayer = List[0];
				if (IsInvalidPlayer(extPlayer))
				{
					List.RemoveAt(0);
					UpdateListUnsafe();
					return;
				}
				List.RemoveAt(0);
				UpdateListUnsafe();
				if (Main.ServerSettings.MaxGameSlots > Main.PlayersOnLogin.Count && !Main.PlayersOnLogin.Contains(extPlayer))
				{
					Main.PlayersOnLogin.Add(extPlayer);
				}
			}
			if (extPlayer != null)
			{
				await NeptuneEvo.Players.Connect.Repository.PlayerToAuntidication(extPlayer);
				try
				{
					await Task.Delay(3000).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				catch (OperationCanceledException)
				{
					return;
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("CheckQueue Exception: " + ex2.ToString());
		}
	}

	private static void UpdateListUnsafe()
	{
		List<ExtPlayer> list = List.ToList();
		int count = List.Count;
		foreach (ExtPlayer target in list)
		{
			if (!(target == null))
			{
				string queued = LangFunc.GetText(LangType.Ru, DataName.YouQueued, list.IndexOf(target) + 1, count);
				Trigger.SetMainTask(() =>
				{
					ClientEvents.queue_text(target, false, queued);
				}, "UpdateListUnsafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Queue\\Repository.cs", 198);
			}
		}
	}

	private static void UpdateList()
	{
		lock (QueueSyncLock)
		{
			UpdateListUnsafe();
		}
	}
}
