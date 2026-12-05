using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players;

internal class DrugAddictionAdmin : Script
{
	private static readonly nLog Log = new nLog("Players.DrugAddictionAdmin");

	[Command("drugaddiction")]
	public static void CMD_DrugAddiction(ExtPlayer player, int id, int uses = 0)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "drugaddiction"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null || !playerByID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
				return;
			}
			if (uses < 0)
			{
				uses = 0;
			}
			DrugAddictionService.AdminSetUses(player, playerByID, uses);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_DrugAddiction Exception: {arg}");
		}
	}

	[Command("drugwithdraw")]
	public static void CMD_DrugWithdraw(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "drugwithdraw"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null || !playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
					return;
				}
				DrugAddictionService.StartWithdrawal(playerByID);
				GameLog.Admin(player.GetCharacterData()?.UUID, "drugwithdraw", playerByID.GetCharacterData()?.UUID);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ломка запущена для " + playerByID.Name + ".", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_DrugWithdraw Exception: {arg}");
		}
	}

	[Command("drugcure")]
	public static void CMD_DrugCure(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "drugcure"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null || !playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
				}
				else
				{
					DrugAddictionService.AdminCure(player, playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_DrugCure Exception: {arg}");
		}
	}

	[Command("drugattack")]
	public static void CMD_DrugAttack(ExtPlayer player, int id, int seconds = 10)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "drugattack"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null || !playerByID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
				return;
			}
			if (seconds < 1)
			{
				seconds = 1;
			}
			if (seconds > 7200)
			{
				seconds = 7200;
			}
			DrugAddictionService.ScheduleAttackInSeconds(playerByID, seconds);
			GameLog.Admin(player.GetCharacterData()?.UUID, "drugattack", playerByID.GetCharacterData()?.UUID);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Приступ ломки для {playerByID.Name} через {seconds} сек.", 3000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_DrugAttack Exception: {arg}");
		}
	}
}
