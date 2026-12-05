namespace NeptuneEvo.Table.Models.Payloads;

public sealed class GovSupplyRequestCreatePayload
{
	public int RequestId { get; set; }

	public int MaterialAmount { get; set; }

	public string? MaterialType { get; set; }

	public string? ScheduledAt { get; set; }
}
