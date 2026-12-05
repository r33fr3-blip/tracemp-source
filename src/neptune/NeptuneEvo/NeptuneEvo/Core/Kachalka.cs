using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Kachalka : Script
{
	private static readonly nLog Log = new nLog("Kachalka");

	public static DateTime NextKachalkaProcess = DateTime.MinValue;

	public static Vector3[] KachalkaPosition = new Vector3[8]
	{
		new Vector3(-1200.0417, -1571.1727, 4.6093836),
		new Vector3(-1204.7358, -1564.3451, 4.609508),
		new Vector3(-1196.9862, -1572.9838, 4.612496),
		new Vector3(-1199.1576, -1574.3323, 4.609554),
		new Vector3(-1202.8447, -1565.3687, 4.611555),
		new Vector3(-1210.321, -1561.4531, 4.607896),
		new Vector3(-1202.6019, -1573.1466, 4.6078873),
		new Vector3(-1209.3153, -1558.7826, 4.6082983)
	};

	public static Vector3[] KachalkaRotation = new Vector3[8]
	{
		new Vector3(0.0, 0.0, -145.03812),
		new Vector3(0.0, 0.0, 36.35458),
		new Vector3(0.0, 0.0, -142.6718),
		new Vector3(0.0, 0.0, -148.63629),
		new Vector3(0.0, 0.0, 34.83052),
		new Vector3(0.0, 0.0, 77.22939),
		new Vector3(0.0, 0.0, 126.88766),
		new Vector3(0.0, 0.0, 54.660595)
	};

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Kachalka.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			Log.Write("Качалка загружена ");
			Main.CreateBlip(new Main.BlipData(311, "Качалка", new Vector3(-1201.4053, -1569.2816, 4.6092987), 4, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_m_y_musclbeac_01", new Vector3(-1196.6759, -1566.2045, 4.621216), 123.42125f, 0u, null, ColShapeEnums.KachalkaBot, "Билл Новгинс\nТренер");
			CustomColShape.CreateCylinderColShape(KachalkaPosition[0], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 1);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[1], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 2);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[2], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 3);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[3], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 4);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[4], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 5);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[5], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 6);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[6], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 7);
			CustomColShape.CreateCylinderColShape(KachalkaPosition[7], 1f, 1f, 0u, ColShapeEnums.KachalkaPoint, 8);
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.KachalkaPoint, false, false)]
	public static void KachalkaPoint(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			if (characterData.AbonimentTime == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет абонемента в качалку.", 3000);
				return;
			}
			DateTime nextKachalkaProcess = sessionData.TimingsData.NextKachalkaProcess;
			if (DateTime.Now < nextKachalkaProcess)
			{
				long num = sessionData.TimingsData.NextKachalkaProcess.Ticks - DateTime.Now.Ticks;
				if (num >= 1)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Вы перезанимались, подождите {new DateTime(num).Second} секунд что бы выполнять упражнения снова.", 1488);
					return;
				}
			}
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 160);
			switch (index)
			{
			case 1:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[0]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[0]);
					Trigger.PlayAnimation(player, "amb@prop_human_muscle_chin_ups@male@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 2:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[1]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[1]);
					Trigger.PlayAnimation(player, "amb@prop_human_muscle_chin_ups@male@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 3:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_02"), 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 180f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[2]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[2]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 4:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_02"), 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 180f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[3]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[3]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 5:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_02"), 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 180f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[4]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[4]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 6:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_02"), 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 180f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[5]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[5]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 7:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_01"), 64112, new Vector3(0.025, -0.03, 0.0), new Vector3(0f, 90f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[6]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[6]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			case 8:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					Main.OnAntiAnim(player);
					BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_barbell_01"), 64112, new Vector3(0.025, -0.03, 0.0), new Vector3(0f, 90f, 0f));
					TeleportDetectMonitor.SetEntityPositionWithReset(player, KachalkaPosition[7]);
					NAPI.Entity.SetEntityRotation(player, KachalkaRotation[7]);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@base", "base", 1);
					ClientEvents.keysMinigame_start(player);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("index Exception: " + ex.ToString());
		}
	}

	[CustomEvent("KachalkaProcessEnd")]
	public void KachalkaProcessEnd(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			if (characterData.AbonimentTime == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет абонемента в качалку.", 3000);
				return;
			}
			DateTime nextKachalkaProcess = sessionData.TimingsData.NextKachalkaProcess;
			if (DateTime.Now < nextKachalkaProcess)
			{
				long num = sessionData.TimingsData.NextKachalkaProcess.Ticks - DateTime.Now.Ticks;
				if (num >= 1)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Вы перезанимались, подождите {new DateTime(num).Second} секунд что бы выполнять упражнения снова.", 1488);
					return;
				}
			}
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
			BasicSync.DetachObject(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно выполнили упражнение!", 3000);
			int num2 = ThreadSafeRandom.Next(1000, 500000);
			int uUID = player.GetUUID();
			if (num2 > 0 && uUID > 0)
			{
				DateTime nextKachalkaProcess2 = DateTime.Now.AddSeconds(5.0);
				sessionData.TimingsData.NextKachalkaProcess = nextKachalkaProcess2;
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("kachalka", "reward", uUID, uUID, $"until{nextKachalkaProcess2.Ticks}"), "kachalka", "reward", uUID, num2, "kachalka");
			}
			else
			{
				sessionData.TimingsData.NextKachalkaProcess = DateTime.Now.AddSeconds(5.0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("KachalkaProcessEnd Exception: " + ex.ToString());
		}
	}

	public static void Perform(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.AbonimentTime > 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть абонемент в качалку.", 3000);
				}
				else
				{
					Trigger.OpenConfirmDialog(player, "KachalkaBuy", "Вы действительно хотите купить абонемент в качалку на 2 часа за 5.000.000$ ?");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Perform Exception: " + ex.ToString());
		}
	}

	public static void AbonimentTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				if (sessionData != null && sessionData.TimersData?.AbonimentTimer != null)
				{
					Timers.Stop(sessionData.TimersData.AbonimentTimer);
					sessionData.TimersData.AbonimentTimer = null;
				}
			}
			else if (characterData.AbonimentTime-- <= 0)
			{
				AbonimentEnd(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("AbonimentTimer Exception: " + ex.ToString());
		}
	}

	public static void AbonimentEnd(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.TimersData.AbonimentTimer != null)
				{
					Timers.Stop(sessionData.TimersData.AbonimentTimer);
					sessionData.TimersData.AbonimentTimer = null;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					characterData.AbonimentTime = 0;
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "У вас закончился абонемент в качалку.", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AbonimentEnd Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.KachalkaBot, false, false)]
	public static void OpenKachalkaBot(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_kachalka", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_kachalka", 0, 0, 0);
			}
		}
	}

	[Command("aboniment")]
	public static void CMD_Aboniment(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				return;
			}
			if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				return;
			}
			if (characterData.AbonimentTime == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет абонемента в качалку.", 3000);
				return;
			}
			int num = characterData.AbonimentTime / 60;
			int abonimentTime = characterData.AbonimentTime;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Абонемент действует ещё {num} минут или {abonimentTime} секунд.", 5000);
		}
	}
}
