namespace NeptuneEvo.Table.Models.Payloads;

public sealed class GovAdvertisementPayload
{
	public int Id { get; set; }

	public bool? Enabled { get; set; }

	public string? Reason { get; set; }

	public string? Text { get; set; }
}
