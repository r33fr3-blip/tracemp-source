using GTANetworkAPI;

namespace GTANetworkMethods;

public class Pickup : Clean, IPickup
{
	public GTANetworkAPI.Pickup CreatePickup(PickupHash pickupHash, Vector3 pos, Vector3 rot, int amount, uint respawnTime, uint dimension = uint.MaxValue)
	{
		API.NotImplementedFunc("CreatePickup");
		return null;
	}

	public GTANetworkAPI.Pickup CreatePickup(int model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue)
	{
		API.NotImplementedFunc("CreatePickup");
		return null;
	}

	public GTANetworkAPI.Pickup CreatePickup(uint model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue)
	{
		API.NotImplementedFunc("CreatePickup");
		return null;
	}

	public void RespawnPickup(NetHandle pickup)
	{
		API.NotImplementedFunc("RespawnPickup");
	}

	public int GetPickupAmount(NetHandle pickup)
	{
		API.NotImplementedFunc("GetPickupAmount");
		return 0;
	}

	public uint GetPickupCustomModel(NetHandle pickup)
	{
		API.NotImplementedFunc("GetPickupCustomModel");
		return 0u;
	}

	public bool GetPickupPickedUp(NetHandle pickup)
	{
		API.NotImplementedFunc("GetPickupPickedUp");
		return false;
	}
}
