using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Players.Phone.Property.House;

public class Events : Script
{
	[CustomEvent("server.phone.house.load")]
	public void GetHouseData(ExtPlayer player, int houseId = 0)
	{
		if (InboundArgs.server_phone_house_loadArgs.TryParse(new object[1] { houseId }, out var dto, out var _))
		{
			houseId = dto.A0;
			Repository.GetHouseData(player, houseId);
		}
	}

	[CustomEvent("server.phone.house.moneyOperation")]
	public void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		if (InboundArgs.server_phone_house_moneyOperationArgs.TryParse(new object[2] { type, amount }, out var dto, out var _) && !(player == null) && EconomyActionCooldown.TryAcquire(player.Value, 500))
		{
			Repository.MoneyOperation(player, dto.A0, dto.A1);
		}
	}
}
