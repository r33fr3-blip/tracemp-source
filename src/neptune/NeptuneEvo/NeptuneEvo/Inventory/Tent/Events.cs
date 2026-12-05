using GTANetworkAPI;
using NeptuneEvo.Core;

namespace NeptuneEvo.Inventory.Tent;

internal class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Inventory.Tent.Events.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Repository.OnResourceStart();
		}
	}
}
