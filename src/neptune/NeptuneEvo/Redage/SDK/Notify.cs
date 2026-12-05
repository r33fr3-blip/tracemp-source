using System.Threading;
using GTANetworkAPI;
using NeptuneEvo;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;

namespace Redage.SDK;

public static class Notify
{
	public static void Send(Player player, NotifyType type, NotifyPosition pos, string msg, int time)
	{
		if (Thread.CurrentThread.Name != "Main" || MainThreadDispatcher.IsDraining)
		{
			if (!TryCapture(player, out var playerId, out var generation, out var requireGeneration))
			{
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2))
				{
					ClientEvents.notify(player2, (int)type, (int)pos, msg, time);
				}
			}, "Notify.Send");
		}
		else
		{
			ClientEvents.notify(player as ExtPlayer, (int)type, (int)pos, msg, time);
		}
	}

	public static void SendToKey(Player player, NotifyType type, NotifyPosition pos, string msg, int time, int keyCode)
	{
		if (Thread.CurrentThread.Name != "Main" || MainThreadDispatcher.IsDraining)
		{
			if (!TryCapture(player, out var playerId, out var generation, out var requireGeneration))
			{
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2))
				{
					ClientEvents.notifyToKey(player2, (int)type, (int)pos, msg, time, keyCode);
				}
			}, "Notify.SendToKey");
		}
		else
		{
			ClientEvents.notifyToKey(player as ExtPlayer, (int)type, (int)pos, msg, time, keyCode);
		}
	}

	public static void SendBanner(ExtPlayer player, string title, string msg)
	{
		if (Thread.CurrentThread.Name != "Main" || MainThreadDispatcher.IsDraining)
		{
			if (!TryCapture(player, out var playerId, out var generation, out var requireGeneration))
			{
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2))
				{
					ClientEvents.notifyBanner(player2, title, msg);
				}
			}, "Notify.SendBanner");
		}
		else
		{
			ClientEvents.notifyBanner(player, title, msg);
		}
	}

	public static void ClearBanner(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name != "Main" || MainThreadDispatcher.IsDraining)
		{
			if (!TryCapture(player, out var playerId, out var generation, out var requireGeneration))
			{
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2))
				{
					ClientEvents.clearBanner(player2);
				}
			}, "Notify.ClearBanner");
		}
		else
		{
			ClientEvents.clearBanner(player);
		}
	}

	private static bool TryCapture(Player player, out int playerId, out long generation, out bool requireGeneration)
	{
		playerId = -1;
		generation = 0L;
		requireGeneration = false;
		if (!(player is ExtPlayer extPlayer))
		{
			return false;
		}
		playerId = extPlayer.Value;
		SessionData sessionData = extPlayer.SessionData;
		if (sessionData != null)
		{
			generation = sessionData.SessionGeneration;
			requireGeneration = true;
		}
		return true;
	}
}
