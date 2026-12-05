using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableMembersPagePayload
{
	public int page { get; set; }

	public List<ClientTableMemberPayload> list { get; set; }

	public bool endList { get; set; }

	public ClientTableMembersOnlineStatsPayload onlineStats { get; set; }

	public string sort { get; set; }

	public string filterType { get; set; }

	public string filterValue { get; set; }

	public string leaderDate { get; set; }

	public int leaderDays { get; set; }
}
