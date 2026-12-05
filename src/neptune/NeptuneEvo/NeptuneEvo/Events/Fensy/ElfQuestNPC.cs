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

public class ElfQuestNPC : Script
{
	private static readonly nLog Log = new nLog("ElfQuestNPC");

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.Fensy.ElfQuestNPC.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Vector3 vector = new Vector3(3551.1416f, -4691.849f, 114.378746f);
			Vector3 vector2 = new Vector3(0f, 0f, 141.66422f);
			uint dimension = 66u;
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_bankman", vector, vector2.Z, dimension, "zadanie2", ColShapeEnums.ElfQuest, "~y~NPC~w~ Новогодний мастер\nНачните поиск эльфов", isBlipVisible: false);
			NAPI.Blip.CreateBlip(280, vector, 1.2f, 5, "Новогодний ивент", byte.MaxValue, 0f, shortRange: true, 0, dimension);
			Log.Write("Elf Quest NPC created successfully");
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ElfQuest, false, false)]
	public static void ElfQuestInteraction(ExtPlayer player, int index)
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
					player.SelectQuest(new PlayerQuestModel("zadanie2", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "zadanie2", 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ElfQuestInteraction Exception: " + ex.ToString());
		}
	}
}
