using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IClientEventThreadSafe
{
	void TriggerClientEvent(NetHandle player, string eventName, params object[] args);

	void TriggerClientEventForAll(string eventName, params object[] args);

	void TriggerClientEventToPlayers(NetHandle[] players, string eventName, params object[] args);
}
