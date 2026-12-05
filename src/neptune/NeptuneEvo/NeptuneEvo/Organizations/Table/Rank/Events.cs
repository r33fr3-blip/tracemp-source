using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Rank;

public class Events : Script
{
	[CustomEvent("server.org.main.rankAccessLoad")]
	public void RankAccessLoad(ExtPlayer player, int id)
	{
		if (InboundArgs.server_org_main_rankAccessLoadArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.RankAccessLoad(player, id);
		}
	}

	[CustomEvent("server.org.main.updateRankAccess")]
	public void UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		if (InboundArgs.server_org_main_updateRankAccessArgs.TryParse(new object[2] { id, json }, out var dto, out var _))
		{
			id = dto.A0;
			json = dto.A1;
			Repository.UpdateRankAccess(player, id, json);
		}
	}

	[CustomEvent("server.org.main.createRank")]
	public void CreateRank(ExtPlayer player, string name)
	{
		if (InboundArgs.server_org_main_createRankArgs.TryParse(new object[1] { name }, out var dto, out var _))
		{
			name = dto.A0;
			Repository.CreateRank(player, name);
		}
	}

	[CustomEvent("server.org.main.removeRank")]
	public void RemoveRank(ExtPlayer player, int id)
	{
		if (InboundArgs.server_org_main_removeRankArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			Repository.RemoveRank(player, id);
		}
	}

	[CustomEvent("server.org.main.swapRanks")]
	public void SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		Repository.SwapRanks(player, fromId, toId);
	}

	[CustomEvent("server.org.main.updateRankName")]
	public void UpdateRankName(ExtPlayer player, int id, string name)
	{
		if (InboundArgs.server_org_main_updateRankNameArgs.TryParse(new object[2] { id, name }, out var dto, out var _))
		{
			id = dto.A0;
			name = dto.A1;
			Repository.UpdateRankName(player, id, name);
		}
	}

	[CustomEvent("server.org.main.deletePlayer")]
	public void DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		if (InboundArgs.server_org_main_deletePlayerArgs.TryParse(new object[3] { uuid, reason, addBlacklist }, out var dto, out var _))
		{
			uuid = dto.A0;
			reason = dto.A1;
			addBlacklist = dto.A2;
			Repository.DeletePlayer(player, uuid, reason, addBlacklist);
		}
	}

	[CustomEvent("server.org.main.updateMemberRankAccess")]
	public void UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		if (InboundArgs.server_org_main_updateMemberRankAccessArgs.TryParse(new object[2] { uuid, json }, out var dto, out var _))
		{
			uuid = dto.A0;
			json = dto.A1;
			Repository.UpdateMemberRankAccess(player, uuid, json);
		}
	}

	[CustomEvent("server.org.main.updatePlayerRank")]
	public void UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		if (InboundArgs.server_org_main_updatePlayerRankArgs.TryParse(new object[4] { uuid, rank, actionType, reason }, out var dto, out var _))
		{
			uuid = dto.A0;
			rank = dto.A1;
			actionType = dto.A2;
			reason = dto.A3;
			Repository.UpdatePlayerRank(player, uuid, rank, actionType, reason);
		}
	}

	[CustomEvent("server.org.main.defaultRanks")]
	public void DefaultRanks(ExtPlayer player)
	{
		Repository.DefaultRanks(player);
	}

	[CustomEvent("server.org.main.setLeader")]
	public void SetLeader(ExtPlayer player, int uuid)
	{
		if (InboundArgs.server_org_main_setLeaderArgs.TryParse(new object[1] { uuid }, out var dto, out var _))
		{
			uuid = dto.A0;
			Repository.SetLeader(player, uuid);
		}
	}
}
