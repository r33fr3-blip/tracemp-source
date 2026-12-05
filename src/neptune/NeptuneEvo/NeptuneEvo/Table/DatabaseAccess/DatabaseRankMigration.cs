using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Table.DatabaseAccess;

public static class DatabaseRankMigration
{
	private static readonly nLog Log = new nLog("Table.DatabaseAccess.DatabaseRankMigration");

	private static bool FractionsDone;

	public static void MigrateLiveRanks()
	{
		if (FractionsDone)
		{
			return;
		}
		FractionsDone = true;
		int num = 0;
		int num2 = 0;
		foreach (FractionData value2 in Manager.Fractions.Values)
		{
			if (value2?.DefaultAccess == null || value2.Ranks == null || !WantedTrackingService.HasDatabaseModule(value2.Id))
			{
				continue;
			}
			bool flag = false;
			int count = value2.DefaultAccess.Count;
			DatabaseRankAccess.EnsureFractionDefaults(value2);
			if (value2.DefaultAccess.Count != count)
			{
				flag = true;
			}
			foreach (KeyValuePair<int, RankData> item in value2.Ranks.ToList())
			{
				List<RankToAccess> list = item.Value?.Access;
				if (list != null && list.Contains(RankToAccess.Su) && !list.Contains(RankToAccess.Database))
				{
					list.Add(RankToAccess.Database);
					value2.SaveRank(item.Key);
					num2++;
					flag = true;
				}
			}
			if (Manager.AllMembers.TryGetValue(value2.Id, out List<FractionMemberData> value) && value != null)
			{
				foreach (FractionMemberData item2 in value)
				{
					List<RankToAccess> list2 = item2?.Access;
					if (list2 != null && list2.Contains(RankToAccess.Su) && !list2.Contains(RankToAccess.Database))
					{
						list2.Add(RankToAccess.Database);
						if (item2 != null)
						{
							NeptuneEvo.Fractions.Player.Repository.UpdateAccess(value2.Id, item2.UUID, list2, item2.Lock ?? new List<RankToAccess>());
						}
						num2++;
						flag = true;
					}
				}
			}
			if (flag)
			{
				num++;
			}
		}
		Log.Write($"DatabaseAccess migrate fractions: fractions={num}, ranks={num2}");
	}
}
