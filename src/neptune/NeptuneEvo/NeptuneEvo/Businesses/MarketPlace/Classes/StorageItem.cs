using System;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Classes;

public class StorageItem
{
	[JsonProperty("id")]
	public int Id { get; set; }

	[JsonProperty("type")]
	public LotType Type { get; set; }

	[JsonProperty("data")]
	public string? Data { get; set; }

	[JsonProperty("endDate")]
	public DateTime EndDate { get; set; }

	[JsonProperty("deliveryKey", NullValueHandling = NullValueHandling.Ignore)]
	public string? DeliveryKey { get; set; }
}
