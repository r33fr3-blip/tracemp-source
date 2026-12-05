using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.SupplyRequests;

namespace NeptuneEvo.Table.Stock;

public static class FactionItemWeight
{
	public static decimal Get(ItemId itemId)
	{
		if (!MaterialSupplyRules.IsCargo(itemId))
		{
			return 1m;
		}
		if (!MaterialSupplyRules.IsCrate(itemId))
		{
			return 0.002m;
		}
		return 1m;
	}
}
