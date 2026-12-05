using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableDepartmentRankPayload
{
	public int playerCount { get; set; }

	public string name { get; set; }

	public List<int> access { get; set; }

	public List<int> @lock { get; set; }
}
