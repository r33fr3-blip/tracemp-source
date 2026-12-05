namespace NeptuneEvo.Core;

public readonly struct PropertyEconomyDebitSpec(string debitKey, string targetType, int targetId, long amount, bool requireFunds = true)
{
	public readonly string DebitKey = debitKey;

	public readonly string TargetType = targetType;

	public readonly int TargetId = targetId;

	public readonly long Amount = amount;

	public readonly bool RequireFunds = requireFunds;
}
