using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class ArmyDeputyRankMigration
{
	private static readonly nLog Log = new nLog("Fractions.ArmyDeputyRankMigration");

	private static bool Done;

	private static readonly RankToAccess[] DeputyAccess = new RankToAccess[9]
	{
		RankToAccess.Invite,
		RankToAccess.UnInvite,
		RankToAccess.SetRank,
		RankToAccess.Gov,
		RankToAccess.OpenStock,
		RankToAccess.Warg,
		RankToAccess.SupplyParticipant,
		RankToAccess.ZAKAZ_POSTAVO4KI,
		RankToAccess.BlacklistManage
	};

	public static void MigrateLiveRanks()
	{
		if (Done)
		{
			return;
		}
		Done = true;
		FractionData fractionData = Manager.GetFractionData(14);
		if (fractionData?.Ranks == null)
		{
			return;
		}
		int num = 0;
		int[] array = new int[2] { 13, 14 };
		foreach (int num2 in array)
		{
			if (!fractionData.Ranks.TryGetValue(num2, out RankData value) || value?.Access == null)
			{
				continue;
			}
			bool flag = false;
			RankToAccess[] deputyAccess = DeputyAccess;
			foreach (RankToAccess item in deputyAccess)
			{
				if (!value.Access.Contains(item))
				{
					value.Access.Add(item);
					flag = true;
				}
			}
			if (flag)
			{
				fractionData.SaveRank(num2);
				num++;
			}
		}
		Log.Write($"ARMY deputy migrate: ranks={num}");
	}
}
