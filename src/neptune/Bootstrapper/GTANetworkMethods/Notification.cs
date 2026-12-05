using Bootstrapper;
using GTANetworkAPI;

namespace GTANetworkMethods;

public class Notification : Clean, INotification
{
	public void SendNotificationToPlayer(GTANetworkAPI.Player player, string message, bool flashing = false)
	{
		Rage.SendNotification(player.Handle.Value, message);
	}

	public void SendNotificationToAll(string message, bool flashing = false)
	{
		NAPI.Pools.GetAllPlayers().ForEach((GTANetworkAPI.Player c) =>
		{
			Rage.SendNotification(c.Handle.Value, message);
		});
	}

	public void SendPictureNotificationToPlayer(GTANetworkAPI.Player player, string body, string pic, int flash, int iconType, string sender, string subject)
	{
		API.NotImplementedFunc("SendPictureNotificationToPlayer");
	}

	public void SendPictureNotificationToAll(string body, string pic, int flash, int iconType, string sender, string subject)
	{
		NAPI.Pools.GetAllPlayers().ForEach((GTANetworkAPI.Player c) =>
		{
			SendPictureNotificationToPlayer(c, body, pic, flash, iconType, sender, subject);
		});
	}
}
