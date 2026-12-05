using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.World;

internal class TrainSync : Script
{
	private static readonly nLog Log = new nLog("World.TrainSync");

	private static double trainSpeed = 10.0;

	private static double trainCurrentPoint;

	private static double trainLastPoint;

	private static DateTime trainStartTime;

	private static bool trainInitialized;

	private static HashSet<ExtPlayer> subscribers = new HashSet<ExtPlayer>();

	private static HashSet<ExtPlayer> nearPlayers = new HashSet<ExtPlayer>();

	private static Dictionary<int, long> nextNearSyncAtMs = new Dictionary<int, long>();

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
			DictionaryExtensions.TryRemove(nextNearSyncAtMs, uuid, out var _);
		}
	}

	public static void Initialize()
	{
		try
		{
			trainStartTime = DateTime.Now;
			trainCurrentPoint = 0.0;
			trainInitialized = true;
			Log.Write("TrainSync initialized.", nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("TrainSync Initialize Exception: " + ex.ToString());
		}
	}

	public static void UpdateTrainPosition()
	{
		try
		{
			if (!trainInitialized)
			{
				return;
			}
			trainCurrentPoint = GetCurrentPoint();
			long num = (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalMilliseconds;
			if (subscribers.Count == 0)
			{
				return;
			}
			List<ExtPlayer> list = new List<ExtPlayer>();
			foreach (ExtPlayer subscriber in subscribers)
			{
				if (subscriber == null || !subscriber.Exists)
				{
					if (subscriber != null)
					{
						list.Add(subscriber);
					}
				}
				else
				{
					if (!nearPlayers.Contains(subscriber))
					{
						continue;
					}
					int playerUuid = GetPlayerUuid(subscriber);
					if (playerUuid > 0)
					{
						long num2 = num;
						if (!nextNearSyncAtMs.TryGetValue(playerUuid, out var value) || num2 >= value)
						{
							nextNearSyncAtMs[playerUuid] = num2 + 30000;
							ClientEvents.trainSyncUpdate(subscriber, trainCurrentPoint, num, trainSpeed);
						}
					}
				}
			}
			if (list.Count <= 0)
			{
				return;
			}
			foreach (ExtPlayer item in list)
			{
				subscribers.Remove(item);
				nearPlayers.Remove(item);
				ClearForPlayer(item);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TrainSync UpdateTrainPosition Exception: " + ex.ToString());
		}
	}

	[CustomEvent("trainClientInit")]
	public static void OnTrainClientInit(ExtPlayer player, double lastPoint)
	{
		if (!InboundArgs.trainClientInitArgs.TryParse(new object[1] { lastPoint }, out var dto, out var _))
		{
			return;
		}
		lastPoint = dto.A0;
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (lastPoint > 0.0 && trainLastPoint == 0.0)
				{
					trainLastPoint = lastPoint;
					Log.Write($"Train lastPoint received from client: {lastPoint}", nLog.Type.Success);
				}
				if (trainInitialized)
				{
					subscribers.Add(player);
					trainCurrentPoint = GetCurrentPoint();
					long num = (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalMilliseconds;
					ClientEvents.trainSyncUpdate(player, trainCurrentPoint, num, trainSpeed);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TrainSync OnTrainClientInit Exception: " + ex.ToString());
		}
	}

	[CustomEvent("trainNearState")]
	public static void OnTrainNearState(ExtPlayer player, bool near)
	{
		if (!InboundArgs.trainNearStateArgs.TryParse(new object[1] { near }, out var dto, out var _))
		{
			return;
		}
		near = dto.A0;
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			subscribers.Add(player);
			int playerUuid = GetPlayerUuid(player);
			if (near)
			{
				nearPlayers.Add(player);
				if (playerUuid > 0 && !nextNearSyncAtMs.ContainsKey(playerUuid))
				{
					nextNearSyncAtMs[playerUuid] = 0L;
				}
			}
			else
			{
				nearPlayers.Remove(player);
				if (playerUuid > 0)
				{
					DictionaryExtensions.TryRemove(nextNearSyncAtMs, playerUuid, out var _);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TrainSync OnTrainNearState Exception: " + ex.ToString());
		}
	}

	public static void SubscribeAndSend(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				subscribers.Add(player);
				trainCurrentPoint = GetCurrentPoint();
				long num = (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalMilliseconds;
				ClientEvents.trainSyncUpdate(player, trainCurrentPoint, num, trainSpeed);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TrainSync SubscribeAndSend Exception: " + ex.ToString());
		}
	}

	private static double GetCurrentPoint()
	{
		double totalSeconds = (DateTime.Now - trainStartTime).TotalSeconds;
		double num = trainSpeed * totalSeconds;
		if (trainLastPoint <= 0.0)
		{
			return num;
		}
		num %= trainLastPoint;
		if (num < 0.0)
		{
			num += trainLastPoint;
		}
		return num;
	}
}
