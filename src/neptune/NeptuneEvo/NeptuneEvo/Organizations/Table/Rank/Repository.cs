using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Rank;

namespace NeptuneEvo.Organizations.Table.Rank;

public class Repository
{
	public static void RankAccessLoad(ExtPlayer player, int id)
	{
		NeptuneEvo.Table.Rank.Repository.RankAccessLoad(player, TableSideKind.Organization, id);
	}

	public static void UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateRankAccess(player, TableSideKind.Organization, id, json);
	}

	public static void CreateRank(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Rank.Repository.CreateRank(player, TableSideKind.Organization, name);
	}

	public static void RemoveRank(ExtPlayer player, int id)
	{
		NeptuneEvo.Table.Rank.Repository.RemoveRank(player, TableSideKind.Organization, id);
	}

	public static void CompactRanks(OrganizationData organizationData)
	{
		NeptuneEvo.Table.Rank.Repository.CompactOrganizationRanks(organizationData);
	}

	public static void SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		NeptuneEvo.Table.Rank.Repository.SwapRanks(player, TableSideKind.Organization, fromId, toId);
	}

	public static void UpdateRankName(ExtPlayer player, int id, string name)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateRankName(player, TableSideKind.Organization, id, name);
	}

	public static void DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		NeptuneEvo.Table.Rank.Repository.DeletePlayer(player, TableSideKind.Organization, uuid, reason, addBlacklist);
	}

	public static void UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		NeptuneEvo.Table.Rank.Repository.UpdatePlayerRank(player, TableSideKind.Organization, uuid, rank, actionType, reason);
	}

	public static void UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		NeptuneEvo.Table.Rank.Repository.UpdateMemberRankAccess(player, TableSideKind.Organization, uuid, json);
	}

	public static void DefaultRanks(ExtPlayer player)
	{
		NeptuneEvo.Table.Rank.Repository.DefaultRanks(player, TableSideKind.Organization);
	}

	public static void SetLeader(ExtPlayer player, int uuid)
	{
		NeptuneEvo.Table.Rank.Repository.SetLeader(player, uuid);
	}
}
