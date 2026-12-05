using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IChatThreadSafe
{
	void SendChatMessageToAll(string message, bool oldColors = true);

	void SendChatMessageToAll(string sender, string message, bool oldColors = true);

	void SendChatMessageToPlayer(NetHandle player, string message, bool oldColors = true);

	void SendChatMessageToPlayer(NetHandle player, string sender, string message, bool oldColors = true);
}
