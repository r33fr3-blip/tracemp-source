using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations;

public sealed class FamilyWarehouseCargoController : Script
{
	[CustomEvent("server.familyWarehouse.cargoRefresh")]
	public void Refresh(ExtPlayer player)
	{
		FamilyWarehouseCargo.Open(player, unload: true, result: true);
	}

	[CustomEvent("server.familyWarehouse.cargoTransfer")]
	public void Transfer(ExtPlayer player, string truck, int slot, bool unload, int sqlId, int count)
	{
		FamilyWarehouseCargo.Request(player, truck, slot, unload, sqlId, count);
	}
}
