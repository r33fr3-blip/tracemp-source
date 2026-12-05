using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.DTOs;
using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Auction.DTOs;

public class AuctionItemDTO : BaseItemDTO
{
	[JsonProperty("currentBet")]
	public long CurrentBet { get; set; }

	[JsonProperty("betStep")]
	public long BetStep { get; set; }

	[JsonProperty("favourites")]
	public int Favourites { get; set; }

	[JsonProperty("views")]
	public int Views { get; set; }

	[JsonProperty("endDate")]
	public long EndDate { get; set; }

	[JsonProperty("createDate")]
	public long CreateDate { get; set; }

	[JsonProperty("participants")]
	public int Participants { get; set; }

	public AuctionItemDTO(int id, LotType lotType)
		: base(id, lotType)
	{
		AuctionItem auctionItem = AuctionManager.GetAuctionItem(id);
		if (auctionItem != null)
		{
			CurrentBet = ((auctionItem.CurrentBet == null) ? auctionItem.Cost : auctionItem.CurrentBet.NewBet);
			BetStep = auctionItem.BetStep;
			Favourites = auctionItem.Favourites.Count;
			Views = auctionItem.Views.Count;
			EndDate = Formatter.DateTimeToMilliseconds(auctionItem.EndDate);
			Participants = auctionItem.Participants;
			switch (lotType)
			{
			case LotType.Vehicle:
				Params = new VehicleParams(auctionItem.Data);
				break;
			case LotType.House:
				Params = new HouseParams(auctionItem.Data);
				break;
			case LotType.Business:
				Params = new BusinessParams(auctionItem.Data);
				break;
			case LotType.Atm:
				Params = new AtmParams(auctionItem.Data);
				break;
			case LotType.Warehouse:
				Params = new WarehouseParams(auctionItem.Data);
				break;
			case LotType.Item:
			case LotType.Service:
			case LotType.Clothes:
				break;
			}
		}
	}
}
