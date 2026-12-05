using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class ArrayPlayersPayload
{
	[JsonProperty("arrayPlayers")]
	public object? ArrayPlayers { get; set; }
}
