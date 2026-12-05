using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class Shamancode : Script
{
	private static readonly nLog Log = new nLog("Core.Shamancode");

	[CustomEvent("Snake")]
	public static void Snake(ExtPlayer player, bool active)
	{
		if (!InboundArgs.SnakeArgs.TryParse(new object[1] { active }, out var dto, out var _))
		{
			return;
		}
		active = dto.A0;
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.AntiAnimDown && !(sessionData.Following != null) && sessionData.SitPos == -1 && sessionData.InAirsoftLobby < 0 && !player.IsInVehicle)
			{
				if (!active)
				{
					Trigger.StopAnimation(player);
				}
				else
				{
					Trigger.PlayAnimation(player, "move_crawlprone2crawlfront", "front", 2);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Snake Exception: {arg}");
		}
	}
}
