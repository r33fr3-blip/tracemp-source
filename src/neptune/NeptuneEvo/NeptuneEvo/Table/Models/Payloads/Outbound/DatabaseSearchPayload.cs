using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class DatabaseSearchPayload
{
	[JsonProperty("tab")]
	public string? Tab { get; set; }

	[JsonProperty("profile")]
	public object? Profile { get; set; }

	[JsonProperty("rows")]
	public object? Rows { get; set; }
}
