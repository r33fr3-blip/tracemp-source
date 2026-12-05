using System;
using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.DTOs.Params;

public class ClothesParams : ParamsBase
{
	[JsonProperty("itemId")]
	public ItemId ItemId { get; set; }

	[JsonProperty("count")]
	public int Count { get; set; }

	[JsonProperty("itemData")]
	public string? ItemData { get; set; }

	[JsonProperty("drawable")]
	public int Drawable { get; set; }

	[JsonProperty("texture")]
	public int Texture { get; set; }

	[JsonProperty("gender")]
	public string? Gender { get; set; }

	public ClothesParams(string? data)
		: base(data)
	{
		if (string.IsNullOrEmpty(data))
		{
			throw new ArgumentException("Invalid data format: data is null or empty");
		}
		string[] array = data.Split("@@");
		if (array.Length < 3)
		{
			throw new ArgumentException("Invalid data format: expected format 'itemId@@count@@itemData', got '" + data + "'");
		}
		if (!int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
		{
			throw new ArgumentException("Invalid item ID or count format: itemId='" + array[0] + "', count='" + array[1] + "'");
		}
		ItemId = (ItemId)result;
		Count = result2;
		ItemData = array[2];
		if (string.IsNullOrEmpty(ItemData))
		{
			throw new ArgumentException("Invalid clothes info format: ItemData is null or empty, full data='" + data + "'");
		}
		string[] array2 = ItemData.Split("_");
		if (array2.Length < 3)
		{
			throw new ArgumentException($"Invalid clothes info format: expected format 'drawable_texture_gender', got '{ItemData}' (split into {array2.Length} parts), full data='{data}'");
		}
		if (!int.TryParse(array2[0], out var result3) || !int.TryParse(array2[1], out var result4))
		{
			throw new ArgumentException("Invalid drawable or texture format: drawable='" + array2[0] + "', texture='" + array2[1] + "', full data='" + data + "'");
		}
		Drawable = result3;
		Texture = result4;
		Gender = array2[2];
	}
}
