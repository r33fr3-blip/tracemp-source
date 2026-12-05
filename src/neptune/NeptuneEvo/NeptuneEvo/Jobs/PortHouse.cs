using System;
using GTANetworkAPI;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Quests;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class PortHouse : Script
{
	private static nLog Log = new nLog("PortHouse");

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.PortHouse.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			NAPI.Blip.CreateBlip(478, new Vector3(51.913948, -2478.9958, 6.006785), 1f, 67, Main.StringToU16("Порт"), byte.MaxValue, 0f, shortRange: true, 0, 0u);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", new Vector3(51.913948, -2478.9958, 6.006785), 94.108734f, 0u, null, ColShapeEnums.PortWork, "~y~NPC~w~ Margielic Чёрный\nСледящий по порту");
			CustomColShape.CreateCylinderColShape(new Vector3(42.763783, -2482.9878, 6.006782), 1f, 1f, 0u, ColShapeEnums.PortPoint, 3);
			NAPI.Marker.CreateMarker(0, new Vector3(42.763783, -2482.9878, 6.006782), new Vector3(), new Vector3(), 1f, new Color(255, 0, 0));
			CustomColShape.CreateCylinderColShape(new Vector3(22.157898, -2462.6843, 6.0067806), 1f, 1f, 0u, ColShapeEnums.SellPort, 3);
			NAPI.Marker.CreateMarker(0, new Vector3(22.157898, -2462.6843, 6.0067806), new Vector3(), new Vector3(), 1f, new Color(255, 0, 0));
			Log.Write("PortSystem load", nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("ResourceStart: " + ex.Message, nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.PortWork, false, false)]
	public static void JobJoin(ExtPlayer player)
	{
		if (NAPI.Data.GetEntityData(player, "ON_WORK") == true)
		{
			PortLayoff(player);
		}
		else
		{
			PortJoin(player);
		}
	}

	public static void PortLayoff(ExtPlayer player)
	{
		if (player.GetData<int>("PACKAGES") >= 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала продайте груз.", 6000);
		}
		else if (NAPI.Data.GetEntityData(player, "ON_WORK") != false)
		{
			Customization.ApplyCharacter(player);
			player.SetData("ON_WORK", value: false);
			player.SetData("ON_WORK2", 0);
			ClientEvents.deleteCheckpoint(player, 15.ToString());
			ClientEvents.deleteWorkBlip(player);
			VehicleManager.GetVehiclesAirNumberToPlayer(player.GetCharacterData()?.UUID ?? 0);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы больше не заложник Margielic, бегите!!!", 6000);
			player.SetData("PACKAGES", 0);
			int data = player.GetData<int>("PAYMENT");
			EconomyRewardTicks.CreditJobCash(player, "port", data, "port_pay");
			Zdobich.AddWorkQuestEarnings(player, data);
			if (data >= 2000000)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 166);
			}
			ClientEvents.CloseJobStatsInfo(player, data);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"+ {data}$", 3000);
			player.SetData("PAYMENT", 0);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже тут не работаете.", 3000);
		}
	}

	public static void PortJoin(ExtPlayer player)
	{
		if (WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.Gender)
			{
				player.SetClothes(8, 59, 0);
			}
			else
			{
				player.SetClothes(8, 36, 0);
			}
			player.SetData("PACKAGES", 0);
			player.SetData("ON_WORK", value: true);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Теперь вы работник порта. Разносите ящики, что бы получать прибыль! За каждый ящик вы получите по 250.000$.", 7000);
			ClientEvents.JobStatsInfo(player, player.GetData<int>("PAYMENT"));
		}
	}

	[Interaction(ColShapeEnums.SellPort, false, false)]
	public static void playerSellPort(ExtPlayer player)
	{
		if (!player.GetData<bool>("ON_WORK"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не устроены на работника порта", 3000);
		}
		else if (player.GetData<int>("PACKAGES") > 0)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно отдали груз. Идите за следующим", 6000);
			player.SetData("PACKAGES", 0);
			player.SetData("PAYMENT", player.GetData<int>("PAYMENT") + 250000);
			BasicSync.DetachObject(player);
			Trigger.StopAnimation(player);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нету груза для продажи", 3000);
		}
	}

	[Interaction(ColShapeEnums.PortPoint, true, false)]
	private static void PlayerEnterCheckpoint(ExtPlayer player, int colID)
	{
		try
		{
			_ = player.CharacterData;
			if (player.GetData<bool>("ON_WORK") && player.GetData<int>("PACKAGES") == 0)
			{
				player.SetData("PACKAGES", player.GetData<int>("PACKAGES") + 2);
				Trigger.PlayAnimation(player, "anim@mp_snowball", "pickup_snowball", 47);
				ClientEvents.client_portmenu_start(player, EventJson.Of(new ClientportmenuStartA0Payload
				{
					callback = "Port.EndMinigame",
					requirementScore = 100
				}));
				player.SetData("Port.isMinigame", value: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint: " + ex.Message, nLog.Type.Error);
		}
	}

	[CustomEvent("Port.EndMinigame")]
	public static void PortEnd(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null && player.HasData("Port.isMinigame") && player.GetData<bool>("Port.isMinigame"))
			{
				player.SetData("Port.isMinigame", value: false);
				Trigger.StopAnimation(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PortEnd: " + ex.ToString(), nLog.Type.Error);
		}
	}

	[CustomEvent("Port.EndMinigameY")]
	public static void PortY(ExtPlayer player)
	{
		if (player != null)
		{
			Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
			BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("bkr_prop_biker_gcase_s"), 18905, new Vector3(0.1, 0.1, 0.3), new Vector3(-10f, -75f, -40f));
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно взяли груз. Идите на красную метку, чтобы его сдать", 6000);
		}
	}

	[CustomEvent("Port.NoEnd")]
	public static void PortEndd(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null)
			{
				BasicSync.DetachObject(player);
				player.SetData("PACKAGES", 0);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы уронили груз. Попробуйте еще раз", 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PortEnd: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void Event_PlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (!(player == null) && player.GetData<bool>("ON_WORK"))
			{
				Customization.ApplyCharacter(player);
				player.SetData("ON_WORK", value: false);
				player.SetData("ON_WORK2", 0);
				ClientEvents.deleteCheckpoint(player, 15.ToString());
				ClientEvents.deleteWorkBlip(player);
				player.SetData("PACKAGES", 0);
				BasicSync.DetachObject(player);
				EconomyRewardTicks.CreditJobCash(player, "port", player.GetData<int>("PAYMENT"), "port_pay");
				Zdobich.AddWorkQuestEarnings(player, player.GetData<int>("PAYMENT"));
				ClientEvents.CloseJobStatsInfo(player, player.GetData<int>("PAYMENT"));
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, string.Format("+ {0}$", player.GetData<int>("PAYMENT")), 3000);
				player.SetData("PAYMENT", 0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerDeath: " + ex.Message, nLog.Type.Error);
		}
	}

	public static void Event_PlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (player.GetData<bool>("ON_WORK"))
			{
				Customization.ApplyCharacter(player);
				player.SetData("ON_WORK", value: false);
				player.SetData("ON_WORK2", 0);
				player.SetData("PACKAGES", 0);
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
				BasicSync.DetachObject(player);
				player.SetData("PAYMENT", 0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerDisconnected: " + ex.Message, nLog.Type.Error);
		}
	}
}
