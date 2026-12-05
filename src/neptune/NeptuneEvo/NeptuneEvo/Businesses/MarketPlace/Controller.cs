using System.Text.RegularExpressions;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.MarketPlace;

public class Controller : Script
{
	private static readonly Regex ValidPageNameRegex = new Regex("^[a-zA-Z0-9_]{1,20}$", RegexOptions.Compiled | RegexOptions.Singleline);

	[ServerEvent(Event.ResourceStart)]
	public static void OnStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Businesses.MarketPlace.Controller.OnStart", () =>
		{
			OnStart();
		});
	}

	[CustomEvent("server.marketPlace.openApp")]
	public static void OpenApp(ExtPlayer player)
	{
		Manager.Subscribe(player);
	}

	[CustomEvent("server.marketPlace.closeApp")]
	public static void CloseApp(ExtPlayer player)
	{
		Manager.UnSubscribe(player);
	}

	[CustomEvent("server.marketPlace.setPage")]
	public static void SetPage(ExtPlayer player, string pageName, int listPage)
	{
		if (!InboundArgs.server_marketPlace_setPageArgs.TryParse(new object[2] { pageName, listPage }, out var dto, out var _))
		{
			return;
		}
		pageName = dto.A0;
		listPage = dto.A1;
		if (!string.IsNullOrWhiteSpace(pageName) && ValidPageNameRegex.IsMatch(pageName) && !(player == null) && Main.SafeEntityExists(player))
		{
			if (listPage < 1)
			{
				listPage = 1;
			}
			if (listPage > 1000)
			{
				listPage = 1000;
			}
			Manager.SetPage(player, pageName, forceRefresh: false, 0, listPage);
		}
	}
}
