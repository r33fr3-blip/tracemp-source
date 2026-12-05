namespace NeptuneEvo.Premium;

public class PremiumBenefits
{
	public PremiumTier Tier { get; set; }

	public int HourlyTc { get; set; }

	public float PayDayMultiplier { get; set; } = 1f;

	public float JobPayMultiplier { get; set; } = 1f;

	public int FiveHourTcBonus { get; set; }

	public int EmsSpawnHp { get; set; }

	public bool ChooseDeathSpawn { get; set; }

	public int MaxCarsWithoutHouse { get; set; }

	public int TaxPrepayDays { get; set; }

	public int CasinoWheelCooldownHours { get; set; }

	public float PunishmentReduction { get; set; }

	public int ExtraHouseSlots { get; set; }

	public int ExtraBusinessSlots { get; set; }

	public bool DailyRegularCase { get; set; }

	public bool DailyCarCase { get; set; }
}
