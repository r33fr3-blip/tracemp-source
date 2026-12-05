using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class QueryRowsPayload
{
	[JsonProperty("query")]
	public string Query { get; set; } = "";

	[JsonProperty("rows")]
	public object? Rows { get; set; }
}
