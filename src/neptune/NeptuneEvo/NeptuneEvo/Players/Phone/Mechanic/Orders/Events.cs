using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Mechanic.Orders;

public class Events : Script
{
	[CustomEvent("server.phone.mechjob.load")]
	public void GetSelect(ExtPlayer player)
	{
		Repository.GetSelect(player);
	}

	[CustomEvent("server.phone.mechjob.take")]
	public void OnTake(ExtPlayer player, int id)
	{
		if (InboundArgs.server_phone_mechjob_takeArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.OnTake(player, id);
		}
	}
}
