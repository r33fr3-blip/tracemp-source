namespace NeptuneEvo.Core;

public readonly struct PropertyEconomyCreditSpec(string creditKey, string targetType, int targetId, long amount, string reason, bool requireFunds = false)
{
	public readonly string CreditKey = creditKey;

	public readonly string TargetType = targetType;

	public readonly int TargetId = targetId;

	public readonly long Amount = amount;

	public readonly string Reason = reason;

	public readonly bool RequireFunds = requireFunds;
}
