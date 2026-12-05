namespace NeptuneEvo.MoneySystem;

public class DepositData
{
	public DepositType Type { get; set; }

	public long MinAmount { get; set; }

	public long MaxAmount { get; set; }

	public int MinHours { get; set; }

	public int MaxHours { get; set; }

	public double InterestRate { get; set; }

	public bool CanTopUp { get; set; }

	public bool CanEarlyClose { get; set; }
}
