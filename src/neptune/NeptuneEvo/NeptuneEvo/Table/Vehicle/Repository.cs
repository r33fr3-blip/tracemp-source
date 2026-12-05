using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Vehicle;

public static class Repository
{
	public static void GetVehicles(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null)
				{
					bool flag = player.IsFractionAccess(RankToAccess.SetVehicleRank, notify: false);
					ClientTableVehiclesHubPayload value = VehicleHubBuilder.BuildPayload(player, fractionData, fractionMemberData.Rank);
					Trigger.ClientEvent(player, TableSideEvents.Vehicles(side), flag, JsonConvert.SerializeObject(value));
				}
			}
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null)
			{
				bool flag2 = player.IsOrganizationAccess(RankToAccess.SetVehicleRank, notify: false);
				ClientTableVehiclesHubPayload value2 = VehicleHubBuilder.BuildPayload(player, organizationData, organizationMemberData.Rank);
				Trigger.ClientEvent(player, TableSideEvents.Vehicles(side), flag2, JsonConvert.SerializeObject(value2));
			}
		}
	}
}
