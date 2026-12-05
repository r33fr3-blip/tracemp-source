using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.Supplier;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic.Orders;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

public class Repository
{
	private static void StopWorkExitTimer(SessionData sessionData)
	{
		if (sessionData?.TimersData != null)
		{
			if (sessionData.TimersData.WorkExitTimer != null)
			{
				Timers.Stop(sessionData.TimersData.WorkExitTimer);
				sessionData.TimersData.WorkExitTimer = null;
			}
			if (sessionData.WorkData != null)
			{
				sessionData.WorkData.TimerCount = 0;
			}
		}
	}

	public static void OnPlayerEnterVehicle(ExtPlayer player, ExtVehicle vehicle, sbyte seatId)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || seatId != 0)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Work)
		{
			if (vehicleLocalData.WorkDriver != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehBusy), 3000);
				VehicleManager.WarpPlayerOutOfVehicle(player);
			}
			else
			{
				StopWorkExitTimer(sessionData);
			}
		}
	}

	public static void OnPlayerExitVehicle(ExtPlayer player, ExtVehicle vehicle)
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
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.WorkId != JobsId.None && vehicleLocalData.WorkDriver == characterData.UUID)
		{
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.FjobNotify));
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehjobNotify), 8000);
			StopWorkExitTimer(sessionData);
			sessionData.TimersData.WorkExitTimer = Timers.Start(1000, () =>
			{
				timer_playerExitWorkVehicle(player, vehicle);
			}, isnapitask: true, "OnPlayerExitVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Repository.cs", 77);
		}
	}

	private static void timer_playerExitWorkVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.TimersData.WorkExitTimer == null)
		{
			return;
		}
		if (!sessionData.WorkData.OnWork)
		{
			StopWorkExitTimer(sessionData);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			StopWorkExitTimer(sessionData);
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.WorkId == JobsId.None || vehicleLocalData.WorkDriver != characterData.UUID)
		{
			StopWorkExitTimer(sessionData);
		}
		else if (sessionData.WorkData.TimerCount++ >= 600)
		{
			if (vehicleLocalData.SpecialTaxiVeh)
			{
				vehicleLocalData.WorkDriver = -1;
				vehicleLocalData.WorkId = JobsId.None;
				vehicleLocalData.SpecialTaxiVeh = false;
			}
			StopWorkExitTimer(sessionData);
			Trigger.SetMainTask(() =>
			{
				JobEnd(player);
			}, "timer_playerExitWorkVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Repository.cs", 118);
		}
	}

	public static void JobEnd(ExtPlayer player)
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
		StopWorkExitTimer(sessionData);
		if (!sessionData.WorkData.OnWork)
		{
			if (sessionData.RentData == null)
			{
				return;
			}
			ExtVehicle vehicle = sessionData.RentData.Vehicle;
			if (vehicle != null && vehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Work && vehicleLocalData.WorkDriver == characterData.UUID)
				{
					Rentcar.OnReturnVehicle(player);
				}
			}
			return;
		}
		switch ((JobsId)characterData.WorkID)
		{
		case JobsId.Shaxta:
			Shaxta.EndWork(player);
			break;
		case JobsId.Lawnmower:
			Lawnmower.EndWork(player);
			break;
		case JobsId.Postman:
			Gopostal.EndWork(player);
			break;
		case JobsId.Taxi:
			NeptuneEvo.Players.Phone.Taxi.Orders.Repository.EndWork(player);
			break;
		case JobsId.Bus:
			Bus.EndWork(player);
			break;
		case JobsId.CarMechanic:
			NeptuneEvo.Players.Phone.Mechanic.Orders.Repository.EndWork(player);
			break;
		case JobsId.Trucker:
			if (!Truckers.EndWork(player))
			{
				return;
			}
			break;
		case JobsId.Supplier:
			if (!NeptuneEvo.Jobs.Supplier.Repository.EndWork(player))
			{
				return;
			}
			break;
		case JobsId.CashCollector:
			Collector.EndWork(player);
			break;
		}
		sessionData.WorkData = new WorkData();
		if (sessionData.RentData == null)
		{
			return;
		}
		ExtVehicle vehicle2 = sessionData.RentData.Vehicle;
		if (vehicle2 != null && vehicle2.Exists)
		{
			VehicleLocalData vehicleLocalData2 = vehicle2.GetVehicleLocalData();
			if (vehicleLocalData2 != null && vehicleLocalData2.Access == VehicleAccess.Work && vehicleLocalData2.WorkDriver == characterData.UUID)
			{
				Rentcar.OnReturnVehicle(player);
			}
		}
	}
}
