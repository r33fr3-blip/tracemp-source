using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableTaskPayload
{
	public string name { get; set; }

	public string desc { get; set; }

	public int count { get; set; }

	public int maxCount { get; set; }

	public bool success { get; set; }

	public int exp { get; set; }

	public List<ClientTableAwardPayload> awards { get; set; }

	public int time { get; set; }
}
