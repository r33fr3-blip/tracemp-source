namespace GTANetworkAPI;

public class Pickup : Entity
{
	public int Amount => NAPI.Pickup.GetPickupAmount(this);

	public uint CustomModel => NAPI.Pickup.GetPickupCustomModel(this);

	public bool PickedUp => NAPI.Pickup.GetPickupPickedUp(this);

	public Pickup(NetHandle handle)
		: base(handle)
	{
	}

	public void Respawn()
	{
		NAPI.Pickup.RespawnPickup(this);
	}
}
