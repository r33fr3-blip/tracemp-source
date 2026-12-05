using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IPed
{
	GTANetworkAPI.Ped CreatePed(PedHash model, Vector3 pos, float heading, uint dimension = uint.MaxValue);

	GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, uint dimension = uint.MaxValue);

	GTANetworkAPI.Ped CreatePed(uint model, Vector3 pos, float heading, bool dynamic = false, bool invincible = false, bool frozen = false, bool controlLocked = true, uint dimension = uint.MaxValue);

	void PlayPedAnimation(GTANetworkAPI.Ped ped, bool looped, string dictionary, string name);

	void PlayPedScenario(GTANetworkAPI.Ped ped, string scenario);

	void ClearPedTasks(GTANetworkAPI.Ped ped);
}
