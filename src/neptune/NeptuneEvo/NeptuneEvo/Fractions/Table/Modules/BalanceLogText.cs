namespace NeptuneEvo.Fractions.Table.Modules;

public static class BalanceLogText
{
	public static string ToCode(BalanceLogKind kind)
	{
		return kind switch
		{
			BalanceLogKind.StockIn => "STOCK_IN", 
			BalanceLogKind.StockOut => "STOCK_OUT", 
			BalanceLogKind.TreasuryIn => "TREASURY_IN", 
			BalanceLogKind.TreasuryOut => "TREASURY_OUT", 
			BalanceLogKind.BonusIssue => "BONUS_ISSUE", 
			BalanceLogKind.BonusMass => "BONUS_MASS", 
			_ => kind.ToString().ToUpperInvariant(), 
		};
	}

	public static bool TryFromCode(string code, out BalanceLogKind kind)
	{
		switch (code)
		{
		case "REPLENISH":
			kind = BalanceLogKind.Replenish;
			return true;
		case "WITHDRAW":
			kind = BalanceLogKind.Withdraw;
			return true;
		case "TRANSFER":
			kind = BalanceLogKind.Transfer;
			return true;
		case "STOCK_IN":
			kind = BalanceLogKind.StockIn;
			return true;
		case "STOCK_OUT":
			kind = BalanceLogKind.StockOut;
			return true;
		case "TREASURY_IN":
			kind = BalanceLogKind.TreasuryIn;
			return true;
		case "TREASURY_OUT":
			kind = BalanceLogKind.TreasuryOut;
			return true;
		case "BONUS_ISSUE":
			kind = BalanceLogKind.BonusIssue;
			return true;
		case "BONUS_MASS":
			kind = BalanceLogKind.BonusMass;
			return true;
		case "BONUS":
			kind = BalanceLogKind.Bonus;
			return true;
		case "SALARY":
			kind = BalanceLogKind.Salary;
			return true;
		default:
			kind = BalanceLogKind.Replenish;
			return false;
		}
	}

	public static bool IsBalanceHistory(BalanceLogKind kind)
	{
		return kind != BalanceLogKind.Bonus;
	}

	public static bool IsBonusHistory(BalanceLogKind kind)
	{
		if (kind != BalanceLogKind.Bonus)
		{
			return kind == BalanceLogKind.BonusMass;
		}
		return true;
	}

	public static bool IsStockMoney(BalanceLogKind kind)
	{
		if ((uint)(kind - 3) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static string? UiType(BalanceLogKind kind)
	{
		switch (kind)
		{
		case BalanceLogKind.Replenish:
		case BalanceLogKind.StockIn:
		case BalanceLogKind.TreasuryIn:
			return "Пополнение казны";
		case BalanceLogKind.Withdraw:
		case BalanceLogKind.StockOut:
		case BalanceLogKind.TreasuryOut:
			return "Снятие средств";
		case BalanceLogKind.Transfer:
			return "Перевод";
		case BalanceLogKind.BonusIssue:
		case BalanceLogKind.BonusMass:
		case BalanceLogKind.Bonus:
			return "Выплата премии";
		case BalanceLogKind.Salary:
			return "Выплата зарплаты";
		default:
			return null;
		}
	}

	public static bool IsWithdrawKind(BalanceLogKind kind)
	{
		if (kind == BalanceLogKind.Withdraw || kind == BalanceLogKind.StockOut || kind == BalanceLogKind.TreasuryOut)
		{
			return true;
		}
		return false;
	}
}
