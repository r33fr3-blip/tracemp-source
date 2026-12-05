using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules.Blacklist;

public static class RankMigration
{
	private static readonly nLog Log = new nLog("Fractions.Table.Modules.Blacklist.RankMigration");

	private static bool FractionsDone;

	private static bool OrgsDone;

	public static void MigrateLiveRanks()
	{
		if (FractionsDone)
		{
			return;
		}
		FractionsDone = true;
		int num = 0;
		int num2 = 0;
		foreach (FractionData value in Manager.Fractions.Values)
		{
			if (value?.DefaultAccess == null || value.Ranks == null)
			{
				continue;
			}
			if (!value.DefaultAccess.Contains(RankToAccess.BlacklistManage))
			{
				value.DefaultAccess.Add(RankToAccess.BlacklistManage);
			}
			bool flag = false;
			foreach (KeyValuePair<int, RankData> item in value.Ranks.ToList())
			{
				List<RankToAccess> list = item.Value?.Access;
				if (list != null && !list.Contains(RankToAccess.BlacklistManage) && list.Contains(RankToAccess.UnInvite))
				{
					list.Add(RankToAccess.BlacklistManage);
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
		Log.Write($"BlacklistManage migrate fractions: fractions={num}, ranks={num2}");
	}

	public static void MigrateOrganizationRanks()
	{
		if (OrgsDone)
		{
			return;
		}
		OrgsDone = true;
		int num = 0;
		int num2 = 0;
		foreach (OrganizationData item in NeptuneEvo.Organizations.Manager.EnumerateOrganizations())
		{
			if (item?.DefaultAccess == null || item.Ranks == null)
			{
				continue;
			}
			if (!item.DefaultAccess.Contains(RankToAccess.BlacklistManage))
			{
				item.DefaultAccess.Add(RankToAccess.BlacklistManage);
			}
			bool flag = false;
			foreach (KeyValuePair<int, RankData> item2 in item.Ranks.ToList())
			{
				List<RankToAccess> list = item2.Value?.Access;
				if (list != null && !list.Contains(RankToAccess.BlacklistManage) && list.Contains(RankToAccess.UnInvite))
				{
					list.Add(RankToAccess.BlacklistManage);
					num2++;
					flag = true;
				}
			}
			if (flag)
			{
				item.SaveRank();
				num++;
			}
		}
		Log.Write($"BlacklistManage migrate orgs: orgs={num}, orgRanks={num2}");
	}
}
