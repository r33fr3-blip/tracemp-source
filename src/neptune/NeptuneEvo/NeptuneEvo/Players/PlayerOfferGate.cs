using System;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class PlayerOfferGate
{
	public const string CloseConfirmCallback = "__CLOSE__";

	public static bool IsBusy(ExtPlayer player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			return IsBusy(sessionData);
		}
		return false;
	}

	public static bool IsModalBusy(SessionData sessionData)
	{
		if (sessionData == null)
		{
			return true;
		}
		if (sessionData.RequestData != null && sessionData.RequestData.IsRequested)
		{
			if (!(DateTime.Now >= sessionData.RequestData.Time))
			{
				return true;
			}
			sessionData.RequestData = new RequestData();
		}
		if (sessionData.PendingConfirmCallback == null && sessionData.PendingInputCallback == null)
		{
			return sessionData.PopupData?.List != null;
		}
		return true;
	}

	public static bool IsBusy(SessionData sessionData)
	{
		if (sessionData == null)
		{
			return true;
		}
		if (IsModalBusy(sessionData))
		{
			return true;
		}
		if (sessionData.DiceData?.Target != null)
		{
			return true;
		}
		if (sessionData.SellItemData != null && (sessionData.SellItemData.Seller != null || sessionData.SellItemData.Buyer != null))
		{
			return true;
		}
		if (sessionData.WeddingData != null)
		{
			return true;
		}
		if (sessionData.InviteData?.Sender != null)
		{
			return true;
		}
		if (sessionData.TicketsData?.Target != null)
		{
			return true;
		}
		if (sessionData.Pledge > 0)
		{
			return true;
		}
		return false;
	}

	public static void NotifyOfferBusy(ExtPlayer initiator)
	{
		if (!(initiator == null))
		{
			Notify.Send(initiator, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerAlreadyTraded), 3000);
		}
	}

	public static void NotifySelfBusy(ExtPlayer player)
	{
		if (!(player == null))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
		}
	}

	public static bool TryOpenConfirmDialog(ExtPlayer player, string callback, string message)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (IsModalBusy(sessionData))
		{
			return false;
		}
		sessionData.PendingConfirmCallback = callback;
		ClientEvents.openDialog(player, callback, message);
		return true;
	}

	public static bool TryOpenInput(ExtPlayer player, string title, string placeholder, int length, string callback)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (IsModalBusy(sessionData))
		{
			return false;
		}
		sessionData.PendingInputCallback = callback;
		ClientEvents.openInput(player, title, placeholder, length, callback);
		return true;
	}

	public static void ClearInput(ExtPlayer player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			sessionData.PendingInputCallback = null;
		}
	}

	public static bool TryOpenList(ExtPlayer player, FrameListData frameListData)
	{
		return NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
	}

	public static bool TryBeginRequest(ExtPlayer target, string request, ExtPlayer from, int seconds = 10)
	{
		SessionData sessionData = target?.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (IsModalBusy(sessionData))
		{
			return false;
		}
		sessionData.RequestData.IsRequested = true;
		sessionData.RequestData.Request = request;
		sessionData.RequestData.From = from;
		sessionData.RequestData.Time = DateTime.Now.AddSeconds(seconds);
		return true;
	}

	public static void CloseConfirmDialog(ExtPlayer player)
	{
		if (!(player == null))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.PendingConfirmCallback != null)
			{
				sessionData.PendingConfirmCallback = null;
				ClientEvents.openDialog(player, "__CLOSE__", "");
			}
		}
	}

	public static void ClearModalSlot(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			bool flag = sessionData.PendingConfirmCallback != null;
			bool flag2 = sessionData.PendingInputCallback != null;
			sessionData.PendingConfirmCallback = null;
			sessionData.PendingInputCallback = null;
			if (sessionData.PopupData != null)
			{
				sessionData.PopupData.List = null;
			}
			if (flag)
			{
				ClientEvents.openDialog(player, "__CLOSE__", "");
			}
			else if (flag2)
			{
				ClientEvents.closeInput(player);
			}
		}
	}

	public static void ClearOfferState(ExtPlayer player, bool notifyPartner = true)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		ExtPlayer extPlayer = sessionData.TicketsData?.Target;
		ClearModalSlot(player);
		if (sessionData.InviteData != null)
		{
			sessionData.InviteData = new InviteData();
		}
		if (sessionData.TicketsData != null)
		{
			sessionData.TicketsData = new TicketsData();
		}
		sessionData.WeddingData = null;
		sessionData.Pledge = 0;
		if (sessionData.RequestData != null)
		{
			sessionData.RequestData.IsRequested = false;
			sessionData.RequestData.From = null;
			sessionData.RequestData.Request = null;
			sessionData.RequestData.Time = DateTime.MinValue;
		}
		if (extPlayer != null && extPlayer != player)
		{
			CloseConfirmDialog(extPlayer);
			if (notifyPartner)
			{
				Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DisconnectedSellClose), 3000);
			}
		}
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player2 == null || player2 == player)
			{
				continue;
			}
			SessionData sessionData2 = player2.GetSessionData();
			if (sessionData2 == null)
			{
				continue;
			}
			bool flag = false;
			if (sessionData2.InviteData?.Sender == player)
			{
				sessionData2.InviteData = new InviteData();
				flag = true;
			}
			if (sessionData2.WeddingData?.player == player)
			{
				sessionData2.WeddingData = null;
				flag = true;
			}
			if (flag)
			{
				CloseConfirmDialog(player2);
				if (notifyPartner)
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DisconnectedSellClose), 3000);
				}
			}
		}
	}
}
