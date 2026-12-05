namespace NeptuneEvo.Table.Models.Payloads;

public sealed class FinancingGivePayload
{
	public string? Uid { get; set; }

	public long Sum { get; set; }

	public string? Comment { get; set; }

	public int FracId { get; set; }
}
