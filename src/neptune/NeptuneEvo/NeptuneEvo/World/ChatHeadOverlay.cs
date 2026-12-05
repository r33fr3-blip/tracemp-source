using GTANetworkAPI;
using Newtonsoft.Json;

namespace NeptuneEvo.World;

public static class ChatHeadOverlay
{
	public enum MessageType
	{
		Message = 1,
		Me,
		Do,
		Try
	}

	private const string SendOverlayMessageEvent = "SRV::CL::OverlayMessage";

	public static void SendOverlayMessage(Player player, int senderId, MessageType type, string message, bool result = false)
	{
		var value = new
		{
			sender = senderId,
			type = (int)type,
			text = message,
			result = result
		};
		player.TriggerEvent("SRV::CL::OverlayMessage", JsonConvert.SerializeObject(value));
	}
}
