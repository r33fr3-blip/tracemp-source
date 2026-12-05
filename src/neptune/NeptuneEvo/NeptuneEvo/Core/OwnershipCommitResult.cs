namespace NeptuneEvo.Core;

internal readonly struct OwnershipCommitResult
{
	public readonly OwnershipCommitReason Reason;

	public readonly int LiveOwner;

	public readonly int ExpectedOwner;

	public readonly bool AlreadyApplied;

	public bool Ok => Reason == OwnershipCommitReason.Ok;

	public OwnershipCommitResult(OwnershipCommitReason reason, int expectedOwner = 0, int liveOwner = 0, bool alreadyApplied = false)
	{
		Reason = reason;
		ExpectedOwner = expectedOwner;
		LiveOwner = liveOwner;
		AlreadyApplied = alreadyApplied;
	}

	public static OwnershipCommitResult Success(bool alreadyApplied = false)
	{
		return new OwnershipCommitResult(OwnershipCommitReason.Ok, 0, 0, alreadyApplied);
	}

	public static OwnershipCommitResult Deny(OwnershipCommitReason reason, int expectedOwner = 0, int liveOwner = 0)
	{
		return new OwnershipCommitResult(reason, expectedOwner, liveOwner);
	}
}
