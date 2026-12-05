using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PlayerLookup
{
	private static readonly nLog Log = new nLog("Core.PlayerLookup");

	public static ExtPlayer? GetPlayerByID(int id)
	{
		if (Main.PlayerIdToEntity.ContainsKey(id))
		{
			ExtPlayer extPlayer = Main.PlayerIdToEntity[id];
			if (extPlayer.IsCharacterData())
			{
				return extPlayer;
			}
		}
		return null;
	}

	public static ExtPlayer? GetPlayerByIDv2(int id)
	{
		if (Main.PlayerIdToEntity.ContainsKey(id))
		{
			return Main.PlayerIdToEntity[id];
		}
		return null;
	}

	public static ExtPlayer? GetPlayerByUUID(int UUID)
	{
		if (Main.PlayerUUIDToPlayerId.ContainsKey(UUID))
		{
			return GetPlayerByID(Main.PlayerUUIDToPlayerId[UUID]);
		}
		return null;
	}

	public static List<ExtPlayer> GetPlayersInRadiusOfPosition(Vector3 position, float radius, uint dimension = 39999999u)
	{
		try
		{
			List<ExtPlayer> list = NAPI.Player.GetPlayersInRadiusOfPosition(radius, position).Cast<ExtPlayer>().ToList();
			list.RemoveAll((ExtPlayer P) => !P.GetLoginIn());
			list.RemoveAll((ExtPlayer P) => UpdateData.GetPlayerDimension(P) != dimension && dimension != 39999999);
			return list;
		}
		catch (Exception arg)
		{
			Log.Write($"GetPlayersInRadiusOfPosition Exception: {arg}");
			return new List<ExtPlayer>();
		}
	}

	public static ExtPlayer? GetNearestPlayer(ExtPlayer player, int radius)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return null;
			}
			IEnumerable<ExtPlayer> enumerable = NAPI.Player.GetPlayersInRadiusOfPosition(radius, player.Position).Cast<ExtPlayer>();
			ExtPlayer extPlayer = null;
			foreach (ExtPlayer item in enumerable)
			{
				if (item.IsCharacterData() && !(item == player) && UpdateData.GetPlayerDimension(item) == UpdateData.GetPlayerDimension(player))
				{
					if (extPlayer == null)
					{
						extPlayer = item;
					}
					else if (player.Position.DistanceTo(item.Position) < player.Position.DistanceTo(extPlayer.Position))
					{
						extPlayer = item;
					}
				}
			}
			return extPlayer;
		}
		catch (Exception arg)
		{
			Log.Write($"GetNearestPlayer Exception: {arg}");
			return null;
		}
	}
}
