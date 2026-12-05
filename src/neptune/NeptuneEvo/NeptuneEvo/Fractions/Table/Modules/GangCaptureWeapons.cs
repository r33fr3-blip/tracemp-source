using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Events;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GangCaptureWeapons
{
	public const int Count = 9;

	private static readonly AirsoftWeaponData[] CaptureWeapons = new AirsoftWeaponData[9]
	{
		new AirsoftWeaponData(ItemId.Revolver, 500),
		new AirsoftWeaponData(ItemId.MiniSMG, 500),
		new AirsoftWeaponData(ItemId.DoubleBarrelShotgun, 500),
		new AirsoftWeaponData(ItemId.HeavyShotgun, 500),
		new AirsoftWeaponData(ItemId.SpecialCarbineMk2, 500),
		new AirsoftWeaponData(ItemId.SpecialCarbine, 500),
		new AirsoftWeaponData(ItemId.HeavyRifle, 500),
		new AirsoftWeaponData(ItemId.SniperRifle, 500),
		new AirsoftWeaponData(ItemId.Musket, 500)
	};

	private static readonly AirsoftWeaponData[] GunGameWeapons = new AirsoftWeaponData[17]
	{
		new AirsoftWeaponData(ItemId.Pistol, 500),
		new AirsoftWeaponData(ItemId.CombatPistol, 500),
		new AirsoftWeaponData(ItemId.Pistol50, 500),
		new AirsoftWeaponData(ItemId.MarksmanPistol, 500),
		new AirsoftWeaponData(ItemId.RevolverMk2, 500),
		new AirsoftWeaponData(ItemId.MachinePistol, 500),
		new AirsoftWeaponData(ItemId.MiniSMG, 500),
		new AirsoftWeaponData(ItemId.Gusenberg, 500),
		new AirsoftWeaponData(ItemId.DoubleBarrelShotgun, 500),
		new AirsoftWeaponData(ItemId.HeavyShotgun, 500),
		new AirsoftWeaponData(ItemId.CompactRifle, 500),
		new AirsoftWeaponData(ItemId.AssaultRifle, 500),
		new AirsoftWeaponData(ItemId.SpecialCarbineMk2, 500),
		new AirsoftWeaponData(ItemId.MilitaryRifle, 500),
		new AirsoftWeaponData(ItemId.SniperRifle, 500),
		new AirsoftWeaponData(ItemId.MarksmanRifleMk2, 500),
		new AirsoftWeaponData(ItemId.Musket, 500)
	};

	public static AirsoftWeaponData[] GetGunGameWeapons()
	{
		return GunGameWeapons;
	}

	public static int ClampIndex(int index)
	{
		if (index >= 0)
		{
			if (index < 9)
			{
				return index;
			}
			return 8;
		}
		return 0;
	}

	public static bool TryGetWeaponData(int index, out AirsoftWeaponData weaponData)
	{
		index = ClampIndex(index);
		weaponData = CaptureWeapons[index];
		return weaponData != null;
	}

	public static string GetDisplayName(int index)
	{
		if (!TryGetWeaponData(index, out AirsoftWeaponData weaponData))
		{
			return index.ToString();
		}
		if (weaponData.weapon == ItemId.Revolver)
		{
			return "Heavy Revolver";
		}
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(weaponData.weapon, out ItemsInfo value) && !string.IsNullOrEmpty(value.Name))
		{
			return value.Name;
		}
		return weaponData.weapon.ToString();
	}

	public static string[] GetDisplayNames()
	{
		string[] array = new string[9];
		for (int i = 0; i < 9; i++)
		{
			array[i] = GetDisplayName(i);
		}
		return array;
	}
}
