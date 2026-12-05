using NeptuneEvo.Character.Models;
using NeptuneEvo.Utils;
using Redage.SDK.Models;

namespace NeptuneEvo.Premium;

public static class PremiumConfig
{
	private static readonly PremiumBenefits[] TierBenefits = new PremiumBenefits[5]
	{
		new PremiumBenefits(),
		new PremiumBenefits
		{
			Tier = PremiumTier.Bronze,
			HourlyTc = 15,
			PayDayMultiplier = 1.25f,
			JobPayMultiplier = 1.25f,
			FiveHourTcBonus = 2000,
			EmsSpawnHp = 50,
			MaxCarsWithoutHouse = 2,
			TaxPrepayDays = 14,
			CasinoWheelCooldownHours = 6,
			PunishmentReduction = 0f,
			ExtraHouseSlots = 0,
			ExtraBusinessSlots = 0,
			DailyRegularCase = true,
			DailyCarCase = false
		},
		new PremiumBenefits
		{
			Tier = PremiumTier.Silver,
			HourlyTc = 25,
			PayDayMultiplier = 1.5f,
			JobPayMultiplier = 1.5f,
			FiveHourTcBonus = 3000,
			EmsSpawnHp = 60,
			MaxCarsWithoutHouse = 3,
			TaxPrepayDays = 20,
			CasinoWheelCooldownHours = 6,
			PunishmentReduction = 0.15f,
			ExtraHouseSlots = 0,
			ExtraBusinessSlots = 0,
			DailyRegularCase = true,
			DailyCarCase = false
		},
		new PremiumBenefits
		{
			Tier = PremiumTier.Gold,
			HourlyTc = 50,
			PayDayMultiplier = 1.75f,
			JobPayMultiplier = 1.75f,
			FiveHourTcBonus = 4000,
			EmsSpawnHp = 80,
			MaxCarsWithoutHouse = 3,
			TaxPrepayDays = 31,
			CasinoWheelCooldownHours = 6,
			PunishmentReduction = 0.25f,
			ExtraHouseSlots = 1,
			ExtraBusinessSlots = 1,
			DailyRegularCase = false,
			DailyCarCase = true
		},
		new PremiumBenefits
		{
			Tier = PremiumTier.Platinum,
			HourlyTc = 100,
			PayDayMultiplier = 2f,
			JobPayMultiplier = 2f,
			FiveHourTcBonus = 6000,
			EmsSpawnHp = 100,
			ChooseDeathSpawn = true,
			MaxCarsWithoutHouse = 3,
			TaxPrepayDays = 45,
			CasinoWheelCooldownHours = 4,
			PunishmentReduction = 0.5f,
			ExtraHouseSlots = 2,
			ExtraBusinessSlots = 2,
			DailyRegularCase = true,
			DailyCarCase = true
		}
	};

	public static PremiumSettings Settings => Main.PremiumSettings;

	public static PremiumBenefits GetBenefits(PremiumTier tier)
	{
		if (!Settings.Enabled)
		{
			return GetBaseBenefits();
		}
		if ((int)tier <= 0 || (int)tier >= TierBenefits.Length)
		{
			return GetBaseBenefits();
		}
		return CloneBenefits(TierBenefits[(uint)tier]);
	}

	public static PremiumBenefits GetBenefits(CharacterData? character)
	{
		if (!Settings.Enabled || character == null || !IsActive(character))
		{
			return GetBaseBenefits();
		}
		return GetBenefits((PremiumTier)character.PremiumTier);
	}

	public static PremiumBenefits GetBaseBenefits()
	{
		PremiumSettings settings = Settings;
		return new PremiumBenefits
		{
			Tier = PremiumTier.None,
			HourlyTc = 0,
			PayDayMultiplier = 1f,
			JobPayMultiplier = 1f,
			FiveHourTcBonus = settings.FiveHourTcBase,
			EmsSpawnHp = settings.BaseEmsSpawnHp,
			MaxCarsWithoutHouse = settings.BaseCarsWithoutHouse,
			TaxPrepayDays = settings.BaseTaxPrepayDays,
			CasinoWheelCooldownHours = 6,
			PunishmentReduction = 0f,
			ExtraHouseSlots = 0,
			ExtraBusinessSlots = 0,
			DailyRegularCase = false,
			DailyCarCase = false
		};
	}

	public static int MapLegacyVipLevel(int legacyVipLvl)
	{
		return legacyVipLvl switch
		{
			1 => 1, 
			2 => 2, 
			3 => 3, 
			4 => 4, 
			5 => 4, 
			_ => 0, 
		};
	}

	public static bool IsActive(CharacterData character)
	{
		if (character != null && character.PremiumTier > 0 && character.PremiumUntil.HasValue)
		{
			return character.PremiumUntil.Value > ServerTime.NowMsk;
		}
		return false;
	}

	private static PremiumBenefits CloneBenefits(PremiumBenefits source)
	{
		return new PremiumBenefits
		{
			Tier = source.Tier,
			HourlyTc = source.HourlyTc,
			PayDayMultiplier = source.PayDayMultiplier,
			JobPayMultiplier = source.JobPayMultiplier,
			FiveHourTcBonus = source.FiveHourTcBonus,
			EmsSpawnHp = source.EmsSpawnHp,
			ChooseDeathSpawn = source.ChooseDeathSpawn,
			MaxCarsWithoutHouse = source.MaxCarsWithoutHouse,
			TaxPrepayDays = source.TaxPrepayDays,
			CasinoWheelCooldownHours = source.CasinoWheelCooldownHours,
			PunishmentReduction = source.PunishmentReduction,
			ExtraHouseSlots = source.ExtraHouseSlots,
			ExtraBusinessSlots = source.ExtraBusinessSlots,
			DailyRegularCase = source.DailyRegularCase,
			DailyCarCase = source.DailyCarCase
		};
	}
}
