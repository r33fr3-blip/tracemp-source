using System;

namespace NeptuneEvo.DeathScreens;

public sealed class DeathDamageEntry
{
	public string Name { get; set; } = "";

	public int StaticId { get; set; }

	public string Weapon { get; set; } = "";

	public int Damage { get; set; }

	public int WeaponSqlId { get; set; }

	public int WeaponId { get; set; }

	public DateTime At { get; set; }
}
