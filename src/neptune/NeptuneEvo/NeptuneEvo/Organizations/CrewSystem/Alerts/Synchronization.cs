using System;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Organizations.CrewSystem.Extensions;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.CrewSystem.Alerts;

public class Synchronization : Script
{
	[CustomEvent("e-dev.crew-system.alert-marker.request")]
	public void SyncAlert(ExtPlayer player, float x, float y, float z)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !player.GetPlayerCrew(out Crew crew) || !crew.GetCrewMember(player.GetUUID(), out CrewMember crewMember))
		{
			return;
		}
		Vector3 vector = new Vector3(x, y, z);
		if (sessionData.CrewSession.AlertMarkers.Count >= Manager.Config.MaxAlertMarkers)
		{
			if ((DateTime.Now - sessionData.CrewSession.AlertMarkers[0]).TotalMilliseconds < (double)Manager.Config.AlertMarkerDuration)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Подождите, маркеры перезагружаются...", 3000);
				return;
			}
			sessionData.CrewSession.AlertMarkers.RemoveAt(0);
		}
		sessionData.CrewSession.AlertMarkers.Add(DateTime.Now);
		ClientEvents.e_dev_crew_system_alert_markerToPlayers(crew.GetPlayers(), vector.X, vector.Y, vector.Z, (int)crewMember.Access);
	}
}
