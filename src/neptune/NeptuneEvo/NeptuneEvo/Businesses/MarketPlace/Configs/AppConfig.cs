using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class AppConfig
{
	[JsonProperty("marketPercent")]
	public decimal MarketPercent { get; set; } = 0.001m;

	[JsonProperty("maxHours")]
	public int MaxHours { get; set; } = 120;

	[JsonProperty("minHours")]
	public int MinHours { get; set; } = 5;

	[JsonProperty("minPriceMultiplier")]
	public decimal MinPriceMultiplier { get; set; } = 0.5m;

	[JsonProperty("priceHighLimit")]
	public long PriceHighLimit { get; set; } = 999999999999L;

	[JsonProperty("priceLowLimit")]
	public int PriceLowLimit { get; set; } = 40000;

	[JsonProperty("removeLotPrice")]
	public int RemoveLotPrice { get; set; } = 1000;

	[JsonProperty("servicePercent")]
	public decimal ServicePercent { get; set; } = 0.1m;

	[JsonProperty("timeRuleToAddByBet")]
	public int TimeRuleToAddByBet { get; set; } = 60;

	[JsonProperty("timeAddAuctionByBet")]
	public int TimeAddAuctionByBet { get; set; } = 30;

	[JsonProperty("auctionTime")]
	public int AuctionTime { get; set; } = 12;

	[JsonProperty("betStep")]
	public long BetStep { get; set; } = 5000000L;
}
