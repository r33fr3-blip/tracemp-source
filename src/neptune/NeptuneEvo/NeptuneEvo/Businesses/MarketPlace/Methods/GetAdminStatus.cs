using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class GetAdminStatus : Script
{
	[CustomEvent("server.marketPlace.getAdminStatus")]
	public static void On(ExtPlayer player)
	{
		try
		{
			if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int num = (CommandsAccess.RankAtLeast(characterData.AdminLVL, "marketplace_panel") ? 1 : 0);
				if (!player.HasData("MP_ADMIN_STATUS") || player.GetData<int>("MP_ADMIN_STATUS") != num)
				{
					player.SetData("MP_ADMIN_STATUS", num);
					ClientEvents.client_marketPlace_setAdminStatus(player, num);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Market GetAdminStatus Error: " + ex.Message);
		}
	}
}
