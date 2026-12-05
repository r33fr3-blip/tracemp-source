using System;
using System.Collections.Concurrent;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Businesses.VehicleMarket.Classes;
using NeptuneEvo.Businesses.VehicleMarket.Configs;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.VehicleMarket;

public class Controller : Script
{
	private static ConcurrentDictionary<int, Area> _areas = new ConcurrentDictionary<int, Area>();

	public static VehicleMarketConfig Config = new VehicleMarketConfig();

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Businesses.VehicleMarket.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			Area[] areas = Config.Areas;
			foreach (Area area in areas)
			{
				area.GTAElements();
				_areas.TryAdd(area.Id, area);
			}
		}
	}

	[Interaction(ColShapeEnums.VehicleMarket, false, false)]
	public void OnInteraction(ExtPlayer player)
	{
		if (player.HasData("VEHICLE:MARKET::PLACE"))
		{
			player.GetData<Place>("VEHICLE:MARKET::PLACE")?.Interaction(player);
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		if (player.HasSharedData("VEHICLE:MARKET::AREA_ID"))
		{
			int sharedData = Main.GetSharedData(player, "VEHICLE:MARKET::AREA_ID", 0);
			if (sharedData != 0 && GetArea(sharedData, out Area area))
			{
				area?.DeletePlayerPlaces(player, isDisconnected: true);
			}
		}
	}

	[CustomEvent("e-dev.vehicleMarket.place_action")]
	public void OnAction(ExtPlayer player, string action)
	{
		if (!InboundArgs.e_dev_vehicleMarket_place_actionArgs.TryParse(new object[1] { action }, out var dto, out var _))
		{
			return;
		}
		action = dto.A0;
		if (!player.HasData("VEHICLE:MARKET::SELECTED"))
		{
			return;
		}
		Place data = player.GetData<Place>("VEHICLE:MARKET::SELECTED");
		if (data == null)
		{
			return;
		}
		if (!(action == "buy"))
		{
			if (action == "cancel")
			{
				data.Cancel(player);
			}
		}
		else
		{
			data.Buy(player);
		}
	}

	public static bool GetArea(int id, out Area? area)
	{
		return _areas.TryGetValue(id, out area);
	}

	public static bool IsVehicleOnSale(int sqlId)
	{
		return _areas.Values.ToList().Find((Area x) => x.Places.Find((Place place) => place.SqlId == sqlId) != null) != null;
	}

	public static bool IsVehicleOnSale(ExtVehicle vehicle)
	{
		return _areas.Values.ToList().Find((Area x) => x.Places.Find((Place place) => place.Vehicle == vehicle) != null) != null;
	}

	public static Vector3 GetOffsetPosition(Vector3 pos, float angle, float dist)
	{
		angle *= 0.0174533f;
		pos.Y += dist * (float)Math.Sin(angle);
		pos.X += dist * (float)Math.Cos(angle);
		return pos;
	}
}
