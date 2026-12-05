using GTANetworkAPI;

namespace GTANetworkMethods;

public interface INative
{
	T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, Hash native, params object[] args);

	T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, ulong longHash, params object[] args);

	void SendNativeToAllPlayers(Hash native, params object[] args);

	void SendNativeToAllPlayers(ulong longHash, params object[] args);

	void SendNativeToPlayer(GTANetworkAPI.Player player, Hash native, params object[] args);

	void SendNativeToPlayer(GTANetworkAPI.Player player, ulong longHash, params object[] args);

	void SendNativeToPlayersInDimension(uint dimension, Hash native, params object[] args);

	void SendNativeToPlayersInDimension(uint dimension, ulong hash, params object[] args);

	void SendNativeToPlayersInRange(Vector3 pos, float range, Hash native, params object[] args);

	void SendNativeToPlayersInRange(Vector3 pos, float range, ulong hash, params object[] args);

	void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, Hash native, params object[] args);

	void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, ulong hash, params object[] args);
}
