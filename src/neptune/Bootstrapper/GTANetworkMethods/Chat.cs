using System.Collections.Generic;
using System.Linq;
using Bootstrapper;
using GTANetworkAPI;

namespace GTANetworkMethods;

public class Chat : Clean, IChat
{
	public void SendChatMessageToAll(string message, bool oldColors = true)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			message = "!{255, 255, 255, 0}-";
			oldColors = false;
		}
		if (oldColors)
		{
			message = ConvertToNewColors(message);
		}
		Rage.BroadcastMessage(message);
	}

	public void SendChatMessageToAll(string sender, string message, bool oldColors = true)
	{
		SendChatMessageToAll(sender + ": " + message, oldColors);
	}

	public void SendChatMessageToPlayer(GTANetworkAPI.Player player, string message, bool oldColors = true)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			message = "!{255, 255, 255, 0}-";
			oldColors = false;
		}
		if (oldColors)
		{
			message = ConvertToNewColors(message);
		}
		Rage.SendChatMessage(player.Handle.Value, message);
	}

	public void SendChatMessageToPlayer(GTANetworkAPI.Player player, string sender, string message, bool oldColors = true)
	{
		SendChatMessageToPlayer(player, sender + ": " + message, oldColors);
	}

	internal string ConvertToNewColors(string text)
	{
		if (!OldColors.colors.Keys.Any(text.Contains))
		{
			return text;
		}
		return OldColors.colors.Aggregate(text, (string current, KeyValuePair<string, string> c) => current.Replace(c.Key, c.Value));
	}
}
