using System.Collections.Generic;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Blacklist;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Fractions.Table.Modules.Blacklist;

public static class Repository
{
	public static void LoadAsync(ExtPlayer player, int fractionId, string? query = null)
	{
		NeptuneEvo.Table.Blacklist.Repository.LoadAsync(player, TableSideKind.Fraction, fractionId, query);
	}

	public static List<object> GetRows(int fractionId)
	{
		return NeptuneEvo.Table.Blacklist.Repository.GetRows(TableSideKind.Fraction, fractionId);
	}

	public static void Add(int fractionId, string name, string uid, string reason, string actorName, string actorUid)
	{
		NeptuneEvo.Table.Blacklist.Repository.Add(TableSideKind.Fraction, fractionId, name, uid, reason, actorName, actorUid);
	}

	public static void Remove(int fractionId, string uid, string reason, string actorName, string actorUid)
	{
		NeptuneEvo.Table.Blacklist.Repository.Remove(TableSideKind.Fraction, fractionId, uid, reason, actorName, actorUid);
	}

	public static bool IsBlacklisted(int fractionId, int uuid)
	{
		return NeptuneEvo.Table.Blacklist.Repository.IsBlacklisted(TableSideKind.Fraction, fractionId, uuid);
	}
}
