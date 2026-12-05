using System;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public static class VoicePhoneService
{
	private static readonly nLog Log = new nLog("Voice.Phone");

	public static void PlayerQuit(ExtPlayer player, string reson)
	{
		try
		{
			if (!(player == null) && player.GetSessionData() != null && player.GetCharacterData() != null)
			{
				Selecting.UnMuteAllList(player);
				EndActiveCallFor(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"PlayerQuit Exception: {arg}");
		}
	}

	private static void EndActiveCallFor(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		VoiceData voiceData = sessionData.VoiceData;
		ExtPlayer extPlayer = voiceData?.Target;
		if (extPlayer == null || !extPlayer.Exists)
		{
			return;
		}
		SessionData sessionData2 = extPlayer.GetSessionData();
		CharacterData characterData = extPlayer.GetCharacterData();
		if (sessionData2 != null && characterData != null)
		{
			VoiceData voiceData2 = sessionData2.VoiceData;
			Notify.Send(extPlayer, NotifyType.Alert, NotifyPosition.BottomCenter, "Завершил вызов", 3000);
			if (voiceData2 != null)
			{
				voiceData2.Target = null;
				voiceData2.CallingState = "nothing";
			}
			sessionData2.AntiAnimDown = false;
			if (!extPlayer.IsInVehicle)
			{
				Trigger.StopAnimation(extPlayer);
			}
			else
			{
				sessionData2.ToResetAnimPhone = true;
			}
			Attachments.RemoveAttachment(extPlayer, Attachments.AttachmentsName.PhoneCall);
			ClientEvents.voice_phoneStop(extPlayer);
			if (voiceData != null)
			{
				voiceData.Target = null;
				voiceData.CallingState = "nothing";
			}
			UnlinkCallVoice(player, extPlayer);
			UnlinkCallVoice(extPlayer, player);
		}
	}

	public static void LinkCallVoice(ExtPlayer player, ExtPlayer target)
	{
		if (!(player == null) && !(target == null) && player.IsCharacterData() && target.IsCharacterData())
		{
			player.SetSharedData("PhoneTalk", target.Value + 1);
			VoicePeerRegistry.Connect(player, target, VoiceEdgeKind.Phone);
		}
	}

	public static void UnlinkCallVoice(ExtPlayer player, ExtPlayer target)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			if (player.Exists && player.IsCharacterData())
			{
				player.SetSharedData("PhoneTalk", 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"UnlinkCallVoice SetSharedData Exception: {arg}");
		}
		if (target != null && target.Exists)
		{
			VoicePeerRegistry.Disconnect(player, target, VoiceEdgeKind.Phone);
		}
	}

	public static void HardDropFor(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int value = player.Value;
		try
		{
			EndActiveCallFor(player);
		}
		catch (Exception arg)
		{
			Log.Write($"HardDropFor EndActiveCallFor Exception: {arg}");
		}
		VoicePeerRegistry.DropOutgoingByKind(value, VoiceEdgeKind.Phone);
		VoicePeerRegistry.DropIncomingByKind(value, VoiceEdgeKind.Phone);
		try
		{
			if (player.Exists && player.IsCharacterData())
			{
				player.SetSharedData("PhoneTalk", 0);
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"HardDropFor SetSharedData Exception: {arg2}");
		}
	}
}
