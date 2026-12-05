namespace NeptuneEvo.MoneySystem;

public readonly struct BankPeerTransferOutcome(bool ok, long fromBalanceAfter, long toBalanceAfter)
{
	public readonly bool Ok = ok;

	public readonly long FromBalanceAfter = fromBalanceAfter;

	public readonly long ToBalanceAfter = toBalanceAfter;

	public static BankPeerTransferOutcome Fail(long fromBalance = 0L, long toBalance = 0L)
	{
		return new BankPeerTransferOutcome(ok: false, fromBalance, toBalance);
	}

	public static BankPeerTransferOutcome Success(long fromBalance, long toBalance)
	{
		return new BankPeerTransferOutcome(ok: true, fromBalance, toBalance);
	}
}
