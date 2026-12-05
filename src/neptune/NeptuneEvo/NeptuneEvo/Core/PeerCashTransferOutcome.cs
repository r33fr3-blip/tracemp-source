namespace NeptuneEvo.Core;

public readonly struct PeerCashTransferOutcome(bool ok, long fromBalanceAfter, long toBalanceAfter)
{
	public readonly bool Ok = ok;

	public readonly long FromBalanceAfter = fromBalanceAfter;

	public readonly long ToBalanceAfter = toBalanceAfter;

	public static PeerCashTransferOutcome Fail(long fromBalance = 0L, long toBalance = 0L)
	{
		return new PeerCashTransferOutcome(ok: false, fromBalance, toBalance);
	}

	public static PeerCashTransferOutcome Success(long fromBalance, long toBalance)
	{
		return new PeerCashTransferOutcome(ok: true, fromBalance, toBalance);
	}
}
