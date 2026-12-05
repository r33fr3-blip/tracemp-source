using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Core;

namespace NeptuneEvo.Table.Modules;

public static class ControlHelper
{
	private static readonly Dictionary<int, string> BizTypeKeys = new Dictionary<int, string>
	{
		{ 0, "item_shops" },
		{ 1, "fuel_stations" },
		{ 2, "auto_shops" },
		{ 3, "auto_shops" },
		{ 4, "auto_shops" },
		{ 5, "auto_shops" },
		{ 6, "ammo_shops" },
		{ 7, "clothes_shops" },
		{ 8, "item_shops" },
		{ 9, "tattoo_shops" },
		{ 10, "barber_shops" },
		{ 11, "clothes_shops" },
		{ 12, "tuning_shops" },
		{ 13, "carwash_shops" },
		{ 14, "item_shops" },
		{ 15, "auto_shops" }
	};

	public static object BuildPayload()
	{
		List<object> list = new List<object>();
		foreach (IGrouping<int, Business> item in from b in BusinessManager.BizList.Values
			group b by b.Type into g
			orderby g.Key
			select g)
		{
			List<Business> source = item.ToList();
			List<string> controllingBy = source.Select((Business b) => FractionControlClass(b.Mafia)).ToList();
			int incomePerHour = source.Where((Business b) => b.Mafia > 0).Sum((Business _) => EconomyConfig.MafiaForBiz);
			list.Add(new
			{
				type = (BizTypeKeys.TryGetValue(item.Key, out string value) ? value : $"biz_{item.Key}"),
				incomePerHour = incomePerHour,
				controllingBy = controllingBy
			});
		}
		return new
		{
			control = list
		};
	}

	private static string FractionControlClass(int fractionId)
	{
		if (fractionId <= 0)
		{
			return "AOD";
		}
		switch (fractionId)
		{
		case 10:
			return "La_Cosa_Nostra";
		case 11:
			return "Russian_Mafia";
		case 12:
			return "Yakuza";
		case 13:
			return "Mexican_Cartel";
		case 16:
			return "The_Lost_MS";
		case 1:
			return "IM";
		case 2:
		case 3:
		case 4:
		case 5:
			return "AOD";
		default:
			return "AOD";
		}
	}
}
