using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;

namespace NeptuneEvo.Inventory.Drop;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Inventory.Drop.Events.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Repository.OnResourceStart();
		}
	}

	[CustomEvent("server.raise")]
	private void OnRaise(ExtPlayer player, ExtObject obj)
	{
		if (InboundArgs.server_raiseArgs.TryParse(new object[1] { obj }, out var dto, out var _))
		{
			ExtObject extObject = ExtObject.FromObject(dto.A0 as Object);
			if (!(extObject == null) && !StationaryShieldService.TryPickup(player, extObject))
			{
				Repository.ItemRaise(player, extObject);
			}
		}
	}

	[CustomEvent("server.hookahManage")]
	private void OnHookah(ExtPlayer player, ExtObject obj)
	{
		if (InboundArgs.server_hookahManageArgs.TryParse(new object[1] { obj }, out var dto, out var _))
		{
			ExtObject extObject = ExtObject.FromObject(dto.A0 as Object);
			if (!(extObject == null))
			{
				Repository.OnHookah(player, extObject);
			}
		}
	}
}
