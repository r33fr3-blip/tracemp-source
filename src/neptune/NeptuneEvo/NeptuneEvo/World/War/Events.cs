using GTANetworkAPI;
using NeptuneEvo.Core;

namespace NeptuneEvo.World.War;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResource()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.World.War.Events.OnResource", () =>
		{
			OnResource();
		}))
		{
			Repository.OnResource();
		}
	}
}
