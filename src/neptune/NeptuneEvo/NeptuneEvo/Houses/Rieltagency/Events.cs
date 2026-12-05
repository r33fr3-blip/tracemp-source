using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Houses.Rieltagency;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Houses.Rieltagency.Events.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Repository.OnResourceStart();
		}
	}

	[CustomEvent("server.rieltagency.buy")]
	private void OnBuyInfo(ExtPlayer player, int id, int type)
	{
		if (InboundArgs.server_rieltagency_buyArgs.TryParse(new object[2] { id, type }, out var dto, out var _))
		{
			id = dto.A0;
			type = dto.A1;
			Repository.OnBuy(player, id, type);
		}
	}

	[CustomEvent("server.rieltagency.close")]
	private void OnClose(ExtPlayer player)
	{
		Repository.OnClose(player);
	}
}
