using System.Collections.Generic;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Table.DatabaseAccess;

public static class DatabaseRankAccess
{
	public static void EnsureInAccessList(List<RankToAccess>? access, bool requireSu = true)
	{
		if (access != null && (!requireSu || access.Contains(RankToAccess.Su)) && !access.Contains(RankToAccess.Database))
		{
			access.Add(RankToAccess.Database);
		}
	}

	public static void EnsureFractionDefaults(FractionData? fractionData)
	{
		if (fractionData?.DefaultAccess == null || !WantedTrackingService.HasDatabaseModule(fractionData.Id))
		{
			return;
		}
		if (!fractionData.DefaultAccess.Contains(RankToAccess.Database))
		{
			fractionData.DefaultAccess.Add(RankToAccess.Database);
		}
		if (fractionData.RanksDefaultAccess == null)
		{
			return;
		}
		foreach (KeyValuePair<int, List<RankToAccess>> item in fractionData.RanksDefaultAccess)
		{
			EnsureInAccessList(item.Value);
		}
	}
}
