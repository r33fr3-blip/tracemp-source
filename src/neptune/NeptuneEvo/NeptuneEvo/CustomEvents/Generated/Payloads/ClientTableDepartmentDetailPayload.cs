using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableDepartmentDetailPayload
{
	public int id { get; set; }

	public string name { get; set; }

	public string tag { get; set; }

	public object date { get; set; }

	public int playerCount { get; set; }

	public Dictionary<int, ClientTableDepartmentRankPayload> ranks { get; set; }

	public bool isSettings { get; set; }

	public int myRank { get; set; }
}
