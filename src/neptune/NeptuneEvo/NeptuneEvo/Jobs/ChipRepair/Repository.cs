using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.Supplier;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs.ChipRepair;

internal class Repository : Script
{
	private class WorkSlot
	{
		public int LockedBy = -1;
	}

	private static readonly nLog Log = new nLog("Jobs.ChipRepair");

	private static readonly object StockLock = new object();

	private static readonly ConcurrentDictionary<int, byte> InFactoryPlayers = new ConcurrentDictionary<int, byte>();

	private const string DataOnWork = "CHIP_ON_WORK";

	private const string DataMinigame = "CHIP_MINIGAME";

	private const string DataMinigameCd = "CHIP_MINIGAME_CD";

	private const string DataZoneEjectCd = "CHIP_ZONE_EJECT_CD";

	private const string DataTeleportCd = "CHIP_TP_CD";

	private const string DataInFactory = "CHIP_IN_FACTORY";

	private const string DataSlot = "CHIP_SLOT";

	private const string DataChipsReserved = "CHIP_RESERVED";

	private const string DataMinigameAt = "CHIP_MINIGAME_AT";

	private static int ChipStock;

	private static ExtTextLabel? ChipStockLabel;

	private static readonly WorkSlot[] Slots = new WorkSlot[4]
	{
		new WorkSlot(),
		new WorkSlot(),
		new WorkSlot(),
		new WorkSlot()
	};

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.ChipRepair.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			LoadChipStock();
			CustomColShape.CreateCylinderColShape(Config.EnterStreet, 1.2f, 2f, 0u, ColShapeEnums.ChipStreetEnter);
			NAPI.Marker.CreateMarker(1, Config.EnterStreet - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 0u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Вход\n~w~Ремонт микросхем"), Config.EnterStreet + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			Main.CreateBlip(new Main.BlipData(521, "Ремонт микросхем", Config.EnterStreet, 3, shortRange1: true, 0.8f));
			CustomColShape.CreateSphereColShape(Config.ChipStockPos, 4f, 0u, ColShapeEnums.ChipStock);
			NAPI.Marker.CreateMarker(1, Config.ChipStockPos - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1.6f, new Color(245, 200, 66, 160), bobUpAndDown: false, 0u);
			ChipStockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(FormatChipStockLabel()), Config.ChipStockPos + new Vector3(0f, 0f, 0.5f), 12f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			CustomColShape.CreateCylinderColShape(Config.EnterInterior, 1.2f, 2f, 91003u, ColShapeEnums.ChipInteriorExit);
			NAPI.Marker.CreateMarker(1, Config.EnterInterior - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 91003u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Выход"), Config.EnterInterior + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 91003u);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_lathandy_01", Config.NpcPos, -2.7784252f, 91003u, "npc_chip", ColShapeEnums.ChipNpc, "~y~NPC~w~ Бригадир\nМикросхемы", isBlipVisible: false);
			for (int num = 0; num < Config.WorkPoints.Length; num++)
			{
				CustomColShape.CreateCylinderColShape(Config.WorkPoints[num], 1.2f, 2f, 91003u, ColShapeEnums.ChipWorkPoint, num);
				NAPI.Marker.CreateMarker(1, Config.WorkPoints[num] - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(255, 138, 61, 160), bobUpAndDown: false, 91003u);
			}
			PeriodicZoneWatchHub.Register(WatchGreenZone);
			Log.Write($"ChipRepair started, chips={ChipStock}");
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	private static string FormatChipStockLabel()
	{
		return $"~y~Склад чипов\n~w~Чипы: {ChipStock}";
	}

	private static void RefreshChipStockLabel()
	{
		if (!(ChipStockLabel == null))
		{
			ChipStockLabel.Text = Main.StringToU16(FormatChipStockLabel());
		}
	}

	private static void LoadChipStock()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		ResourceWarehouses resourceWarehouses = serverBD.ResourceWarehouses.Find(7);
		if (resourceWarehouses == null)
		{
			serverBD.Insert(new ResourceWarehouses
			{
				Id = 7,
				Iron = 0,
				Sand = 0,
				Wood = 0,
				Chips = 2500
			});
			ChipStock = 2500;
		}
		else
		{
			ChipStock = Math.Clamp(resourceWarehouses.Chips, 0, 100000);
		}
	}

