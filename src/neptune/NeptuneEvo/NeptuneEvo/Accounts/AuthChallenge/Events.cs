using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.AuthChallenge;

internal class Events : Script
{
	[CustomEvent("authcode")]
	private void TryAuthCode(ExtPlayer player, byte state, string payload)
	{
		if (state == 2)
		{
			Repository.Cancel(player);
		}
		else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (state == 0)
				{
					await Repository.SendCode(live);
				}
				else if (state == 1)
				{
					await Repository.ConfirmCode(live, payload ?? "");
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось завершить вход. Повторите попытку.", 5000);
				AuthEmailStep.AuthCode(live, 1, "confirm_rejected", 0, "", "Не удалось завершить вход. Повторите попытку.");
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryAuthCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\AuthChallenge\\Events.cs", 23) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
			AuthEmailStep.AuthCode(player, 1, "confirm_rejected", 0, "", "Сервер занят. Попробуйте ещё раз.");
		}
	}
}
