using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Fishing.Classes;
using NeptuneEvo.Jobs.Fishing.Data;
using NeptuneEvo.Jobs.Fishing.Store;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing;

public class FishingManager
{
	private static readonly nLog Log = new nLog("FishingManager");

	public static void Initialize()
	{
		try
		{
			FishingPlayer.Inititalize();
			Config.Initialize();
			FishSellQuota.Initialize();
			FishSellQuotaCheck.Run();
		}
		catch (Exception ex)
		{
			Log.Write("Initialize: " + ex.ToString());
		}
	}

	public static void OnPayday()
	{
		Config.STORES.ForEach((StorePlace buyer) =>
		{
			buyer.UpdatePrices();
		});
	}

	public static FishItemData? GetRandomFish(int currentLvl, List<ItemId> fish, ItemId rodId)
	{
		try
		{
			int pool = 0;
			List<FishItemData> list = Config.FISH_ITEMS_DATA.Where((FishItemData x) => fish.Contains(x.ItemId) && x.MinLvl <= currentLvl && x.Rods != null && x.Rods.Contains(rodId)).ToList();
			list.ForEach((FishItemData item) =>
			{
				pool += item.Chance;
			});
			int num = ThreadSafeRandom.Next(0, pool);
			int num2 = 0;
			foreach (FishItemData item in list)
			{
				num2 += item.Chance;
				if (num <= num2)
				{
					return item;
				}
			}
			return list[0];
		}
		catch (Exception ex)
		{
			Log.Write("GetRandomFish: " + ex.ToString());
			return null;
		}
	}

	public static void UseRod(ExtPlayer player, InventoryItemData item)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !Config.RODS_DATA.TryGetValue(item.ItemId, out RodData value))
			{
				return;
			}
			if (player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FishSpot) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в зоне рыболовства", 3000);
				return;
			}
			if (player.HasData("fishing.timer"))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы уже рыбачите!", 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Bait) < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет наживки!", 3000);
				return;
			}
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Bait);
			int num = ThreadSafeRandom.Next(value.MinTime, value.MaxTime);
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			string value2 = Timers.StartOnce(num * 1000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
				{
					StartMinigame(player2);
				}
			}, isnapitask: true, "UseRod", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\FishingManager.cs", 104);
			player.SetData("fishing.timer", value2);
			Trigger.PlayAnimation(player, "amb@world_human_stand_fishing@base", "base", 1);
			player.SetData("fishing.currentRod", item);
			Attachments.AddAttachment(player, Attachments.AttachmentsName.Rod);
		}
		catch (Exception ex)
		{
			Log.Write("UseRod: " + ex.ToString());
		}
	}

	private static void StartMinigame(ExtPlayer player)
	{
		try
		{
			if ((object)player != null && player.HasData("fishing.timer"))
			{
				Timers.Stop(player.GetData<string>("fishing.timer"));
				player.ResetData("fishing.timer");
				Trigger.StopAnimation(player);
				Trigger.PlayAnimation(player, "amb@world_human_stand_fishing@idle_a", "idle_c", 1);
				ClientEvents.client_fishing_minigame_open(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Что-то клюнуло...", 3000);
				player.SetData("fishing.minigame.started", value: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartMinigame: " + ex.ToString());
		}
	}

	public static void EndMinigame(ExtPlayer player, bool state)
	{
		try
		{
			if (!player.HasData("fish.spot") || !player.HasData("fishing.minigame.started") || !player.HasData("fishing.currentRod"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			Reset(player, !state);
			if (!state)
			{
				return;
			}
			FishSpot data = player.GetData<FishSpot>("fish.spot");
			InventoryItemData data2 = player.GetData<InventoryItemData>("fishing.currentRod");
			if (data2 == null || !Config.RODS_DATA.TryGetValue(data2.ItemId, out RodData value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках должна быть удочка", 3000);
				BasicSync.DetachObject(player);
				return;
			}
			FishingPlayerData fishingPlayerData = player.GetFishingPlayer();
			if (fishingPlayerData == null)
			{
				if (Trigger.IsOnMainThread)
				{
					CharacterData expectedCharacter = characterData;
					SessionData expectedSession = sessionData;
					InventoryItemData expectedRod = data2;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						FishingPlayerData loaded = await FishingPlayer.GetFishingPlayerByUUIDAsync(expectedCharacter.UUID, ct).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Main.SafeEntityExists(live) && live.GetCharacterData() == expectedCharacter && live.GetSessionData() == expectedSession && live.HasData("fishing.currentRod") && live.GetData<InventoryItemData>("fishing.currentRod") == expectedRod)
							{
								if (loaded == null)
								{
									Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить прогресс рыбалки. Попробуйте позже", 3000);
								}
								else
								{
									EndMinigame(live, state);
								}
							}
						}, "EndMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\FishingManager.cs", 175).ConfigureAwait(continueOnCapturedContext: false);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EndMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\FishingManager.cs", 172) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
			else
			{
				if (data?.Fish == null)
				{
					return;
				}
				FishItemData randomFish = GetRandomFish(fishingPlayerData.LVL, data.Fish, data2.ItemId);
				if (randomFish == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вам не удалось поймать рыбу!", 3000);
					BasicSync.DetachObject(player);
					return;
				}
				if (string.IsNullOrEmpty(data2.Data))
				{
					data2.Data = "100";
				}
				if (!double.TryParse(data2.Data, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					result = 100.0;
				}
				result -= value.Wear;
				data2.Data = result.ToString(CultureInfo.InvariantCulture);
				if (result < 1.0)
				{
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", data2.ItemId);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Удочка сломалась!", 3000);
					BasicSync.DetachObject(player);
				}
				int uuid = characterData.UUID;
				ItemId fishItemId = randomFish.ItemId;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool granted = false;
					try
					{
						(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{uuid}", "inventory", fishItemId, 1).ConfigureAwait(continueOnCapturedContext: false);
						granted = tuple.Item1 >= 0 && tuple.Item2 <= 0;
					}
					catch (Exception ex2)
					{
						Log.Write("EndMinigame grant: " + ex2);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						FinishCatch(player, fishingPlayerData, fishItemId, granted);
					}, "EndMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\FishingManager.cs", 230).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EndMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\FishingManager.cs", 218) != TaskQueueAdmitResult.Accepted)
				{
					FinishCatch(player, fishingPlayerData, fishItemId, granted: false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("EndMinigame: " + ex.ToString());
		}
	}

	private static void FinishCatch(ExtPlayer player, FishingPlayerData fishingPlayerData, ItemId fishItemId, bool granted)
	{
		if (Main.SafeEntityExists(player))
		{
			if (!granted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				BasicSync.DetachObject(player);
				return;
			}
			MonthlyLoginReward.RecordActivity(player, 151);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 151);
			fishingPlayerData.AddProgress(player);
			string text = (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(fishItemId, out ItemsInfo value) ? value.Name : null);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы поймали " + text + "!", 3000);
			BasicSync.DetachObject(player);
		}
	}

	public static void Reset(ExtPlayer player, bool isLoose = false)
	{
		try
		{
			if (player.HasData("fishing.minigame.started"))
			{
				if (player.HasData("fishing.timer"))
				{
					Timers.Stop(player.GetData<string>("fishing.timer"));
					player.ResetData("fishing.timer");
				}
				Trigger.StopAnimation(player);
				ClientEvents.client_fishing_minigame_close(player);
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Rod);
				if (isLoose)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Наживка слетела", 3000);
				}
				BasicSync.DetachObject(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDead: " + ex.ToString());
		}
	}
}
