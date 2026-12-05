using System;
using System.Collections.Generic;
using NeptuneEvo.DeathScreens;

namespace NeptuneEvo.Players.Models;

public class DeathData
{
	public bool IsReviving { get; set; }

	public bool IsDying { get; set; }

	public bool InDeath { get; set; }

	public bool HospitalChoiceMade { get; set; }

	public string? LastDeath { get; set; }

	public bool TclBanIssued { get; set; }

	public int NokHp { get; set; } = 100;

	public DateTime NokReadyAt { get; set; } = DateTime.MinValue;

	public int RevivingTargetValue { get; set; } = -1;

	public int RevivingTargetEpoch { get; set; }

	public int RevivingMedicValue { get; set; } = -1;

	public int RevivingMedicGeneration { get; set; }

	public DateTime DeathTimerEndsAt { get; set; } = DateTime.MinValue;

	public int HospitalTimerRevision { get; set; }

	public bool HospitalTransitionStarted { get; set; }

	public bool SelfReanimPending { get; set; }

	public int SelfReanimRevision { get; set; }

	public int RevivingRevision { get; set; }

	public string ReviveProgressToken { get; set; } = "";

	public bool TimerExtended { get; set; }

	public long DeathStartedAt { get; set; }

	public string RespawnId { get; set; } = "hospital";

	public string KillerCard { get; set; } = "";

	public List<DeathDamageEntry> RecentDamage { get; } = new List<DeathDamageEntry>();

	public int DeathEpoch { get; set; }

	public int ReviveEpoch { get; set; }
}
