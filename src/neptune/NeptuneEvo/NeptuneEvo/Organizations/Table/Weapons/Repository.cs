using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Weapons;

namespace NeptuneEvo.Organizations.Table.Weapons;

public class Repository
{
	public static void WeaponsLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Weapons.Repository.WeaponsLoad(player, TableSideKind.Organization);
	}

	public static void WeaponKitLoad(ExtPlayer player, int kitId)
	{
		NeptuneEvo.Table.Weapons.Repository.WeaponKitLoad(player, TableSideKind.Organization, kitId);
	}

	public static void UpdateKitName(ExtPlayer player, int kitId, string name)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitName(player, TableSideKind.Organization, kitId, name);
	}

	public static void UpdateKitAccess(ExtPlayer player, int kitId, string json)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitAccess(player, TableSideKind.Organization, kitId, json);
	}

	public static void UpdateKitWeapons(ExtPlayer player, int kitId, string json)
	{
		NeptuneEvo.Table.Weapons.Repository.UpdateKitWeapons(player, TableSideKind.Organization, kitId, json);
	}

	public static void CreateWeaponKit(ExtPlayer player, string name)
	{
		NeptuneEvo.Table.Weapons.Repository.CreateWeaponKit(player, TableSideKind.Organization, name);
	}
}
