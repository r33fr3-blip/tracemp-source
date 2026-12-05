using System;
using System.Text.RegularExpressions;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.EternalFactions.Wanted;

public class Controller : Script
{
	public static void Open(ExtPlayer player, ExtPlayer target)
	{
		if (!player.IsFractionAccess(RankToAccess.Su) || (object)target == null)
		{
			return;
		}
		CharacterData characterData = target.GetCharacterData();
		SessionData sessionData = target.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		SessionData sessionData2 = player.GetSessionData();
		if (sessionData2 == null)
		{
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			if (!sessionData2.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
			}
			else if (!sessionData2.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
			}
			else if (fractionMemberData.Id == 6 && !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.Court))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться в здании суда", 3000);
			}
			else if (characterData.ArrestTime != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок в тюрьме", 3000);
			}
			else if (!sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
			}
			else
			{
				ClientEvents.e_dev_wantedMenu_open(player);
			}
		}
	}

	[CustomEvent("e-dev.wantedMenu.cancel")]
	public static void Cancel(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.SelectData.SelectedPlayer = null;
			ClientEvents.e_dev_wantedMenu_close(player);
		}
	}

	[CustomEvent("e-dev.wantedMenu.submit")]
	public static void Submit(ExtPlayer player, int stars, string reason)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				return;
			}
			ExtPlayer selectedPlayer = sessionData.SelectData.SelectedPlayer;
			if ((object)selectedPlayer == null || !selectedPlayer.IsCharacterData())
			{
				return;
			}
			CharacterData characterData2 = selectedPlayer.GetCharacterData();
			SessionData sessionData2 = selectedPlayer.GetSessionData();
			if (characterData2 == null || sessionData2 == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			if (!WantedLevel.IsValidLevel(stars))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Уровень розыска должен быть от {0} до {5}", 3000);
				return;
			}
			if (player == selectedPlayer)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно применить на себе", 3000);
				return;
			}
			if (player.Position.DistanceTo(selectedPlayer.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Цель слишком далеко", 3000);
				return;
			}
			if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Требуется рабочий день", 3000);
				return;
			}
			if (!sessionData2.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
				return;
			}
			string text = SanitizeReason(reason);
			if (stars == 0)
			{
				if (characterData2.WantedLVL == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок не в розыске", 3000);
					return;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Розыск снят: " + (selectedPlayer.Name ?? "").Replace('_', ' '), 3000);
				Notify.Send(selectedPlayer, NotifyType.Info, NotifyPosition.BottomCenter, (player.Name ?? "").Replace('_', ' ') + " снял с вас розыск", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Su, $"Снял розыск с {selectedPlayer.GetName().Replace('_', ' ')} #{selectedPlayer.GetUUID()}");
				Police.setPlayerWantedLevel(selectedPlayer, null);
				selectedPlayer.Eval("mp.game.audio.playSoundFrontend(-1, \"LOOSE_MATCH\", \"HUD_MINI_GAME_SOUNDSET\", true);");
				GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData2.UUID, player.Name ?? "", selectedPlayer.Name ?? "", "su[0]");
				string message = "!{#FF8C00}[F] " + string.Format("{0} #{1} снял розыск с {2} #{3}. Причина: {4}", (player.Name ?? "").Replace('_', ' '), characterData.UUID, (selectedPlayer.Name ?? "").Replace('_', ' '), characterData2.UUID, text);
				Manager.sendFractionMessage(7, message, inChat: true);
				Manager.sendFractionMessage(9, message, inChat: true);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Розыск объявлен: " + (selectedPlayer.Name ?? "").Replace('_', ' '), 3000);
				Notify.Send(selectedPlayer, NotifyType.Info, NotifyPosition.BottomCenter, (player.Name ?? "").Replace('_', ' ') + " объявил вас в розыск. Причина: " + text, 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Su, $"Объявил в розыск {selectedPlayer.GetName().Replace('_', ' ')} #{selectedPlayer.GetUUID()}");
				WantedLevel wantedLevel = new WantedLevel(stars, player.Name ?? "", DateTime.Now, text);
				Police.setPlayerWantedLevel(selectedPlayer, wantedLevel);
				selectedPlayer.Eval("mp.game.audio.playSoundFrontend(-1, \"LOOSE_MATCH\", \"HUD_MINI_GAME_SOUNDSET\", true);");
				GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData2.UUID, player.Name ?? "", selectedPlayer.Name ?? "", $"su[{wantedLevel.Level}]");
				string message2 = "!{#FF8C00}[F] " + string.Format("{0} #{1} объявил в розыск {2} #{3}. Причина: {4}", (player.Name ?? "").Replace('_', ' '), characterData.UUID, (selectedPlayer.Name ?? "").Replace('_', ' '), characterData2.UUID, text);
				Manager.sendFractionMessage(7, message2, inChat: true);
				Manager.sendFractionMessage(9, message2, inChat: true);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		finally
		{
			Cancel(player);
		}
	}

	private static string SanitizeReason(string input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return "не указана";
		}
		string text = Regex.Replace(input, "[{}<>\\[\\]\"\\\\;]", string.Empty);
		if (text.Length <= 100)
		{
			return text;
		}
		return text.Substring(0, 100);
	}
}
