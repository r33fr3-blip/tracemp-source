using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Miner : Script
{
	private class OreData
	{
		public int Price { get; set; }

		public ItemId ItemId { get; set; }

		public OreData(int Price, ItemId ItemId)
		{
			this.Price = Price;
			this.ItemId = ItemId;
		}
	}

	private static readonly nLog Log = new nLog("Jobs.Miner");

	private static Dictionary<int, int> MinerJobPlayersOreTypeInfo = new Dictionary<int, int>();

	private static List<int> MineStockOres = new List<int> { 0, 0, 0, 0, 0, 0 };

	private static List<int> PlantStockOres = new List<int> { 0, 0, 0, 0, 0, 0 };

	private static readonly ConcurrentDictionary<int, DateTime> _lastMineReward = new ConcurrentDictionary<int, DateTime>();

	private static readonly Vector3[] MineZoneCenters = new Vector3[2]
	{
		new Vector3(124.831116f, -397.94046f, 41.263977f),
		new Vector3(-596f, 2089f, 131f)
	};

	private const float MineZoneRadius = 120f;

	private static Dictionary<int, OreData> OresData = new Dictionary<int, OreData>();

	public static ExtTextLabel? MineStockLabel { get; set; }

	public static ExtTextLabel? PlantStockLabel { get; set; }

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Miner.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(527, "Гражданская шахта", new Vector3(124.831116, -397.94046, 41.263977), 4, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(527, "Государственная шахта", new Vector3(-596f, 2089f, 131f), 4, shortRange1: true));
			UpdateOres();
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM mine_stocks"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Log.Write("Table 'mine_stocks' returns null result");
			}
			else
			{
				foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
				{
					if (item != null)
					{
						if (Convert.ToInt32(item["id"]) == 1)
						{
							MineStockOres[0] = Convert.ToInt32(item["coal"]);
							MineStockOres[1] = Convert.ToInt32(item["iron"]);
							MineStockOres[2] = Convert.ToInt32(item["gold"]);
							MineStockOres[3] = Convert.ToInt32(item["sulfur"]);
							MineStockOres[4] = Convert.ToInt32(item["emerald"]);
							MineStockOres[5] = Convert.ToInt32(item["ruby"]);
						}
						else if (Convert.ToInt32(item["id"]) == 2)
						{
							PlantStockOres[0] = Convert.ToInt32(item["coal"]);
							PlantStockOres[1] = Convert.ToInt32(item["iron"]);
							PlantStockOres[2] = Convert.ToInt32(item["gold"]);
							PlantStockOres[3] = Convert.ToInt32(item["sulfur"]);
							PlantStockOres[4] = Convert.ToInt32(item["emerald"]);
							PlantStockOres[5] = Convert.ToInt32(item["ruby"]);
						}
					}
				}
			}
			MineStockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16($"~y~Состояние хранилища:\n\nИскопаемого угля {MineStockOres[0]} ед.\nЖелезной руды {MineStockOres[1]} ед.\nСерной руды {MineStockOres[3]} ед.\nДрагоценных камней {MineStockOres[2] + MineStockOres[4] + MineStockOres[5]} ед."), new Vector3(-595.855, 2094.609, 131.4356), 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			PlantStockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16($"~y~Состояние хранилища:\n\nИскопаемого угля {PlantStockOres[0]} ед.\nЖелезной руды {PlantStockOres[1]} ед.\nЗолотой руды {PlantStockOres[2]} ед.\nДрагоценных камней {PlantStockOres[4] + PlantStockOres[5]} ед."), new Vector3(1066.399, -1980.138, 31.01464), 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", new Vector3(-1265.8403, -1469.4089, 4.327912), -152.24019f, 0u, null, ColShapeEnums.OresSell, "~y~NPC~w~ Марк\nСкупщик руды");
			Main.CreateBlip(new Main.BlipData(618, "Скупщик руды", new Vector3(-1265.8403, -1469.4089, 4.327912), 70, shortRange1: true, 0.5f));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", new Vector3(1790.3956, 4609.9946, 37.681118), -176.00648f, 0u, null, ColShapeEnums.OresSell, "~y~NPC~w~ Марк\nСкупщик руды");
			Main.CreateBlip(new Main.BlipData(618, "Скупщик руды", new Vector3(1790.3956, 4609.9946, 37.681118), 70, shortRange1: true, 0.5f));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", new Vector3(-733.594, 5835.1426, 18.105083), 165.90607f, 0u, null, ColShapeEnums.OresSell, "~y~NPC~w~ Марк\nСкупщик руды");
			Main.CreateBlip(new Main.BlipData(618, "Скупщик руды", new Vector3(-733.594, 5835.1426, 18.105083), 70, shortRange1: true, 0.5f));
			CustomColShape.CreateSphereColShape(new Vector3(-595.855, 2094.609, 131.4356), 5f, 0u, ColShapeEnums.GovMineStock);
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.OresSell, false, false)]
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
					player.SelectQuest(new PlayerQuestModel("npc_oressale", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_oressale", 0, 0, 0);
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
			if (player.IsCharacterData())
			{
				ClientEvents.resourceSell_openMenu(player, 0, EventJson.Of(OresData));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Perform Exception: " + ex.ToString());
		}
	}

	private static List<ItemId> GetItems()
	{
		return new List<ItemId>
		{
			ItemId.Coal,
			ItemId.Iron,
			ItemId.Gold,
			ItemId.Sulfur,
			ItemId.Emerald,
			ItemId.Ruby
		};
	}

	[Interaction(ColShapeEnums.GovMineStock, false, false)]
	public static void GovMineStockLoad(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("GovMineStockLoad"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null || fractionMemberData.Id != 14)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PickaxeBroken), 3000);
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustBeInVeh), 3000);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (!vehicleLocalData.CanMats)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoResources), 3000);
				return;
			}
			if (vehicleLocalData.Fraction != 14)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGruzitVehResc), 3000);
				return;
			}
			int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate ?? string.Empty), GetItems());
			if (countItem >= 3200)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehMaxResc), 3000);
				return;
			}
			if (MineStockOres[0] == 0 && MineStockOres[1] == 0 && MineStockOres[2] == 0 && MineStockOres[3] == 0 && MineStockOres[4] == 0 && MineStockOres[5] == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseEmpty), 3000);
				return;
			}
			string text = "";
			for (int i = 0; i < 6; i++)
			{
				if (MineStockOres[i] < 1)
				{
					continue;
				}
				ItemId itemId = ItemId.Coal;
				switch (i)
				{
				case 1:
					itemId = ItemId.Iron;
					break;
				case 2:
					itemId = ItemId.Gold;
					break;
				case 3:
					itemId = ItemId.Sulfur;
					break;
				case 4:
					itemId = ItemId.Emerald;
					break;
				case 5:
					itemId = ItemId.Ruby;
					break;
				}
				if (MineStockOres[i] + countItem < 3200)
				{
					NeptuneEvo.Chars.Repository.AddNewItem(player, VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate ?? string.Empty), "vehicle", itemId, MineStockOres[i]);
					switch (itemId)
					{
					case ItemId.Coal:
						text += LangFunc.GetText(LangType.Ru, DataName.Puglya, MineStockOres[i]);
						break;
					case ItemId.Iron:
						text += LangFunc.GetText(LangType.Ru, DataName.Piron, MineStockOres[i]);
						break;
					case ItemId.Sulfur:
						text += LangFunc.GetText(LangType.Ru, DataName.Psera, MineStockOres[i]);
						break;
					case ItemId.Emerald:
						text += LangFunc.GetText(LangType.Ru, DataName.PRedAge, MineStockOres[i]);
						break;
					}
					MineStockOres[i] = 0;
				}
				else
				{
					NeptuneEvo.Chars.Repository.AddNewItem(player, VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate ?? string.Empty), "vehicle", itemId, 3200 - countItem);
					switch (itemId)
					{
					case ItemId.Coal:
						text += LangFunc.GetText(LangType.Ru, DataName.Puglya, 3200 - countItem);
						break;
					case ItemId.Iron:
						text += LangFunc.GetText(LangType.Ru, DataName.Piron, 3200 - countItem);
						break;
					case ItemId.Sulfur:
						text += LangFunc.GetText(LangType.Ru, DataName.Psera, 3200 - countItem);
						break;
					case ItemId.Emerald:
						text += LangFunc.GetText(LangType.Ru, DataName.PRedAge, 3200 - countItem);
						break;
					}
					MineStockOres[i] -= 3200 - countItem;
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucLoadResToVeh), 3000);
			SaveMineStocks(1);
			text = text.Remove(text.Length - 2);
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeOre, LangFunc.GetText(LangType.Ru, DataName.LoadedFromWarehouse, text));
		}
		catch (Exception ex)
		{
			Log.Write("GovMineStockLoad Exception: " + ex.ToString());
		}
	}

	[CustomEvent("PlayerEnteredMineShape")]
	public static void PlayerEnteredMineShape(ExtPlayer player, int zone)
	{
		if (!InboundArgs.PlayerEnteredMineShapeArgs.TryParse(new object[1] { zone }, out var dto, out var _))
		{
			return;
		}
		zone = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null || fractionMemberData.Id != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OnlyGosMine), 3000);
				}
				else if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
				}
				else
				{
					ClientEvents.confirmPlayerEnteredMineShape(player, zone);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnteredMineShape Exception: " + ex.ToString());
		}
	}

	[CustomEvent("PlayerStartedMining")]
	public static void RemoteEvent_PlayerStartedMining(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("PlayerStartedMining"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (sessionData.AnimationUse != null || Main.IHaveDemorgan(player, withsmg: true))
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
				else if (MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы переносите груз.", 3000);
				}
				else if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.AntiAnimDown)
				{
					if (sessionData.ActiveWeap?.Item != null && sessionData.ActiveWeap.Item.ItemId == ItemId.WorkAxe)
					{
						WeaponRepository.RemoveHands(player);
					}
					else
					{
						Attachments.RemoveAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
					}
					if (!Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe))
					{
						Attachments.AddAttachment(player, Attachments.AttachmentsName.Pickaxe);
					}
					Trigger.PlayAnimation(player, "melee@large_wpn@streamed_core", "car_side_attack_a", 0, share: true, null, forceReplay: true);
					ClientEvents.mineJob_startMining(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantStartJobNow), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerStartedMining Exception: " + ex.ToString());
		}
	}

	[CustomEvent("PlayerFinishedMining")]
	public static void RemoteEvent_PlayerFinishedMining(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				RemoveMinerPickaxeIfNotHeld(player);
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerFinishedMining Exception: " + ex.ToString());
		}
	}

	private static bool IsActiveWeapPickaxe(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index < 0)
		{
			return false;
		}
		ItemId itemId = sessionData.ActiveWeap.Item.ItemId;
		if (itemId != ItemId.Pickaxe1 && itemId != ItemId.Pickaxe2)
		{
			return itemId == ItemId.Pickaxe3;
		}
		return true;
	}

	private static void RemoveMinerPickaxeIfNotHeld(ExtPlayer player)
	{
		if (!IsActiveWeapPickaxe(player))
		{
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Pickaxe);
		}
	}

	[CustomEvent("PlayerStopCarryOre")]
	public static void PlayerStopCarryOre(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MinerJobPlayersOreTypeInfo.Remove(player.Value);
				}
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MineRock);
				ClientEvents.mineJob_updateOreCarryStatus(player, false);
				ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, false, "mineJob");
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerStopCarryOre Exception: " + ex.ToString());
		}
	}

	private static void ConsumePickaxeDurability(ExtPlayer player, CharacterData characterData, ItemStruct pickaxe, bool stopMiningOnBreak)
	{
		if (pickaxe?.Item == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(pickaxe.Item.Data) || !int.TryParse(pickaxe.Item.Data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PickaxeBroken), 3000);
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", pickaxe.Item.ItemId);
			if (stopMiningOnBreak)
			{
				ClientEvents.mineJob_stopMining(player);
			}
			return;
		}
		result--;
		if (result <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PickaxeBroken), 3000);
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", pickaxe.Item.ItemId);
			if (stopMiningOnBreak)
			{
				ClientEvents.mineJob_stopMining(player);
			}
		}
		else
		{
			pickaxe.Item.Data = result.ToString(CultureInfo.InvariantCulture);
			NeptuneEvo.Chars.Repository.SetItemData(player, pickaxe.Location ?? "inventory", pickaxe.Index, pickaxe.Item, send: true);
		}
	}

	[CustomEvent("PlayerMinedGovResources")]
	public static void RemoteEvent_PlayerMinedGovResources(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Trigger.StopAnimation(player);
			RemoveMinerPickaxeIfNotHeld(player);
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe3);
			if (itemStruct == null)
			{
				itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe2);
			}
			if (itemStruct == null)
			{
				itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe1);
			}
			if (itemStruct == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
				return;
			}
			ConsumePickaxeDurability(player, characterData, itemStruct, stopMiningOnBreak: false);
			Attachments.AddAttachment(player, Attachments.AttachmentsName.MineRock);
			int num = ThreadSafeRandom.Next(1, 101);
			if (num > 17 && num <= 32)
			{
				if (!MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MinerJobPlayersOreTypeInfo.Add(player.Value, 1);
				}
				else
				{
					MinerJobPlayersOreTypeInfo[player.Value] = 1;
				}
			}
			else if (num > 1 && num <= 17)
			{
				if (!MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MinerJobPlayersOreTypeInfo.Add(player.Value, 3);
				}
				else
				{
					MinerJobPlayersOreTypeInfo[player.Value] = 3;
				}
			}
			else if (num == 1)
			{
				if (!MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MinerJobPlayersOreTypeInfo.Add(player.Value, 4);
				}
				else
				{
					MinerJobPlayersOreTypeInfo[player.Value] = 4;
				}
			}
			else if (!MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
			{
				MinerJobPlayersOreTypeInfo.Add(player.Value, 0);
			}
			else
			{
				MinerJobPlayersOreTypeInfo[player.Value] = 0;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucResDobil), 3000);
			player.AddTableScore(TableTaskId.Item19);
			ClientEvents.mineJob_updateOreCarryStatus(player, true);
			Main.OnAntiAnim(player);
			ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, true, "mineJob");
		}
		catch (Exception ex)
		{
			Log.Write("PlayerMinedGovResources Exception: " + ex.ToString());
		}
	}

	private static bool IsPlayerInMineZone(ExtPlayer player)
	{
		Vector3 position = player.Position;
		Vector3[] mineZoneCenters = MineZoneCenters;
		foreach (Vector3 right in mineZoneCenters)
		{
			if (position.DistanceTo(right) <= 120f)
			{
				return true;
			}
		}
		return false;
	}

	[CustomEvent("PlayerMinedResources")]
	public static void RemoteEvent_PlayerMinedResources(ExtPlayer player)
	{
		PlayerMinedResourcesCore(player);
	}

	private static void PlayerMinedResourcesCore(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !IsPlayerInMineZone(player) || (!sessionData.AntiAnimDown && !Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe)))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if (_lastMineReward.TryGetValue(player.Value, out var value) && (nowMsk - value).TotalSeconds < 4.0)
			{
				return;
			}
			_lastMineReward[player.Value] = nowMsk;
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe3);
			if (itemStruct == null)
			{
				itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe2);
			}
			if (itemStruct == null)
			{
				itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pickaxe1);
			}
			if (itemStruct == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
				return;
			}
			ConsumePickaxeDurability(player, characterData, itemStruct, stopMiningOnBreak: true);
			int num = ThreadSafeRandom.Next(1, 101);
			ItemId item_type = ItemId.Coal;
			if (num > 9 && num <= 23)
			{
				item_type = ItemId.Iron;
			}
			else if (num > 2 && num <= 9)
			{
				item_type = ItemId.Gold;
			}
			else
			{
				switch (num)
				{
				case 2:
					item_type = ItemId.Emerald;
					break;
				case 1:
					item_type = ItemId.Ruby;
					break;
				}
			}
			int uuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{uuid}", "inventory", item_type, 1).ConfigureAwait(continueOnCapturedContext: false);
					if (tuple.Item1 < 0 || tuple.Item2 > 0)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Main.SafeEntityExists(player))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							}
						}, "PlayerMinedResourcesCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Miner.cs", 685).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"PlayerMinedResources grant Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PlayerMinedResourcesCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Miner.cs", 678) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerMinedResources Exception: " + ex.ToString());
		}
	}

	[CustomEvent("PlayerPutGovResources")]
	public static void RemoteEvent_PlayerPutGovResources(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MineRock);
				if (MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MineStockOres[MinerJobPlayersOreTypeInfo[player.Value]]++;
					SaveMineStocks(1);
					MinerJobPlayersOreTypeInfo.Remove(player.Value);
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SklafFulled), 3000);
				ClientEvents.mineJob_updateOreCarryStatus(player, false);
				ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, false, "mineJob");
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerPutGovResources Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void onPlayerDeathHandler(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
				{
					MinerJobPlayersOreTypeInfo.Remove(player.Value);
				}
				if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe))
				{
					RemoveMinerPickaxeIfNotHeld(player);
					ClientEvents.mineJob_stopMining(player);
				}
				else if (Attachments.HasAttachment(player, Attachments.AttachmentsName.MineRock))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MineRock);
					ClientEvents.mineJob_updateOreCarryStatus(player, false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex.ToString());
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (MinerJobPlayersOreTypeInfo.ContainsKey(player.Value))
			{
				MinerJobPlayersOreTypeInfo.Remove(player.Value);
			}
			_lastMineReward.TryRemove(player.Value, out var _);
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.MineRock))
			{
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.MineRock);
				ClientEvents.mineJob_updateOreCarryStatus(player, false);
			}
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe))
			{
				RemoveMinerPickaxeIfNotHeld(player);
				ClientEvents.mineJob_stopMining(player);
			}
			Trigger.StopAnimation(player);
			Main.OffAntiAnim(player);
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDisconnected Exception: " + ex.ToString());
		}
	}

	public static void UpdateOres()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		Dictionary<int, OreData> dictionary = new Dictionary<int, OreData>();
		foreach (Ores item in configBD.Ores.ToList())
		{
			ItemId itemId = (ItemId)item.ItemId;
			if (itemId != ItemId.Iron)
			{
				dictionary.Add(item.Index, new OreData(item.Price, itemId));
			}
		}
		OresData = dictionary;
	}

	[CustomEvent("PlayerSellOres")]
	public static void RemoteEvent_PlayerSellOres(ExtPlayer player, int stock_item_index, int amount)
	{
		if (!InboundArgs.PlayerSellOresArgs.TryParse(new object[2] { stock_item_index, amount }, out var dto, out var _))
		{
			return;
		}
		stock_item_index = dto.A0;
		amount = dto.A1;
		try
		{
			if (!FunctionsAccess.IsWorking("PlayerSellOres"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (player.GetSessionData() == null)
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				if (CustomColShape.GetData(player, ColShapeEnums.OresSell) == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				}
				else
				{
					if (!EconomyInputValidation.IsPositiveAmount(amount, 100000) || !OresData.ContainsKey(stock_item_index))
					{
						return;
					}
					ItemId itemId = OresData[stock_item_index].ItemId;
					if (itemId == ItemId.Iron)
					{
						return;
					}
					int price = OresData[stock_item_index].Price;
					ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", itemId);
					if (((itemStruct?.Item != null) ? itemStruct.Item.Count : 0) < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughRes), 3000);
						return;
					}
					string locationName = $"char_{characterData.UUID}";
					int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, "inventory", itemId);
					NeptuneEvo.Chars.Repository.Remove(player, locationName, "inventory", itemId, amount);
					int countToLacationItem2 = NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, "inventory", itemId);
					if (countToLacationItem - countToLacationItem2 != amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
						return;
					}
					int num = Convert.ToInt32(price * amount);
					EconomyRewardTicks.CreditJobCash(player, "miner", num, "miner_pay");
					GameLog.Money("server", $"player({characterData.UUID})", num, $"sellOre({stock_item_index},{amount})");
					if (num >= 2000000)
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 154);
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellResources, Wallet.Format(num)), 3000);
					PlantStockOres[stock_item_index] += amount;
					SaveMineStocks(2);
					Perform(player);
					Zdobich.AddWorkQuestEarnings(player, num);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerSellOres Exception: " + ex.ToString());
		}
	}

	public static void SaveMineStocks(int mine_index)
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.MineStocks.Where((MineStocks v) => v.Id == mine_index).Set((MineStocks v) => v.Coal, (mine_index == 1) ? MineStockOres[0] : PlantStockOres[0]).Set((MineStocks v) => v.Iron, (mine_index == 1) ? MineStockOres[1] : PlantStockOres[1])
						.Set((MineStocks v) => v.Gold, (mine_index == 1) ? MineStockOres[2] : PlantStockOres[2])
						.Set((MineStocks v) => v.Sulfur, (mine_index == 1) ? MineStockOres[3] : PlantStockOres[3])
						.Set((MineStocks v) => v.Emerald, (mine_index == 1) ? MineStockOres[4] : PlantStockOres[4])
						.Set((MineStocks v) => v.Ruby, (mine_index == 1) ? MineStockOres[5] : PlantStockOres[5])
						.UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveMineStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Miner.cs", 895) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Miner admit rejected");
			}
			if (mine_index == 1 && MineStockLabel != null)
			{
				MineStockLabel.Text = Main.StringToU16($"~y~Состояние хранилища:\n\nИскопаемого угля {MineStockOres[0]} ед.\nЖелезной руды {MineStockOres[1]} ед.\nСерной руды {MineStockOres[3]} ед.\nДрагоценных камней {MineStockOres[2] + MineStockOres[4] + MineStockOres[5]} ед.");
			}
			else if (mine_index == 2 && PlantStockLabel != null)
			{
				PlantStockLabel.Text = Main.StringToU16($"~y~Состояние хранилища:\n\nИскопаемого угля {PlantStockOres[0]} ед.\nЖелезной руды {PlantStockOres[1]} ед.\nЗолотой руды {PlantStockOres[2]} ед.\nДрагоценных камней {PlantStockOres[4] + PlantStockOres[5]} ед.");
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveMineStocks Exception: " + ex.ToString());
		}
	}
}
