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

public class PassengerAutoRoom : Script
{
	public static readonly nLog Log = new nLog("VehicleModel.PassengerAutoRoom");

	public static Vector3 NpcBuyPosition = new Vector3(-31.652628, -1113.7064, 26.422363);

	private static float NpcBuyRotation = 0.00614717f;

	public static string NpcName = "npc_passengerroom";

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.VehicleModel.PassengerAutoRoom.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			Main.CreateBlip(new Main.BlipData(810, "Автосалон", NpcBuyPosition, 4, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_movprem_01", NpcBuyPosition, NpcBuyRotation, 0u, null, ColShapeEnums.PassengerAutoRoom, "~y~NPC~w~ Продавец Легкового транспорта");
		}
	}

	[Interaction(ColShapeEnums.PassengerAutoRoom, false, false)]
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
					where b.Value.salon == BusinessManager.AutoSaloType.Passenger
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
