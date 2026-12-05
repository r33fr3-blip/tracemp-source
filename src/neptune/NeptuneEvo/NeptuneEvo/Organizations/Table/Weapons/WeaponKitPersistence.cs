using System.Collections.Generic;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Weapons;

namespace NeptuneEvo.Organizations.Table.Weapons;

public static class WeaponKitPersistence
{
	public static bool TryLoadOrganization(int orgId, out List<WeaponKitData> kits)
	{
		return NeptuneEvo.Table.Weapons.WeaponKitPersistence.TryLoad(TableSideKind.Organization, orgId, out kits);
	}

	public static void SaveOrganization(int orgId, List<WeaponKitData> kits, int nextKitId)
	{
		NeptuneEvo.Table.Weapons.WeaponKitPersistence.Save(TableSideKind.Organization, orgId, kits, nextKitId);
	}
}
