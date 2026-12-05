using System.Collections.Generic;
using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Houses;

public class ShopFurnitureBuy
{
	public int Price;

	public string Prop { get; }

	public string Type { get; }

	public Dictionary<ItemId, int> Items { get; }

	public ShopFurnitureBuy(string prop, string type, int price, Dictionary<ItemId, int> items)
	{
		Prop = prop;
		Type = type;
		Price = price;
		Items = items;
	}
}
