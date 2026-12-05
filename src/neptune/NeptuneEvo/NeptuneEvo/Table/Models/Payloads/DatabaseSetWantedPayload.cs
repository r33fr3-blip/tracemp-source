namespace NeptuneEvo.Table.Models.Payloads;

public sealed class DatabaseSetWantedPayload
{
	public string? Uid { get; set; }

	public int Level { get; set; } = 1;

	public string? Reason { get; set; }

	public string? Query { get; set; }
}
