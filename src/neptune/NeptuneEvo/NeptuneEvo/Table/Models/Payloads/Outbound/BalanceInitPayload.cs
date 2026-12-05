using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class BalanceInitPayload
{
	[JsonProperty("query")]
	public string Query { get; set; } = "";

	[JsonProperty("balance")]
	public long Balance { get; set; }

	[JsonProperty("rows")]
	public List<object>? Rows { get; set; }
}
