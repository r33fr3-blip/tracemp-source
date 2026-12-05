using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.BlackList;

public class Events : Script
{
	[CustomEvent("server.phone.addBlackList")]
	public void AddBlackList(ExtPlayer player, int number)
	{
		if (InboundArgs.server_phone_addBlackListArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.AddBlackList(player, number);
		}
	}

	[CustomEvent("server.phone.dellBlackList")]
	public void DeleteBlackList(ExtPlayer player, int number)
	{
		if (InboundArgs.server_phone_dellBlackListArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.DeleteBlackList(player, number);
		}
	}
}
