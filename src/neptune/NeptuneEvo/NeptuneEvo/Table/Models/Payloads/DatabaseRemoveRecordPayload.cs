namespace NeptuneEvo.Table.Models.Payloads;

public sealed class DatabaseRemoveRecordPayload
{
	public string? Uid { get; set; }

	public string? RecordId { get; set; }

	public string Tab { get; set; } = "record";
}
