using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Call;

public class Events : Script
{
	[CustomEvent("server.phone.call")]
	public void OnCall(ExtPlayer player, int number)
	{
		if (InboundArgs.server_phone_callArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.OnCall(player, number);
		}
	}

	[CustomEvent("server.phone.take")]
	public void OnTake(ExtPlayer player)
	{
		Repository.OnTake(player);
	}

	[CustomEvent("server.phone.put")]
	public void OnPut(ExtPlayer player)
	{
		Repository.OnPut(player);
	}
}
