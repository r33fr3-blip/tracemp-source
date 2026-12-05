using System;
using System.Linq;
using Database;

namespace NeptuneEvo.Utils;

public static class PhoneMessageQueries
{
	public const int HistoryPageSize = 64;

	public static IQueryable<Phonemessages> LatestConversations(IQueryable<Phonemessages> messages, int uuid, int phone)
	{
		IQueryable<Phonemessages> queryable = messages.Where((Phonemessages pm) => (pm.FromPhone == phone && pm.FromUuid == uuid) || (pm.ToPhone == phone && pm.ToUuid == uuid));
		var inner = from pm in queryable
			group pm by (pm.FromPhone == phone) ? pm.ToPhone : pm.FromPhone into @group
			select new
			{
				Peer = @group.Key,
				Date = @group.Max((Phonemessages pm) => pm.Date)
			};
		IQueryable<Phonemessages> source = from pm in queryable
			join latest in inner on new
			{
				Peer = ((pm.FromPhone == phone) ? pm.ToPhone : pm.FromPhone),
				Date = pm.Date
			} equals new { latest.Peer, latest.Date }
			select pm;
		IQueryable<int> latestIds = from pm in source
			group pm by (pm.FromPhone == phone) ? pm.ToPhone : pm.FromPhone into @group
			select @group.Max((Phonemessages pm) => pm.AutoId);
		return from pm in queryable
			where latestIds.Contains(pm.AutoId)
			orderby pm.Date descending, pm.AutoId descending
			select pm;
	}

	public static IQueryable<Phonemessages> ConversationPage(IQueryable<Phonemessages> messages, int uuid, int phone, int peer, DateTime? beforeDate = null, int beforeId = 0)
	{
		IQueryable<Phonemessages> source = ConversationHistory(messages, uuid, phone, peer);
		if (beforeDate.HasValue)
		{
			source = source.Where((Phonemessages pm) => pm.Date < ((DateTime?)beforeDate).Value || (pm.Date == ((DateTime?)beforeDate).Value && pm.AutoId < beforeId));
		}
		return source.Take(64);
	}

	public static IQueryable<Phonemessages> ConversationHistory(IQueryable<Phonemessages> messages, int uuid, int phone, int peer)
	{
		return from pm in messages
			where (pm.FromUuid == uuid && pm.FromPhone == phone && pm.ToPhone == peer) || (pm.ToUuid == uuid && pm.ToPhone == phone && pm.FromPhone == peer)
			orderby pm.Date descending, pm.AutoId descending
			select pm;
	}
}
