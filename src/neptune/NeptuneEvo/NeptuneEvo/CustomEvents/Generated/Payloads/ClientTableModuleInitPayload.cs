using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableModuleInitPayload
{
	public string query { get; set; }

	public long balance { get; set; }

	public List<object> rows { get; set; }
}
