using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.Containers;

public class Controller : Script
{
	private const long MIN_BET = 1L;

	private const long MAX_BET = 9000000000000000L;

	private static readonly HashSet<string> ALLOWED_PAYMENT_TYPES = new HashSet<string> { "Wallet", "Card" };

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Businesses.Containers.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			Manager.OnStart();
		}
	}

	public static void OnDisconnected(Player player)
	{
		if (player is ExtPlayer player2)
		{
			Manager.OnDisconnected(player2);
		}
	}

	[Interaction(ColShapeEnums.Container, false, false)]
	public void OnInteraction(ExtPlayer player, int containerId)
	{
		if (!Manager.Containers.ContainsKey(containerId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098", 3000);
		}
		else
		{
			Manager.Containers[containerId].OnInteraction(player);
		}
	}

	[CustomEvent("server.containers.menu.close")]
	public void OnClose(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.CurrentContainer != null)
		{
			sessionData.CurrentContainer.UnSubscribe(player);
		}
	}

	[CustomEvent("server.containers.menu.place_bet")]
	public void OnPlaceBet(ExtPlayer player, string betStr, string paymentType)
	{
		if (!InboundArgs.server_containers_menu_place_betArgs.TryParse(new object[2] { betStr, paymentType }, out var dto, out var _))
		{
			UnlockBet();
			return;
		}
		betStr = dto.A0;
		paymentType = dto.A1;
		SessionData sessionData = player.GetSessionData();
		long result;
		if (sessionData == null || sessionData.CurrentContainer == null)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098, \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098.", 3000);
			UnlockBet();
		}
		else if (!long.TryParse(betStr, out result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098", 3000);
			UnlockBet();
		}
		else if (result < 1 || result > 9000000000000000L)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098! \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098: {1L:N0} - {9000000000000000L:N0}", 4000);
			UnlockBet();
		}
		else if (!ALLOWED_PAYMENT_TYPES.Contains(paymentType))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098 \u0098\u0098\u0098\u0098\u0098\u0098! \u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098\u0098: " + string.Join(", ", ALLOWED_PAYMENT_TYPES), 4000);
			UnlockBet();
		}
		else
		{
			sessionData.CurrentContainer.PlaceBet(player, result, paymentType);
		}
		void UnlockBet()
		{
			try
			{
				if (!(player == null) && Main.SafeEntityExists(player))
				{
					ClientEvents.client_containers_menu_betUnlock(player);
				}
			}
			catch (Exception)
			{
			}
		}
	}
}
