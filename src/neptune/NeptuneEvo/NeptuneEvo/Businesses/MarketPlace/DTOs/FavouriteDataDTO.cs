using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class FavouriteDataDTO
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("type")]
	public string? Type { get; set; }

	[JsonProperty("subData")]
	public string? SubData { get; set; }
}
