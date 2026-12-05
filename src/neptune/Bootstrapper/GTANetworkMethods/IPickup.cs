using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IPickup
{
	GTANetworkAPI.Pickup CreatePickup(int model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue);

	GTANetworkAPI.Pickup CreatePickup(PickupHash pickupHash, Vector3 pos, Vector3 rot, int amount, uint respawnTime, uint dimension = uint.MaxValue);

	GTANetworkAPI.Pickup CreatePickup(uint model, Vector3 pos, Vector3 rot, bool vehicle, uint respawnTime, uint dimension = uint.MaxValue);

	int GetPickupAmount(NetHandle pickup);

	uint GetPickupCustomModel(NetHandle pickup);

	bool GetPickupPickedUp(NetHandle pickup);

	void RespawnPickup(NetHandle pickup);
}
