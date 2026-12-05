using GTANetworkAPI;
using NeptuneEvo.Atms.History;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Players.Phone.Property.Atms;

public class Events : Script
{
	[CustomEvent("server.phone.atm.load")]
	public void Load(ExtPlayer player, int atmId)
	{
		if (InboundArgs.server_phone_atm_loadArgs.TryParse(new object[1] { atmId }, out var dto, out var _))
		{
			atmId = dto.A0;
			Repository.GetData(player, atmId);
		}
	}

	[CustomEvent("server.phone.atm.extraCharge")]
	public void ExtraCharge(ExtPlayer player, string name, int value)
	{
		if (InboundArgs.server_phone_atm_extraChargeArgs.TryParse(new object[2] { name, value }, out var dto, out var _))
		{
			name = dto.A0;
			value = dto.A1;
			Repository.OnExtraCharge(player, name, value);
		}
	}

	[CustomEvent("server.phone.atm.sell")]
	public void Sell(ExtPlayer player)
	{
		Repository.OnSell(player);
	}

	[CustomEvent("server.phone.atm.loadStats")]
	public void LoadStats(ExtPlayer player, int atmId)
	{
		if (InboundArgs.server_phone_atm_loadStatsArgs.TryParse(new object[1] { atmId }, out var dto, out var _))
		{
			atmId = dto.A0;
			NeptuneEvo.Atms.History.Repository.GetHistory(player, (uint)atmId);
		}
	}

	[CustomEvent("server.phone.atm.moneyOperation")]
	public void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		if (InboundArgs.server_phone_atm_moneyOperationArgs.TryParse(new object[2] { type, amount }, out var dto, out var _) && !(player == null) && EconomyActionCooldown.TryAcquire(player.Value, 500))
		{
			Repository.MoneyOperation(player, dto.A0, dto.A1);
		}
	}
}
