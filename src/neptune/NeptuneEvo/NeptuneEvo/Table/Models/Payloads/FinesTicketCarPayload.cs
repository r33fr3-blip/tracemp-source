namespace NeptuneEvo.Table.Models.Payloads;

public sealed class FinesTicketCarPayload
{
	public string? Number { get; set; }

	public string? Plate { get; set; }

	public string? Reason { get; set; }

	public int Sum { get; set; }

	public string? Query { get; set; }
}
