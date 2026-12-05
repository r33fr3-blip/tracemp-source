using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvSpeedTracker
{
	private sealed class Entry
	{
		public Vector3? Pos;

		public DateTime At;

		public int LastSpeed;

		public uint LastSectorId;
	}

	private static readonly ConcurrentDictionary<int, Entry> Entries = new ConcurrentDictionary<int, Entry>();

	private const double MinDeltaSeconds = 0.35;

	public const double MaxDeltaSeconds = 5.0;

	private const int MaxSpeedKm = 450;

	private const int FreshSampleSeconds = 6;

	private const int PruneAfterSeconds = 30;

	public static int Update(int vehicleId, Vector3 pos, DateTime now, uint sectorId = 0u)
	{
		if (Entries.TryGetValue(vehicleId, out Entry value))
		{
			double totalSeconds = (now - value.At).TotalSeconds;
			if (totalSeconds < 0.35 || totalSeconds > 5.0)
			{
				value.Pos = pos;
				value.At = now;
				value.LastSectorId = sectorId;
				return value.LastSpeed;
			}
			double num = (double)pos.DistanceTo2D(value.Pos) / totalSeconds * 3.6;
			if (num < 0.0 || num > 450.0)
			{
				value.Pos = pos;
				value.At = now;
				value.LastSectorId = sectorId;
				return value.LastSpeed;
			}
			int num2 = (int)Math.Round(num);
			value.Pos = pos;
			value.At = now;
			value.LastSpeed = num2;
			value.LastSectorId = sectorId;
			return num2;
		}
		Entries[vehicleId] = new Entry
		{
			Pos = pos,
			At = now,
			LastSpeed = 0,
			LastSectorId = sectorId
		};
		return 0;
	}

	public static int GetLastSpeed(int vehicleId)
	{
		if (!Entries.TryGetValue(vehicleId, out Entry value))
		{
			return 0;
		}
		if ((DateTime.Now - value.At).TotalSeconds > 6.0)
		{
			return 0;
		}
		return value.LastSpeed;
	}

	public static uint GetLastSectorId(int vehicleId)
	{
		if (!Entries.TryGetValue(vehicleId, out Entry value))
		{
			return 0u;
		}
		if ((DateTime.Now - value.At).TotalSeconds > 6.0)
		{
			return 0u;
		}
		return value.LastSectorId;
	}

	public static void Prune(DateTime now)
	{
		foreach (KeyValuePair<int, Entry> entry in Entries)
		{
			if ((now - entry.Value.At).TotalSeconds > 30.0)
			{
				Entries.TryRemove(entry.Key, out Entry _);
			}
		}
	}
}
