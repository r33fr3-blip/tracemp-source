using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.DeathScreens;

public sealed class DeathScreenCommands : Script
{
	private static readonly nLog Log = new nLog("DeathScreens.Commands");

	[Command("give_death_skin")]
	public void Give(ExtPlayer player, int playerId = -1, string type = "", int skinId = 0)
	{
		if (!CommandsAccess.CanUseCmd(player, "give_death_skin"))
		{
			return;
		}
		string text;
		switch (type?.Trim().ToLowerInvariant())
		{
		case "design":
		case "death_screen_design":
			text = "death_screen_design";
			break;
		case "emoji":
		case "death_screen_emoji":
			text = "death_screen_emoji";
			break;
		case "phrase":
		case "death_screen_phrase":
			text = "death_screen_phrase";
			break;
		default:
			text = "";
			break;
		}
		string entity = text;
		if (!DeathScreenCatalog.IsValid(entity, skinId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "/give_death_skin ID design|emoji|phrase номер. Фон и изображение: 1–7, фраза: 1–15.", 6000);
			return;
		}
		ExtPlayer playerByID = Main.GetPlayerByID(playerId);
		CharacterData characterData = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
		SessionData sessionData = (((object)playerByID != null) ? playerByID.GetSessionData() : null);
		CharacterData characterData2 = player.GetCharacterData();
		SessionData sessionData2 = player.GetSessionData();
		if (playerByID == null || characterData == null || sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
		}
		else if (characterData2 != null && sessionData2 != null)
		{
			int adminHandle = player.Value;
			int adminGeneration = sessionData2.SessionGeneration;
			int adminUuid = characterData2.UUID;
			string adminName = player.Name;
			int targetHandle = playerByID.Value;
			int targetGeneration = sessionData.SessionGeneration;
			int targetUuid = characterData.UUID;
			string targetName = playerByID.Name;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool completed = false;
				bool unlocked = false;
				DeathSkinState state = null;
				try
				{
					unlocked = await DeathScreenStore.UnlockAsync(targetUuid, entity, skinId).ConfigureAwait(continueOnCapturedContext: false);
					completed = true;
					state = await DeathScreenStore.LoadAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write($"Give admin={adminUuid} uuid={targetUuid} entity={entity} id={skinId}: {ex}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (unlocked)
					{
						GameLog.Admin(adminUuid, string.Format("{0}({1},{2})", "give_death_skin", entity, skinId), targetUuid);
					}
					if (Trigger.TryResolvePlayer(targetHandle, targetGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == targetUuid)
					{
						if (state != null)
						{
							ClientEvents.client_deathScreen_state(player2, JsonConvert.SerializeObject(new
							{
								mode = "catalog",
								owned = state.Owned,
								equipped = state.Equipped,
								message = ""
							}));
						}
						if (unlocked)
						{
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы получили оформление карточки убийцы: {type} №{skinId} от {adminName}. Выберите его в F2 → Магазин → Карточка убийцы.", 6000);
						}
					}
					if (Trigger.TryResolvePlayer(adminHandle, adminGeneration, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == adminUuid)
					{
						ExtPlayer player4 = player3;
						int type2 = ((!completed) ? 1 : (unlocked ? 2 : 3));
						string msg = ((!completed) ? "Не удалось выдать оформление. Повторите команду." : (unlocked ? $"Вы выдали {targetName} оформление {entity} №{skinId}." : $"У {targetName} уже есть оформление {entity} №{skinId}."));
						Notify.Send(player4, (NotifyType)type2, NotifyPosition.BottomCenter, msg, 5000);
					}
				}, "Give", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenCommands.cs", 69).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Give", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenCommands.cs", 54) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен. Повторите команду.", 3000);
			}
		}
	}
}
