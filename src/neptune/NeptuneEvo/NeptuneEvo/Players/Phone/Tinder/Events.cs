using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Tinder.Models;

namespace NeptuneEvo.Players.Phone.Tinder;

public class Events : Script
{
	[CustomEvent("server.phone.tinder.load")]
	public void OnLoad(ExtPlayer player)
	{
		Repository.Init(player);
	}

	[CustomEvent("server.phone.tinder.action")]
	public void OnAction(ExtPlayer player, int uuid, bool isLove)
	{
		if (InboundArgs.server_phone_tinder_actionArgs.TryParse(new object[2] { uuid, isLove }, out var dto, out var _))
		{
			uuid = dto.A0;
			isLove = dto.A1;
			Repository.OnAction(player, uuid, isLove);
		}
	}

	[CustomEvent("server.phone.tinder.save")]
	public void OnSave(ExtPlayer player, string avatar, string text, int type, bool isVisible)
	{
		if (InboundArgs.server_phone_tinder_saveArgs.TryParse(new object[4] { avatar, text, type, isVisible }, out var dto, out var _))
		{
			avatar = dto.A0;
			text = dto.A1;
			type = dto.A2;
			isVisible = dto.A3;
			Repository.OnSave(player, avatar, text, (TinderType)type, isVisible);
		}
	}
}
