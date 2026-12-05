using System.Threading.Tasks;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Vehicle;

namespace NeptuneEvo.Organizations.Table.Vehicle;

public static class VehicleHubBuilder
{
	public static ClientTableVehiclesHubPayload BuildPayload(ExtPlayer player, OrganizationData organizationData, int playerRank)
	{
		return NeptuneEvo.Table.Vehicle.VehicleHubBuilder.BuildPayload(player, organizationData, playerRank);
	}

	public static Task<(bool Ok, string? Error, bool DeliveredToParking)> TrySpawnAsync(ExtPlayer player, OrganizationData organizationData, int playerRank, string model)
	{
		return NeptuneEvo.Table.Vehicle.VehicleHubBuilder.TrySpawnOrganizationAsync(player, organizationData, playerRank, model);
	}
}
