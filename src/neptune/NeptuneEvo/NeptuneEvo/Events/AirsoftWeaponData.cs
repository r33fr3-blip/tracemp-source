using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Events;

public class AirsoftWeaponData
{
	public ItemId weapon { get; set; }

	public int ammo { get; set; }

	public AirsoftWeaponData(ItemId Weapon, int Ammo)
	{
		weapon = Weapon;
		ammo = Ammo;
	}
}
