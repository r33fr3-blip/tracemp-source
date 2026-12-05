using System;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Utils.Mail;

public static class AuthEventDebounce
{
	public static bool TryBeginSend(ExtPlayer player, Action<int> notifyCooldown)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (DateTime.Now < sessionData.TimingsData.NextRestorePass)
		{
			int obj = Math.Max(1, (int)Math.Ceiling((sessionData.TimingsData.NextRestorePass - DateTime.Now).TotalSeconds));
			notifyCooldown?.Invoke(obj);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Попробуйте еще раз через секунду.", 2500);
			return false;
		}
		sessionData.TimingsData.NextRestorePass = DateTime.Now.AddSeconds(1.0);
		return true;
	}
}
