using Bootstrapper;
using RAGE;

namespace GTANetworkAPI;

public class Ped : Entity
{
	public Player Controller
	{
		get
		{
			return Entities.Players.GetAt(Rage.GetPedController(Id));
		}
		set
		{
			Rage.SetPedController(Id, (value != null) ? value.Id : ushort.MaxValue);
		}
	}

	public Ped(NetHandle handle)
		: base(handle)
	{
	}
}
