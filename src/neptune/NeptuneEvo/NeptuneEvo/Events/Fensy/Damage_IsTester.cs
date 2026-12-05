using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Events.Fensy;

internal class Damage_IsTester : Script
{
	private static readonly nLog Log = new nLog("Fensy.Damage_IsTester");

	[Command("set_tester_mode")]
	public static void CMD_set_tester_mode(ExtPlayer player, int id, bool status)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "set_tester_mode"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			CharacterData characterData = playerByID.GetCharacterData();
			if (playerByID == null || characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (status)
			{
				playerByID.SetSharedData("isTester", 1);
			}
			else
			{
				playerByID.SetSharedData("isTester", 0);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали игроку {playerByID.Name}: Test_Mode: {status}", 5000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givehc Exception: " + ex.ToString());
		}
	}

	[Command("set_tester_mode_radius")]
	public static void CMD_set_tester_mode_radius(ExtPlayer player, int radius, bool status)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "set_tester_mode_radius"))
			{
				return;
			}
			foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, radius, UpdateData.GetPlayerDimension(player)))
			{
				if (item.GetCharacterData() != null)
				{
					if (status)
					{
						item.SetSharedData("isTester", 1);
					}
					else
					{
						item.SetSharedData("isTester", 0);
					}
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали игрокам в радиусе {radius}: Test_Mode: {status}", 6000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givehcrad Exception: " + ex.ToString());
		}
	}
}
