using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Chars.Models;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class SlotRepairBatch
{
	private readonly struct Repair
	{
		public readonly string LocationName;

		public readonly string Location;

		public readonly int SlotId;

		public readonly InventoryItemData Item;

		public readonly int? SourceSlot;

		public string Key => $"{LocationName}|{Location}|{Item.SqlId}|{Item.LedgerRowVersion}|{SourceSlot}|{SlotId}";

		public long Bytes => 128 + (long)(Item.Data?.Length ?? 0) * 2L;

		public Repair(string locationName, string location, int slotId, InventoryItemData item, int? sourceSlot)
		{
			LocationName = locationName;
			Location = location;
			SlotId = slotId;
			Item = item;
			SourceSlot = sourceSlot;
		}
	}

	private static readonly ConcurrentDictionary<string, ConcurrentQueue<Repair>> Pending = new ConcurrentDictionary<string, ConcurrentQueue<Repair>>(StringComparer.Ordinal);

	private static readonly object PendingLock = new object();

	private static readonly ConcurrentDictionary<string, byte> Scheduled = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	private static readonly Timer RetryTimer = new Timer((object? _) =>
	{
		SchedulePending();
	}, null, TimeSpan.FromSeconds(1.0), TimeSpan.FromSeconds(1.0));

	private const int Capacity = 8192;

	private const int PerBagCapacity = 512;

	private const long ByteCapacity = 33554432L;

	private static readonly HashSet<string> PendingKeys = new HashSet<string>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, (int Failures, long Next)> Backoff = new ConcurrentDictionary<string, (int, long)>();

	private static int _active;

	private static long _bytes;

	private static long _rejected;

	private static long _persisted;

	private static long _failed;

	private static long _retried;

	private static void NoteFailure(string bag)
	{
		Backoff.AddOrUpdate(bag, (string _) => (Failures: 1, Next: Environment.TickCount64 + RetryBackoff.DelayMs(1, bag.GetHashCode())), (string _, (int Failures, long Next) previous) =>
		{
			int num = Math.Min(30, previous.Failures + 1);
			return (Failures: num, Next: Environment.TickCount64 + RetryBackoff.DelayMs(num, bag.GetHashCode()));
		});
	}

	public static void Enqueue(string locationName, string location, int slotId, InventoryItemData item, int? sourceSlot = null)
	{
		if (string.IsNullOrEmpty(locationName) || item == null)
		{
			return;
		}
		lock (PendingLock)
		{
			Repair repair = new Repair(locationName, location, slotId, item, sourceSlot);
			if (PendingKeys.Contains(repair.Key))
			{
				return;
			}
			if (PendingKeys.Count >= 8192 || repair.Bytes > 33554432 - _bytes || (Pending.TryGetValue(locationName, out ConcurrentQueue<Repair> value) && value.Count >= 512))
			{
				Interlocked.Increment(ref _rejected);
				throw new InvalidOperationException("Slot repair queue full; new repair was not accepted");
			}
			ConcurrentQueue<Repair> orAdd = Pending.GetOrAdd(locationName, (string _) => new ConcurrentQueue<Repair>());
			repair = new Repair(locationName, location, slotId, Clone(item), sourceSlot);
			orAdd.Enqueue(repair);
			PendingKeys.Add(repair.Key);
			_bytes += repair.Bytes;
		}
		LocationHydrationFlight.NoteSlotRepairBatched();
		Schedule(locationName);
	}

	private static void Schedule(string locationName)
	{
		if (!Backoff.TryGetValue(locationName, out (int, long) value) || Environment.TickCount64 >= value.Item2)
		{
			if (Interlocked.Increment(ref _active) > 4)
			{
				Interlocked.Decrement(ref _active);
			}
			else if (!Scheduled.TryAdd(locationName, 0))
			{
				Interlocked.Decrement(ref _active);
			}
			else if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					if (Pending.TryGetValue(locationName, out ConcurrentQueue<Repair> q))
					{
						while (true)
						{
							if (q.TryPeek(out var repair))
							{
								try
								{
									if (!(await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(repair.LocationName), async (CancellationToken token) =>
									{
										token.ThrowIfCancellationRequested();
										return await Repository.UpdateSqlItemDataAsync(repair.LocationName, repair.Location, repair.SlotId, repair.Item, ItemId.Debug, slotRepair: true, repair.SourceSlot).ConfigureAwait(continueOnCapturedContext: false);
									}, ct, $"slot-repair:{repair.LocationName}:{repair.SlotId}").ConfigureAwait(continueOnCapturedContext: false)))
									{
										NoteFailure(locationName);
									}
									else
									{
										lock (PendingLock)
										{
											if (q.TryDequeue(out var result))
											{
												PendingKeys.Remove(result.Key);
												_bytes -= result.Bytes;
												goto IL_0177;
											}
										}
									}
									goto end_IL_0054;
									IL_0177:
									Backoff.TryRemove(locationName, out (int, long) _);
									Interlocked.Increment(ref _persisted);
									continue;
									end_IL_0054:;
								}
								catch (Exception arg)
								{
									Interlocked.Increment(ref _failed);
									NoteFailure(locationName);
									new nLog("Chars.SlotRepairBatch").Write($"repair {locationName}: {arg}");
								}
							}
							break;
						}
						lock (PendingLock)
						{
							if (q.IsEmpty)
							{
								((ICollection<KeyValuePair<string, ConcurrentQueue<Repair>>>)Pending).Remove(new KeyValuePair<string, ConcurrentQueue<Repair>>(locationName, q));
							}
						}
					}
				}
				finally
				{
					Scheduled.TryRemove(locationName, out var _);
					Interlocked.Decrement(ref _active);
				}
			}, "slot-repair:" + locationName, default, 30000, TaskQueueWorkPolicy.MustRun, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\SlotRepairBatch.cs", 88) != TaskQueueAdmitResult.Accepted)
			{
				Scheduled.TryRemove(locationName, out var _);
				Interlocked.Decrement(ref _active);
				NoteFailure(locationName);
			}
		}
	}

	private static InventoryItemData Clone(InventoryItemData item)
	{
		return new InventoryItemData(item.SqlId, item.ItemId, item.Count, item.Data, item.Index)
		{
			Price = item.Price,
			LedgerRowVersion = item.LedgerRowVersion,
			Locked = item.Locked,
			SkinItemsPng = item.SkinItemsPng,
			ArmorSkinPreviewUrl = item.ArmorSkinPreviewUrl
		};
	}

	private static void SchedulePending()
	{
		foreach (KeyValuePair<string, ConcurrentQueue<Repair>> item in Pending)
		{
			if (!item.Value.IsEmpty)
			{
				Interlocked.Increment(ref _retried);
				Schedule(item.Key);
			}
		}
	}

	public static async Task<bool> DrainAllAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken))
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (stopwatch.Elapsed < timeout)
		{
			cancellationToken.ThrowIfCancellationRequested();
			SchedulePending();
			if (Pending.IsEmpty && Scheduled.IsEmpty)
			{
				return true;
			}
			await Task.Delay(25, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return Pending.IsEmpty && Scheduled.IsEmpty;
	}

	public static void StopRetryTimer()
	{
		RetryTimer.Dispose();
	}

	public static string FormatMetrics()
	{
		long num = 0L;
		foreach (ConcurrentQueue<Repair> value in Pending.Values)
		{
			num += value.Count;
		}
		return $"pending={num} bytes={Interlocked.Read(in _bytes)} rejected={Interlocked.Read(in _rejected)} flights={Scheduled.Count} persisted={Interlocked.Read(in _persisted)} failed={Interlocked.Read(in _failed)} retried={Interlocked.Read(in _retried)}";
	}
}
