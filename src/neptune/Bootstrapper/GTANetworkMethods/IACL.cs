using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IACL
{
	bool DoesPlayerHaveAccessToCommand(GTANetworkAPI.Player player, string cmd);

	string GetPlayerAclGroup(GTANetworkAPI.Player player);

	bool IsAclEnabled();

	bool IsPlayerLoggedIn(GTANetworkAPI.Player player);

	LoginResult LoginPlayer(GTANetworkAPI.Player player, string password);

	void LogoutPlayer(GTANetworkAPI.Player player);
}
