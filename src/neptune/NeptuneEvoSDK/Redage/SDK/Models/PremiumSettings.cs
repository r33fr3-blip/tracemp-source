namespace Redage.SDK.Models;

public class PremiumSettings
{
	public bool Enabled { get; set; } = true;

	public int HourlyTcTickMinutes { get; set; } = 60;

	public int DailyActiveMinutesForCase { get; set; } = 300;

	public int FiveHourProgressMinutes { get; set; } = 300;

	public int FiveHourTcBase { get; set; } = 2000;

	public int FiveHourBpExpBase { get; set; } = 500;

	public int CasinoWheelBaseHours { get; set; } = 24;

	public int BaseCarsWithoutHouse { get; set; } = 1;

	public int BaseHouseSlots { get; set; } = 1;

	public int BaseBusinessSlots { get; set; } = 1;

	public int BaseEmsSpawnHp { get; set; } = 20;

	public int BaseTaxPrepayDays { get; set; } = 7;
}
