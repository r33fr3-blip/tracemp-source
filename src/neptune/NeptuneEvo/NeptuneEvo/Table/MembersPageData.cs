using System.Collections.Generic;
using NeptuneEvo.CustomEvents.Generated.Payloads;

namespace NeptuneEvo.Table;

public class MembersPageData
{
	public int Page { get; set; }

	public List<ClientTableMemberPayload>? List { get; set; }

	public bool EndList { get; set; }
}
