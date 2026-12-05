using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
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

namespace NeptuneEvo.Chars;

internal class Stock : Script
{
	private static readonly nLog Log = new nLog("Chars.Stock");

	[ServerEvent(Event.ResourceStart)]
	public void Init()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Chars.Stock.Init", () =>
		{
			Init();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(478, "Хранилище 'GoPostal'", new Vector3(133.07741, 96.67618, 83.50758), 32, shortRange1: true));
			CustomColShape.CreateCylinderColShape(new Vector3(1048.2255, -3097.1624, -38.9999), 1f, 2f, 5u, ColShapeEnums.WarehouseExit);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_postal_01", new Vector3(133.07741, 96.67618, 83.50758), 162.61156f, 0u, null, ColShapeEnums.Warehouse, "~y~NPC~w~ Почтальон Александр\nСклад посылок");
		}
		catch (Exception ex)
		{
			Log.Write("StartWork Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.WarehouseEnter, false, false)]
	public static void WarehouseEnter(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(1048.2255, -3097.1624, -38.9999), 5u, instancedFullVoiceAndRadioReset: false);
			characterData.IsInPostalStock = true;
		}
	}

	[Interaction(ColShapeEnums.WarehouseExit, false, false)]
	public static void WarehouseExit(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(132.9969, 96.3529, 83.5076), 0u, instancedFullVoiceAndRadioReset: false);
			characterData.IsInPostalStock = false;
		}
	}

	[Interaction(ColShapeEnums.Warehouse, false, false)]
	public static void OpenWarehouse(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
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
				player.SelectQuest(new PlayerQuestModel("npc_stock", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_stock", 0, 0, 0);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 151);
			}
		}
	}

	[CustomEvent("server.gta5devmenustock")]
	public static void Perform(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_gta5devmenustockArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && index == 0)
			{
				if (!FunctionsAccess.IsWorking("warehouseopen"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				}
				else
				{
					Repository.LoadOtherItemsData(player, "warehouse", characterData.UUID.ToString(), 100);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnWarehouse Exception: " + ex.ToString());
		}
	}
}
