using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class GovRankPaydayMigration
{
	private static readonly nLog Log = new nLog("Fractions.GovRankPaydayMigration");

	private static bool Done;

	public static void MigrateLiveRanks()
	{
		if (Done)
		{
			return;
		}
		Done = true;
		int govPaydayBaseSalary = Main.PricesSettings.GovPaydayBaseSalary;
		foreach (KeyValuePair<int, FractionsType> fractionType in Manager.FractionTypes)
		{
			if (fractionType.Value != FractionsType.Gov)
			{
				continue;
			}
			FractionData fractionData = Manager.GetFractionData(fractionType.Key);
			if (fractionData?.Ranks == null || fractionData.Ranks.Count < 2)
			{
				continue;
			}
			List<int> list = fractionData.Ranks.Values.Select((RankData r) => r.Salary).Distinct().ToList();
			if (list.Count != 1 || list[0] != govPaydayBaseSalary)
			{
				continue;
			}
			List<int> list2 = fractionData.Ranks.Keys.OrderBy((int k) => k).ToList();
			int num = 0;
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				int num3 = list2[num2];
				int num4 = ((list2.Count <= 1) ? govPaydayBaseSalary : (govPaydayBaseSalary + (int)Math.Round((double)(num2 * 25000) / (double)(list2.Count - 1))));
				if (fractionData.Ranks.TryGetValue(num3, out RankData value) && value.Salary != num4)
				{
					value.Salary = num4;
					fractionData.SaveRank(num3);
					num++;
				}
			}
			if (num > 0)
			{
				Log.Write($"Gov payday ladder: frac={fractionType.Key} ranks={num}");
			}
		}
	}
}
