namespace NeptuneEvo.Core;

public sealed class EconomyPayoutIntentRow
{
	public ulong Id;

	public string IntentKey = "";

	public string Domain = "";

	public string OperationType = "";

	public string TargetType = "";

	public int TargetId;

	public long Amount;

	public string Currency = "";

	public string PayloadHash = "";

	public string? PayloadJson;

	public string Status = "";
}
