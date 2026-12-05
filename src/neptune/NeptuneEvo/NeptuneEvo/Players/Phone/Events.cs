using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone;

public class Events : Script
{
	[Command("phonenotify")]
	public void notify(ExtPlayer player, int number, string text)
	{
		ClientEvents.phone_notify(player, number, text, 10);
	}

	[CustomEvent("server.phone.open")]
	public void Open(ExtPlayer player)
	{
		Repository.Open(player);
	}

	[CustomEvent("server.phone.close")]
	public void Close(ExtPlayer player)
	{
		Repository.Close(player);
	}

	[CustomEvent("server.phone.anim")]
	public void PhoneAnim(ExtPlayer player, int id)
	{
		if (InboundArgs.server_phone_animArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.PhoneAnim(player, id);
		}
	}

	[CustomEvent("server.ipad.open")]
	public void OpenIpad(ExtPlayer player)
	{
		Repository.OpenIpad(player);
	}

	[CustomEvent("server.ipad.close")]
	public void CloseIpad(ExtPlayer player)
	{
		Repository.CloseIpad(player);
	}
}
