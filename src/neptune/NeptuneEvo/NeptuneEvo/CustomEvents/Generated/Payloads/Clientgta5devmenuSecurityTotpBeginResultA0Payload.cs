using Newtonsoft.Json;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

[JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
public sealed class Clientgta5devmenuSecurityTotpBeginResultA0Payload
{
	public object ok { get; set; }

	public object err { get; set; }

	public object wait { get; set; }

	public object uri { get; set; }

	public object secret { get; set; }
}
