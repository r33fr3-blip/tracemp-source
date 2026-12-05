using NeptuneEvo.Core;

namespace NeptuneEvo.VehicleModel.ChipTuning.Methods;

public class VehiclePrice
{
	public static int Get(string? model)
	{
		if (string.IsNullOrEmpty(model) || !BusinessManager.BusProductsData.TryGetValue(model, out BusinessManager.BusProductData value))
		{
			return 0;
		}
		if (value.Price != 0)
		{
			return value.Price;
		}
		return value.OtherPrice;
	}

	public static int GetSalon(string? model)
	{
		if (string.IsNullOrEmpty(model) || !BusinessManager.VehInfosData.TryGetValue(model, out BusinessManager.VehInfoData value))
		{
			return 0;
		}
		if (value.price > int.MaxValue)
		{
			return int.MaxValue;
		}
		return (int)value.price;
	}
}
