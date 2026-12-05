using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models.Payloads.Outbound;

public sealed class BalanceRowPayload
{
	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("uid")]
	public string? Uid { get; set; }

	[JsonProperty("rank")]
	public string? Rank { get; set; }

	[JsonProperty("type")]
	public string? Type { get; set; }

	[JsonProperty("comment")]
	public string? Comment { get; set; }

	[JsonProperty("sum")]
	public long Sum { get; set; }

	[JsonProperty("date")]
	public string? Date { get; set; }
}
