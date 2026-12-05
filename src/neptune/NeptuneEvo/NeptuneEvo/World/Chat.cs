using System;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.World;

internal class Chat : Script
{
	private static readonly nLog Log = new nLog("World.Chat");

	[ServerEvent(Event.ChatMessage)]
	public void API_onChatMessage(ExtPlayer player, string? message)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else
			{
				if (sessionData.DeathData.InDeath || !Main.TryAcceptPlayerChat(player, ref message) || message == null)
				{
					return;
				}
				message = Main.RainbowExploit(message);
				if (!string.IsNullOrEmpty(message))
				{
					message = message.Replace("<", string.Empty).Replace(">", string.Empty);
				}
				string testmsg = message.ToLower();
				if (Main.stringDefaultBlock.Any((string c) => testmsg.Contains(c)))
				{
					return;
				}
				int[] value = new int[1] { player.Value };
				string a = "{name}: " + message;
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				if (characterData.AdminLVL > 0 && adminOption.RedName)
				{
					a = "(( Администратор {name}: " + message + " ))";
				}
				foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 10f, UpdateData.GetPlayerDimension(player)))
				{
					ClientEvents.sendRPMessage(item, "chat", a, EventJson.Of(value));
					ChatHeadOverlay.SendOverlayMessage(item, player.Value, ChatHeadOverlay.MessageType.Message, message);
				}
				VoiceData voiceData = sessionData.VoiceData;
				if (voiceData.CallingState == "talk")
				{
					ExtPlayer target = voiceData.Target;
					if (!(target == null))
					{
						CharacterData characterData2 = target.GetCharacterData();
						if (characterData2 != null)
						{
							_ = characterData.Sim;
							Trigger.SendChatMessage(target, "[В телефоне]: " + message);
							GameLog.AddInfo($"(CChat) player({characterData.UUID}) {message} -> player({characterData2.UUID})");
						}
					}
				}
				else
				{
					GameLog.AddInfo($"(Chat) player({characterData.UUID}) {message}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("API_onChatMessage Exception: " + ex.ToString());
		}
	}
}
