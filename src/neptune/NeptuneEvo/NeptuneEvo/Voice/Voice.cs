using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Voice;

public class Voice : Script
{
	public static void PlayerQuit(ExtPlayer player, string reson)
	{
		VoicePhoneService.PlayerQuit(player, reson);
	}

	public static void LinkCallVoice(ExtPlayer player, ExtPlayer target)
	{
		VoicePhoneService.LinkCallVoice(player, target);
	}

	public static void UnlinkCallVoice(ExtPlayer player, ExtPlayer target)
	{
		VoicePhoneService.UnlinkCallVoice(player, target);
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		VoiceSession.OnPlayerDisconnected(player);
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Voice.Voice.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			VoiceSession.EnsureSweepStarted();
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void OnResourceStop()
	{
		VoiceSession.StopSweep();
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		VoiceSession.OnPlayerDeath(player);
	}
}
