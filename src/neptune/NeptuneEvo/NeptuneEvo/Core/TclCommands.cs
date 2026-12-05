using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class TclCommands : Script
{
	private static readonly nLog Log = new nLog("Core.TclCommands");

	[Command("tcl_start")]
	public void CMD_TclStart(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "tcl_start"))
			{
				Main.LoadTclSettings();
				Main.TclSettings.TclModeEnabled = true;
				TclSessionStats.ResetSession();
				TclSessionStats.StartSession();
				Settings.Save("TCL_Settings", Main.TclSettings);
				string text = player.Name.Replace('_', ' ');
				NAPI.Chat.SendChatMessageToAll("!{#006400}[TCL] Администратор " + text + ": TCL-режим включён.");
				GameLog.Admin(player.GetCharacterData()?.UUID, "tclStart");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "TCL-режим включён. Сессионная статистика сброшена.", 5000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_TclStart Exception: {arg}");
		}
	}

	[Command("tcl_stop")]
	public void CMD_TclStop(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "tcl_stop"))
			{
				Main.LoadTclSettings();
				Main.TclSettings.TclModeEnabled = false;
				TclSessionStats.StopSession();
				Settings.Save("TCL_Settings", Main.TclSettings);
				string text = player.Name.Replace('_', ' ');
				NAPI.Chat.SendChatMessageToAll("!{#006400}[TCL] Администратор " + text + ": TCL-режим выключен.");
				GameLog.Admin(player.GetCharacterData()?.UUID, "tclStop");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "TCL-режим выключен.", 5000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_TclStop Exception: {arg}");
		}
	}

	[Command("tcl_ban_death")]
	public void CMD_TclBanOnDeath(ExtPlayer player, int mode)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "tcl_ban_death") && !TclFamilyAccess.NotifyTclModeRequired(player))
			{
				if (mode != 0 && mode != 1)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Использование: /tcl_ban_death 0 — отключить бан за смерть, 1 — включить.", 9000);
					return;
				}
				bool flag = mode == 1;
				Main.TclSettings.TclBanOnDeathEnabled = flag;
				Settings.Save("TCL_Settings", Main.TclSettings);
				string text = player.Name.Replace('_', ' ');
				string text2 = (flag ? "включён" : "отключён");
				NAPI.Chat.SendChatMessageToAll("!{#006400}[TCL] Администратор " + text + ": бан игроков за смерть в TCL " + text2 + ".");
				GameLog.Admin(player.GetCharacterData()?.UUID, $"tclBanOnDeath {flag}");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, flag ? "Бан за смерть в TCL включён." : "Бан за смерть в TCL отключён.", 5000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_TclBanOnDeath Exception: {arg}");
		}
	}

	[Command("tcl_help")]
	public void CMD_TclHelp(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "tcl_help"))
			{
				string[] array = "Команды TCL:\n/tcl_start — включить TCL-режим и начать новую сессию статистики\n/tcl_stop — выключить TCL-режим\n/tcl_help — эта справка\n/refresh tcl — перезагрузка TCL_Settings (нужны права на /refresh)\n/tcl_ban_death 0|1 — выключить или включить бан за смерть\n/tcl_npc_create <itemId> <count> [state] — создать NPC выдачи предметов (state только для бронежилета, 1-100)\n/tcl_npc_del <id> — удалить NPC\n/tcl_npc_list — список NPC\n/tcl_inv_clear <id> — очистить inventory и fastSlots игрока".Split('\n');
				foreach (string text in array)
				{
					NAPI.Chat.SendChatMessageToPlayer(player, "!{#87CEEB}[TCL] ~w~" + text);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_TclHelp Exception: {arg}");
		}
	}

	[Command("tcl_inv_clear")]
	public void CMD_TclInvClear(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tcl_inv_clear") || TclFamilyAccess.NotifyTclModeRequired(player))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null || !playerByID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Игрок с id {id} не найден.", 5000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Игрок с id {id} не авторизован.", 5000);
				return;
			}
			int num = NeptuneEvo.Chars.Repository.InventoryMaxSlots["inventory"];
			for (int i = 0; i < num; i++)
			{
				NeptuneEvo.Chars.Repository.SetItemData(playerByID, "inventory", i, new InventoryItemData(), send: true);
			}
			int num2 = NeptuneEvo.Chars.Repository.InventoryMaxSlots["fastSlots"];
			for (int j = 0; j < num2; j++)
			{
				NeptuneEvo.Chars.Repository.SetItemData(playerByID, "fastSlots", j, new InventoryItemData(), send: true);
			}
			Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.BottomCenter, "Ваш инвентарь и быстрые слоты очищены администратором TCL.", 5000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы очистили инвентарь и быстрые слоты игрока " + playerByID.Name.Replace('_', ' ') + ".", 5000);
			GameLog.Admin(player.GetCharacterData()?.UUID, "tclInvClear " + playerByID.Name, characterData.UUID);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_TclInvClear Exception: {arg}");
		}
	}
}
