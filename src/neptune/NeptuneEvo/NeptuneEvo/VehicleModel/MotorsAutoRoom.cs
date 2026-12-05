using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel;

public class MotorsAutoRoom : Script
{
	public static readonly nLog Log = new nLog("VehicleModel.MotorsAutoRoom");

	public static Vector3 NpcBuyPosition = new Vector3(-802.8061, -223.79027, 37.216164);

	private static float NpcBuyRotation = 118.05264f;

	public static string NpcName = "npc_motorsroom";

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.VehicleModel.MotorsAutoRoom.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			Main.CreateBlip(new Main.BlipData(810, "Автосалон", NpcBuyPosition, 4, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("u_m_m_streetart_01", NpcBuyPosition, NpcBuyRotation, 0u, null, ColShapeEnums.MotorsAutoRoom, "~y~NPC~w~ Продавец эксклюзивного транспорта");
		}
	}

	[Interaction(ColShapeEnums.MotorsAutoRoom, false, false)]
	public static void OpenDialog(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData())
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
					player.SelectQuest(new PlayerQuestModel(NpcName, 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, NpcName, 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenDialog Exception: " + ex.ToString());
		}
	}

	public static void Perform(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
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
				List<string> list = (from b in BusinessManager.VehInfosData
					where b.Value.salon == BusinessManager.AutoSaloType.Motors
					where b.Value.price > 0
					select b.Key).ToList();
				if (list.Count < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoVehAccessed), 3000);
					return;
				}
				characterData.ExteriorPos = player.Position;
				Trigger.UniqueDimension(player);
				AutoshopShowroomPositions.SyncPlayerToShowroom(player);
				CarRoom.OpenCarromMenuGos(player, list);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Perform Exception: " + ex.ToString());
		}
	}
}
