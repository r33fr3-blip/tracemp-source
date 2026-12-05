using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public class VoiceCommandHandlers : Script
{
	private static readonly nLog Log = new nLog("Voice.Commands");

	private const int VoiceReloadCooldownSec = 5;

	[Command("v_reload")]
	public void voiceDebugReload(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DateTime nowMsk = ServerTime.NowMsk;
				if (nowMsk < sessionData.VoiceReloadCooldownUntilMsk)
				{
					int num = Math.Max(1, (int)Math.Ceiling((sessionData.VoiceReloadCooldownUntilMsk - nowMsk).TotalSeconds));
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Подождите {num} сек.", 3000);
					return;
				}
				sessionData.VoiceReloadCooldownUntilMsk = nowMsk.AddSeconds(5.0);
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Vreload));
				ClientEvents.v_reload(player);
				Selecting.UnMuteAllList(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("voiceDebugReload Exception: " + ex.ToString());
		}
	}

	[Command("to")]
	public static void CMD_to(ExtPlayer player, int sender_id)
	{
		VoiceRadioService.CmdTo(player, sender_id);
	}

	[Command("setmicrophone")]
	public static void CMD_setmicrophone(ExtPlayer player, int id, int value)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setmicrophone"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null) && playerByID.IsCharacterData())
				{
					playerByID.SetSharedData("VoiceDist", value);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("setmicrophone Exception: " + ex.ToString());
		}
	}
}
