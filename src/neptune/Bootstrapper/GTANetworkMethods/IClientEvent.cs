using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IClientEvent
{
	void TriggerClientEvent(GTANetworkAPI.Player player, string eventName, params object[] args);

	void TriggerClientEventForAll(string eventName, params object[] args);

	void TriggerClientEventInDimension(uint dimension, string eventName, params object[] args);

	void TriggerClientEventInRange(Vector3 pos, float range, string eventName, params object[] args);

	void TriggerClientEventToPlayers(GTANetworkAPI.Player[] players, string eventName, params object[] args);

	void Register(MethodInfo method, string eventName, object classInstance);

	void Unregister(string eventName);
}
