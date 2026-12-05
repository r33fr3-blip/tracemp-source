using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Glassblower;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.Jobs.Sawmill;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Truckers : Script
{
	private static readonly nLog Log = new nLog("Jobs.Truckers");

	public const int CyclePay = 150000000;

	public const int LoadPerResource = 1000;

	public const int DutyCapacity = 3000;

	private const int CheckpointUid = 10;

	private const string DataRentPed = "TRUCKER_RENT_PED";

	private static readonly Vector3[] DeliveryPoints = new Vector3[3]
	{
		NeptuneEvo.Jobs.Metalworking.Config.IronStockPos,
		NeptuneEvo.Jobs.Sawmill.Config.WoodStockPos,
		NeptuneEvo.Jobs.Glassblower.Config.SandStockPos
	};

	private static readonly string[] DeliveryNames = new string[3] { "Металлообработка", "Лесопилка", "Стеклозавод" };

	private static ExtVehicle? GetRentTruck(ExtPlayer player)
	{
		ExtVehicle extVehicle = player.GetSessionData()?.RentData?.Vehicle;
		if (extVehicle == null || !extVehicle.Exists)
		{
			return null;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Trucker)
		{
			return null;
		}
		return extVehicle;
	}

	private static int GetVehicleCargoTotal(ExtVehicle? vehicle)
	{
		VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return 0;
		}
		return vehicleLocalData.ResourceIron + vehicleLocalData.ResourceSand + vehicleLocalData.ResourceWood + vehicleLocalData.ResourceChips;
	}

	public static bool HasLoadedCargo(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.OrderData.GotProduct)
		{
			return true;
		}
		return GetVehicleCargoTotal(GetRentTruck(player)) > 0;
	}

	private static void ReturnCargoToWarehouse(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			OrderData orderData = sessionData.OrderData;
			if (orderData.WarehouseId < 0)
			{
				return;
			}
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			ExtVehicle rentTruck = GetRentTruck(player);
			VehicleLocalData vehicleLocalData = (((object)rentTruck != null) ? rentTruck.GetVehicleLocalData() : null);
			if (vehicleLocalData != null && GetVehicleCargoTotal(rentTruck) > 0)
			{
				num = vehicleLocalData.ResourceIron;
				num2 = vehicleLocalData.ResourceSand;
				num3 = vehicleLocalData.ResourceWood;
				vehicleLocalData.ResourceIron = 0;
				vehicleLocalData.ResourceSand = 0;
				vehicleLocalData.ResourceWood = 0;
				if (rentTruck != null)
				{
					VehicleManager.PersistResourceCargo(rentTruck);
				}
			}
			else if (orderData.RemainingIron + orderData.RemainingSand + orderData.RemainingWood > 0)
			{
				num = orderData.RemainingIron;
				num2 = orderData.RemainingSand;
				num3 = orderData.RemainingWood;
			}
			if (num + num2 + num3 > 0)
			{
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(orderData.WarehouseId, ResourceKind.Iron, num);
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(orderData.WarehouseId, ResourceKind.Sand, num2);
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(orderData.WarehouseId, ResourceKind.Wood, num3);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReturnCargoToWarehouse Exception: {arg}");
		}
	}

	public static void ClearRoute(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			ReturnCargoToWarehouse(player);
			OrderData orderData = sessionData.OrderData;
			orderData.WarehouseId = -1;
			int num = (orderData.CargoSand = 0);
			int cargoIron = (orderData.CargoWood = num);
			orderData.CargoIron = cargoIron;
			num = (orderData.RemainingSand = 0);
			cargoIron = (orderData.RemainingWood = num);
			orderData.RemainingIron = cargoIron;
			orderData.GotProduct = false;
			ClientEvents.deleteCheckpoint(player, 10.ToString());
			ClientEvents.deleteWorkBlip(player);
		}
	}

	public static void CancelOrder(ExtPlayer player)
	{
		ClearRoute(player);
	}

	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null && !WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			sessionData.WorkData.OnWork = true;
			EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
			ClientEvents.client_jobStockBlips_setDuty(player, true);
			ClearRoute(player);
			AssignWarehouse(player);
		}
	}

	public static bool EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (!sessionData.WorkData.OnWork)
		{
			return false;
		}
		if (HasLoadedCargo(player))
		{
			ClearRoute(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Груз возвращён на склад.", 4000);
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
		sessionData.WorkData.OnWork = false;
		ClientEvents.client_jobStockBlips_setDuty(player, false);
		ClearRoute(player);
		return true;
	}

	public static void TryHire(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.WorkID == 6)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже работаете дальнобойщиком.", 3000);
			}
			else
			{
				WorkManager.JobJoin(player, 6);
			}
		}
	}

	public static void TryFire(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		if (characterData.WorkID != 6)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не работаете дальнобойщиком.", 3000);
			return;
		}
		if (HasLoadedCargo(player))
		{
			ClearRoute(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Груз возвращён на склад.", 4000);
		}
		if (sessionData.WorkData.OnWork)
		{
			sessionData.WorkData.OnWork = false;
			ClientEvents.client_jobStockBlips_setDuty(player, false);
		}
		ClearRoute(player);
		if (sessionData.RentData != null)
		{
			Rentcar.OnReturnVehicle(player);
		}
		WorkManager.Layoff(player);
	}

	public static void OpenRentCars(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int num = (player.HasData("TRUCKER_RENT_PED") ? player.GetData<int>("TRUCKER_RENT_PED") : (-1));
				if (num >= 0)
				{
					Rentcar.OpenRentMenuByPed(player, num);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenRentCars Exception: {arg}");
		}
	}

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				player.SetData("TRUCKER_RENT_PED", pedIndex);
				int num = ((characterData.WorkID == 6) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel("npc_trucker_rent", num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, pedIndex, "npc_trucker_rent", num, 0, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenNpcMenu Exception: {arg}");
		}
	}

	public static void Take(ExtPlayer player, int index)
	{
		switch (index)
		{
		case 1:
			TryHire(player);
			break;
		case 2:
			TryFire(player);
			break;
		case 3:
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.WorkID != 6)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
				}
				else
				{
					OpenRentCars(player);
				}
			}
			break;
		}
		}
	}

	public static int GetEffectiveCapacity(ExtPlayer player, ExtVehicle vehicle)
	{
		if (player == null || vehicle == null || !vehicle.Exists)
		{
			return NeptuneEvo.Jobs.ResourceGather.Config.GetVehicleCapacity(vehicle?.Model ?? 0);
		}
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (characterData != null && sessionData != null && vehicleLocalData != null && characterData.WorkID == 6 && sessionData.WorkData.OnWork && vehicleLocalData.WorkId == JobsId.Trucker)
		{
			return 3000;
		}
		return NeptuneEvo.Jobs.ResourceGather.Config.GetVehicleCapacity(vehicle.Model);
	}

	public static void AssignWarehouse(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		List<int> list = new List<int>();
		for (int i = 0; i < 3; i++)
		{
			var (num, num2, num3) = NeptuneEvo.Jobs.ResourceGather.Repository.GetWarehouseStock(i);
			if (num > 0 || num2 > 0 || num3 > 0)
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Все склады пусты. Ждите поставок.", 5000);
			return;
		}
		int num4 = list[new Random().Next(list.Count)];
		sessionData.OrderData.WarehouseId = num4;
		sessionData.OrderData.GotProduct = false;
		Vector3 item = Points.Stocks[NeptuneEvo.Jobs.ResourceGather.Config.AutoKeys[num4]].Pos;
		ClientEvents.createWaypoint(player, item.X, item.Y);
		ClientEvents.createCheckpoint(player, 10.ToString(), 1, (item - new Vector3(0.0, 0.0, 1.5)).X, (item - new Vector3(0.0, 0.0, 1.5)).Y, (item - new Vector3(0.0, 0.0, 1.5)).Z, 7f, 0, 255, 200, 0);
		ClientEvents.createWorkBlip(player, item.X, item.Y, item.Z);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Едьте на склад: " + NeptuneEvo.Jobs.ResourceGather.Config.WarehouseNames[num4], 8000);
	}

	public static bool TryLoadAtWarehouse(ExtPlayer player, int warehouseId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return false;
			}
			if (characterData.WorkID != 6 || !sessionData.WorkData.OnWork)
			{
				return false;
			}
			if (sessionData.OrderData.GotProduct)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Груз уже загружен. Развезите его по заводам.", 4000);
				return true;
			}
			if (sessionData.OrderData.WarehouseId < 0)
			{
				return false;
			}
			if (sessionData.OrderData.WarehouseId != warehouseId)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это не ваш назначенный склад.", 3000);
				return true;
			}
			RentData rentData = sessionData.RentData;
			if (rentData == null || !player.IsInVehicle || rentData.Vehicle != player.Vehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeInTruck), 3000);
				return true;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			VehicleLocalData vehicleLocalData = (((object)extVehicle != null) ? extVehicle.GetVehicleLocalData() : null);
			if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Trucker)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
				return true;
			}
			if (vehicleLocalData.ResourceIron + vehicleLocalData.ResourceSand + vehicleLocalData.ResourceWood + vehicleLocalData.ResourceChips > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Освободите багаж перед загрузкой рейса.", 4000);
				return true;
			}
			int num = NeptuneEvo.Jobs.ResourceGather.Repository.TakeUpTo(warehouseId, ResourceKind.Iron, 1000);
			int num2 = NeptuneEvo.Jobs.ResourceGather.Repository.TakeUpTo(warehouseId, ResourceKind.Sand, 1000);
			int num3 = NeptuneEvo.Jobs.ResourceGather.Repository.TakeUpTo(warehouseId, ResourceKind.Wood, 1000);
			if (num + num2 + num3 <= 0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Склад пуст. Назначаем другой.", 4000);
				AssignWarehouse(player);
				return true;
			}
			if (num + num2 + num3 > 3000)
			{
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(warehouseId, ResourceKind.Iron, num);
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(warehouseId, ResourceKind.Sand, num2);
				NeptuneEvo.Jobs.ResourceGather.Repository.AddWarehouseAmount(warehouseId, ResourceKind.Wood, num3);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Превышен лимит груза.", 3000);
				return true;
			}
			vehicleLocalData.ResourceIron = num;
			vehicleLocalData.ResourceSand = num2;
			vehicleLocalData.ResourceWood = num3;
			if (extVehicle != null)
			{
				VehicleManager.PersistResourceCargo(extVehicle);
			}
			OrderData orderData = sessionData.OrderData;
			int cargoIron = (orderData.RemainingIron = num);
			orderData.CargoIron = cargoIron;
			cargoIron = (orderData.RemainingSand = num2);
			orderData.CargoSand = cargoIron;
			cargoIron = (orderData.RemainingWood = num3);
			orderData.CargoWood = cargoIron;
			orderData.GotProduct = true;
			ClientEvents.deleteCheckpoint(player, 10.ToString());
			ShowNextDelivery(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Загружено: железо {num}, дерево {num3}, песок {num2}. Развезите по заводам.", 7000);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryLoadAtWarehouse Exception: {arg}");
			return false;
		}
	}

	public static void OnResourceDelivered(ExtPlayer player, ResourceKind kind, int amount)
	{
		try
		{
			if (amount <= 0)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null && characterData.WorkID == 6 && sessionData.WorkData.OnWork && sessionData.OrderData.GotProduct)
			{
				OrderData orderData = sessionData.OrderData;
				switch (kind)
				{
				default:
					return;
				case ResourceKind.Iron:
					orderData.RemainingIron = Math.Max(0, orderData.RemainingIron - amount);
					break;
				case ResourceKind.Sand:
					orderData.RemainingSand = Math.Max(0, orderData.RemainingSand - amount);
					break;
				case ResourceKind.Wood:
					orderData.RemainingWood = Math.Max(0, orderData.RemainingWood - amount);
					break;
				}
				if (orderData.RemainingIron <= 0 && orderData.RemainingSand <= 0 && orderData.RemainingWood <= 0)
				{
					CompleteCycle(player);
				}
				else
				{
					ShowNextDelivery(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceDelivered Exception: {arg}");
		}
	}

	private static void CompleteCycle(ExtPlayer player)
	{
		SessionData? sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		ClearRoute(player);
		int num = Convert.ToInt32(150000000f * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
		EconomyRewardTicks.CreditJobCash(player, "truckers", num, "truckers_pay");
		Zdobich.AddWorkQuestEarnings(player, num);
		GameLog.Money("server", $"player({characterData.UUID})", num, "truckerCycle");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Рейс завершён. +${num}", 5000);
		if (characterData.JobSkills.ContainsKey(6))
		{
			if (characterData.JobSkills[6] < 700)
			{
				characterData.JobSkills[6]++;
			}
		}
		else
		{
			characterData.JobSkills.Add(6, 1);
		}
		AssignWarehouse(player);
	}

	private static void ShowNextDelivery(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			OrderData orderData = sessionData.OrderData;
			int num = -1;
			if (orderData.RemainingIron > 0)
			{
				num = 0;
			}
			else if (orderData.RemainingWood > 0)
			{
				num = 1;
			}
			else if (orderData.RemainingSand > 0)
			{
				num = 2;
			}
			if (num >= 0)
			{
				Vector3 vector = DeliveryPoints[num];
				ClientEvents.createWaypoint(player, vector.X, vector.Y);
				ClientEvents.createCheckpoint(player, 10.ToString(), 1, (vector - new Vector3(0.0, 0.0, 1.5)).X, (vector - new Vector3(0.0, 0.0, 1.5)).Y, (vector - new Vector3(0.0, 0.0, 1.5)).Z, 7f, 0, 255, 0, 0);
				ClientEvents.createWorkBlip(player, vector.X, vector.Y, vector.Z);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Следующая точка: " + DeliveryNames[num], 5000);
			}
		}
	}

	public static bool RejectWrongUnload(ExtPlayer player, ResourceKind expected)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return false;
		}
		if (characterData.WorkID != 6 || !sessionData.OrderData.GotProduct)
		{
			return false;
		}
		ExtVehicle obj = player.Vehicle as ExtVehicle;
		VehicleLocalData vehicleLocalData = (((object)obj != null) ? obj.GetVehicleLocalData() : null);
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (expected switch
		{
			ResourceKind.Iron => vehicleLocalData.ResourceIron, 
			ResourceKind.Sand => vehicleLocalData.ResourceSand, 
			ResourceKind.Wood => vehicleLocalData.ResourceWood, 
			ResourceKind.Chips => vehicleLocalData.ResourceChips, 
			_ => 0, 
		} > 0)
		{
			return false;
		}
		if (vehicleLocalData.ResourceIron + vehicleLocalData.ResourceSand + vehicleLocalData.ResourceWood + vehicleLocalData.ResourceChips <= 0)
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сюда принимается только " + expected switch
		{
			ResourceKind.Iron => "железо", 
			ResourceKind.Sand => "песок", 
			ResourceKind.Wood => "дерево", 
			_ => "ресурс", 
		} + ".", 4000);
		return true;
	}
}
