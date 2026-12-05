using NeptuneEvo.Businesses.Containers.Enums;
using NeptuneEvo.Core;

namespace NeptuneEvo.Businesses.Containers.Classes;

public class PrizeData
{
	public string? Model { get; set; }

	public int Price { get; set; }

	public string? Rarity { get; set; }

	public bool IsDonate { get; set; }

	public int Chance { get; set; }

	public string Name
	{
		get
		{
			BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(Model ?? "");
			if (vehInfoData == null)
			{
				return Model ?? "";
			}
			return vehInfoData.name ?? Model ?? "";
		}
	}

	public PrizeData(string model, int chance, Rarity rarity = NeptuneEvo.Businesses.Containers.Enums.Rarity.Gray, int price = -1, bool isDonate = false)
	{
		Model = model;
		Chance = chance;
		Rarity = rarity.ToString().ToLower();
		Price = price;
		IsDonate = isDonate;
		if (Price == -1)
		{
			if (BusinessManager.BusProductsData.TryGetValue(Model, out BusinessManager.BusProductData value))
			{
				Price = value.Price;
			}
			else
			{
				Price = 0;
			}
		}
	}
}
