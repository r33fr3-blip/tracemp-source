using System;

namespace NeptuneEvo.Events.Halloween;

internal static class HalloweenBloodMoonRules
{
	internal static DateTime Round(DateTime now)
	{
		return now.Date.AddHours(5.0).AddDays((now.Hour < 5) ? (-1) : 0);
	}

	internal static bool IsNight(DateTime now)
	{
		if (now.Hour < 17)
		{
			return now.Hour < 5;
		}
		return true;
	}

	internal static bool Participates(HalloweenProgress state, DateTime now)
	{
		bool flag = state.BloodMoonRound == Round(now);
		if (flag)
		{
			string bloodMoonRole = state.BloodMoonRole;
			bool flag2 = ((bloodMoonRole == "human" || bloodMoonRole == "vampire") ? true : false);
			flag = flag2;
		}
		return flag;
	}

	internal static void Normalize(HalloweenProgress state, DateTime now)
	{
		DateTime dateTime = Round(now);
		if (!(state.BloodMoonRound == dateTime))
		{
			state.BloodMoonRound = dateTime;
			state.BloodMoonRole = "";
			state.BloodMoonUses = 0;
		}
	}

	internal static string Apply(HalloweenProgress actor, HalloweenProgress target, DateTime now, DateTime round, bool bite)
	{
		if (!IsNight(now) || round != Round(now) || actor.BloodMoonRound != round || target.BloodMoonRound != round || actor.InMission || target.InMission || actor.BloodMoonRole != (bite ? "vampire" : "human") || actor.BloodMoonUses <= 0 || !Participates(target, now))
		{
			throw new InvalidOperationException("Blood Moon action is no longer available");
		}
		string bloodMoonRole = target.BloodMoonRole;
		actor.BloodMoonUses--;
		checked
		{
			if (bite && bloodMoonRole == "vampire")
			{
				actor.BloodMoonRole = "neutral";
				actor.BloodMoonUses = 0;
			}
			else if (bite || bloodMoonRole == "vampire")
			{
				target.BloodMoonRole = "neutral";
				target.BloodMoonUses = 0;
				actor.Crystals += HalloweenConfig.Settings.Reward(bite ? "BloodMoonBite" : "BloodMoonStake");
				actor.UpdateCollection();
			}
			return bloodMoonRole;
		}
	}
}
