using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Players;

public class WhiteList
{
	public static List<string> Logins = new List<string>();

	public static bool Check(ExtPlayer player, string login)
	{
		if (login == string.Empty)
		{
			return true;
		}
		login = login.ToLower();
		if (Logins.Count > 0 && !Logins.Any((string l) => l.ToLower() == login))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.AuntificationData.IsBlockAuth = true;
				uint dim = Dimensions.RequestPrivateDimension(sessionData.Value);
				Trigger.SetMainTask(() =>
				{
					ClientEvents.restart(player, "На сервере проходят технические работы. Вернёмся через несколько минут :)");
					TeleportDetectMonitor.ChangeDimensionArmed(player, dim);
				}, "Check", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\WhiteList.cs", 29);
			}
			else
			{
				Trigger.SetMainTask(() =>
				{
					ClientEvents.restart(player, "На сервере проходят технические работы. Вернёмся через несколько минут :)");
				}, "Check", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\WhiteList.cs", 37);
			}
			return false;
		}
		return true;
	}
}
