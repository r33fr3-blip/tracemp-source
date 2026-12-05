using System.Collections.Generic;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List.Models;

namespace NeptuneEvo.Players.Popup.List;

public class Repository
{
	public static bool Open(ExtPlayer player, FrameListData frameListData)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (frameListData == null || frameListData.List == null || frameListData.List.Count == 0)
		{
			return false;
		}
		if (PlayerOfferGate.IsModalBusy(sessionData))
		{
			return false;
		}
		List<PopupListRow> list = new List<PopupListRow>();
		foreach (ListData item in frameListData.List)
		{
			list.Add(new PopupListRow
			{
				Name = item.Name,
				Id = item.Id
			});
		}
		sessionData.PopupData.List = frameListData.Callback;
		ClientEvents.popup_list_open(player, frameListData.Header, EventJson.Of(list));
		return true;
	}

	public static void Callback(ExtPlayer player, string? listItem)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.PopupData != null)
		{
			if (listItem == "null")
			{
				listItem = null;
			}
			ListCallback list = sessionData.PopupData.List;
			sessionData.PopupData.List = null;
			if (listItem != null)
			{
				list?.Invoke(player, listItem);
			}
		}
	}
}
