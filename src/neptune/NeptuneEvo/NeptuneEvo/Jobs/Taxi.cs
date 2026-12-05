using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Taxi : Script
{
	private static readonly nLog Log = new nLog("Jobs.Taxi");

	private const string DataRentPed = "TAXI_RENT_PED";

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 3, "npc_taxi", "TAXI_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 3, "TAXI_RENT_PED");
	}

	[Command("sjob")]
	public static void CMD_sjob(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.WorkID != 3)
			{
				return;
			}
			if (!player.IsInVehicle || player.VehicleSeat != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustBeInVeh), 3000);
			}
			else if (sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyStartedWorkDay), 3000);
			}
			else if (!WorkManager.BlockCivilianWorkIfOnDuty(player))
			{
				VehicleLocalData vehicleLocalData = ExtVehicle.FromVehicle(player.Vehicle)?.GetVehicleLocalData();
				if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Work || vehicleLocalData.WorkId != JobsId.Taxi || vehicleLocalData.WorkDriver != characterData.UUID)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
					return;
				}
				vehicleLocalData.SpecialTaxiVeh = true;
				NeptuneEvo.Players.Phone.Taxi.Orders.Repository.StartWork(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartWorkDay), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sjob Exception: " + ex.ToString());
		}
	}
}
