using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IChat
{
	void SendChatMessageToAll(string message, bool oldColors = true);

	void SendChatMessageToAll(string sender, string message, bool oldColors = true);

	void SendChatMessageToPlayer(GTANetworkAPI.Player player, string message, bool oldColors = true);

	void SendChatMessageToPlayer(GTANetworkAPI.Player player, string sender, string message, bool oldColors = true);
}
