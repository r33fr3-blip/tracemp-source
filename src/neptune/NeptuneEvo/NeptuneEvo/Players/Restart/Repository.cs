using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Players.Restart;

public class Repository
{
	public static void Add(ExtPlayer player, string text)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.Value == -1)
		{
			return;
		}
		string testmsg = text.ToLower();
		if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)) || Main.stringDefaultBlock.Any((string c) => testmsg.Contains(c)))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы ввели запрещенное слово", 3000);
			return;
		}
		NAPI.ClientEvent.TriggerClientEvent(player, "restart.send", "Я", text);
		foreach (ExtPlayer item in Entities.Players.All.Cast<ExtPlayer>())
		{
			if (item.GetSessionData() != null && !(item == player))
			{
				NAPI.ClientEvent.TriggerClientEvent(item, "restart.send", sessionData.Name, text);
			}
		}
	}
}
