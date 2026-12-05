using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Taxi.Orders;

public class Events : Script
{
	[CustomEvent("server.phone.taxijob.load")]
	public void GetSelect(ExtPlayer player)
	{
		Repository.GetSelect(player);
	}

	[CustomEvent("server.phone.taxijob.take")]
	public void OnTake(ExtPlayer player, int id)
	{
		if (InboundArgs.server_phone_taxijob_takeArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.OnTake(player, id);
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seatId)
	{
		if (!(player == null) && !(vehicle == null))
		{
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				Repository.OnPlayerEnterVehicle(player, extVehicle, seatId);
			}
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
	{
		if (!(player == null) && !(vehicle == null))
		{
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				Repository.OnPlayerExitVehicle(player, extVehicle);
			}
		}
	}
}
