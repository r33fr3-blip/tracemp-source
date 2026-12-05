using System;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Favourite : Script
{
	private const int MaxSubDataLength = 100;

	private const int MaxFavouritesPerPlayer = 1000;

	[CustomEvent("server.marketPlace.set_favourite")]
	public static void On(ExtPlayer player, string type, int id, string subData)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_set_favouriteArgs.TryParse(new object[3] { type, id, subData }, out var dto, out var _))
			{
				return;
			}
			type = dto.A0;
			id = dto.A1;
			subData = dto.A2;
			if (player == null || !Main.SafeEntityExists(player) || !player.GetMarketPlaceSession(out AppSession appSession))
			{
				return;
			}
			int uUID = player.GetUUID();
			if (GetPlayerFavouritesCount(uUID) >= 1000)
			{
				return;
			}
			switch (type)
			{
			default:
				return;
			case "auction":
				ProcessAuctionItem(uUID, id);
				break;
			case "market":
				ProcessMarketItem(uUID, id);
				break;
			case "clothes":
			case "item":
				subData = SanitizeInput(subData);
				if (string.IsNullOrEmpty(subData) || subData.Length > 100)
				{
					return;
				}
				ProcessItem(player, uUID, id, subData, type);
				break;
			}
			player.UpdateMarketplaceFavourites();
			if (appSession.Page == "favourites")
			{
				Manager.SetPage(player, "favourites", forceRefresh: true);
			}
		}
		catch (Exception)
		{
		}
	}

	private static string SanitizeInput(string input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return string.Empty;
		}
		return new string(input.Where((char c) => char.IsLetterOrDigit(c) || c == '@' || c == '_' || c == '-').ToArray());
	}

	private static int GetPlayerFavouritesCount(int uuid)
	{
		return 0;
	}

	private static void ProcessAuctionItem(int uuid, int id)
	{
		AuctionItem auctionItem = AuctionManager.GetAuctionItem(id);
		if (auctionItem == null)
		{
			return;
		}
		lock (auctionItem.Favourites)
		{
			if (auctionItem.Favourites.Contains(uuid))
			{
				auctionItem.Favourites.Remove(uuid);
			}
			else
			{
				auctionItem.Favourites.Add(uuid);
			}
		}
		auctionItem.Save();
	}

	private static void ProcessMarketItem(int uuid, int id)
	{
		MarketItem marketItem = Manager.GetMarketItem(id);
		if (marketItem == null)
		{
			return;
		}
		lock (marketItem.Favourites)
		{
			if (marketItem.Favourites.Contains(uuid))
			{
				marketItem.Favourites.Remove(uuid);
			}
			else
			{
				marketItem.Favourites.Add(uuid);
			}
		}
		marketItem.Save();
	}

	private static void ProcessItem(ExtPlayer player, int uuid, int id, string subData, string type)
	{
		foreach (MarketItem item in (from x in Manager.MarketItems.Values.ToList()
			where x.Type == LotType.Item || x.Type == LotType.Clothes
			select x).Take(1000).ToList())
		{
			try
			{
				string[] array = item.Data?.Split(new string[1] { "@@" }, StringSplitOptions.RemoveEmptyEntries);
				if (array == null || array.Length < 3 || !int.TryParse(array[0], out var result))
				{
					continue;
				}
				string text = array[2];
				if (result != id || text != subData)
				{
					continue;
				}
				lock (item.Favourites)
				{
					if (item.Favourites.Contains(uuid))
					{
						item.Favourites.Remove(uuid);
					}
					else
					{
						item.Favourites.Add(uuid);
					}
				}
				item.Save();
				Manager.UpdateItem("inventory", item.Type, item.Id);
			}
			catch
			{
			}
		}
	}
}
