using GTANetworkAPI;

namespace GTANetworkMethods;

public interface INotification
{
	void SendNotificationToAll(string message, bool flashing = false);

	void SendNotificationToPlayer(GTANetworkAPI.Player player, string message, bool flashing = false);

	void SendPictureNotificationToAll(string body, string pic, int flash, int iconType, string sender, string subject);

	void SendPictureNotificationToPlayer(GTANetworkAPI.Player player, string body, string pic, int flash, int iconType, string sender, string subject);
}
