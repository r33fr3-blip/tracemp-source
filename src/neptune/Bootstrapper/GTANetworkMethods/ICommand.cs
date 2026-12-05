using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface ICommand
{
	void Register(MethodInfo method, RuntimeCommandInfo cmd);

	void Unregister(string commandName);
}
