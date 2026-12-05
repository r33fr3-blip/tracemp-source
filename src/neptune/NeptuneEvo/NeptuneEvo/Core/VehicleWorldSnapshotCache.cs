using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Core;

public static class VehicleWorldSnapshotCache
{
	public const int RefreshIntervalMs = 1000;

	public const int MaxStaleMs = 2000;

	private static readonly ConcurrentDictionary<int, ExtVehicle> ByHandle = new ConcurrentDictionary<int, ExtVehicle>();

	private static readonly ConcurrentDictionary<int, ExtVehicle> ByValue = new ConcurrentDictionary<int, ExtVehicle>();

	private static readonly ConcurrentDictionary<uint, ConcurrentDictionary<int, ExtVehicle>> ByDimension = new ConcurrentDictionary<uint, ConcurrentDictionary<int, ExtVehicle>>();

	private static readonly ConcurrentDictionary<int, uint> ValueToDim = new ConcurrentDictionary<int, uint>();

	private static List<ExtVehicle> _vehicles = new List<ExtVehicle>();

	private static int _generation;

	private static long _capturedAt;

	private static long _lastRefreshTick;

	private static long _maxObservedStaleMs;

	private static long _windowMaxStaleMs;

	private static readonly long[] _staleBuckets = new long[5];

	private static readonly long[] _windowStaleBuckets = new long[5];

	public static long MaxObservedStaleMs => Interlocked.Read(in _maxObservedStaleMs);

	public static int Generation => _generation;

	public static int Count => _vehicles.Count;

	public static long CapturedAtTick => _capturedAt;

	public static string FormatStaleDistribution()
	{
		return $"vehStale b0_250={Interlocked.Read(in _staleBuckets[0])} " + $"b250_500={Interlocked.Read(in _staleBuckets[1])} " + $"b500_1k={Interlocked.Read(in _staleBuckets[2])} " + $"b1k_2k={Interlocked.Read(in _staleBuckets[3])} " + $"b2kplus={Interlocked.Read(in _staleBuckets[4])} " + $"max={MaxObservedStaleMs}ms";
	}

	public static string ExportStaleWindowAndReset()
	{
		long num = Interlocked.Exchange(ref _windowStaleBuckets[0], 0L);
		long num2 = Interlocked.Exchange(ref _windowStaleBuckets[1], 0L);
		long num3 = Interlocked.Exchange(ref _windowStaleBuckets[2], 0L);
		long num4 = Interlocked.Exchange(ref _windowStaleBuckets[3], 0L);
		long num5 = Interlocked.Exchange(ref _windowStaleBuckets[4], 0L);
		long num6 = Interlocked.Exchange(ref _windowMaxStaleMs, 0L);
		return $"vehStaleWin b0_250={num} b250_500={num2} b500_1k={num3} b1k_2k={num4} b2kplus={num5} max={num6}ms";
	}

	private static void ObserveStaleBucket(long ageMs)
	{
		int num = ((ageMs >= 250) ? ((ageMs < 500) ? 1 : ((ageMs < 1000) ? 2 : ((ageMs < 2000) ? 3 : 4))) : 0);
		Interlocked.Increment(ref _staleBuckets[num]);
		Interlocked.Increment(ref _windowStaleBuckets[num]);
		if (ageMs > Interlocked.Read(in _windowMaxStaleMs))
		{
			Interlocked.Exchange(ref _windowMaxStaleMs, ageMs);
		}
	}

	public static void Register(ExtVehicle vehicle)
	{
		if (vehicle == null)
		{
			return;
		}
		try
		{
			if (!vehicle.Exists)
			{
				return;
			}
		}
		catch
		{
			return;
		}
		ushort value = vehicle.Handle.Value;
		int value2 = vehicle.Value;
		ByHandle[value] = vehicle;
		ByValue[value2] = vehicle;
		uint num = 0u;
		try
		{
			num = vehicle.Dimension;
		}
		catch
		{
			num = 0u;
		}
		SetDimensionIndex(value2, vehicle, num);
	}

	public static void Unregister(ExtVehicle vehicle)
	{
		if (vehicle == null)
		{
			return;
		}
		int num = -1;
		int num2 = -1;
		try
		{
			num = vehicle.Handle.Value;
		}
		catch
		{
		}
		try
		{
			num2 = vehicle.Value;
		}
		catch
		{
		}
		ExtVehicle value;
		if (num >= 0)
		{
			ByHandle.TryRemove(num, out value);
		}
		if (num2 < 0)
		{
			return;
		}
		ByValue.TryRemove(num2, out value);
		if (ValueToDim.TryRemove(num2, out var value2) && ByDimension.TryGetValue(value2, out ConcurrentDictionary<int, ExtVehicle> value3))
		{
			value3.TryRemove(num2, out value);
			if (value3.IsEmpty)
			{
				ByDimension.TryRemove(value2, out ConcurrentDictionary<int, ExtVehicle> _);
			}
		}
	}

