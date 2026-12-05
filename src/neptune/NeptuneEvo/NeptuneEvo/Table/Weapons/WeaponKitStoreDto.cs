using System.Collections.Generic;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Table.Weapons;

internal class WeaponKitStoreDto
{
	public int NextKitId { get; set; } = 1;

	public List<WeaponKitData> Kits { get; set; } = new List<WeaponKitData>();
}
