using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Recovery;

internal class Events : Script
{
	[CustomEvent("restorepass")]
	private void TryRecovery(ExtPlayer player, byte state, string loginOrCode)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
		}
		else if (state == 3)
		{
			Repository.CancelRecovery(player);
		}
		else if ((state != 0 || AuthEventDebounce.TryBeginSend(player, (int wait) =>
		{
			AuthEmailStep.Recovery(player, Repository.CooldownUiStep(sessionData), "cooldown", wait, "Попробуйте еще раз через секунду.");
		})) && Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (state == 0)
				{
					await Repository.SendEmail(live, loginOrCode);
				}
				else if (state == 1)
				{
					Repository.RecoveryPassword(live, loginOrCode);
				}
				else if (state == 2)
				{
					await Repository.SetRecoveredPassword(live, loginOrCode);
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось восстановить пароль. Попробуйте ещё раз.", 5000);
				AuthEmailStep.Recovery(live, 2, "mail_failed", 0, "Не удалось восстановить пароль. Попробуйте ещё раз.");
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryRecovery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Recovery\\Events.cs", 34) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}
}
