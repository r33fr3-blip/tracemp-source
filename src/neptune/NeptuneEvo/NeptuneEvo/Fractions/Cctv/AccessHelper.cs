using System.Collections.Generic;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Fractions.Cctv;

public static class AccessHelper
{
	private static readonly HashSet<int> AllowedFractions = new HashSet<int> { 6, 7, 9, 18 };

	public static bool IsAllowedFraction(int fractionId)
	{
		return AllowedFractions.Contains(fractionId);
	}

	public static bool IsGovFraction(int fractionId)
	{
		return fractionId == 6;
	}

	public static bool IsInGreenZone(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (!sessionData.IsSafeZone)
		{
			return sessionData.InsideSafeZone >= 0;
		}
		return true;
	}

	public static bool IsInOwnGreenZone(ExtPlayer player, int fractionId)
	{
		return IsInGreenZone(player);
	}

	public static bool TryAuthorizeInstall(ExtPlayer player, out string? error)
	{
		error = null;
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "Вы не состоите во фракции";
			return false;
		}
		if (!IsGovFraction(fractionMemberData.Id))
		{
			error = "Установка камер доступна только Government";
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			error = "Ошибка сессии";
			return false;
		}
		if (!sessionData.WorkData.OnDuty)
		{
			error = "Вы должны быть на службе";
			return false;
		}
		if (!player.IsFractionAccess(RankToAccess.Gov, notify: false))
		{
			error = "Недостаточно прав";
			return false;
		}
		return true;
	}

	public static bool TryAuthorizeView(ExtPlayer player, out string? error, out int fractionId)
	{
		error = null;
		fractionId = 0;
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "Вы не состоите во фракции";
			return false;
		}
		fractionId = fractionMemberData.Id;
		if (!IsAllowedFraction(fractionId))
		{
			error = "Нет доступа к системе видеонаблюдения";
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			error = "Ошибка сессии";
			return false;
		}
		if (!sessionData.WorkData.OnDuty)
		{
			error = "Вы должны быть на службе";
			return false;
		}
		if (!player.IsFractionAccess(RankToAccess.Ticket, notify: false))
		{
			error = "Недостаточно прав (штрафы)";
			return false;
		}
		if (!IsInGreenZone(player))
		{
			error = "Вы должны находиться в зелёной зоне";
			return false;
		}
		return true;
	}
}
