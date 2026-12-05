using System.Collections.Generic;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Blacklist;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Organizations.Table.Modules.Blacklist;

public static class Repository
{
	public static void LoadAsync(ExtPlayer player, int orgId, string? query = null)
	{
		NeptuneEvo.Table.Blacklist.Repository.LoadAsync(player, TableSideKind.Organization, orgId, query);
	}

	public static List<object> GetRows(int orgId)
	{
		return NeptuneEvo.Table.Blacklist.Repository.GetRows(TableSideKind.Organization, orgId);
	}

	public static void Add(int orgId, string name, string uid, string reason, string actorName, string actorUid)
	{
		NeptuneEvo.Table.Blacklist.Repository.Add(TableSideKind.Organization, orgId, name, uid, reason, actorName, actorUid);
	}

	public static void Remove(int orgId, string uid, string reason, string actorName, string actorUid)
	{
		NeptuneEvo.Table.Blacklist.Repository.Remove(TableSideKind.Organization, orgId, uid, reason, actorName, actorUid);
	}

	public static bool IsBlacklisted(int orgId, int uuid)
	{
		return NeptuneEvo.Table.Blacklist.Repository.IsBlacklisted(TableSideKind.Organization, orgId, uuid);
	}
}
