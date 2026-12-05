using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Businesses.GunShop.Configs;

public class ProductDataConfig
{
	public ItemId ItemId { get; set; }

	public int Count { get; set; }

	public string? ItemData { get; set; }

	public int BasePrice { get; set; }

	public ProductDataConfig(ItemId itemId, int basePrice, int count = 1, string? itemData = null)
	{
		ItemId = itemId;
		Count = count;
		ItemData = itemData;
		BasePrice = basePrice;
	}

	public bool IsValid(string name)
	{
		if (!(ItemId.ToString() == name) && (ItemId != ItemId.BodyArmorLightCriminal || !(name == "BodyArmor")))
		{
			if (Repository.ItemsInfo.TryGetValue(ItemId, out ItemsInfo value))
			{
				return value.Name == name;
			}
			return false;
		}
		return true;
	}
}
