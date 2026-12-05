namespace NeptuneEvo.Events;

public sealed class PvPDamageJsonWeapon
{
	public string? Name { get; set; }

	public int Hash { get; set; }

	public int Damage { get; set; }

	public float Range { get; set; }

	public float HeadMultiplier { get; set; } = 1.5f;

	public int ShotCount { get; set; } = 1;

	public float HeadCf { get; set; } = 1.5f;

	public float Time { get; set; }

	public string? Category { get; set; }

	public bool IsMelee { get; set; }

	public bool IsPet { get; set; }

	public bool IsProjectile { get; set; }

	public bool IsStungun { get; set; }

	public bool IsSniper { get; set; }
}
