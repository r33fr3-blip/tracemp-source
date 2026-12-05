using System;

namespace NeptuneEvo.MoneySystem;

public class Deposit
{
	public int ID { get; set; }

	public int UUID { get; set; }

	public DepositType Type { get; set; }

	public long Amount { get; set; }

	public int Hours { get; set; }

	public DateTime StartTime { get; set; }

	public DateTime EndTime { get; set; }

	public double InterestRate { get; set; }

	public bool CanTopUp { get; set; }

	public bool CanEarlyClose { get; set; }

	public long TopUpAmount { get; set; }

	public bool IsClosed { get; set; }
}
