namespace NeptuneEvo.Core;

public readonly struct EconomyMoneyDebitOutcome(bool ok, long balanceAfter)
{
	public readonly bool Ok = ok;

	public readonly long BalanceAfter = balanceAfter;

	public static EconomyMoneyDebitOutcome Success(long balanceAfter)
	{
		return new EconomyMoneyDebitOutcome(ok: true, balanceAfter);
	}

	public static EconomyMoneyDebitOutcome Fail(long balanceAfter = 0L)
	{
		return new EconomyMoneyDebitOutcome(ok: false, balanceAfter);
	}
}