	private static void SaveChipStock()
	{
		int chips = ChipStock;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				ServerBD db = ServerDb.OpenMain();
				try
				{
					if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.ResourceWarehouses, (ResourceWarehouses v) => v.Id == 7)))
					{
						await MySqlDuplicateKey.InsertOrUpdate(() => db.InsertAsync(new ResourceWarehouses
						{
							Id = 7,
							Iron = 0,
							Sand = 0,
							Wood = 0,
							Chips = chips
						}), () => db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 7).Set((ResourceWarehouses v) => v.Chips, chips).UpdateAsync());
					}
					else
					{
						await db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 7).Set((ResourceWarehouses v) => v.Chips, chips).UpdateAsync();
					}
				}
				finally
				{
					if (db != null)
					{
						await db.DisposeAsync();
					}
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveChipStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 140) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static int GetChipStock()
	{
		lock (StockLock)
		{
			return ChipStock;
		}
	}

	public static bool SetChipStock(int amount, bool persist = true)
	{
		amount = Math.Clamp(amount, 0, 100000);
		lock (StockLock)
		{
			ChipStock = amount;
		}
		if (persist)
		{
			SaveChipStock();
			RefreshChipStockLabel();
		}
		return true;
	}

	public static int AddChipStock(int amount, bool persist = true)
	{
		if (amount <= 0)
		{
			return 0;
		}
		int num2;
		lock (StockLock)
		{
			int num = Math.Min(100000, ChipStock + amount);
			num2 = num - ChipStock;
			ChipStock = num;
		}
		if ((num2 > 0) & persist)
		{
			SaveChipStock();
			RefreshChipStockLabel();
		}
		return num2;
	}

	private static bool TryConsumeChips(int amount)
	{
		lock (StockLock)
		{
			if (amount <= 0 || ChipStock < amount)
			{
				return false;
			}
			ChipStock -= amount;
		}
		SaveChipStock();
		RefreshChipStockLabel();
		return true;
	}

	private static void RefundReservedChips(ExtPlayer player)
	{
		int num = (player.HasData("CHIP_RESERVED") ? player.GetData<int>("CHIP_RESERVED") : 0);
		player.SetData("CHIP_RESERVED", 0);
		if (num > 0)
		{
			lock (StockLock)
			{
				ChipStock = Math.Min(100000, ChipStock + num);
			}
			SaveChipStock();
			RefreshChipStockLabel();
		}
	}

	[Interaction(ColShapeEnums.ChipStock, false, false)]
	public static void OnChipStock(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtVehicle extVehicle = player.Vehicle as ExtVehicle;
			if (extVehicle == null || !extVehicle.Exists)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Чипы на складе: {ChipStock}", 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (sessionData == null || characterData == null || vehicleLocalData == null)
			{
				return;
			}
			if (characterData.WorkID != 9 || !sessionData.WorkData.OnWork || vehicleLocalData.WorkId != JobsId.Supplier)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сдавать чипы может только поставщик на смене.", 3000);
				return;
			}
			if (vehicleLocalData.ResourceChips <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В багаже нет чипов.", 3000);
				return;
			}
			int num2;
			lock (StockLock)
			{
				int num = Math.Max(0, 100000 - ChipStock);
				if (num <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад чипов заполнен.", 3000);
					return;
				}
				num2 = Math.Min(vehicleLocalData.ResourceChips, num);
				vehicleLocalData.ResourceChips -= num2;
				ChipStock += num2;
			}
			VehicleManager.PersistResourceCargo(extVehicle);
			SaveChipStock();
			RefreshChipStockLabel();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сдано чипов: {num2}. На складе: {ChipStock}", 4000);
			NeptuneEvo.Jobs.Supplier.Repository.OnChipsDelivered(player, num2);
		}
		catch (Exception arg)
		{
			Log.Write($"OnChipStock Exception: {arg}");
		}
	}

	private static bool IsInsideGreenZone(Vector3 pos)
	{
		Vector3[] greenZoneCorners = Config.GreenZoneCorners;
		if (greenZoneCorners == null || greenZoneCorners.Length < 3)
		{
			return true;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		List<GreenZoneVertex> list = new List<GreenZoneVertex>(greenZoneCorners.Length);
		Vector3[] array = greenZoneCorners;
		foreach (Vector3 vector in array)
		{
			if (vector.Z < num)
			{
				num = vector.Z;
			}
			if (vector.Z > num2)
			{
				num2 = vector.Z;
			}
			list.Add(new GreenZoneVertex
			{
				x = vector.X,
				y = vector.Y,
				z = vector.Z
			});
		}
		num -= 2f;
		num2 = Math.Max(num2, num) + 25f;
		if (pos.Z < num || pos.Z > num2 + 2f)
		{
			return false;
		}
		return GreenZoneGeometry.PointInPolygon2D(pos.X, pos.Y, list);
	}

	private static void WatchGreenZone()
	{
		try
		{
			foreach (int key in InFactoryPlayers.Keys)
			{
				ExtPlayer playerByID = PlayerLookup.GetPlayerByID(key);
				byte value;
				if (playerByID == null || !playerByID.Exists)
				{
					InFactoryPlayers.TryRemove(key, out value);
				}
				else if (!IsInFactory(playerByID))
				{
					InFactoryPlayers.TryRemove(key, out value);
				}
				else if (!IsTeleportLocked(playerByID) && playerByID.Dimension == 91003 && !IsInsideGreenZone(playerByID.Position))
				{
					HandleZoneExitLikeMarker(playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"WatchGreenZone Exception: {arg}");
		}
	}

	public static void OnLeaveGreenZone(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && IsInFactory(player) && !IsTeleportLocked(player) && player.Dimension == 91003)
			{
				HandleZoneExitLikeMarker(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnLeaveGreenZone Exception: {arg}");
		}
	}

	private static void SetInFactory(ExtPlayer player, bool value)
	{
		player.SetData("CHIP_IN_FACTORY", value);
		if (value)
		{
			InFactoryPlayers[player.Value] = 1;
		}
		else
		{
			InFactoryPlayers.TryRemove(player.Value, out var _);
		}
	}

	private static bool IsInFactory(ExtPlayer player)
	{
		if (player.HasData("CHIP_IN_FACTORY"))
		{
			return player.GetData<bool>("CHIP_IN_FACTORY");
		}
		return false;
	}

	public static bool IsPlayerInFactory(ExtPlayer player)
	{
		if (player != null && player.Exists)
		{
			return IsInFactory(player);
		}
		return false;
	}

	private static bool IsTeleportLocked(ExtPlayer player)
	{
		if (player.HasData("CHIP_TP_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("CHIP_TP_CD");
		}
		return false;
	}

	private static void LockTeleport(ExtPlayer player)
	{
		player.SetData("CHIP_TP_CD", DateTime.Now.AddMilliseconds(3500.0));
		player.SetData("CHIP_ZONE_EJECT_CD", DateTime.Now.AddSeconds(4.0));
	}

	private static void HandleZoneExitLikeMarker(ExtPlayer player)
	{
		if (!(player == null) && player.Exists && !IsTeleportLocked(player) && (!player.HasData("CHIP_ZONE_EJECT_CD") || !(DateTime.Now < player.GetData<DateTime>("CHIP_ZONE_EJECT_CD"))))
		{
			player.SetData("CHIP_ZONE_EJECT_CD", DateTime.Now.AddSeconds(3.0));
			if (InMinigame(player))
			{
				RefundReservedChips(player);
				ReleaseSlot(player);
				player.SetData("CHIP_MINIGAME", value: false);
				ClientEvents.client_chiprepair_close(player);
			}
			if (IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала увольтесь у бригадира.", 3000);
				TeleportTo(player, Config.EnterInterior, 66.06245f, 91003u);
			}
			else
			{
				ExitToStreet(player);
			}
		}
	}

	private static void ExitToStreet(ExtPlayer player)
	{
		SetInFactory(player, value: false);
		TeleportTo(player, Config.EnterStreet, 49.5097f, 0u);
	}

	private static int PayBase(int chipCount)
	{
		return chipCount switch
		{
			1 => 2800000, 
			2 => 4200000, 
			3 => 5600000, 
			_ => 0, 
		};
	}

	private static int PayForBoard(ExtPlayer player, int chipCount)
	{
		int num = PayBase(chipCount);
		if (num <= 0)
		{
			return 0;
		}
		double num2 = NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player);
		if (num2 <= 0.0 || double.IsNaN(num2) || double.IsInfinity(num2))
		{
			num2 = 1.0;
		}
		double num3 = (double)num * num2;
		if (num3 <= 0.0)
		{
			return 0;
		}
		if (num3 >= 2147483647.0)
		{
			return int.MaxValue;
		}
		return (int)Math.Round(num3);
	}

	private static bool IsOnWork(ExtPlayer player)
	{
		if (player.HasData("CHIP_ON_WORK"))
		{
			return player.GetData<bool>("CHIP_ON_WORK");
		}
		return false;
	}

	private static bool InMinigame(ExtPlayer player)
	{
		if (player.HasData("CHIP_MINIGAME"))
		{
			return player.GetData<bool>("CHIP_MINIGAME");
		}
		return false;
	}

	private static bool OnMinigameCooldown(ExtPlayer player)
	{
		if (player.HasData("CHIP_MINIGAME_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("CHIP_MINIGAME_CD");
		}
		return false;
	}

	private static void SetMinigameCooldown(ExtPlayer player)
	{
		player.SetData("CHIP_MINIGAME_CD", DateTime.Now.AddMilliseconds(2000.0));
	}

	private static void ReleaseSlot(ExtPlayer player)
	{
		if (!player.HasData("CHIP_SLOT"))
		{
			return;
		}
		int data = player.GetData<int>("CHIP_SLOT");
		if (data >= 0 && data < Slots.Length)
		{
			if (Slots[data].LockedBy == player.Value)
			{
				Slots[data].LockedBy = -1;
			}
			player.SetData("CHIP_SLOT", -1);
		}
	}

	private static int FindFirstFreeSlot()
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].LockedBy == -1)
			{
				return i;
			}
		}
		return -1;
	}

	private static void TeleportTo(ExtPlayer player, Vector3 pos, float heading, uint dimension)
	{
		if (player == null || !player.Exists || IsTeleportLocked(player))
		{
			return;
		}
		LockTeleport(player);
		ClientEvents.freeze(player, true);
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(50, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						if (player2.IsInVehicle)
						{
							player2.WarpOutOfVehicle();
						}
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player2, pos, dimension, instancedFullVoiceAndRadioReset: true, heading);
						Timers.StartOnce(700, () =>
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player3))
								{
									ClientEvents.freeze(player3, false);
								}
							}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 490);
						}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 490);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"TeleportTo Exception: {arg}");
				}
			}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 483);
		}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 483);
	}

	[Interaction(ColShapeEnums.ChipStreetEnter, false, false)]
	public static void OnStreetEnter(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !IsTeleportLocked(player))
			{
				SetInFactory(player, value: true);
				TeleportTo(player, Config.EnterInterior, 66.06245f, 91003u);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnStreetEnter Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.ChipInteriorExit, false, false)]
	public static void OnInteriorExit(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !IsTeleportLocked(player))
			{
				if (IsOnWork(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала увольтесь у бригадира.", 3000);
				}
				else
				{
					ExitToStreet(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnInteriorExit Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.ChipNpc, false, false)]
	public static void OnNpc(ExtPlayer player, int index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int num = (IsOnWork(player) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel("npc_chip", num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_chip", num, 0, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnNpc Exception: {arg}");
		}
	}

	public static void Take(ExtPlayer player, int index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				switch (index)
				{
				case 1:
					Hire(player);
					break;
				case 2:
					Fire(player);
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Take Exception: {arg}");
		}
	}

	public static void Hire(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.Dimension != 91003 || !IsInFactory(player))
			{
				return;
			}
			if (player.Position.DistanceTo(Config.NpcPos) > 3f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите к бригадиру.", 3000);
			}
			else if (IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже на смене.", 3000);
			}
			else
			{
				if (WorkManager.BlockCivilianWorkIfOnDuty(player))
				{
					return;
				}
				if (characterData.LVL < 10)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужен {10} уровень.", 3000);
					return;
				}
				if (characterData.Gender)
				{
					ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
					ClothesComponents.SetSpecialClothes(player, 11, 132, 0);
					ClothesComponents.SetSpecialClothes(player, 4, 33, 0);
					ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 129, 0);
				}
				else
				{
					ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
					ClothesComponents.SetSpecialClothes(player, 11, 129, 0);
					ClothesComponents.SetSpecialClothes(player, 4, 32, 0);
					ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 159, 0);
				}
				NeptuneEvo.Chars.Repository.LoadAccessories(player);
				player.SetData("CHIP_ON_WORK", value: true);
				player.SetData("CHIP_MINIGAME", value: false);
				player.SetData("CHIP_SLOT", -1);
				ShowWorkPoint(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы устроились на ремонт микросхем. Идите к свободному столу.", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Hire Exception: {arg}");
		}
	}

	public static void Fire(ExtPlayer player)
	{
		try
		{
			if (!IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не работаете здесь.", 3000);
			}
			else
			{
				EndShift(player, notify: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Fire Exception: {arg}");
		}
	}

	private static void EndShift(ExtPlayer player, bool notify)
	{
		if (InMinigame(player))
		{
			RefundReservedChips(player);
			ClientEvents.client_chiprepair_close(player);
		}
		ReleaseSlot(player);
		ClearJobHud(player);
		Customization.ApplyCharacter(player);
		player.SetData("CHIP_ON_WORK", value: false);
		player.SetData("CHIP_MINIGAME", value: false);
		player.SetData("CHIP_SLOT", -1);
		player.SetData("CHIP_RESERVED", 0);
		if (notify)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уволились.", 3000);
		}
	}

	private static void ShowWorkPoint(ExtPlayer player)
	{
		int num = FindFirstFreeSlot();
		if (num < 0)
		{
			num = 0;
		}
		Vector3 vector = Config.WorkPoints[num];
		ClientEvents.deleteCheckpoint(player, 22.ToString());
		ClientEvents.createCheckpoint(player, 22.ToString(), 1, (vector - new Vector3(0f, 0f, 1.2f)).X, (vector - new Vector3(0f, 0f, 1.2f)).Y, (vector - new Vector3(0f, 0f, 1.2f)).Z, 1f, 91003, 255, 138, 61);
		ClientEvents.createWorkBlip(player, vector.X, vector.Y, vector.Z);
	}

	private static void ClearJobHud(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 22.ToString());
		ClientEvents.deleteWorkBlip(player);
	}

	[Interaction(ColShapeEnums.ChipWorkPoint, false, false)]
	public static void OnWorkPoint(ExtPlayer player, int slotIndex)
	{
		try
		{
			if (!player.IsCharacterData() || slotIndex < 0 || slotIndex >= Slots.Length)
			{
				return;
			}
			if (!IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь у бригадира.", 3000);
			}
			else
			{
				if (InMinigame(player) || OnMinigameCooldown(player))
				{
					return;
				}
				WorkSlot workSlot = Slots[slotIndex];
				if (workSlot.LockedBy != -1 && workSlot.LockedBy != player.Value)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Стол занят.", 3000);
					return;
				}
				int num = 1 + new Random().Next(3);
				if (!TryConsumeChips(num))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужно {num} чип(ов) на складе. Сейчас: {ChipStock}.", 4000);
					return;
				}
				workSlot.LockedBy = player.Value;
				player.SetData("CHIP_SLOT", slotIndex);
				player.SetData("CHIP_RESERVED", num);
				player.SetData("CHIP_MINIGAME", value: true);
				player.SetData("CHIP_MINIGAME_AT", DateTime.Now);
				ClientEvents.client_chiprepair_start(player, num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWorkPoint Exception: {arg}");
		}
	}

	[CustomEvent("chiprepair.finish")]
	public static void FinishMinigame(ExtPlayer player, int chipCount, int brokenFlag)
	{
		if (!InboundArgs.chiprepair_finishArgs.TryParse(new object[2] { chipCount, brokenFlag }, out var dto, out var _))
		{
			return;
		}
		chipCount = dto.A0;
		brokenFlag = dto.A1;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (!(player == null) && player.IsCharacterData() && InMinigame(player))
				{
					if (!IsOnWork(player) || player.Dimension != 91003 || !IsInFactory(player) || !player.HasData("CHIP_MINIGAME_AT") || (DateTime.Now - player.GetData<DateTime>("CHIP_MINIGAME_AT")).TotalMilliseconds < 8000.0 || !player.HasData("CHIP_SLOT") || player.GetData<int>("CHIP_SLOT") < 0 || player.GetData<int>("CHIP_SLOT") >= Config.WorkPoints.Length || player.Position.DistanceTo(Config.WorkPoints[player.GetData<int>("CHIP_SLOT")]) > 3.5f)
					{
						ForceCloseMinigame(player);
					}
					else
					{
						int num = (player.HasData("CHIP_RESERVED") ? player.GetData<int>("CHIP_RESERVED") : 0);
						player.SetData("CHIP_RESERVED", 0);
						player.SetData("CHIP_MINIGAME", value: false);
						ReleaseSlot(player);
						SetMinigameCooldown(player);
						if (num <= 0)
						{
							ClientEvents.client_chiprepair_close(player);
							if (IsOnWork(player))
							{
								ShowWorkPoint(player);
							}
						}
						else if (brokenFlag != 0)
						{
							ClientEvents.client_chiprepair_close(player);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Плата забракована. Оплата не начислена.", 4000);
							if (IsOnWork(player))
							{
								ShowWorkPoint(player);
							}
						}
						else
						{
							int num2 = PayForBoard(player, num);
							if (num2 <= 0)
							{
								ClientEvents.client_chiprepair_close(player);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Оплата не начислена.", 3000);
								if (IsOnWork(player))
								{
									ShowWorkPoint(player);
								}
							}
							else
							{
								EconomyRewardTicks.CreditJobCash(player, "chiprepair", num2, "chiprepair_pay");
								Zdobich.AddWorkQuestEarnings(player, num2);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"+${num2}", 3000);
								ClientEvents.client_chiprepair_close(player);
								if (IsOnWork(player))
								{
									ShowWorkPoint(player);
								}
							}
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"FinishMinigame Exception: {arg}");
			}
		}, "FinishMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ChipRepair\\Repository.cs", 735);
	}

	[CustomEvent("chiprepair.cancel")]
	public static void CancelMinigame(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && InMinigame(player))
			{
				ForceCloseMinigame(player);
				if (IsOnWork(player))
				{
					ShowWorkPoint(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CancelMinigame Exception: {arg}");
		}
	}

	public static void ForceCloseMinigame(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && InMinigame(player))
			{
				player.SetData("CHIP_MINIGAME", value: false);
				RefundReservedChips(player);
				ReleaseSlot(player);
				SetMinigameCooldown(player);
				ClientEvents.client_chiprepair_close(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceCloseMinigame Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (!(player == null) && IsOnWork(player))
			{
				EndShift(player, notify: false);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Смена прервана.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnDisconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (!(player == null))
			{
				if (InMinigame(player))
				{
					ClientEvents.client_chiprepair_close(player);
				}
				RefundReservedChips(player);
				ReleaseSlot(player);
				SetInFactory(player, value: false);
				if (IsOnWork(player))
				{
					player.SetData("CHIP_ON_WORK", value: false);
					player.SetData("CHIP_MINIGAME", value: false);
					player.SetData("CHIP_SLOT", -1);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnDisconnect Exception: {arg}");
		}
	}
}