	public static void UpdateDimension(ExtVehicle vehicle, uint dimension)
	{
		if (vehicle == null)
		{
			return;
		}
		int value;
		try
		{
			if (!vehicle.Exists)
			{
				return;
			}
			value = vehicle.Value;
		}
		catch
		{
			return;
		}
		ByHandle[vehicle.Handle.Value] = vehicle;
		ByValue[value] = vehicle;
		SetDimensionIndex(value, vehicle, dimension);
	}

	public static ExtVehicle? GetByHandle(int handle)
	{
		if (handle < 0)
		{
			return null;
		}
		if (!ByHandle.TryGetValue(handle, out ExtVehicle value))
		{
			return null;
		}
		return value;
	}

	public static ExtVehicle? GetByValue(int value)
	{
		if (value < 0)
		{
			return null;
		}
		if (!ByValue.TryGetValue(value, out ExtVehicle value2))
		{
			return null;
		}
		return value2;
	}

	public static IEnumerable<ExtVehicle> GetInDimension(uint dimension)
	{
		if (!ByDimension.TryGetValue(dimension, out ConcurrentDictionary<int, ExtVehicle> value) || value == null || value.IsEmpty)
		{
			return Array.Empty<ExtVehicle>();
		}
		return value.Values;
	}

	public static (int Generation, List<ExtVehicle> Vehicles) CaptureGeneration()
	{
		long tickCount = Environment.TickCount64;
		ObserveStaleAge(tickCount);
		if (Thread.CurrentThread.Name != "Main")
		{
			return (Generation: _generation, Vehicles: _vehicles);
		}
		long num = ((_capturedAt > 0) ? (tickCount - _capturedAt) : long.MaxValue);
		if (_vehicles.Count > 0 && num < 2000 && tickCount - _lastRefreshTick < 975)
		{
			return (Generation: _generation, Vehicles: _vehicles);
		}
		_lastRefreshTick = tickCount;
		RefreshMain(tickCount);
		return (Generation: _generation, Vehicles: _vehicles);
	}

	private static void ObserveStaleAge(long now)
	{
		if (_capturedAt > 0)
		{
			long num = now - _capturedAt;
			ObserveStaleBucket(num);
			if (num > Interlocked.Read(in _maxObservedStaleMs))
			{
				Interlocked.Exchange(ref _maxObservedStaleMs, num);
			}
		}
	}

	private static void RefreshMain(long now)
	{
		HashSet<int> hashSet = new HashSet<int>(ByValue.Count);
		List<ExtVehicle> list = new List<ExtVehicle>(ByValue.Count);
		foreach (KeyValuePair<int, ExtVehicle> item in ByValue)
		{
			ExtVehicle value = item.Value;
			if (value == null)
			{
				continue;
			}
			try
			{
				if (value.Exists)
				{
					hashSet.Add(item.Key);
					SyncDimension(value);
					list.Add(value);
				}
			}
			catch
			{
			}
		}
		Publish(list, hashSet, now);
	}

	private static void Publish(List<ExtVehicle> list, HashSet<int> liveValues, long now)
	{
		PruneMissing(liveValues);
		_vehicles = list;
		_generation++;
		_capturedAt = now;
	}

	private static void PruneMissing(HashSet<int> liveValues)
	{
		foreach (int key in ByValue.Keys)
		{
			if (liveValues.Contains(key) || !ByValue.TryRemove(key, out ExtVehicle value))
			{
				continue;
			}
			ExtVehicle value2;
			try
			{
				ByHandle.TryRemove(value.Handle.Value, out value2);
			}
			catch
			{
			}
			if (ValueToDim.TryRemove(key, out var value3) && ByDimension.TryGetValue(value3, out ConcurrentDictionary<int, ExtVehicle> value4))
			{
				value4.TryRemove(key, out value2);
				if (value4.IsEmpty)
				{
					ByDimension.TryRemove(value3, out ConcurrentDictionary<int, ExtVehicle> _);
				}
			}
		}
	}

	private static void SyncDimension(ExtVehicle vehicle)
	{
		uint num = 0u;
		try
		{
			num = vehicle.Dimension;
		}
		catch
		{
			return;
		}
		SetDimensionIndex(vehicle.Value, vehicle, num);
	}

	private static void SetDimensionIndex(int value, ExtVehicle vehicle, uint dimension)
	{
		if (ValueToDim.TryGetValue(value, out var value2) && value2 != dimension && ByDimension.TryGetValue(value2, out ConcurrentDictionary<int, ExtVehicle> value3))
		{
			value3.TryRemove(value, out var _);
			if (value3.IsEmpty)
			{
				ByDimension.TryRemove(value2, out ConcurrentDictionary<int, ExtVehicle> _);
			}
		}
		ValueToDim[value] = dimension;
		ByDimension.GetOrAdd(dimension, (uint _) => new ConcurrentDictionary<int, ExtVehicle>())[value] = vehicle;
	}
}
