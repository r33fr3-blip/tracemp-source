namespace NeptuneEvo.Table.Models.Payloads;

public sealed class GovSupplyRequestRejectPayload
{
	public int RequestId { get; set; }

	public string? Reason { get; set; }
}
