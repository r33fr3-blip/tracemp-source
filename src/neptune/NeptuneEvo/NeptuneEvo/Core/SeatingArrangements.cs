using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class SeatingArrangements : Script
{
	private static readonly nLog Log = new nLog("Core.SeatingArrangements");

	private static Dictionary<int, Vector3> LandingData = new Dictionary<int, Vector3>();

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(LandingData, uuid, out var _);
		}
	}

	[CustomEvent("server.landing.sit")]
	public static void LandingSit(ExtPlayer player, float posX, float posY, float posZ, float heading)
	{
		if (!InboundArgs.server_landing_sitArgs.TryParse(new object[4] { posX, posY, posZ, heading }, out var dto, out var _))
		{
			return;
		}
		posX = dto.A0;
		posY = dto.A1;
		posZ = dto.A2;
		heading = dto.A3;
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || float.IsNaN(posX) || float.IsNaN(posY) || float.IsNaN(posZ) || float.IsNaN(heading) || float.IsInfinity(posX) || float.IsInfinity(posY) || float.IsInfinity(posZ))
			{
				return;
			}
			Vector3 position = new Vector3(posX, posY, posZ);
			if (player.Position.DistanceTo(position) > 8f)
			{
				return;
			}
			if (LandingData.Values.Any((Vector3 p) => (double)p.DistanceTo2D(position) < 0.5))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSitNear), 3000);
				return;
			}
			int uUID = characterData.UUID;
			if (uUID > 0)
			{
				LandingData[uUID] = position;
				ClientEvents.client_seat_yes(player, posX, posY, posZ, heading);
				player.SetSharedData("AnimToKey", "sit");
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerFinishedMining Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.landing.end")]
	public static void LandingEnd(ExtPlayer player)
	{
		try
		{
			int playerUuid = GetPlayerUuid(player);
			if (!(player == null) && playerUuid > 0 && LandingData.ContainsKey(playerUuid))
			{
				DictionaryExtensions.TryRemove(LandingData, playerUuid, out var _);
				if (player.IsCharacterData())
				{
					player.SetSharedData("AnimToKey", "");
					ClientEvents.freeze(player, false);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, player.Position + new Vector3(0f, 0f, 0.35f));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LandingEnd Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void onPlayerDeathHandler(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		LandingEnd(player);
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		LandingEnd(player);
	}
}
