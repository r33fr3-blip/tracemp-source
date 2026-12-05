using System;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;

namespace NeptuneEvo.Players.Phone.Property.Businesses.Orders;

public class Repository
{
	public static long GetPrice(long amount, string name, float coef)
	{
		long num = Convert.ToInt64((double)(amount * BusinessManager.BusProductsData[name].Price) * 0.5 * (double)Main.ServerSettings.MoneyMultiplier);
		long num2 = Convert.ToInt64((float)Economy.DalnoboyMoney[0] * coef * (float)Main.ServerSettings.MoneyMultiplier);
		long num3 = Convert.ToInt64((float)Economy.DalnoboyMoney[1] * coef * (float)Main.ServerSettings.MoneyMultiplier);
		if (num > num2)
		{
			num = num2;
		}
		else if (num < num3)
		{
			num = num3;
		}
		return num;
	}

	public static void Open(ExtPlayer player)
	{
	}

	public static void Take(ExtPlayer player, int uid)
	{
	}

	public static void Cancel(ExtPlayer player)
	{
		Truckers.CancelOrder(player);
	}
}
