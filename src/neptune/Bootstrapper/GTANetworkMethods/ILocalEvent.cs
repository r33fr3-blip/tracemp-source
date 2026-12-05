using System.Reflection;

namespace GTANetworkMethods;

public interface ILocalEvent
{
	void TriggerEvent(string eventName, params object[] args);

	void Register(MethodInfo method, string eventName, object classInstance);

	void Unregister(string eventName);
}
