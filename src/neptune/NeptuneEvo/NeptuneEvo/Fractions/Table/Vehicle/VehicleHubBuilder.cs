using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Vehicle;

namespace NeptuneEvo.Fractions.Table.Vehicle;

public static class VehicleHubBuilder
{
	public static ClientTableVehiclesHubPayload BuildPayload(ExtPlayer player, FractionData fractionData, int playerRank)
	{
		return NeptuneEvo.Table.Vehicle.VehicleHubBuilder.BuildPayload(player, fractionData, playerRank);
	}

	public static bool TrySpawn(ExtPlayer player, FractionData fractionData, int playerRank, string model, out string? error)
	{
		return NeptuneEvo.Table.Vehicle.VehicleHubBuilder.TrySpawn(player, fractionData, playerRank, model, out error);
	}
}
