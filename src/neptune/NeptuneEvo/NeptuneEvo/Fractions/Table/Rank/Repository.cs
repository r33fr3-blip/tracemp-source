using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Rank;

namespace NeptuneEvo.Fractions.Table.Rank;

public class Repository
{
	public static void RankAccessLoad(ExtPlayer player, int id)
	{
		NeptuneEvo.Table.Rank.Repository.RankAccessLoad(player, TableSideKind.Fraction, id);
	}

	public static void UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateRankAccess(player, TableSideKind.Fraction, id, json);
	}

	public static void CreateRank(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Rank.Repository.CreateRank(player, TableSideKind.Fraction, name);
	}

	public static void RemoveRank(ExtPlayer player, int id)
	{
		NeptuneEvo.Table.Rank.Repository.RemoveRank(player, TableSideKind.Fraction, id);
	}

	public static void SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		NeptuneEvo.Table.Rank.Repository.SwapRanks(player, TableSideKind.Fraction, fromId, toId);
	}

	public static void UpdateRankName(ExtPlayer player, int id, string name)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateRankName(player, TableSideKind.Fraction, id, name);
	}

	public static void DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		NeptuneEvo.Table.Rank.Repository.DeletePlayer(player, TableSideKind.Fraction, uuid, reason, addBlacklist);
	}

	public static void UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		NeptuneEvo.Table.Rank.Repository.UpdatePlayerRank(player, TableSideKind.Fraction, uuid, rank, actionType, reason);
	}

	public static void UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateMemberRankAccess(player, TableSideKind.Fraction, uuid, json);
	}

	public static void DefaultRanks(ExtPlayer player)
	{
		NeptuneEvo.Table.Rank.Repository.DefaultRanks(player, TableSideKind.Fraction);
	}
}
