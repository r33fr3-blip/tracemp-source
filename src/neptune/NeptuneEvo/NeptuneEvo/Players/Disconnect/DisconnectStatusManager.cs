using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Timers;
using Redage.SDK;

namespace NeptuneEvo.Players.Disconnect;

public static class DisconnectStatusManager
{
	private static readonly nLog Log;

	private static readonly ConcurrentDictionary<int, (DateTime disconnectTime, int cuffedByPlayerId, int targetPlayerId)> _disconnectStatuses;

	private static readonly Timer _cleanupTimer;

	static DisconnectStatusManager()
	{
		Log = new nLog("Players.Disconnect.DisconnectStatusManager");
		_disconnectStatuses = new ConcurrentDictionary<int, (DateTime, int, int)>();
		_cleanupTimer = new Timer(60000.0);
		_cleanupTimer.Elapsed += CleanupExpiredStatuses;
		_cleanupTimer.AutoReset = true;
		_cleanupTimer.Start();
	}

	public static void SetDisconnectStatus(int targetPlayerId, DateTime disconnectTime, int? cuffedByPlayerId, int playerId)
	{
		try
		{
			if (cuffedByPlayerId.HasValue)
			{
				_disconnectStatuses.AddOrUpdate(targetPlayerId, (disconnectTime, cuffedByPlayerId.Value, playerId), (int key, (DateTime disconnectTime, int cuffedByPlayerId, int targetPlayerId) oldValue) => (disconnectTime: disconnectTime, cuffedByPlayerId: cuffedByPlayerId.Value, targetPlayerId: playerId));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SetDisconnectStatus Exception: {arg}");
		}
	}

	public static bool GetDisconnectStatus(int targetPlayerId, out DateTime disconnectTime, out (int cuffedByPlayerId, int targetPlayerId)? cuffInfo)
	{
		disconnectTime = DateTime.MinValue;
		cuffInfo = null;
		try
		{
			if (_disconnectStatuses.TryGetValue(targetPlayerId, out (DateTime, int, int) value))
			{
				if (DateTime.Now - value.Item1 <= TimeSpan.FromMinutes(7.0))
				{
					disconnectTime = value.Item1;
					cuffInfo = (value.Item2, value.Item3);
					return true;
				}
				_disconnectStatuses.TryRemove(targetPlayerId, out (DateTime, int, int) _);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GetDisconnectStatus Exception: {arg}");
		}
		return false;
	}

	public static void RemoveDisconnectStatus(int targetPlayerId)
	{
		try
		{
			_disconnectStatuses.TryRemove(targetPlayerId, out (DateTime, int, int) _);
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveDisconnectStatus Exception: {arg}");
		}
	}

	public static Dictionary<int, (int cuffedByPlayerId, int targetPlayerId)> GetCuffedByPlayerIdStatus()
	{
		Dictionary<int, (int, int)> dictionary = new Dictionary<int, (int, int)>();
		try
		{
			DateTime now = DateTime.Now;
			foreach (KeyValuePair<int, (DateTime, int, int)> disconnectStatus in _disconnectStatuses)
			{
				if (now - disconnectStatus.Value.Item1 <= TimeSpan.FromMinutes(7.0))
				{
					dictionary[disconnectStatus.Key] = (disconnectStatus.Value.Item2, disconnectStatus.Value.Item3);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GetCuffedByPlayerIdStatus Exception: {arg}");
		}
		return dictionary;
	}

	private static void CleanupExpiredStatuses(object sender, ElapsedEventArgs e)
	{
		try
		{
			DateTime now = DateTime.Now;
			List<int> list = new List<int>();
			foreach (KeyValuePair<int, (DateTime, int, int)> disconnectStatus in _disconnectStatuses)
			{
				if (now - disconnectStatus.Value.Item1 > TimeSpan.FromMinutes(7.0))
				{
					list.Add(disconnectStatus.Key);
				}
			}
			foreach (int item in list)
			{
				_disconnectStatuses.TryRemove(item, out (DateTime, int, int) _);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CleanupExpiredStatuses Exception: {arg}");
		}
	}
}
