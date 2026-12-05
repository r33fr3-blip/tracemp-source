using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs;

public class AuthorData
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("phoneNumber")]
	public int PhoneNumber { get; set; }
}
