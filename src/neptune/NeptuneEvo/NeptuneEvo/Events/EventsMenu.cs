using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Events;

public class EventsMenu : Script
{
	private static readonly nLog Log = new nLog("Events.EventsMenu");

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.EventsMenu.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateSphereColShape(new Vector3(-264.84537, -2016.2302, 30.145603), 5f, 0u, ColShapeEnums.EventsMenu);
			NeptuneEvo.PedSystem.Repository.CreateQuest("csb_ramp_marine", new Vector3(-264.84537, -2016.2302, 30.145603), -133.73364f, 0u, null, ColShapeEnums.None, "~y~NPC~w~ Вереск\nПрофессиональный Страйкболист");
			Main.CreateBlip(new Main.BlipData(647, "Арена", new Vector3(-264.84537, -2016.2302, 30.145603), 1, shortRange1: true));
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.EventsMenu, false, false)]
	public static void EventsMenuInteraction(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				if (!FunctionsAccess.IsWorking("EventsMenuInteraction"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				}
				else if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
				}
				else if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					ClientEvents.eventsMenuShow(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("EventsMenuInteraction Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.EventsMenu, false, true)]
	public static void OutEventsMenuZone(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				TankRoyale.OutTanksLobbyZone(player);
				MafiaGame.OutMafiaLobbyZone(player);
				Airsoft.OutLobbyZone(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutEventsMenuZone Exception: " + ex.ToString());
		}
	}

	[CustomEvent("selectEventServer")]
	public static void SelectEventServer(ExtPlayer player, int index)
	{
		if (!InboundArgs.selectEventServerArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (index == 0 && sessionData.InAirsoftLobby == -1 && sessionData.InTanksLobby == -1)
				{
					MafiaGame.CheckMafiaLobby(player);
				}
				else if (index == 1 && sessionData.InAirsoftLobby == -1 && sessionData.InMafiaLobby == -1)
				{
					TankRoyale.CheckLobby(player);
				}
				else if (index == 2 && sessionData.InMafiaLobby == -1 && sessionData.InTanksLobby == -1)
				{
					Airsoft.LoadAirsoftLobbyList(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SelectEventServer Exception: " + ex.ToString());
		}
	}
}
