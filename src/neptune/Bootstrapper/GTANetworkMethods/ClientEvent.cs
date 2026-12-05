using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkMethods;

public class ClientEvent : Clean, IClientEvent
{
	public void TriggerClientEventForAll(string eventName, params object[] args)
	{
		TriggerClientEventForAllRel(eventName, reliable: true, args);
	}

	internal void TriggerClientEventForAllUnreliable(string eventName, params object[] args)
	{
		TriggerClientEventForAllRel(eventName, reliable: false, args);
	}

	internal unsafe void TriggerClientEventForAllRel(string eventName, bool reliable, params object[] args)
	{
		//The blocks IL_0013 are reachable both inside and outside the pinned region starting at IL_000f. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventForAll(text);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventForAll(text);
		}
	}

	public void TriggerClientEventToPlayers(GTANetworkAPI.Player[] players, string eventName, params object[] args)
	{
		TriggerClientEventToPlayersRel(players, eventName, reliable: true, args);
	}

	internal void TriggerClientEventToPlayersUnreliable(GTANetworkAPI.Player[] players, string eventName, params object[] args)
	{
		TriggerClientEventToPlayersRel(players, eventName, reliable: false, args);
	}

	internal unsafe void TriggerClientEventToPlayersRel(GTANetworkAPI.Player[] players, string eventName, bool reliable, params object[] args)
	{
		//The blocks IL_003e are reachable both inside and outside the pinned region starting at IL_003a. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ushort[] array = new ushort[players.Length];
		for (int i = 0; i < players.Length; i++)
		{
			array[i] = players[i].Handle.Value;
		}
		EventPusher.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventForPlayers(array, players.Length, text);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventForPlayers(array, players.Length, text);
		}
	}

	internal unsafe void TriggerClientEventRel(GTANetworkAPI.Player player, string eventName, bool reliable, params object[] args)
	{
		//The blocks IL_0014 are reachable both inside and outside the pinned region starting at IL_0010. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.Push(args);
		Rage.TriggerClientEventDelegate triggerClientEvent;
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				triggerClientEvent = Rage.TriggerClientEvent;
				triggerClientEvent(player.Handle.Value, text, reliable);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			triggerClientEvent = Rage.TriggerClientEvent;
			triggerClientEvent(player.Handle.Value, text, reliable);
		}
	}

	public void TriggerClientEvent(GTANetworkAPI.Player player, string eventName, params object[] args)
	{
		TriggerClientEventRel(player, eventName, reliable: true, args);
	}

	public void TriggerClientEventUnreliable(GTANetworkAPI.Player player, string eventName, params object[] args)
	{
		TriggerClientEventRel(player, eventName, reliable: false, args);
	}

	public unsafe Task<object> TriggerClientProc(GTANetworkAPI.Player player, string eventName, params object[] args)
	{
		//The blocks IL_0013 are reachable both inside and outside the pinned region starting at IL_000f. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.Push(args);
		Rage.TriggerClientProcedureDelegate triggerClientProcedure;
		ulong num;
		uint callIdx;
		TaskCompletionSource<object> taskCompletionSource;
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				num = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				triggerClientProcedure = Rage.TriggerClientProcedure;
				callIdx = triggerClientProcedure(player.Handle.Value, num);
				taskCompletionSource = new TaskCompletionSource<object>();
				player.SetPendingRpc(num, callIdx, taskCompletionSource);
				return taskCompletionSource.Task;
			}
		}
		_ = eventName.Length;
		num = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
		triggerClientProcedure = Rage.TriggerClientProcedure;
		callIdx = triggerClientProcedure(player.Handle.Value, num);
		taskCompletionSource = new TaskCompletionSource<object>();
		player.SetPendingRpc(num, callIdx, taskCompletionSource);
		return taskCompletionSource.Task;
	}

	public unsafe bool HasPendingRpc(GTANetworkAPI.Player player, string eventName)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		Rage.HasPendingRpcDelegate hasPendingRpc;
		ulong text;
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				hasPendingRpc = Rage.HasPendingRpc;
				return hasPendingRpc(player.Handle.Value, text);
			}
		}
		_ = eventName.Length;
		text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
		hasPendingRpc = Rage.HasPendingRpc;
		return hasPendingRpc(player.Handle.Value, text);
	}

	public bool HasPendingRpc(GTANetworkAPI.Player player)
	{
		ulong text = ulong.MaxValue;
		return Rage.HasPendingRpc(player.Handle.Value, text);
	}

	public unsafe void CancelPendingRpc(GTANetworkAPI.Player player, string eventName)
	{
		//The blocks IL_000d are reachable both inside and outside the pinned region starting at IL_0009. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		Rage.CancelPendingRpcDelegate cancelPendingRpc;
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				cancelPendingRpc = Rage.CancelPendingRpc;
				cancelPendingRpc(player.Handle.Value, text);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			cancelPendingRpc = Rage.CancelPendingRpc;
			cancelPendingRpc(player.Handle.Value, text);
		}
	}

	public void CancelPendingRpc(GTANetworkAPI.Player player)
	{
		ulong text = ulong.MaxValue;
		Rage.CancelPendingRpc(player.Handle.Value, text);
	}

	public unsafe void TriggerClientEventInRange(Vector3 pos, float range, string eventName, params object[] args)
	{
		//The blocks IL_0014 are reachable both inside and outside the pinned region starting at IL_0010. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventInRange(pos.X, pos.Y, pos.Z, range, uint.MaxValue, text);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventInRange(pos.X, pos.Y, pos.Z, range, uint.MaxValue, text);
		}
	}

	public unsafe void TriggerClientEventInDimension(uint dimension, string eventName, params object[] args)
	{
		//The blocks IL_0013 are reachable both inside and outside the pinned region starting at IL_000f. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		EventPusher.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventInDimension(dimension, text);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventInDimension(dimension, text);
		}
	}

	public void Register(MethodInfo method, string eventName, object classInstance)
	{
		GameServer.RemoteEventHandler.RegisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)), eventName, method, classInstance);
	}

	public void Unregister(string eventName)
	{
		GameServer.RemoteEventHandler.UnregisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)));
	}

	public void RegisterProc(MethodInfo method, string eventName, object classInstance, bool async = false)
	{
		GameServer.RemoteProcedureHandler.RegisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)), eventName, method, classInstance, async);
	}

	public void UnregisterProc(string eventName)
	{
		GameServer.RemoteProcedureHandler.UnregisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)));
	}
}
