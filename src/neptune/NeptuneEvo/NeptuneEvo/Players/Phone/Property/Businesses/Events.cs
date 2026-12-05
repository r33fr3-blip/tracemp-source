using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Players.Phone.Property.Businesses;

public class Events : Script
{
	[CustomEvent("server.phone.business.load")]
	public void GetData(ExtPlayer player, int bizId)
	{
		if (InboundArgs.server_phone_business_loadArgs.TryParse(new object[1] { bizId }, out var dto, out var _))
		{
			bizId = dto.A0;
			Repository.GetData(player, bizId);
		}
	}

	[CustomEvent("server.phone.business.extraCharge")]
	public void ExtraCharge(ExtPlayer player, string name, int value)
	{
		if (InboundArgs.server_phone_business_extraChargeArgs.TryParse(new object[2] { name, value }, out var dto, out var _))
		{
			name = dto.A0;
			value = dto.A1;
			Repository.ExtraCharge(player, name, value);
		}
	}

	[CustomEvent("server.phone.business.addOrder")]
	public void AddOrder(ExtPlayer player, string name, int value)
	{
		if (InboundArgs.server_phone_business_addOrderArgs.TryParse(new object[2] { name, value }, out var dto, out var _))
		{
			name = dto.A0;
			value = dto.A1;
			Repository.AddOrder(player, name, value);
		}
	}

	[CustomEvent("server.phone.business.cancelOrder")]
	public void CancelOrder(ExtPlayer player, int uid)
	{
		if (InboundArgs.server_phone_business_cancelOrderArgs.TryParse(new object[1] { uid }, out var dto, out var _))
		{
			uid = dto.A0;
			Repository.CancelOrder(player, uid);
		}
	}

	[CustomEvent("server.phone.business.maxProducts")]
	public void MaxProducts(ExtPlayer player)
	{
		Repository.MaxProducts(player);
	}

	[CustomEvent("server.phone.business.sell")]
	public void OnSell(ExtPlayer player)
	{
		Repository.OnSell(player);
	}

	[CustomEvent("server.phone.business.moneyOperation")]
	public void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		if (InboundArgs.server_phone_business_moneyOperationArgs.TryParse(new object[2] { type, amount }, out var dto, out var _) && !(player == null) && EconomyActionCooldown.TryAcquire(player.Value, 500))
		{
			Repository.MoneyOperation(player, dto.A0, dto.A1);
		}
	}
}
