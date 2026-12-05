namespace NeptuneEvo.MoneySystem;

public readonly struct BankMoneyOutcome(bool ok, long balanceAfter)
{
	public readonly bool Ok = ok;

	public readonly long BalanceAfter = balanceAfter;

	public static BankMoneyOutcome Fail(long balanceAfter = 0L)
	{
		return new BankMoneyOutcome(ok: false, balanceAfter);
	}

	public static BankMoneyOutcome Success(long balanceAfter)
	{
		return new BankMoneyOutcome(ok: true, balanceAfter);
	}
}
