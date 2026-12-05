using System;
using System.Collections.Generic;
using System.Diagnostics;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class AutoFineMonitor
{
	private sealed class DomeZone
	{
		public uint Id { get; set; }

		public float OriginX { get; set; }

		public float OriginY { get; set; }

		public float RadiusSq { get; set; }
	}

	private static readonly nLog Log = new nLog("Fractions.Cctv.Auto");

	private static string? TimerId;

	private const int VehicleBatchSizeMin = 20;

	private const int VehicleBatchSizeMax = 40;

	private const int TickBudgetMs = 8;

	private const int MaxFinesPerTick = 2;

	private static int _vehicleCursor;

	private static int _vehicleGen = -1;

	private static List<ExtVehicle> _vehicleSnapshot = new List<ExtVehicle>();

	private static List<DomeZone> _domeCache = new List<DomeZone>();

	private static int _domeCacheSectorCount = -1;

	private static DateTime _domeCacheAt = DateTime.MinValue;

	private const double DomeCacheTtlSeconds = 2.0;

	public static void Start()
	{
		if (string.IsNullOrEmpty(TimerId))
		{
			TimerId = Timers.Start("cctvAutoFine", 1000, Tick, isnapitask: true);
			FineService.WarmPlayerCooldowns();
			Log.Write("CCTV auto-fine monitor started (dome)");
		}
	}

	private static void Tick()
	{
		try
		{
			if (WorldBootGate.ShouldPauseBackgroundWorkers || MainThreadDispatcher.Health != MainThreadHealthState.Healthy || MainThreadDispatcher.CriticalDepth > 8 || MainThreadDispatcher.OldestCriticalAgeMs() > 100)
			{
				return;
			}
			DateTime now = DateTime.Now;
			List<DomeZone> domeZones = GetDomeZones(now);
			if (domeZones.Count == 0)
			{
				return;
			}
			(int, List<ExtVehicle>) tuple = VehicleWorldSnapshotCache.CaptureGeneration();
			if (tuple.Item1 != _vehicleGen || _vehicleSnapshot.Count == 0)
			{
				_vehicleGen = tuple.Item1;
				_vehicleSnapshot = tuple.Item2;
				_vehicleCursor = 0;
			}
			List<ExtVehicle> vehicleSnapshot = _vehicleSnapshot;
			if (vehicleSnapshot.Count == 0)
			{
				CctvSpeedTracker.Prune(now);
				return;
			}
			if (_vehicleCursor >= vehicleSnapshot.Count)
			{
				_vehicleCursor = 0;
			}
			double num = 4.5;
			if (num < 1.0)
			{
				num = 1.0;
			}
			int val = (int)Math.Ceiling((double)vehicleSnapshot.Count / num);
			int val2 = Math.Max(20, val);
			val2 = Math.Min(val2, 40);
			val2 = Math.Min(val2, vehicleSnapshot.Count);
			Stopwatch stopwatch = Stopwatch.StartNew();
			int num2 = 0;
			for (int i = 0; i < val2; i++)
			{
				if (stopwatch.ElapsedMilliseconds >= 8)
				{
					break;
				}
				if (_vehicleCursor >= vehicleSnapshot.Count)
				{
					_vehicleCursor = 0;
				}
				ExtVehicle extVehicle = vehicleSnapshot[_vehicleCursor++];
				try
				{
					if (extVehicle == null || !extVehicle.Exists || extVehicle.VehicleLocalData == null || !FineService.IsEligibleForSpeedFine(extVehicle))
					{
						continue;
					}
					Vector3 position = extVehicle.Position;
					DomeZone domeZone = FindDome(domeZones, position);
					uint lastSectorId = CctvSpeedTracker.GetLastSectorId(extVehicle.Value);
					uint sectorId = domeZone?.Id ?? 0;
					int num3 = CctvSpeedTracker.Update(extVehicle.Value, position, now, sectorId);
					if (num3 <= 160)
					{
						num3 = CctvSpeedTracker.GetLastSpeed(extVehicle.Value);
					}
					if (num3 <= 160)
					{
						continue;
					}
					uint num4 = 0u;
					if (domeZone != null)
					{
						num4 = domeZone.Id;
					}
					else if (lastSectorId != 0)
					{
						num4 = lastSectorId;
					}
					if (num4 != 0 && !SessionManager.IsSectorBusy(num4))
					{
						string text = ResolvePlate(extVehicle, extVehicle);
						if (text != null && FineService.IsValidPlate(text) && num2 < 2 && FineService.TryEnqueueAutoFine(num4, text, num3, extVehicle))
						{
							num2++;
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Tick vehicle Exception: {arg}");
				}
			}
			CctvSpeedTracker.Prune(now);
		}
		catch (Exception arg2)
		{
			Log.Write($"Tick Exception: {arg2}");
		}
	}

	private static List<DomeZone> GetDomeZones(DateTime now)
	{
		IReadOnlyList<CctvSectorData> sectors = Repository.GetSectors();
		int count = sectors.Count;
		if (_domeCache.Count > 0 && count == _domeCacheSectorCount && (now - _domeCacheAt).TotalSeconds < 2.0)
		{
			return _domeCache;
		}
		_domeCache = BuildDomeZones(sectors);
		_domeCacheSectorCount = count;
		_domeCacheAt = now;
		return _domeCache;
	}

	private static List<DomeZone> BuildDomeZones(IReadOnlyList<CctvSectorData> sectors)
	{
		List<DomeZone> list = new List<DomeZone>();
		foreach (CctvSectorData sector in sectors)
		{
			if (CctvPointsJsonHelper.HasVec3(sector.Dome))
			{
				CctvVec3 dome = sector.Dome;
				if (dome != null)
				{
					float num = 40f;
					list.Add(new DomeZone
					{
						Id = sector.Id,
						OriginX = dome.X,
						OriginY = dome.Y,
						RadiusSq = num * num
					});
				}
			}
		}
		return list;
	}

	private static DomeZone? FindDome(List<DomeZone> zones, Vector3 pos)
	{
		foreach (DomeZone zone in zones)
		{
			float num = pos.X - zone.OriginX;
			float num2 = pos.Y - zone.OriginY;
			if (num * num + num2 * num2 <= zone.RadiusSq)
			{
				return zone;
			}
		}
		return null;
	}

	private static string? ResolvePlate(ExtVehicle ext, Vehicle vehicle)
	{
		try
		{
			VehicleLocalData vehicleLocalData = ext.VehicleLocalData;
			if (vehicleLocalData != null && !string.IsNullOrWhiteSpace(vehicleLocalData.NumberPlate) && !vehicleLocalData.NumberPlate.Equals("null", StringComparison.OrdinalIgnoreCase))
			{
				return vehicleLocalData.NumberPlate;
			}
		}
		catch
		{
		}
		try
		{
			if (!string.IsNullOrWhiteSpace(vehicle.NumberPlate))
			{
				return vehicle.NumberPlate;
			}
		}
		catch
		{
		}
		return null;
	}
}
