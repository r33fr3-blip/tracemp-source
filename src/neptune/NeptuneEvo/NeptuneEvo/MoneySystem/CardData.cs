namespace NeptuneEvo.MoneySystem;

public class CardData
{
	public CardType Type { get; set; }

	public long MonthlyFee { get; set; }

	public long TransferLimit { get; set; }

	public double CommissionPercent { get; set; }

	public long CommissionMax { get; set; }

	public double CashbackPercent { get; set; }

	public long CashbackPerOperationLimit { get; set; }

	public long CashbackMonthlyLimit { get; set; }

	public long AtmInLimit { get; set; }

	public long AtmOutLimit { get; set; }

	public long TransferDailyLimit { get; set; }

	public long ConnectionPrice { get; set; }

	public long DailyPayment { get; set; }
}
