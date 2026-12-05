using System.Reflection;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Command : Clean, ICommand
{
	public void Register(MethodInfo method, RuntimeCommandInfo cmd)
	{
		GameServer.CommandHandler.RegisterRuntime(method, cmd);
	}

	public void Unregister(string commandName)
	{
		GameServer.CommandHandler.UnregisterRuntime(commandName);
	}
}
