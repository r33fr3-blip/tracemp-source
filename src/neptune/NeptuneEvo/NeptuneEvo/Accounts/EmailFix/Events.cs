using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.EmailFix;

internal class Events : Script
{
	[CustomEvent("emailfix")]
	private void OnEmailFix(ExtPlayer player, byte state, string payload)
	{
		if ((state != 0 || AuthEventDebounce.TryBeginSend(player, (int wait) =>
		{
			AuthEmailStep.EmailFix(player, 0, "cooldown", wait, deferrable: false, $"Слишком быстро! Подождите {wait} сек.");
		})) && Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await Repository.HandleStep(live, state, payload ?? "");
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnEmailFix", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\EmailFix\\Events.cs", 19) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}

	[CustomEvent("emailfix_ingame")]
	private void OnEmailFixInGame(ExtPlayer player, byte state, string payload)
	{
		if ((state != 0 || AuthEventDebounce.TryBeginSend(player, (int wait) =>
		{
			AuthEmailStep.EmailFixInGame(player, 0, "cooldown", wait, $"Слишком быстро! Подождите {wait} сек.");
		})) && Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await Repository.HandleInGameStep(live, state, payload ?? "");
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnEmailFixInGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\EmailFix\\Events.cs", 34) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}
}
