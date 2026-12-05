using GTANetworkAPI;
using NeptuneEvo.Core;

namespace NeptuneEvo.Table.Tasks.Patrolling;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void ResourceInit()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Table.Tasks.Patrolling.Events.ResourceInit", () =>
		{
			ResourceInit();
		}))
		{
			Repository.ResourceInit();
		}
	}
}
