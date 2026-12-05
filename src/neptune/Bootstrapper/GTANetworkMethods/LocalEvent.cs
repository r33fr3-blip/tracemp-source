using System.Reflection;
using System.Text;
using Bootstrapper;
using GTANetworkInternals;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

namespace GTANetworkMethods;

public class LocalEvent : Clean, ILocalEvent
{
	public void TriggerEvent(string eventName, params object[] args)
	{
		EventPusher.Push(args);
		ulong text = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName));
		Rage.TriggerLocalEvent(text);
	}

	public void Register(MethodInfo method, string eventName, object classInstance)
	{
		GameServer.LocalEventHandler.RegisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)), eventName, method, classInstance);
	}

	public void Unregister(string eventName)
	{
		GameServer.LocalEventHandler.UnregisterRuntime(HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0uL, MP.Legacy.WireNames.Utf8(eventName)));
	}
}
