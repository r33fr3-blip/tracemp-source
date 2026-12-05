using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players;

public sealed class SaveReviewCommands : Script
{
	[Command("saveconflicts")]
	public void List(ExtPlayer player)
	{
		CharacterData? characterData = player.GetCharacterData();
		if ((characterData != null && characterData.AdminLVL < 8) || player.GetCharacterData() == null)
		{
			return;
		}
		DisconnectSaveJournal.ReviewEntry[] reviews = DisconnectSaveJournal.GetReviews();
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Снимков для сверки: {reviews.Length}. /saveconflictacceptdb [id] сохраняет БД после ручной сверки; снимок архивируется.", 10000);
		foreach (DisconnectSaveJournal.ReviewEntry item in reviews.Take(10))
		{
			Trigger.SendChatMessage(player, $"uuid={item.Uuid} id={item.Id} reason={item.Reason}");
		}
	}

	[Command("saveconflictacceptdb")]
	public void Accept(ExtPlayer player, string id)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && characterData.AdminLVL >= 8)
		{
			int adminUuid = characterData.UUID;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				bool ok = await DisconnectSaveJournal.AcceptDatabaseAsync(id, adminUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(live, (!ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, ok ? "Решение сохранено: БД оставлена, снимок архивирован." : "Конфликт не найден", 5000);
				}, ct, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DisconnectSaveJournal.Review.cs", 66).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DisconnectSaveJournal.Review.cs", 65) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Очередь занята, решение не принято. Повторите команду.", 5000);
			}
		}
	}
}
