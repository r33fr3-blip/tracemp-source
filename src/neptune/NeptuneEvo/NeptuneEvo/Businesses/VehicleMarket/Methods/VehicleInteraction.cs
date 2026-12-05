using System;
using GTANetworkAPI;
using NeptuneEvo.Businesses.VehicleMarket.Classes;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.VehicleMarket.Methods;

public class VehicleInteraction : Script
{
	[CustomEvent("e-dev.vehicleMarket.vehicle_interaction")]
	public void On(ExtPlayer player, ExtVehicle vehicle, string functionName)
	{
		if (!InboundArgs.e_dev_vehicleMarket_vehicle_interactionArgs.TryParse(new object[2] { vehicle, functionName }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		functionName = dto.A1;
		try
		{
			if (!(functionName == "ETERNAL::VEHICLE:MARKET:SUBSCRIBE"))
			{
				if (!(functionName == "ETERNAL::VEHICLE:MARKET:UNSUBSCRIBE"))
				{
					return;
				}
				int sharedData = Main.GetSharedData(player, "VEHICLE:MARKET::AREA_ID", 0);
				if (sharedData != 0 && Controller.GetArea(sharedData, out Area area) && area != null)
				{
					Place place = area.Places.Find((Place x) => x.Vehicle == vehicle);
					if (place == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка...", 3000);
					}
					else
					{
						place.UnSubscribe();
					}
				}
			}
			else
			{
				Trigger.OpenInput(player, "Введите сумму в долларах", "Сумма...", 14, "ETERNAL::VEHICLE:MARKET:COST");
			}
		}
		catch (Exception value)
		{
			Console.WriteLine(value);
		}
	}
}
