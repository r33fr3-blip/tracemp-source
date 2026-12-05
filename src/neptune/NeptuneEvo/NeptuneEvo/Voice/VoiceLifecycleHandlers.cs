using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public class VoiceLifecycleHandlers : Script
{
	private static readonly nLog Log = new nLog("Voice.Lifecycle");

	[ServerEvent(Event.PlayerExitVehicle)]
	public void Event_PlayerExitVehicle(ExtPlayer player, Vehicle veh)
	{
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.ToResetAnimPhone)
				{
					Trigger.StopAnimation(player);
					sessionData.ToResetAnimPhone = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerExitVehicle Exception: " + ex.ToString());
		}
	}
}
