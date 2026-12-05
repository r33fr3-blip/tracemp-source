using System;
using System.Text;
using Bootstrapper;
using GTANetworkAPI;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkMethods;

public class ClientEventThreadSafe : Clean, IClientEventThreadSafe
{
	public unsafe void TriggerClientEventForAll(string eventName, params object[] args)
	{
		//The blocks IL_0014 are reachable both inside and outside the pinned region starting at IL_0010. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		IntPtr eventsSlot = EventPusherThreadSafe.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventForAll_TS(eventsSlot, args.Length, evName);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventForAll_TS(eventsSlot, args.Length, evName);
		}
	}

	public unsafe void TriggerClientEventToPlayers(NetHandle[] players, string eventName, params object[] args)
	{
		//The blocks IL_003a are reachable both inside and outside the pinned region starting at IL_0036. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		ushort[] array = new ushort[players.Length];
		for (int i = 0; i < players.Length; i++)
		{
			array[i] = players[i].Value;
		}
		IntPtr eventsSlot = EventPusherThreadSafe.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEventForPlayers_TS(eventsSlot, args.Length, array, players.Length, evName);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEventForPlayers_TS(eventsSlot, args.Length, array, players.Length, evName);
		}
	}

	public unsafe void TriggerClientEvent(NetHandle player, string eventName, params object[] args)
	{
		//The blocks IL_0014 are reachable both inside and outside the pinned region starting at IL_0010. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		IntPtr eventsSlot = EventPusherThreadSafe.Push(args);
		if (eventName != null)
		{
			fixed (char* ptr = &eventName.GetPinnableReference())
			{
				_ = ptr;
				_ = eventName.Length;
				ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
				Rage.TriggerClientEvent_TS(eventsSlot, args.Length, player.Value, evName);
			}
		}
		else
		{
			_ = eventName.Length;
			ulong evName = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
			Rage.TriggerClientEvent_TS(eventsSlot, args.Length, player.Value, evName);
		}
	}
}
