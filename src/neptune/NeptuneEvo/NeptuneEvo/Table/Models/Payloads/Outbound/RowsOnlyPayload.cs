using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class RowsOnlyPayload
{
	[JsonProperty("rows")]
	public object? Rows { get; set; }
}
