using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableLogsEnvelopePayload
{
	public string text { get; set; }

	public int pageId { get; set; }

	public List<ClientTableLogPayload> rows { get; set; }
}
