namespace NeptuneEvo.MoneySystem;

public readonly struct CashBankExchangeOutcome(bool ok, long cashBalanceAfter, long bankBalanceAfter, long commissionBankBalanceAfter = 0L)
{
	public readonly bool Ok = ok;

	public readonly long CashBalanceAfter = cashBalanceAfter;

	public readonly long BankBalanceAfter = bankBalanceAfter;

	public readonly long CommissionBankBalanceAfter = commissionBankBalanceAfter;

	public static CashBankExchangeOutcome Fail(long cashBalance = 0L, long bankBalance = 0L, long commissionBankBalance = 0L)
	{
		return new CashBankExchangeOutcome(ok: false, cashBalance, bankBalance, commissionBankBalance);
	}

	public static CashBankExchangeOutcome Success(long cashBalance, long bankBalance, long commissionBankBalance = 0L)
	{
		return new CashBankExchangeOutcome(ok: true, cashBalance, bankBalance, commissionBankBalance);
	}
}
