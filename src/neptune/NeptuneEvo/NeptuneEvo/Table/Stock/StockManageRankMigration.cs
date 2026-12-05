using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Table.Stock;

public static class StockManageRankMigration
{
	private static readonly nLog Log = new nLog("Table.Stock.StockManageRankMigration");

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
		foreach (FractionData value2 in NeptuneEvo.Fractions.Manager.Fractions.Values)
		{
			if (value2?.DefaultAccess == null || value2.Ranks == null)
			{
				continue;
			}
			bool flag = false;
			if (value2.DefaultAccess.Contains(RankToAccess.OpenStock))
			{
				int count = value2.DefaultAccess.Count;
				StockManageAccess.EnsureCatalog(value2.DefaultAccess);
				if (value2.DefaultAccess.Count != count)
				{
					flag = true;
				}
			}
			bool flag2 = flag;
			foreach (KeyValuePair<int, RankData> item in value2.Ranks.ToList())
			{
				List<RankToAccess> list = item.Value?.Access;
				if (list != null && list.Contains(RankToAccess.OpenStock) && !list.Contains(RankToAccess.OpenCraft))
				{
					list.Add(RankToAccess.OpenCraft);
					value2.SaveRank(item.Key);
					num2++;
					flag2 = true;
				}
			}
			if (NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(value2.Id, out List<FractionMemberData> value) && value != null)
			{
				foreach (FractionMemberData item2 in value)
				{
					List<RankToAccess> list2 = item2?.Access;
					if (list2 != null && list2.Contains(RankToAccess.OpenStock) && !list2.Contains(RankToAccess.OpenCraft))
					{
						list2.Add(RankToAccess.OpenCraft);
						if (item2 != null)
						{
							NeptuneEvo.Fractions.Player.Repository.UpdateAccess(value2.Id, item2.UUID, list2, item2.Lock ?? new List<RankToAccess>());
						}
						num2++;
						flag2 = true;
					}
				}
			}
			if (flag2)
			{
				num++;
			}
		}
		Log.Write($"StockManage migrate fractions: fractions={num}, ranks={num2}");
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
			if (item.Stock)
			{
				StockManageAccess.AddOpenStockCatalog(item.DefaultAccess);
			}
			else
			{
				StockManageAccess.EnsureCatalog(item.DefaultAccess);
			}
			bool flag = false;
			foreach (KeyValuePair<int, RankData> item2 in item.Ranks.ToList())
			{
				List<RankToAccess> list = item2.Value?.Access;
				if (list != null && list.Contains(RankToAccess.OpenStock) && !list.Contains(RankToAccess.OpenCraft))
				{
					list.Add(RankToAccess.OpenCraft);
					num2++;
					flag = true;
				}
			}
			if (NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(item.Id, out List<OrganizationMemberData> value) && value != null)
			{
				foreach (OrganizationMemberData item3 in value)
				{
					List<RankToAccess> list2 = item3?.Access;
					if (list2 != null && list2.Contains(RankToAccess.OpenStock) && !list2.Contains(RankToAccess.OpenCraft))
					{
						list2.Add(RankToAccess.OpenCraft);
						if (item3 != null)
						{
							NeptuneEvo.Organizations.Player.Repository.UpdateAccess(item.Id, item3.UUID, list2, item3.Lock ?? new List<RankToAccess>());
						}
						num2++;
						flag = true;
					}
				}
			}
			if (flag)
			{
				item.SaveRank();
				num++;
			}
		}
		Log.Write($"StockManage migrate orgs: orgs={num}, orgRanks={num2}");
	}
}
