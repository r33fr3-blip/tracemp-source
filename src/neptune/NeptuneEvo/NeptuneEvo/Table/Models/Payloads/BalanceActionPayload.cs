namespace NeptuneEvo.Table.Models.Payloads;

public sealed class BalanceActionPayload
{
	public string? Type { get; set; }

	public long Amount { get; set; }

	public string? Comment { get; set; }
}
