using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils.Mail;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Accounts.TotpRecovery;

internal class Events : Script
{
	[CustomEvent("totprecover")]
	private void TryTotpRecover(ExtPlayer player, byte state, string payload)
	{
		if ((state != 0 || AuthEventDebounce.TryBeginSend(player, (int wait) =>
		{
			AuthEmailStep.TotpRecover(player, 0, "cooldown", wait, $"Слишком быстро! Подождите {wait} сек.");
		})) && Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (state == 0)
				{
					await Repository.SendRecoverEmail(live);
				}
				else if (state == 1)
				{
					string code;
					string password;
					try
					{
						JObject jObject = JObject.Parse(payload ?? "{}");
						code = jObject.Value<string>("code") ?? "";
						password = jObject.Value<string>("password") ?? "";
					}
					catch
					{
						Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные. Повторите попытку.", 3000);
						AuthEmailStep.RejectKeepSent(live, AuthEmailGate.TotpRecover, "Некорректные данные. Повторите попытку.");
						return;
					}
					await Repository.ConfirmRecover(live, code, password);
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сбросить 2FA. Попробуйте ещё раз.", 5000);
				AuthEmailStep.RejectKeepSent(live, AuthEmailGate.TotpRecover, "Не удалось сбросить 2FA. Попробуйте ещё раз.");
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryTotpRecover", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\TotpRecovery\\Events.cs", 20) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}
}
