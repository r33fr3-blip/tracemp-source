using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.ShopSupply;

internal class ShopSupplyCommands : Script
{
	private static readonly nLog Log = new nLog("ShopSupply.Commands");

	[Command("refreshshopsupply")]
	public void CMD_RefreshShopSupply(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "refreshshopsupply"))
			{
				Repository.RestockAll(notifyChat: false);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ShopSupplyRestocked), 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_RefreshShopSupply Exception: {arg}");
		}
	}
}
