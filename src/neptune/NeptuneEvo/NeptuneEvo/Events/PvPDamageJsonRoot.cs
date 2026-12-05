using System.Collections.Generic;

namespace NeptuneEvo.Events;

public sealed class PvPDamageJsonRoot
{
	public int Version { get; set; }

	public PvPDamageDistanceConfig? Distance { get; set; }

	public PvPDamageBoneMultipliers? BoneMultipliers { get; set; }

	public Dictionary<string, List<int>>? BoneGroups { get; set; }
}
