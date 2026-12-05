using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Character.Delete;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Accounts.Delete.Events");

	[CustomEvent("server.character.delete")]
	private void DeleteCharacter(ExtPlayer player, int slot)
	{
		if (!InboundArgs.server_character_deleteArgs.TryParse(new object[1] { slot }, out var dto, out var _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось удалить персонажа. Попробуйте ещё раз.", 3000);
			return;
		}
		slot = dto.A0;
		if (!FunctionsAccess.IsWorking("DeleteCharacter"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		if (player.GetSessionData() == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Войдите ещё раз.", 3000);
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден. Войдите ещё раз.", 3000);
		}
		else if (slot < 0 || slot >= accountData.Chars.Count)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот слот нельзя удалить.", 3000);
		}
		else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await Repository.IsDeleteCharacter(live, slot);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Delete\\Events.cs", 53) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}
}
