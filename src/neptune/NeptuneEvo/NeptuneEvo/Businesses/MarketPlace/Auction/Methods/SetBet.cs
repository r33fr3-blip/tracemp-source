using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Auction.Methods;

public class SetBet : Script
{
	private static readonly HashSet<int> AllowedMultipliers = new HashSet<int> { 1, 3, 5 };

	private static readonly Dictionary<int, DateTime> _lastBetTime = new Dictionary<int, DateTime>();

	private static void UnlockAuctionBet(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && Main.SafeEntityExists(player))
			{
				ClientEvents.client_marketPlace_auction_betUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Deny(ExtPlayer player, string message)
	{
		UnlockAuctionBet(player);
		if (player != null && Main.SafeEntityExists(player) && !string.IsNullOrEmpty(message))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
		}
	}

	[CustomEvent("server.marketPlace.auction.setBet")]
	public static void On(ExtPlayer player, int lotId, int multiplayer)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_auction_setBetArgs.TryParse(new object[2] { lotId, multiplayer }, out var dto, out var _))
			{
				UnlockAuctionBet(player);
				return;
			}
			lotId = dto.A0;
			multiplayer = dto.A1;
			if (player == null || !Main.SafeEntityExists(player))
			{
				return;
			}
			if (Admin.IsServerStoping)
			{
				UnlockAuctionBet(player);
				return;
			}
			int value = player.Handle.Value;
			if (_lastBetTime.TryGetValue(value, out var value2))
			{
				double totalSeconds = (DateTime.Now - value2).TotalSeconds;
				if (totalSeconds < 1.0)
				{
					Deny(player, $"Подождите {1 - (int)totalSeconds} сек. перед новой ставкой");
					return;
				}
			}
			_lastBetTime[value] = DateTime.Now;
			if (lotId <= 0)
			{
				Deny(player, "Некорректный ID лота");
				return;
			}
			if (!AllowedMultipliers.Contains(multiplayer))
			{
				Deny(player, "Недопустимый множитель");
				return;
			}
			int capturedLotId = lotId;
			int capturedMulti = multiplayer;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer capturedPlayer, CancellationToken ct) =>
			{
				PlaceBetResult result;
				try
				{
					result = await AuctionSettlement.PlaceBetAsync(capturedPlayer, capturedLotId, capturedMulti).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception)
				{
					result = PlaceBetResult.Error;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					switch (result)
					{
					case PlaceBetResult.Ok:
						UnlockAuctionBet(capturedPlayer);
						break;
					case PlaceBetResult.NotFound:
						Deny(capturedPlayer, "Лот не найден");
						break;
					case PlaceBetResult.OwnBet:
						Deny(capturedPlayer, "Последняя ставка была сделана вами!");
						break;
					case PlaceBetResult.StorageFull:
						UnlockAuctionBet(capturedPlayer);
						if (capturedPlayer != null && Main.SafeEntityExists(capturedPlayer))
						{
							AuctionItem auctionItem = AuctionManager.GetAuctionItem(capturedLotId);
							if (auctionItem != null)
							{
								MarketStorageSlots.NotifyStorageFull(capturedPlayer, auctionItem.Type);
							}
							else
							{
								Notify.Send(capturedPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Склад маркета полон", 3000);
							}
						}
						break;
					case PlaceBetResult.InsufficientFunds:
						Deny(capturedPlayer, "Недостаточно средств!");
						break;
					case PlaceBetResult.Inactive:
						Deny(capturedPlayer, "Лот недоступен для ставки");
						break;
					case PlaceBetResult.InvalidBank:
						Deny(capturedPlayer, "Банковский счёт недоступен");
						break;
					default:
						Deny(capturedPlayer, "Ошибка системы");
						break;
					}
				}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\Methods\\SetBet.cs", 102).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\Methods\\SetBet.cs", 89) != TaskQueueAdmitResult.Accepted)
			{
				Deny(player, "Сервис перегружен, попробуйте ещё раз");
			}
		}
		catch (Exception)
		{
			UnlockAuctionBet(player);
			if (player != null && Main.SafeEntityExists(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка системы", 3000);
			}
		}
	}
}
