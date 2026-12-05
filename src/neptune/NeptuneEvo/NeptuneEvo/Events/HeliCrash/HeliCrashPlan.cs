using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Events.HeliCrash;

internal sealed class HeliCrashPlan
{
	public string Key = "";

	public int Type;

	public int Location;

	public DateTime CrashAt;

	public DateTime EndsAt;

	public int Opened;

	public int Claimed;

	public bool Complete;

	public List<InventoryDomainService.WarehouseGrantLine>[] Loot = Array.Empty<List<InventoryDomainService.WarehouseGrantLine>>();
}
