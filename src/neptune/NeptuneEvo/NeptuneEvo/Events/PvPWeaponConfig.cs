namespace NeptuneEvo.Events;

public readonly struct PvPWeaponConfig
{
	public int BaseDamage { get; }

	public float MaxRange { get; }

	public float HeadMultiplier { get; }

	public int ShotCount { get; }

	public float HeadCf { get; }

	public float Time { get; }

	public bool IsPet { get; }

	public bool IsMelee { get; }

	public PvPWeaponConfig(int baseDamage, float maxRange, float headMultiplier = 1.5f, int shotCount = 1, float headCf = 0f, bool isPet = false, bool isMelee = false, float time = 0f)
	{
		BaseDamage = baseDamage;
		MaxRange = maxRange;
		HeadMultiplier = headMultiplier;
		ShotCount = ((shotCount < 1) ? 1 : shotCount);
		HeadCf = ((headCf > 0f) ? headCf : headMultiplier);
		Time = ((time > 0f) ? time : 0f);
		IsPet = isPet;
		IsMelee = isMelee;
	}
}
