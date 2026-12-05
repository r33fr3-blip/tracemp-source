using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Popup.List;

public class Events : Script
{
	[CustomEvent("popup.list.callback")]
	public void Callback(ExtPlayer player, string listItem)
	{
		if (InboundArgs.popup_list_callbackArgs.TryParse(new object[1] { listItem }, out var dto, out var _))
		{
			listItem = dto.A0;
			Repository.Callback(player, listItem);
		}
	}
}
