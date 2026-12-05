using System;
using System.Collections.Generic;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class MarketLotDTO : BaseItemDTO
{
	[JsonProperty("cost")]
	public long Cost { get; set; }

	[JsonProperty("favourites")]
	public int Favourites { get; set; }

	[JsonProperty("views")]
	public int Views { get; set; }

	[JsonProperty("endDate")]
	public long EndDate { get; set; }

	[JsonProperty("createDate")]
	public long CreateDate { get; set; }

	[JsonProperty("author")]
	public AuthorData? Author { get; set; }

	[JsonProperty("photos")]
	public List<string>? Photos { get; set; } = new List<string>();

	[JsonProperty("comment")]
	public string? Comment { get; set; }

	public MarketLotDTO(int id, LotType lotType)
		: base(id, lotType)
	{
		MarketItem marketItem = Manager.GetMarketItem(id);
		if (marketItem == null)
		{
			return;
		}
		Favourites = marketItem.Favourites.Count;
		Views = marketItem.Views.Count;
		EndDate = Formatter.DateTimeToMilliseconds(marketItem.EndDate);
		CreateDate = Formatter.DateTimeToMilliseconds(marketItem.CreateDate);
		int phoneNumber = ((Main.TryGetSimByUuid(marketItem.Owner, out var sim) && sim != -1) ? sim : (-1));
		Author = new AuthorData
		{
			Id = marketItem.Owner,
			Name = (Main.TryGetPlayerName(marketItem.Owner, out string name) ? name : "Unknown"),
			PhoneNumber = phoneNumber
		};
		Photos = ((marketItem.Photos != null && marketItem.Photos.Count > 0) ? marketItem.Photos : null);
		Comment = (string.IsNullOrWhiteSpace(marketItem.Comment) ? null : marketItem.Comment);
		Cost = marketItem.Cost;
		switch (marketItem.Type)
		{
		case LotType.Vehicle:
			Params = new VehicleParams(marketItem.Data);
			break;
		case LotType.Business:
			Params = new BusinessParams(marketItem.Data);
			break;
		case LotType.Atm:
			Params = new AtmParams(marketItem.Data);
			break;
		case LotType.House:
			Params = new HouseParams(marketItem.Data);
			break;
		case LotType.Item:
			Params = new ItemParams(marketItem.Data);
			break;
		case LotType.Clothes:
			try
			{
				Params = new ClothesParams(marketItem.Data);
				break;
			}
			catch (ArgumentException ex)
			{
				Console.WriteLine($"[MarketPlace] Error creating ClothesParams in MarketLotDTO: {ex.Message}. Lot ID: {id}, Data: '{marketItem.Data}'");
				Params = null;
				break;
			}
		case LotType.Service:
			Params = new ServiceParams(marketItem.Data);
			break;
		}
	}
}
