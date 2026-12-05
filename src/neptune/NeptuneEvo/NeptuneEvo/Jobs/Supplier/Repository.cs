using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Supplier;

internal class Repository : Script
{
	private static readonly nLog Log = new nLog("Jobs.Supplier");

	private const string DataRentPed = "SUPPLIER_RENT_PED";

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Supplier.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Log.Write("Supplier started");
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	private static bool HasLoadedCargo(ExtPlayer player)
	{
		return player.GetSessionData()?.OrderData.GotProduct ?? false;
	}

	public static void ClearRoute(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 26.ToString());
		ClientEvents.deleteWorkBlip(player);
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.OrderData.GotProduct = false;
			sessionData.OrderData.WarehouseId = -1;
		}
	}

	public static bool EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return false;
		}
		if (characterData.WorkID != 9)
		{
			return false;
		}
		if (!sessionData.WorkData.OnWork)
		{
			return true;
		}
		ReturnLoadedChips(player);
		ClearRoute(player);
		sessionData.WorkData.OnWork = false;
		ClientEvents.client_jobStockBlips_setDuty(player, false);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
		return true;
	}

	private static void ReturnLoadedChips(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			ExtVehicle extVehicle = sessionData.RentData?.Vehicle ?? (player.IsInVehicle ? ExtVehicle.FromVehicle(player.Vehicle) : null);
			VehicleLocalData vehicleLocalData = (((object)extVehicle != null) ? extVehicle.GetVehicleLocalData() : null);
			int num = vehicleLocalData?.ResourceChips ?? 0;
			if (num <= 0 && sessionData.OrderData.GotProduct)
			{
				num = 250;
			}
			if (num <= 0)
			{
				return;
			}
			if (vehicleLocalData != null)
			{
				vehicleLocalData.ResourceChips = 0;
				if (extVehicle != null)
				{
					VehicleManager.PersistResourceCargo(extVehicle);
				}
			}
			NeptuneEvo.Jobs.Metalworking.Repository.RefundSupplierChips(num);
			sessionData.OrderData.GotProduct = false;
		}
		catch (Exception arg)
		{
			Log.Write($"ReturnLoadedChips Exception: {arg}");
		}
	}

	public static void StartWork(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null)
			{
				if (characterData.WorkID != 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь поставщиком.", 3000);
				}
				else if (!WorkManager.BlockCivilianWorkIfOnDuty(player))
				{
					sessionData.WorkData.OnWork = true;
					EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
					ClientEvents.client_jobStockBlips_setDuty(player, true);
					ShowLoadPoint(player);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Едьте на склад железа (завод) за чипами.", 6000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"StartWork Exception: {arg}");
		}
	}

	public static void ShowLoadPoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.OrderData.GotProduct = false;
			Vector3 loadPoint = Config.LoadPoint;
			ClientEvents.createWaypoint(player, loadPoint.X, loadPoint.Y);
			ClientEvents.createCheckpoint(player, 26.ToString(), 1, (loadPoint - new Vector3(0.0, 0.0, 1.5)).X, (loadPoint - new Vector3(0.0, 0.0, 1.5)).Y, (loadPoint - new Vector3(0.0, 0.0, 1.5)).Z, 7f, 0, 255, 200, 0);
			ClientEvents.createWorkBlip(player, loadPoint.X, loadPoint.Y, loadPoint.Z);
		}
	}

	private static void ShowUnloadPoint(ExtPlayer player)
	{
		Vector3 unloadPoint = Config.UnloadPoint;
		ClientEvents.createWaypoint(player, unloadPoint.X, unloadPoint.Y);
		ClientEvents.createCheckpoint(player, 26.ToString(), 1, (unloadPoint - new Vector3(0.0, 0.0, 1.5)).X, (unloadPoint - new Vector3(0.0, 0.0, 1.5)).Y, (unloadPoint - new Vector3(0.0, 0.0, 1.5)).Z, 7f, 0, 255, 0, 0);
		ClientEvents.createWorkBlip(player, unloadPoint.X, unloadPoint.Y, unloadPoint.Z);
	}

	public static bool TryLoadAtFactory(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return false;
			}
			if (characterData.WorkID != 9 || !sessionData.WorkData.OnWork)
			{
				return false;
			}
			if (sessionData.OrderData.GotProduct)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Груз уже загружен. Везите на склад чипов.", 4000);
				return true;
			}
			RentData rentData = sessionData.RentData;
			if (rentData == null || !player.IsInVehicle || rentData.Vehicle != player.Vehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужно быть в арендованном VCLASS.", 3000);
				return true;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			VehicleLocalData vehicleLocalData = (((object)extVehicle != null) ? extVehicle.GetVehicleLocalData() : null);
			if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Supplier)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
				return true;
			}
			if (vehicleLocalData.ResourceIron + vehicleLocalData.ResourceSand + vehicleLocalData.ResourceWood + vehicleLocalData.ResourceChips > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Освободите багаж перед загрузкой.", 4000);
				return true;
			}
			int num = NeptuneEvo.Jobs.Metalworking.Repository.TakeUpToChips(250);
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Склад чипов на заводе пуст. Ждите производство.", 5000);
				return true;
			}
			vehicleLocalData.ResourceChips = num;
			if (extVehicle != null)
			{
				VehicleManager.PersistResourceCargo(extVehicle);
			}
			sessionData.OrderData.GotProduct = true;
			ClientEvents.deleteCheckpoint(player, 26.ToString());
			ShowUnloadPoint(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Загружено чипов: {num}. Везите на Chip_Sklad.", 7000);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryLoadAtFactory Exception: {arg}");
			return false;
		}
	}

	public static void OnChipsDelivered(ExtPlayer player, int amount)
	{
		try
		{
			if (amount <= 0)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null && characterData.WorkID == 9 && sessionData.WorkData.OnWork && sessionData.OrderData.GotProduct)
			{
				ExtVehicle? obj = sessionData.RentData?.Vehicle ?? (player.IsInVehicle ? ExtVehicle.FromVehicle(player.Vehicle) : null);
				VehicleLocalData vehicleLocalData = (((object)obj != null) ? obj.GetVehicleLocalData() : null);
				if (vehicleLocalData == null || vehicleLocalData.ResourceChips <= 0)
				{
					CompleteCycle(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnChipsDelivered Exception: {arg}");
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
		int num = Convert.ToInt32(25000000f * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
		EconomyRewardTicks.CreditJobCash(player, "supplier", num, "supplier_pay");
		Zdobich.AddWorkQuestEarnings(player, num);
		GameLog.Money("server", $"player({characterData.UUID})", num, "supplierCycle");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Рейс завершён. +${num}", 5000);
		if (characterData.JobSkills.ContainsKey(9))
		{
			if (characterData.JobSkills[9] < 700)
			{
				characterData.JobSkills[9]++;
			}
		}
		else
		{
			characterData.JobSkills.Add(9, 1);
		}
		ShowLoadPoint(player);
		if (NeptuneEvo.Jobs.Metalworking.Repository.GetChipStock() <= 0)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "На складе завода нет чипов. Ждите производство.", 5000);
		}
	}

	public static void TryHire(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.WorkID == 9)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже работаете поставщиком.", 3000);
			}
			else if (characterData.LVL < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужен {1} уровень.", 3000);
			}
			else
			{
				WorkManager.JobJoin(player, 9);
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
		if (characterData.WorkID != 9)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не работаете поставщиком.", 3000);
			return;
		}
		if (HasLoadedCargo(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя уволиться с загруженным грузом.", 4000);
			return;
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
				int num = (player.HasData("SUPPLIER_RENT_PED") ? player.GetData<int>("SUPPLIER_RENT_PED") : (-1));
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
				player.SetData("SUPPLIER_RENT_PED", pedIndex);
				int num = ((characterData.WorkID == 9) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel("npc_supplier_rent", num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, pedIndex, "npc_supplier_rent", num, 0, 0);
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
				if (characterData.WorkID != 9)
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
}
