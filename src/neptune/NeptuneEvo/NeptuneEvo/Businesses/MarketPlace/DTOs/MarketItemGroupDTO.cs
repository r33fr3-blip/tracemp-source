using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class MarketItemGroupDTO
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("type")]
	public string? Type { get; set; }

	[JsonProperty("minPrice")]
	public long MinPrice { get; set; }

	[JsonProperty("count")]
	public long Count { get; set; }

	[JsonProperty("params")]
	public ParamsBase? Params { get; set; }
}
