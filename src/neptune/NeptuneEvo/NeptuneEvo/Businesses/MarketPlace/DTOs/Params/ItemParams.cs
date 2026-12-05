using System;
using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class ItemParams : ParamsBase
{
	[JsonProperty("itemId")]
	public ItemId ItemId { get; set; }

	[JsonProperty("count")]
	public int Count { get; set; }

	[JsonProperty("itemData")]
	public string? ItemData { get; set; }

	public ItemParams(string? data)
		: base(data)
	{
		if (string.IsNullOrEmpty(data))
		{
			throw new ArgumentException("Invalid data format");
		}
		string[] array = data.Split("@@");
		if (array.Length < 3)
		{
			throw new ArgumentException("Invalid data format");
		}
		if (!int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
		{
			throw new ArgumentException("Invalid item ID or count format");
		}
		ItemId = (ItemId)result;
		Count = result2;
		ItemData = array[2];
	}
}
