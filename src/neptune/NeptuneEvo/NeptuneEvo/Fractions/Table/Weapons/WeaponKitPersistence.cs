using System.Collections.Generic;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Weapons;

namespace NeptuneEvo.Fractions.Table.Weapons;

public static class WeaponKitPersistence
{
	public static bool TryLoadFraction(int fracId, out List<WeaponKitData> kits)
	{
		return NeptuneEvo.Table.Weapons.WeaponKitPersistence.TryLoad(TableSideKind.Fraction, fracId, out kits);
	}

	public static void SaveFraction(int fracId, List<WeaponKitData> kits, int nextKitId)
	{
		NeptuneEvo.Table.Weapons.WeaponKitPersistence.Save(TableSideKind.Fraction, fracId, kits, nextKitId);
	}
}
