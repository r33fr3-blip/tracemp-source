using System;
using System.Collections.Generic;
using NeptuneEvo.Fractions.Models;

namespace NeptuneEvo.Table.Modules;

public static class FinancingHelper
{
	public static List<object> GetRows(FractionData fractionData)
	{
		return new List<object>
		{
			new
			{
				org = fractionData.Name,
				sum = fractionData.Money,
				comment = "Баланс фракции",
				date = DateTime.Now.ToString("dd.MM.yyyy")
			}
		};
	}
}
