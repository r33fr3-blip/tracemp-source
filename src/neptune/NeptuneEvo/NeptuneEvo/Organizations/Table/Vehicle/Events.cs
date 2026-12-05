using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Vehicle;

public class Events : Script
{
	[CustomEvent("server.org.main.vehiclesLoad")]
	public void VehiclesLoad(ExtPlayer player)
	{
		Repository.GetVehicles(player);
	}

	[CustomEvent("server.org.main.evacuation")]
	public void Evacuation(ExtPlayer player, string number)
	{
		if (InboundArgs.server_org_main_evacuationArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.Evacuation(player, number);
		}
	}

	[CustomEvent("server.org.main.gps")]
	public void Gps(ExtPlayer player, string number)
	{
		if (InboundArgs.server_org_main_gpsArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.Gps(player, number);
		}
	}

	[CustomEvent("server.org.main.updateVehicleRank")]
	public void UpdateRank(ExtPlayer player, string number, int rank)
	{
		if (InboundArgs.server_org_main_updateVehicleRankArgs.TryParse(new object[2] { number, rank }, out var dto, out var _))
		{
			number = dto.A0;
			rank = dto.A1;
			Repository.UpdateRank(player, number, rank);
		}
	}

	[CustomEvent("server.org.main.vehicleSpawn")]
	public void VehicleSpawn(ExtPlayer player, string model)
	{
		if (InboundArgs.server_org_main_vehicleSpawnArgs.TryParse(new object[1] { model }, out var dto, out var _))
		{
			model = dto.A0;
			Repository.Spawn(player, model ?? "");
		}
	}

	[CustomEvent("server.org.main.vehiclePercent")]
	public void VehiclePercent(ExtPlayer player, string number, int percent)
	{
		if (InboundArgs.server_org_main_vehiclePercentArgs.TryParse(new object[2] { number, percent }, out var dto, out var _))
		{
			number = dto.A0;
			percent = dto.A1;
			Repository.SetVehiclePercent(player, number, percent);
		}
	}

	[CustomEvent("server.org.main.vehicleReturn")]
	public void VehicleReturn(ExtPlayer player, string number)
	{
		if (InboundArgs.server_org_main_vehicleReturnArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.ReturnFamilyVehicle(player, number);
		}
	}
}
