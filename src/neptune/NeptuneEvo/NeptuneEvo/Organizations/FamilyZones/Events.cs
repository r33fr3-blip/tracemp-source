using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;

namespace NeptuneEvo.Organizations.FamilyZones;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResource()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Organizations.FamilyZones.Events.OnResource", () =>
		{
			OnResource();
		}))
		{
			Repository.OnResource();
		}
	}

	[CustomEvent("server.familyZoneOpen")]
	public void Open(ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null)
		{
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null)
			{
				CaptureMapHelper.LoadFamilyAsync(player, organizationData);
			}
		}
	}
}
