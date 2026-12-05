using System;
using System.Diagnostics.CodeAnalysis;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Organizations.CrewSystem.Enums;
using NeptuneEvo.Organizations.CrewSystem.Extensions;
using Redage.SDK;

namespace NeptuneEvo.Organizations.CrewSystem;

public static class Chat
{
	private static readonly nLog Log = new nLog("Organizations.CrewSystem.Chat");

	private static string GetCrewRoleLabel(CrewAccess access)
	{
		return access switch
		{
			CrewAccess.Leader => "Лидер", 
			CrewAccess.Commander => "Командир", 
			_ => "Участник", 
		};
	}

	private static bool TryPrepareCrewChat(ExtPlayer player, [NotNullWhen(true)] out CharacterData? characterData, [NotNullWhen(true)] out Crew? crew, [NotNullWhen(true)] out string? roleLabel)
	{
		characterData = null;
		crew = null;
		roleLabel = null;
		characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (!player.GetPlayerCrew(out crew) || crew == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в группе!", 3000);
			return false;
		}
		if (!crew.GetCrewMember(player.GetUUID(), out CrewMember crewMember) || crewMember == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не в группе!", 3000);
			return false;
		}
		if (characterData.Unmute > 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			return false;
		}
		if (characterData.DemorganTime >= 1)
		{
			return false;
		}
		roleLabel = GetCrewRoleLabel(crewMember.Access);
		return true;
	}

	private static void BroadcastToCrew(Crew crew, string msgSender)
	{
		ExtPlayer[] players = crew.GetPlayers();
		foreach (ExtPlayer extPlayer in players)
		{
			if (!(extPlayer == null))
			{
				NAPI.Chat.SendChatMessageToPlayer(extPlayer, msgSender);
			}
		}
	}

	public static void crewChat(ExtPlayer player, string message)
	{
		try
		{
			if (TryPrepareCrewChat(player, out CharacterData characterData, out Crew crew, out string roleLabel))
			{
				string message2 = message;
				if (Main.TryAcceptPlayerChat(player, ref message2))
				{
					message = Main.RainbowExploit(message2);
					string msgSender = "!{#7F63BC}[GRP] " + roleLabel + " " + player.Name.ToString().Replace('_', ' ') + " (" + player.Value + "): " + message;
					BroadcastToCrew(crew, msgSender);
					GameLog.AddInfo($"(GChat({crew.Id})) player({characterData.UUID}) {message}");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"crewChat Exception: {arg}");
		}
	}

	public static void crewChatOOC(ExtPlayer player, string message)
	{
		try
		{
			if (TryPrepareCrewChat(player, out CharacterData characterData, out Crew crew, out string roleLabel))
			{
				string message2 = message;
				if (Main.TryAcceptPlayerChat(player, ref message2))
				{
					message = Main.RainbowExploit(message2);
					string msgSender = "!{#7F63BC}(( [GRP] " + roleLabel + " " + player.Name.ToString().Replace('_', ' ') + " (" + player.Value + "): " + message + " ))";
					BroadcastToCrew(crew, msgSender);
					GameLog.AddInfo($"(GBChat({crew.Id})) player({characterData.UUID}) {message}");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"crewChatOOC Exception: {arg}");
		}
	}
}
