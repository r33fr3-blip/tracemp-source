using System;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using Redage.SDK;

namespace NeptuneEvo.Events.Fensy;

public class VehicleMarketNPC : Script
{
	private static readonly nLog Log = new nLog("VehicleMarketNPC");

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.Fensy.VehicleMarketNPC.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Vector3 pos = new Vector3(-1598.3749f, -874.46045f, 9.788828f);
			float heading = -62.09102f;
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_bankman", pos, heading, 0u, "npc_carmarket", ColShapeEnums.VehicleMarketNPC, "~y~NPC~w~ Консультант авторынка\nИнструкция по использованию", isBlipVisible: false);
			Log.Write("Vehicle Market NPC created successfully");
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.VehicleMarketNPC, false, false)]
	public static void VehicleMarketNPCInteraction(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете взаимодействовать, будучи в наручниках", 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете взаимодействовать, будучи мертвым", 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					player.SelectQuest(new PlayerQuestModel("npc_carmarket", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_carmarket", 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("VehicleMarketNPCInteraction Exception: " + ex.ToString());
		}
	}
}
