using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Jobs.Fishing.Store.Classes;

public class StoreItem
{
	public string? Name { get; set; }

	public ItemId ItemId { get; set; }

	public int Price { get; set; }

	public int Value { get; set; } = 1;

	[JsonIgnore]
	public int MinPrice { get; set; }

	[JsonIgnore]
	public int MaxPrice { get; set; }

	[JsonIgnore]
	public bool IsUpdated { get; set; }

	public bool IsSell { get; set; }

	public bool IsDonate { get; set; }

	public StoreItem(string name, ItemId itemId, int minPrice, int maxPrice, int value = 1, bool isUpdated = false, bool isSell = false, bool isDonate = false)
	{
		Name = name;
		ItemId = itemId;
		MinPrice = minPrice;
		MaxPrice = maxPrice;
		Value = value;
		IsUpdated = isUpdated;
		IsSell = isSell;
		IsDonate = isDonate;
	}
}
