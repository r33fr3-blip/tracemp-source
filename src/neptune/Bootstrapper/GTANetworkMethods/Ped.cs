using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using RAGE;

namespace GTANetworkMethods;

public class Ped : Clean, IPed
{
	private const string warn = "WARNING: Server-side Ped API has not yet been implemented. Check out the Player-side API.";

	public GTANetworkAPI.Ped CreatePed(PedHash model, Vector3 pos, float heading, uint dimension = uint.MaxValue)
	{
		return CreatePed((uint)model, pos, heading, dimension);
	}

	public GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, uint dimension = uint.MaxValue)
	{
		return CreatePed(model, pos, heading, dynamic: false, invincible: false, frozen: false, controlLocked: true, dimension);
	}

	public GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, bool dynamic = false, bool invincible = false, bool frozen = false, bool controlLocked = true, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreatePed");
			return null;
		}
		ushort id = Rage.CreatePed(model, pos.X, pos.Y, pos.Z, heading, dynamic, invincible, frozen, controlLocked, dimension);
		return Entities.Peds.GetAt(id);
	}

	public void PlayPedAnimation(GTANetworkAPI.Ped ped, bool looped, string dictionary, string name)
	{
		Program.Output("WARNING: Server-side Ped API has not yet been implemented. Check out the Player-side API.");
	}

	public void PlayPedScenario(GTANetworkAPI.Ped ped, string scenario)
	{
		Program.Output("WARNING: Server-side Ped API has not yet been implemented. Check out the Player-side API.");
	}

	public void ClearPedTasks(GTANetworkAPI.Ped ped)
	{
		Program.Output("WARNING: Server-side Ped API has not yet been implemented. Check out the Player-side API.");
	}
}
