using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class ACL : Clean, IACL
{
	public bool IsAclEnabled()
	{
		return GameServer.ACLEnabled;
	}

	public string GetPlayerAclGroup(GTANetworkAPI.Player player)
	{
		return GameServer.ACL.GetPlayerGroup(player);
	}

	public bool IsPlayerLoggedIn(GTANetworkAPI.Player player)
	{
		return GameServer.ACL.IsPlayerLoggedIn(player);
	}

	public LoginResult LoginPlayer(GTANetworkAPI.Player player, string password)
	{
		if (GameServer.ACLEnabled)
		{
			return GameServer.ACL.TryLoginPlayer(player, password);
		}
		return LoginResult.ACLDisabled;
	}

	public void LogoutPlayer(GTANetworkAPI.Player player)
	{
		GameServer.ACL.LogOutClient(player);
	}

	public bool DoesPlayerHaveAccessToCommand(GTANetworkAPI.Player player, string cmd)
	{
		cmd = cmd.TrimStart('/');
		if (GameServer.ACLEnabled)
		{
			return GameServer.ACL.DoesUserHaveAccessToCommand(player, cmd);
		}
		return true;
	}
}
