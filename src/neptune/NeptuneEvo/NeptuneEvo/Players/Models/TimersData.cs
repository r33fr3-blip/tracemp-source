using Redage.SDK;

namespace NeptuneEvo.Players.Models;

public class TimersData
{
	public string? DeathTimer { get; set; }

	public string? SelfReanimTimer { get; set; }

	public string? HealingStimulatorTimer { get; set; }

	public string? RecoveryCapsulesTimer { get; set; }

	public string? StylingTimer { get; set; }

	public string? IdentityCreamTimer { get; set; }

	public string? ArrestTimer { get; set; }

	public string? AbonimentTimer { get; set; }

	public string? MuteTimer { get; set; }

	public string? GunBanTimer { get; set; }

	public string? TeoriaTimer { get; set; }

	public string? SpankResistTimer { get; set; }

	public string? AlkoResistTimer { get; set; }

	public string? LoadMatsTimer { get; set; }

	public string? HealTimer { get; set; }

	public string? SchoolTimer { get; set; }

	public string? WorkExitTimer { get; set; }

	public string? BusTimer { get; set; }

	public string? TestDriveTimer { get; set; }

	public string? AutoDCTimer { get; set; }

	public string? CheckInVeh { get; set; }

	public string? DiceAnimation { get; set; }

	public string? CocaineTimer { get; set; }

	public string? DamageResistTimer { get; set; }

	public string? DrugAddictionAttackTimer { get; set; }

	public string? DrugWithdrawalTimer { get; set; }

	public string? TimedUseAnimTimer { get; set; }

	private static string? StopOne(string? id)
	{
		if (id == null)
		{
			return null;
		}
		Timers.Stop(id);
		return null;
	}

	public void StopAll()
	{
		DeathTimer = StopOne(DeathTimer);
		SelfReanimTimer = StopOne(SelfReanimTimer);
		HealingStimulatorTimer = StopOne(HealingStimulatorTimer);
		RecoveryCapsulesTimer = StopOne(RecoveryCapsulesTimer);
		StylingTimer = StopOne(StylingTimer);
		IdentityCreamTimer = StopOne(IdentityCreamTimer);
		ArrestTimer = StopOne(ArrestTimer);
		AbonimentTimer = StopOne(AbonimentTimer);
		MuteTimer = StopOne(MuteTimer);
		GunBanTimer = StopOne(GunBanTimer);
		TeoriaTimer = StopOne(TeoriaTimer);
		SpankResistTimer = StopOne(SpankResistTimer);
		AlkoResistTimer = StopOne(AlkoResistTimer);
		LoadMatsTimer = StopOne(LoadMatsTimer);
		HealTimer = StopOne(HealTimer);
		SchoolTimer = StopOne(SchoolTimer);
		WorkExitTimer = StopOne(WorkExitTimer);
		BusTimer = StopOne(BusTimer);
		TestDriveTimer = StopOne(TestDriveTimer);
		AutoDCTimer = StopOne(AutoDCTimer);
		CheckInVeh = StopOne(CheckInVeh);
		DiceAnimation = StopOne(DiceAnimation);
		CocaineTimer = StopOne(CocaineTimer);
		DamageResistTimer = StopOne(DamageResistTimer);
		DrugAddictionAttackTimer = StopOne(DrugAddictionAttackTimer);
		DrugWithdrawalTimer = StopOne(DrugWithdrawalTimer);
		TimedUseAnimTimer = StopOne(TimedUseAnimTimer);
	}
}
