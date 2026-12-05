using System;

namespace NeptuneEvo.Events;

internal class PlayerData
{
	public int CorrectHealth { get; set; }

	public bool IsGunGamePlayer { get; set; }

	public bool RespawnScheduled { get; set; }

	public Guid LifeReceipt { get; set; } = Guid.NewGuid();

	public PlayerData(int health, bool IsGGPlayer)
	{
		CorrectHealth = health;
		IsGunGamePlayer = IsGGPlayer;
		RespawnScheduled = false;
	}
}
