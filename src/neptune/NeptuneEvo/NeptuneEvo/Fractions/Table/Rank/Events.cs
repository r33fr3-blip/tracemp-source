using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Table.Rank;

public class Events : Script
{
	[CustomEvent("server.frac.main.rankAccessLoad")]
	public void RankAccessLoad(ExtPlayer player, int id)
	{
		if (InboundArgs.server_frac_main_rankAccessLoadArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.RankAccessLoad(player, id);
		}
	}

	[CustomEvent("server.frac.main.updateRankAccess")]
	public void UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		if (InboundArgs.server_frac_main_updateRankAccessArgs.TryParse(new object[2] { id, json }, out var dto, out var _))
		{
			id = dto.A0;
			json = dto.A1;
			Repository.UpdateRankAccess(player, id, json);
		}
	}

	[CustomEvent("server.frac.main.updateRankName")]
	public void UpdateRankName(ExtPlayer player, int id, string name)
	{
		if (InboundArgs.server_frac_main_updateRankNameArgs.TryParse(new object[2] { id, name }, out var dto, out var _))
		{
			id = dto.A0;
			name = dto.A1;
			Repository.UpdateRankName(player, id, name);
		}
	}

	[CustomEvent("server.frac.main.createRank")]
	public void CreateRank(ExtPlayer player, string name)
	{
		Repository.CreateRank(player, name);
	}

	[CustomEvent("server.frac.main.removeRank")]
	public void RemoveRank(ExtPlayer player, int id)
	{
		Repository.RemoveRank(player, id);
	}

	[CustomEvent("server.frac.main.swapRanks")]
	public void SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		Repository.SwapRanks(player, fromId, toId);
	}

	[CustomEvent("server.frac.main.deletePlayer")]
	public void DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		if (InboundArgs.server_frac_main_deletePlayerArgs.TryParse(new object[3] { uuid, reason, addBlacklist }, out var dto, out var _))
		{
			uuid = dto.A0;
			reason = dto.A1;
			addBlacklist = dto.A2;
			Repository.DeletePlayer(player, uuid, reason, addBlacklist);
		}
	}

	[CustomEvent("server.frac.main.updateMemberRankAccess")]
	public void UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		if (InboundArgs.server_frac_main_updateMemberRankAccessArgs.TryParse(new object[2] { uuid, json }, out var dto, out var _))
		{
			uuid = dto.A0;
			json = dto.A1;
			Repository.UpdateMemberRankAccess(player, uuid, json);
		}
	}

	[CustomEvent("server.frac.main.updatePlayerRank")]
	public void UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		if (InboundArgs.server_frac_main_updatePlayerRankArgs.TryParse(new object[4] { uuid, rank, actionType, reason }, out var dto, out var _))
		{
			uuid = dto.A0;
			rank = dto.A1;
			actionType = dto.A2;
			reason = dto.A3;
			Repository.UpdatePlayerRank(player, uuid, rank, actionType, reason);
		}
	}

	[CustomEvent("server.frac.main.defaultRanks")]
	public void DefaultRanks(ExtPlayer player)
	{
		Repository.DefaultRanks(player);
	}
}
