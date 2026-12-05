using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Table.Vehicle;

public class Events : Script
{
	[CustomEvent("server.frac.main.vehiclesLoad")]
	public void VehiclesLoad(ExtPlayer player)
	{
		Repository.GetVehicles(player);
	}

	[CustomEvent("server.frac.main.evacuation")]
	public void Evacuation(ExtPlayer player, string number)
	{
		if (InboundArgs.server_frac_main_evacuationArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.Evacuation(player, number);
		}
	}

	[CustomEvent("server.frac.main.gps")]
	public void Gps(ExtPlayer player, string number)
	{
		if (InboundArgs.server_frac_main_gpsArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.Gps(player, number);
		}
	}

	[CustomEvent("server.frac.main.updateVehicleRank")]
	public void UpdateRank(ExtPlayer player, string number, int rank)
	{
		if (InboundArgs.server_frac_main_updateVehicleRankArgs.TryParse(new object[2] { number, rank }, out var dto, out var _))
		{
			number = dto.A0;
			rank = dto.A1;
			Repository.UpdateRank(player, number, rank);
		}
	}

	[CustomEvent("server.frac.main.vehicleSpawn")]
	public void VehicleSpawn(ExtPlayer player, string model)
	{
		if (InboundArgs.server_frac_main_vehicleSpawnArgs.TryParse(new object[1] { model }, out var dto, out var _))
		{
			model = dto.A0;
			Repository.Spawn(player, model ?? "");
		}
	}
}
