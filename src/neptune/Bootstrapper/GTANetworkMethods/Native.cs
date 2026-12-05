using Bootstrapper;
using GTANetworkAPI;

namespace GTANetworkMethods;

public class Native : Clean, INative
{
	public void SendNativeToPlayer(GTANetworkAPI.Player player, ulong longHash, params object[] args)
	{
		EventPusher.Push(args);
		Rage.InvokeNativeForPlayer(player.Handle.Value, longHash);
	}

	public void SendNativeToPlayer(GTANetworkAPI.Player player, Hash native, params object[] args)
	{
		SendNativeToPlayer(player, (ulong)native, args);
	}

	public void SendNativeToAllPlayers(ulong longHash, params object[] args)
	{
		EventPusher.Push(args);
		Rage.InvokeNativeToAll(longHash);
	}

	public void SendNativeToAllPlayers(Hash native, params object[] args)
	{
		SendNativeToAllPlayers((ulong)native, args);
	}

	public void SendNativeToPlayersInRange(Vector3 pos, float range, ulong hash, params object[] args)
	{
		EventPusher.Push(args);
		Rage.InvokeNativeToPlayersInRange(pos.X, pos.Y, pos.Z, range, uint.MaxValue, hash);
	}

	public void SendNativeToPlayersInRange(Vector3 pos, float range, Hash native, params object[] args)
	{
		SendNativeToPlayersInRange(pos, range, (ulong)native, args);
	}

	public void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, ulong hash, params object[] args)
	{
		EventPusher.Push(args);
		Rage.InvokeNativeToPlayersInRange(pos.X, pos.Y, pos.Z, range, dimension, hash);
	}

	public void SendNativeToPlayersInRangeInDimension(Vector3 pos, float range, uint dimension, Hash native, params object[] args)
	{
		SendNativeToPlayersInRangeInDimension(pos, range, dimension, (ulong)native, args);
	}

	public void SendNativeToPlayersInDimension(uint dimension, ulong hash, params object[] args)
	{
		EventPusher.Push(args);
		Rage.InvokeNativeToPlayersInDimension(dimension, hash);
	}

	public void SendNativeToPlayersInDimension(uint dimension, Hash native, params object[] args)
	{
		SendNativeToPlayersInDimension(dimension, (ulong)native, args);
	}

	public T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, ulong longHash, params object[] args)
	{
		NAPI.Util.ConsoleOutput("WARNING: FetchNativeFromPlayer is not implemented");
		return default;
	}

	public T FetchNativeFromPlayer<T>(GTANetworkAPI.Player player, Hash native, params object[] args)
	{
		NAPI.Util.ConsoleOutput("WARNING: FetchNativeFromPlayer is not implemented");
		return default;
	}
}
