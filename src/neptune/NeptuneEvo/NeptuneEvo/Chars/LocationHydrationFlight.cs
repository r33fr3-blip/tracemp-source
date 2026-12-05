using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class LocationHydrationFlight
{
	private sealed class Flight
	{
		public int State;

		public readonly TaskCompletionSource<bool> Tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

		public int Waiters;

		public long FinishedTick;
	}

	private static readonly nLog Log = new nLog("Chars.LocationHydrationFlight");

	private static readonly ConcurrentDictionary<string, Flight> Flights = new ConcurrentDictionary<string, Flight>(StringComparer.Ordinal);

	private const int RetryCooldownMs = 5000;

	private const int NotLoaded = 0;

	private const int Loading = 1;

	private const int Ready = 2;

	private const int Failed = 3;

	private static long _hydrateFlights;

	private static long _hydrateWaiters;

	private static long _openCoalesced;

	private static long _openStaleCancelled;

	private static long _slotRepairBatched;

	private static long _payloadCacheHit;

	public static long HydrateFlights => Interlocked.Read(in _hydrateFlights);

	public static long HydrateWaiters => Interlocked.Read(in _hydrateWaiters);

	public static long OpenCoalesced => Interlocked.Read(in _openCoalesced);

	public static long OpenStaleCancelled => Interlocked.Read(in _openStaleCancelled);

	public static long SlotRepairBatched => Interlocked.Read(in _slotRepairBatched);

	public static long PayloadCacheHit => Interlocked.Read(in _payloadCacheHit);

	public static void NoteOpenCoalesced()
	{
		Interlocked.Increment(ref _openCoalesced);
	}

	public static void NoteOpenStaleCancelled()
	{
		Interlocked.Increment(ref _openStaleCancelled);
	}

	public static void NoteSlotRepairBatched()
	{
		Interlocked.Increment(ref _slotRepairBatched);
	}

	public static void NotePayloadCacheHit()
	{
		Interlocked.Increment(ref _payloadCacheHit);
	}

	public static Task<bool> EnsureAsync(string locationName, Func<bool> loadSync)
	{
		if (string.IsNullOrEmpty(locationName) || loadSync == null)
		{
			return Task.FromResult(result: false);
		}
		Flight flight = Flights.GetOrAdd(locationName, (string _) => new Flight());
		Interlocked.Increment(ref flight.Waiters);
		Interlocked.Increment(ref _hydrateWaiters);
		int num = Volatile.Read(in flight.State);
		if (num == 2 && flight.Tcs.Task.IsCompleted)
		{
			return CompleteWaiterAsync(flight, Task.FromResult(result: true));
		}
		if (num == 3 && flight.Tcs.Task.IsCompleted)
		{
			if (Environment.TickCount64 - Interlocked.Read(in flight.FinishedTick) < 5000)
			{
				return CompleteWaiterAsync(flight, Task.FromResult(result: false));
			}
			Flight flight2 = new Flight();
			if (Flights.TryUpdate(locationName, flight2, flight))
			{
				flight = flight2;
			}
		}
		if (Interlocked.CompareExchange(ref flight.State, 1, 0) == 0)
		{
			Interlocked.Increment(ref _hydrateFlights);
			Flight local = flight;
			if (Trigger.SetBulkTask((CancellationToken _ct) =>
			{
				bool ok = false;
				try
				{
					ok = loadSync();
				}
				catch (Exception arg)
				{
					Log.Write($"hydrate {locationName}: {arg}");
				}
				Finish(locationName, local, ok);
				return Task.CompletedTask;
			}, null, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "EnsureAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\LocationHydrationFlight.cs", 78) != TaskQueueAdmitResult.Accepted)
			{
				Finish(locationName, local, ok: false);
			}
		}
		return CompleteWaiterAsync(flight, flight.Tcs.Task);
	}

	private static async Task<bool> CompleteWaiterAsync(Flight flight, Task<bool> task)
	{
		try
		{
			return await task.ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			Interlocked.Decrement(ref flight.Waiters);
			Interlocked.Decrement(ref _hydrateWaiters);
		}
	}

	private static void Finish(string locationName, Flight flight, bool ok)
	{
		Interlocked.Exchange(ref flight.FinishedTick, Environment.TickCount64);
		Volatile.Write(ref flight.State, ok ? 2 : 3);
		flight.Tcs.TrySetResult(ok);
		Task.Delay(5000).ContinueWith((Task _) => ((ICollection<KeyValuePair<string, Flight>>)Flights).Remove(new KeyValuePair<string, Flight>(locationName, flight)), TaskScheduler.Default);
	}

	public static void Invalidate(string locationName)
	{
		if (!string.IsNullOrEmpty(locationName))
		{
			Flights.TryRemove(locationName, out Flight _);
		}
	}

	public static string FormatMetrics()
	{
		return $"hydrate_flights={HydrateFlights} hydrate_waiters={HydrateWaiters} open_coalesced={OpenCoalesced} open_stale_cancelled={OpenStaleCancelled} slot_repair_batched={SlotRepairBatched} payload_cache_hit={PayloadCacheHit}";
	}
}
