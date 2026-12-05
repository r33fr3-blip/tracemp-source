using System;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class SelectLot : Script
{
	[CustomEvent("server.marketPlace.selectItem")]
	public static void On(ExtPlayer player, string type, int id)
	{
		if (!InboundArgs.server_marketPlace_selectItemArgs.TryParse(new object[2] { type, id }, out var dto, out var _))
		{
			return;
		}
		type = dto.A0;
		id = dto.A1;
		if (player == null || !Main.SafeEntityExists(player) || !player.GetMarketPlaceSession(out AppSession appSession))
		{
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if ((nowMsk - appSession.LastSelectAtUtc).TotalMilliseconds < 350.0)
		{
			return;
		}
		appSession.LastSelectAtUtc = nowMsk;
		LotType lotType = Formatter.GetLotType(type);
		if (lotType == LotType.None || lotType == LotType.Item)
		{
			appSession.SelectedLot = 0;
			return;
		}
		int uUID = player.GetUUID();
		if (appSession.Page == "auction")
		{
			AuctionItem auctionItem = AuctionManager.GetAuctionItem(id);
			if (auctionItem != null)
			{
				if (!auctionItem.Views.Contains(uUID))
				{
					auctionItem.Views.Add(uUID);
					auctionItem.Save();
					Manager.UpdateItem("auction", lotType, auctionItem.Id);
				}
				appSession.SelectedLot = auctionItem.Id;
			}
			return;
		}
		MarketItem marketItem = Manager.GetMarketItem(id);
		if (marketItem != null && marketItem.Type == lotType)
		{
			if (!marketItem.Views.Contains(uUID))
			{
				marketItem.Views.Add(uUID);
				marketItem.Save();
				Manager.UpdateItem("main", lotType, marketItem.Id);
			}
			appSession.SelectedLot = marketItem.Id;
		}
	}
}
