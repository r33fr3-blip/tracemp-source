using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Weapons;

namespace NeptuneEvo.Fractions.Table.Weapons;

public class Repository
{
	public static void WeaponsLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Weapons.Repository.WeaponsLoad(player, TableSideKind.Fraction);
	}

	public static void WeaponKitLoad(ExtPlayer player, int kitId)
	{
		NeptuneEvo.Table.Weapons.Repository.WeaponKitLoad(player, TableSideKind.Fraction, kitId);
	}

	public static void UpdateKitName(ExtPlayer player, int kitId, string name)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitName(player, TableSideKind.Fraction, kitId, name);
	}

	public static void UpdateKitAccess(ExtPlayer player, int kitId, string json)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitAccess(player, TableSideKind.Fraction, kitId, json);
	}

	public static void UpdateKitWeapons(ExtPlayer player, int kitId, string json)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitWeapons(player, TableSideKind.Fraction, kitId, json);
	}

	public static void CreateWeaponKit(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Weapons.Repository.CreateWeaponKit(player, TableSideKind.Fraction, name);
	}
}
