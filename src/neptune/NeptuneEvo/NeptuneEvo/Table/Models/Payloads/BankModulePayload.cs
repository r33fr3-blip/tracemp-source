namespace NeptuneEvo.Table.Models.Payloads;

public sealed class BankModulePayload
{
	public string? Operation { get; set; }

	public long Sum { get; set; }

	public string? Target { get; set; }

	public int CardType { get; set; }
}
