using System;
using System.Collections.Generic;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class TclFamilyAccess
{
	private static readonly nLog Log = new nLog("Core.TclFamilyAccess");

	private const int KickDelayMs = 400;

	public static bool IsTclModeEnabled()
	{
		if (Main.TclSettings != null)
		{
			return Main.TclSettings.TclModeEnabled;
		}
		return false;
	}

	public static bool NotifyTclModeRequired(ExtPlayer player)
	{
		if (IsTclModeEnabled())
		{
			return false;
		}
		Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Команда доступна только при включённом TCL-режиме (TclModeEnabled).", 6000);
		return true;
	}

	public static bool TryEnterWorld(ExtPlayer player, CharacterData characterData)
	{
		if (!IsTclModeEnabled())
		{
			return true;
		}
		if (characterData.AdminLVL >= 1)
		{
			return true;
		}
		List<int> list = Main.TclSettings.FamilyOrganizationIds ?? new List<int>();
		if (list.Count == 0)
		{
			DenyAndKick(player, characterData, "whitelist пуст", "TCL режим: whitelist семей пуст, вход только у админов.");
			return false;
		}
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(characterData.UUID);
		if (organizationMemberData == null)
		{
			DenyAndKick(player, characterData, "нет организации", "TCL режим: нет семьи — сервер только для whitelist и админов.");
			return false;
		}
		int id = organizationMemberData.Id;
		if (!list.Contains(organizationMemberData.Id))
		{
			DenyAndKick(player, characterData, $"orgId={id}, не в whitelist", "TCL режим: ваша семья не в whitelist.");
			return false;
		}
		return true;
	}

	private static void DenyAndKick(ExtPlayer player, CharacterData characterData, string logReason, string playerReason)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, playerReason, 8000);
		Log.Write($"TCL: kick {player.Name} (UUID {characterData.UUID}): {logReason}. Причина игроку: {playerReason}");
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(400, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					player2.Kick(playerReason);
				}
			}, "DenyAndKick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclFamilyAccess.cs", 64);
		}, isnapitask: true, "DenyAndKick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\TclFamilyAccess.cs", 64);
	}

	public static bool TryBanOnDeath(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return false;
		}
		if (!IsTclModeEnabled())
		{
			return false;
		}
		if (!Main.TclSettings.TclBanOnDeathEnabled)
		{
			return false;
		}
		if (characterData.AdminLVL >= 1)
		{
			return false;
		}
		if (sessionData.DeathData.TclBanIssued)
		{
			return false;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return false;
		}
		sessionData.DeathData.TclBanIssued = true;
		string text = "семья";
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(characterData.UUID);
		if (organizationMemberData != null)
		{
			OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
			if (organizationData != null && !string.IsNullOrWhiteSpace(organizationData.Name))
			{
				text = organizationData.Name;
			}
		}
		DateTime dateTime = ServerTime.NowMsk.AddHours(3.0);
		string text2 = "Выбыл " + text + " by TCL";
		Ban.Online(player, dateTime, ishard: false, text2, "TCL");
		GameLog.Ban(-2, characterData.UUID, (accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), dateTime, text2, isHard: false);
		Log.Write(string.Format("TCL: бан после смерти {0}, до {1:s}, {2}, от имени {3}", player.Name, dateTime, text2, "TCL"));
		player.setBan("Вы заблокированы до " + ServerTime.FormatBanUntilBody(dateTime) + ". Причина: " + text2 + " (от имени TCL).");
		player.Kick(text2);
		return true;
	}
}
