using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyCombat;

public static class RankMigration
{
	private static readonly nLog Log = new nLog("Fractions.SupplyCombat.RankMigration");

	private static bool Done;

	public static void MigrateLiveRanks()
	{
		if (Done)
		{
			return;
		}
		Done = true;
		int num = 0;
		int num2 = 0;
		foreach (FractionData value in Manager.Fractions.Values)
		{
			if (value?.DefaultAccess == null || value.Ranks == null || (!value.DefaultAccess.Contains(RankToAccess.SupplyParticipant) && !value.DefaultAccess.Contains(RankToAccess.CaptureJoin) && !value.DefaultAccess.Contains(RankToAccess.BizwarJoin) && !value.DefaultAccess.Contains(RankToAccess.ZAKAZ_POSTAVO4KI)))
			{
				continue;
			}
			bool flag = false;
			foreach (KeyValuePair<int, RankData> item in value.Ranks.ToList())
			{
				List<RankToAccess> list = item.Value?.Access;
				if (list != null && !list.Contains(RankToAccess.SupplyParticipant))
				{
					list.Add(RankToAccess.SupplyParticipant);
					value.SaveRank(item.Key);
					num2++;
					flag = true;
				}
			}
			if (flag)
			{
				num++;
			}
		}
		Log.Write($"SupplyParticipant migrate: fractions={num}, ranks={num2}");
	}
}
