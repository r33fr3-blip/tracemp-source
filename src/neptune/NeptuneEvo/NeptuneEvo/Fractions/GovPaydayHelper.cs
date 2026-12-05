using System;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK.Models;

namespace NeptuneEvo.Fractions;

public static class GovPaydayHelper
{
	public static bool IsGovNightHour(int hour, int startHour, int endHour)
	{
		if (hour >= startHour)
		{
			return hour < endHour;
		}
		return false;
	}

	static GovPaydayHelper()
	{
	}

	public static float GetNightMultiplier()
	{
		PricesSettings pricesSettings = Main.PricesSettings;
		if (!IsGovNightHour(ServerTime.NowMsk.Hour, pricesSettings.GovNightStartHour, pricesSettings.GovNightEndHour))
		{
			return 1f;
		}
		return pricesSettings.GovNightPaydayMultiplier;
	}

	public static long CalculateGovPayday(int moneyMultiplier, float payDayMultiplier)
	{
		PricesSettings pricesSettings = Main.PricesSettings;
		float nightMultiplier = GetNightMultiplier();
		return Convert.ToInt64((float)(pricesSettings.GovPaydayBaseSalary * moneyMultiplier) * payDayMultiplier * nightMultiplier);
	}

	public static bool IsPlayerOnGovDuty(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.WorkData.OnDuty)
		{
			return false;
		}
		int fractionId = player.GetFractionId();
		if (fractionId > 0 && Manager.FractionTypes.TryGetValue(fractionId, out var value))
		{
			return value == FractionsType.Gov;
		}
		return false;
	}
}
