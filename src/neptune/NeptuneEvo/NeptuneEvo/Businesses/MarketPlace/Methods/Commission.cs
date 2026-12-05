using System;
using NeptuneEvo.Businesses.MarketPlace.Enums;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Commission
{
	public static long Get(LotType lotType, long price, int hours, int count)
	{
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			return Convert.ToInt64(Math.Round((decimal)(hours * price) * Manager.Config.App.ServicePercent / (decimal)((lotType == LotType.Service) ? 1 : 100)));
		}
		decimal num = price;
		decimal num2 = (1m + 0.25m * (decimal)(count - 1)) * num;
		if (num2 < (decimal)Manager.Config.App.PriceLowLimit)
		{
			num2 = Manager.Config.App.PriceLowLimit;
		}
		else if (num2 > (decimal)Manager.Config.App.PriceHighLimit)
		{
			num2 = (decimal)Manager.Config.App.PriceHighLimit + 0.2m * (num2 - (decimal)Manager.Config.App.PriceHighLimit);
		}
		return Convert.ToInt64(Math.Round(num2 * Manager.Config.App.MarketPercent * (decimal)hours));
	}
}
