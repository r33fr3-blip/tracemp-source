using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class DurableDisconnectSave
{
	private sealed class PendingEntry
	{
		public DisconnectSaveSnapshot Snapshot;

		public long Version;

		public long CapturedVersion;

		public int Capturing;

		public int Attempts;

		public long NextAttempt;

		public int Terminal;

		public PendingEntry(DisconnectSaveSnapshot snapshot)
		{
			Snapshot = snapshot;
			Version = 1L;
		}

		public void Replace(DisconnectSaveSnapshot snapshot)
		{
			Volatile.Write(ref Snapshot, snapshot);
			Interlocked.Increment(ref Version);
			Interlocked.Exchange(ref NextAttempt, 0L);
		}
	}

	private static readonly nLog Log = new nLog("Players.DurableDisconnectSave");

	private static readonly object PendingLock = new object();

	private static readonly ConcurrentDictionary<string, PendingEntry> Pending = new ConcurrentDictionary<string, PendingEntry>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, byte> Inflight = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	private static readonly Timer RetryTimer = new Timer((object? _) =>
	{
		TryDrainAll();
	}, null, 1000, 1000);

	private const int Capacity = 8192;

	private static readonly HashSet<string> Sessions = new HashSet<string>(StringComparer.Ordinal);

	private static int _active;

	private static int _activeCapture;

	private static long _nextAccountSessionId;

	private static int _unsavedOnShutdown;

	private static long _completed;

	private static long _failed;

	private static long _retried;

	public static int PendingCount => Pending.Count;

	public static int InFlightCount => Inflight.Count + Volatile.Read(in _activeCapture);

	public static int UnsavedOnShutdown => Volatile.Read(in _unsavedOnShutdown);

	public static long Completed => Interlocked.Read(in _completed);

	public static long Failed => Interlocked.Read(in _failed);

	public static long Retried => Interlocked.Read(in _retried);

	public static long OldestPendingAgeMs
	{
		get
		{
			long tickCount = Environment.TickCount64;
			long num = 0L;
			foreach (PendingEntry value in Pending.Values)
			{
				long num2 = Math.Max(0L, tickCount - Volatile.Read(in value.Snapshot).EnqueuedAtTick);
				if (num2 > num)
				{
					num = num2;
				}
			}
			return num;
		}
	}

	private static string AccountReservationKey(long sessionId)
	{
		return $"account-session:{sessionId}";
	}

	public static long TryReserveAccountSession(long accountId)
	{
		if (accountId <= 0)
		{
			return 0L;
		}
		lock (PendingLock)
		{
			if (Pending.Count + Sessions.Count >= 8192)
			{
				return 0L;
			}
			long num = Interlocked.Increment(ref _nextAccountSessionId);
			Sessions.Add(AccountReservationKey(num));
			return num;
		}
	}

	public static void ReleaseAccountSession(long sessionId)
	{
		if (sessionId <= 0)
		{
			return;
		}
		lock (PendingLock)
		{
			Sessions.Remove(AccountReservationKey(sessionId));
		}
	}

	public static bool TryReserveSession(int uuid, long sessionId, long accountSessionId = 0L)
	{
		string item = StableKey(uuid, sessionId);
		lock (PendingLock)
		{
			if (accountSessionId > 0)
			{
				return Sessions.Contains(AccountReservationKey(accountSessionId));
			}
			if (Sessions.Contains(item))
			{
				return true;
			}
			if (Pending.Count + Sessions.Count >= 8192)
			{
				return false;
			}
			Sessions.Add(item);
			return true;
		}
	}

	public static void ReleaseSession(int uuid, long sessionId)
	{
		lock (PendingLock)
		{
			Sessions.Remove(StableKey(uuid, sessionId));
		}
	}

	private static void Backoff(PendingEntry? entry, string key)
	{
		if (entry != null)
		{
			int failures = Math.Min(30, Interlocked.Increment(ref entry.Attempts));
			Interlocked.Exchange(ref entry.NextAttempt, Environment.TickCount64 + RetryBackoff.DelayMs(failures, key.GetHashCode()));
		}
	}

	public static string StableKey(int uuid, long economySessionId)
	{
		return $"character:{uuid}:session:{economySessionId}";
	}

	public static void Enqueue(DisconnectSaveSnapshot snapshot)
	{
		if (snapshot == null || (snapshot.Uuid <= 0 && snapshot.AccountId <= 0) || snapshot.SaveAsync == null)
		{
			return;
		}
		string text;
		if (snapshot.Uuid <= 0)
		{
			text = $"account:{snapshot.AccountId}:session:{((snapshot.ReservationSessionId > 0) ? snapshot.ReservationSessionId : snapshot.EconomySessionId)}";
		}
		else
		{
			text = ((snapshot.EconomySessionId > 0 || snapshot.ReservationSessionId <= 0) ? StableKey(snapshot.Uuid, snapshot.EconomySessionId) : $"character:{snapshot.Uuid}:account-session:{snapshot.ReservationSessionId}");
		}
		lock (PendingLock)
		{
			string item = ((snapshot.ReservationSessionId > 0) ? AccountReservationKey(snapshot.ReservationSessionId) : text);
			if (Pending.TryGetValue(text, out PendingEntry value))
			{
				if (Volatile.Read(in value.Terminal) != 0)
				{
					throw new InvalidOperationException("Cannot replace a snapshot awaiting review");
				}
				value.Replace(snapshot);
			}
			else
			{
				if (!Sessions.Contains(item) && Pending.Count + Sessions.Count >= 8192)
				{
					throw new InvalidOperationException("Disconnect persistence capacity exhausted");
				}
				Pending[text] = new PendingEntry(snapshot);
			}
			Sessions.Remove(text);
			Sessions.Remove(item);
		}
		TryDrain(text);
	}

	public static void TryDrainAll()
	{
		TryCaptureAll();
		foreach (string key in Pending.Keys)
		{
			TryDrain(key);
		}
	}

	public static void AcceptReviewedDatabase(string operationId)
	{
		lock (PendingLock)
		{
			foreach (KeyValuePair<string, PendingEntry> item in Pending)
			{
				if (item.Value.Snapshot.OperationId == operationId && Volatile.Read(in item.Value.Terminal) != 0)
				{
					Pending.TryRemove(item.Key, out PendingEntry _);
				}
			}
		}
	}

	public static async Task EnsureSavedBeforeCharacterLoadAsync(int uuid, CancellationToken ct)
	{
		DisconnectSaveJournal.RequireReviewed(uuid, 0L);
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { ct });
		budget.CancelAfter(TimeSpan.FromSeconds(30.0));
		while (Pending.Values.Any((PendingEntry entry) => entry.Snapshot.Uuid == uuid))
		{
			if (Pending.Values.Any((PendingEntry entry) => entry.Snapshot.Uuid == uuid && Volatile.Read(in entry.Terminal) != 0))
			{
				throw new InvalidOperationException("Unsaved character snapshot requires administrative review");
			}
			budget.Token.ThrowIfCancellationRequested();
			TryDrainAll();
			await Task.Delay(50, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task EnsureSavedBeforeAccountLoadAsync(long accountId, CancellationToken ct)
	{
		DisconnectSaveJournal.RequireReviewed(0, accountId);
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { ct });
		budget.CancelAfter(TimeSpan.FromSeconds(30.0));
		while (Pending.Values.Any((PendingEntry entry) => entry.Snapshot.AccountId == accountId))
		{
			if (Pending.Values.Any((PendingEntry entry) => entry.Snapshot.AccountId == accountId && Volatile.Read(in entry.Terminal) != 0))
			{
				throw new InvalidOperationException("Unsaved account snapshot requires administrative review");
			}
			budget.Token.ThrowIfCancellationRequested();
			TryDrainAll();
			await Task.Delay(50, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static void StopRetryTimer()
	{
		RetryTimer.Dispose();
	}

	public static int ReportShutdownUnsaved()
	{
		int count = Pending.Count;
		Interlocked.Exchange(ref _unsavedOnShutdown, count);
		if (count > 0)
		{
			Log.Write($"shutdown drain pending durable saves={count}", nLog.Type.Warn);
		}
		return count;
	}

	public static async Task<bool> DrainAllAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken))
	{
		long deadline = Environment.TickCount64 + Math.Max(1L, (long)timeout.TotalMilliseconds);
		while (!cancellationToken.IsCancellationRequested)
		{
			TryDrainAll();
			if (Pending.IsEmpty && Inflight.IsEmpty && Volatile.Read(in _activeCapture) == 0)
			{
				return true;
			}
			if (Environment.TickCount64 >= deadline)
			{
				return false;
			}
			await Task.Delay(25, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return false;
	}

	private static void TryDrain(string key)
	{
		if (!Pending.TryGetValue(key, out PendingEntry entry) || Volatile.Read(in entry.Terminal) != 0 || Environment.TickCount64 < Interlocked.Read(in entry.NextAttempt))
		{
			return;
		}
		TryCapture(key);
		lock (PendingLock)
		{
			if (Interlocked.Read(in entry.CapturedVersion) != entry.Version)
			{
				return;
			}
		}
		if (Interlocked.Increment(ref _active) > 4)
		{
			Interlocked.Decrement(ref _active);
		}
		else if (!Inflight.TryAdd(key, 0))
		{
			Interlocked.Decrement(ref _active);
		}
		else if (Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				while (Pending.TryGetValue(key, out entry))
				{
					DisconnectSaveSnapshot snap;
					long version;
					lock (PendingLock)
					{
						snap = entry.Snapshot;
						version = entry.Version;
						if (Interlocked.Read(in entry.CapturedVersion) != version)
						{
							break;
						}
					}
					PendingEntry value2;
					if (snap.SaveAsync == null)
					{
						Pending.TryRemove(key, out value2);
						break;
					}
					if (snap.CaptureAsync != null)
					{
						await snap.CaptureAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					PlayerSaveResult playerSaveResult = await snap.SaveAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					switch (playerSaveResult)
					{
					case PlayerSaveResult.Conflict:
					case PlayerSaveResult.Invalid:
						Volatile.Write(ref entry.Terminal, (int)playerSaveResult);
						DisconnectSaveJournal.NoteReview(snap.OperationId, snap.Uuid, snap.AccountId, playerSaveResult.ToString());
						Interlocked.Increment(ref _failed);
						Log.Write($"durable save requires review key={key} reason={playerSaveResult}; retained without SQL retry", nLog.Type.Error);
						return;
					default:
						Backoff(entry, key);
						Interlocked.Increment(ref _failed);
						Log.Write($"durable save pending key={key} result={playerSaveResult} attempts={entry.Attempts}", nLog.Type.Warn);
						return;
					case PlayerSaveResult.Saved:
					case PlayerSaveResult.Superseded:
						lock (PendingLock)
						{
							if (version != entry.Version)
							{
								Interlocked.Increment(ref _retried);
								break;
							}
							Pending.TryRemove(key, out value2);
						}
						Interlocked.Increment(ref _completed);
						return;
					}
				}
			}
			catch (OperationCanceledException)
			{
				Interlocked.Increment(ref _failed);
				Backoff(entry, key);
			}
			catch (Exception arg)
			{
				Interlocked.Increment(ref _failed);
				Backoff(entry, key);
				Log.Write($"durable save failed key={key}: {arg}");
			}
			finally
			{
				Inflight.TryRemove(key, out var _);
				Interlocked.Decrement(ref _active);
			}
		}, null, -1, default, 60000, TaskQueueWorkPolicy.MustRun, "TryDrain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DurableDisconnectSave.cs", 256) != TaskQueueAdmitResult.Accepted)
		{
			Inflight.TryRemove(key, out var _);
			Interlocked.Decrement(ref _active);
			Backoff(entry, key);
			Log.Write($"durable save admission rejected key={key} pending={Pending.Count}", nLog.Type.Warn);
		}
	}

	private static void TryCaptureAll()
	{
		if (Volatile.Read(in _activeCapture) >= 4)
		{
			return;
		}
		foreach (string key in Pending.Keys)
		{
			if (Volatile.Read(in _activeCapture) >= 4)
			{
				break;
			}
			TryCapture(key);
		}
	}

	private static void TryCapture(string key)
	{
		if (!Pending.TryGetValue(key, out PendingEntry entry) || Volatile.Read(in entry.Terminal) != 0 || Environment.TickCount64 < Interlocked.Read(in entry.NextAttempt))
		{
			return;
		}
		lock (PendingLock)
		{
			if (Interlocked.Read(in entry.CapturedVersion) == entry.Version)
			{
				return;
			}
		}
		if (Interlocked.CompareExchange(ref entry.Capturing, 1, 0) != 0)
		{
			return;
		}
		int num;
		do
		{
			num = Volatile.Read(in _activeCapture);
			if (num >= 4)
			{
				Volatile.Write(ref entry.Capturing, 0);
				return;
			}
		}
		while (Interlocked.CompareExchange(ref _activeCapture, num + 1, num) != num);
		DisconnectSaveSnapshot snapshot;
		long version;
		long capturedVersion;
		lock (PendingLock)
		{
			if (!Pending.TryGetValue(key, out PendingEntry value) || value != entry || Volatile.Read(in entry.Terminal) != 0 || Interlocked.Read(in entry.CapturedVersion) == entry.Version)
			{
				Volatile.Write(ref entry.Capturing, 0);
				Interlocked.Decrement(ref _activeCapture);
				return;
			}
			snapshot = entry.Snapshot;
			version = entry.Version;
			capturedVersion = Interlocked.Read(in entry.CapturedVersion);
		}
		Task.Run(async () =>
		{
			try
			{
				using CancellationTokenSource budget = new CancellationTokenSource(TimeSpan.FromSeconds(30.0));
				if (snapshot.CaptureAsync != null)
				{
					await snapshot.CaptureAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				Interlocked.CompareExchange(ref entry.CapturedVersion, version, capturedVersion);
			}
			catch (Exception arg)
			{
				Interlocked.Increment(ref _failed);
				lock (PendingLock)
				{
					if (entry.Version == version)
					{
						Backoff(entry, key);
					}
				}
				Log.Write($"durable capture failed key={key}: {arg}", nLog.Type.Warn);
			}
			finally
			{
				Volatile.Write(ref entry.Capturing, 0);
				Interlocked.Decrement(ref _activeCapture);
				TryDrain(key);
				TryCaptureAll();
			}
		});
	}

	public static string FormatMetrics()
	{
		return $"savePending={PendingCount} saveFlight={InFlightCount} saveOldest={OldestPendingAgeMs}ms saveOk={Completed} saveFail={Failed} saveRetry={Retried}";
	}
}
