using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Jobs;

public class Events : Script
{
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
