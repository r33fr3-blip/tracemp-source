using System;
using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Utils.Mail;

public static class AuthEmailSendCooldown
{
	private static readonly Dictionary<int, DateTime> LastSendByHandle = new Dictionary<int, DateTime>();

	public static bool TryGetWaitSeconds(int playerHandle, int cooldownSeconds, out int waitSeconds)
	{
		waitSeconds = 0;
		if (!_lastTryGet(playerHandle, out var last))
		{
			return true;
		}
		double totalSeconds = (DateTime.Now - last).TotalSeconds;
		if (totalSeconds >= (double)cooldownSeconds)
		{
			return true;
		}
		waitSeconds = Math.Max(1, cooldownSeconds - (int)Math.Floor(totalSeconds));
		return false;
	}

	private static bool _lastTryGet(int playerHandle, out DateTime last)
	{
		return LastSendByHandle.TryGetValue(playerHandle, out last);
	}

	public static void MarkSent(int playerHandle)
	{
		LastSendByHandle[playerHandle] = DateTime.Now;
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		if (!(player == null))
		{
			LastSendByHandle.Remove(player.Handle.Value);
		}
	}
}
