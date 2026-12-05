using System.Diagnostics.CodeAnalysis;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Organizations.CrewSystem.Extensions;

public static class Players
{
	public static bool GetPlayerCrew(this ExtPlayer player, [NotNullWhen(true)] out Crew? crew)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.CrewSession == null || sessionData.CrewSession.CrewId == -1)
		{
			crew = null;
			return false;
		}
		return Manager.GetCrew(sessionData.CrewSession.CrewId, out crew);
	}
}
