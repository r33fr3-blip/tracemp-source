using Newtonsoft.Json;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

[JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
public sealed class ClienthouseinfoOpenA0Payload
{
	public object id { get; set; }

	public object type { get; set; }

	public object cars { get; set; }

	public object tax { get; set; }

	public object price { get; set; }

	public object owner { get; set; }

	public object door { get; set; }
}
