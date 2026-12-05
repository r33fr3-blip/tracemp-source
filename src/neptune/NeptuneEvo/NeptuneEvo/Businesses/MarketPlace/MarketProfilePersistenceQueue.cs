using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace;

public static class MarketProfilePersistenceQueue
{
	private sealed class CompletedWatermark
	{
		public long Generation;

		public long Revision;
	}

	private enum PersistOutcome
	{
		Succeeded,
		Deleted,
		CasMiss,
		Stale
	}

	private static readonly ConcurrentDictionary<int, MarketProfilePersistRequest> Pending = new ConcurrentDictionary<int, MarketProfilePersistRequest>();

	private static readonly AsyncKeyedGate Gates = new AsyncKeyedGate();

	public const int SqlDrainConcurrency = 4;

	private static readonly SemaphoreSlim SqlDrainGate = new SemaphoreSlim(4, 4);

	private static int _activeSqlDrains;

	private static readonly ConcurrentDictionary<int, long> Generations = new ConcurrentDictionary<int, long>();

	private static readonly ConcurrentDictionary<int, byte> Purging = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, long> ResurrectBlocked = new ConcurrentDictionary<int, long>();

	private static readonly ConcurrentDictionary<int, byte> DrainOwners = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, string> LastFaults = new ConcurrentDictionary<int, string>();

	private static readonly BoundedTtlCache<int, CompletedWatermark> CompletedRevisions = new BoundedTtlCache<int, CompletedWatermark>(8192);

	private static readonly object CompletedSync = new object();

	private static DurableOperationJournal QuarantineJournal = new DurableOperationJournal(Path.Combine(Environment.GetEnvironmentVariable("TRACE_DURABLE_STATE_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "durable-state"), "market-profile-quarantine"));

	private static readonly ConcurrentDictionary<int, string> Quarantined = new ConcurrentDictionary<int, string>();

	private static readonly Lazy<Task> QuarantineRecovery = new Lazy<Task>(RecoverQuarantineAsync);

	private static readonly ConcurrentDictionary<int, byte> RecoveredQuarantines = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, string> QuarantineAwaitingAck = new ConcurrentDictionary<int, string>();

	private static readonly ConcurrentDictionary<int, int> RetryAttempts = new ConcurrentDictionary<int, int>();

	private static readonly object PendingAdmission = new object();

	private static readonly ConcurrentDictionary<int, byte> ProfileReservations = new ConcurrentDictionary<int, byte>();

	private static int AcceptedProfileLimit = 8192;

	private static int _started;

	private static int _activeDrains;

	private static long _shutdownGeneration;

	private static int _enqueueInFlight;

	public static int ActiveGateCount => Gates.Count;

	public static int ActiveSqlDrainCount => Volatile.Read(in _activeSqlDrains);

	public static int QuarantinedCount => Quarantined.Count;

	public static int CompletedMetadataCount => CompletedRevisions.Count;

	public static int AcceptedProfileCount => ProfileReservations.Count;

	public static void ConfigureQuarantineDirectory(string directory)
	{
		if (Volatile.Read(in _started) != 0 || QuarantineRecovery.IsValueCreated || !DrainOwners.IsEmpty)
		{
			throw new InvalidOperationException("Configure market quarantine before starting persistence");
		}
		QuarantineJournal = new DurableOperationJournal(directory);
	}

	private static async Task RecoverQuarantineAsync()
	{
		foreach (JournalOperation item in await QuarantineJournal.ReadPendingAsync(8192).ConfigureAwait(continueOnCapturedContext: false))
		{
			MarketProfilePersistSnapshot marketProfilePersistSnapshot = JsonConvert.DeserializeObject<MarketProfilePersistSnapshot>(item.PayloadJson);
			if (marketProfilePersistSnapshot == null || marketProfilePersistSnapshot.Uuid <= 0)
			{
				throw new InvalidOperationException("Invalid market quarantine snapshot");
			}
			lock (PendingAdmission)
			{
				ProfileReservations.TryAdd(marketProfilePersistSnapshot.Uuid, 0);
			}
			Quarantined[marketProfilePersistSnapshot.Uuid] = item.OperationId;
			RecoveredQuarantines[marketProfilePersistSnapshot.Uuid] = 0;
			LastFaults[marketProfilePersistSnapshot.Uuid] = "Permanent SQL error: inspect market-profile-quarantine before retry";
		}
	}

	public static async Task<bool> RetryQuarantinedAsync(int uuid, bool recoveredDataReconciled = false)
	{
		await QuarantineRecovery.Value.ConfigureAwait(continueOnCapturedContext: false);
		if (!Quarantined.TryGetValue(uuid, out string value))
		{
			return false;
		}
		if (RecoveredQuarantines.ContainsKey(uuid) && !recoveredDataReconciled)
		{
			throw new InvalidOperationException("Reconcile disk snapshot against SQL before releasing recovered market quarantine");
		}
		if (!Pending.ContainsKey(uuid))
		{
			throw new InvalidOperationException("No accepted current profile request to resume");
		}
		RecoveredQuarantines.TryRemove(uuid, out var _);
		QuarantineAwaitingAck[uuid] = value;
		Quarantined.TryRemove(uuid, out string value3);
		LastFaults.TryRemove(uuid, out value3);
		RetryAttempts.TryRemove(uuid, out var _);
		EnsureDrain(uuid);
		return true;
	}

	private static bool IsPermanent(Exception error)
	{
		if (error is MySqlException ex)
		{
			if (ex.Number != 1406 && ex.Number != 1366 && ex.Number != 1264 && ex.Number != 3819)
			{
				return ex.Number == 4025;
			}
			return true;
		}
		return false;
	}

	public static bool IsRageMainThread()
	{
		return string.Equals(Thread.CurrentThread.Name, "Main", StringComparison.Ordinal);
	}

	public static void Start(int acceptedProfileLimit = 8192)
	{
		if (acceptedProfileLimit <= 0 || ProfileReservations.Count > acceptedProfileLimit)
		{
			throw new ArgumentOutOfRangeException("acceptedProfileLimit");
		}
		AcceptedProfileLimit = acceptedProfileLimit;
		Interlocked.Exchange(ref _started, 1);
	}

	public static void Stop()
	{
		Interlocked.Increment(ref _shutdownGeneration);
		Interlocked.Exchange(ref _started, 0);
	}

	private static bool IsDrainIdle()
	{
		if (!Pending.IsEmpty)
		{
			return false;
		}
		if (!LastFaults.IsEmpty)
		{
			return false;
		}
		if (Volatile.Read(in _activeDrains) != 0)
		{
			return false;
		}
		if (Volatile.Read(in _enqueueInFlight) != 0)
		{
			return false;
		}
		if (Pending.IsEmpty)
		{
			return LastFaults.IsEmpty;
		}
		return false;
	}

	public static async Task<MarketProfileFlushResult> StopAndDrainAsync(int timeoutMs)
	{
		Interlocked.Increment(ref _shutdownGeneration);
		Interlocked.Exchange(ref _started, 0);
		DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(0, timeoutMs));
		while (DateTime.UtcNow < deadline)
		{
			foreach (int item in Pending.Keys.ToList())
			{
				EnsureDrain(item);
			}
			if (IsDrainIdle())
			{
				return MarketProfileFlushResult.Completed;
			}
			await Task.Delay(20).ConfigureAwait(continueOnCapturedContext: false);
		}
		foreach (int item2 in Pending.Keys.ToList())
		{
			EnsureDrain(item2);
		}
		if (IsDrainIdle())
		{
			return MarketProfileFlushResult.Completed;
		}
		return MarketProfileFlushResult.TimedOut;
	}

	public static long GetGeneration(int uuid)
	{
		if (uuid <= 0 || !Generations.TryGetValue(uuid, out var value))
		{
			return 0L;
		}
		return value;
	}

	public static bool IsPurging(int uuid)
	{
		if (uuid > 0)
		{
			return Purging.ContainsKey(uuid);
		}
		return false;
	}

	public static bool IsResurrectBlocked(int uuid)
	{
		if (uuid > 0)
		{
			return ResurrectBlocked.ContainsKey(uuid);
		}
		return false;
	}

	public static void ClearResurrectBlock(int uuid)
	{
		if (uuid > 0)
		{
			ResurrectBlocked.TryRemove(uuid, out var _);
		}
	}

	public static void AllowPersistCreate(int uuid)
	{
		ClearResurrectBlock(uuid);
	}

	public static void BlockResurrect(int uuid, long generation = 0L)
	{
		if (uuid > 0)
		{
			ResurrectBlocked[uuid] = ((generation > 0) ? generation : GetGeneration(uuid));
		}
	}

	public static long BeginPurge(int uuid)
	{
		if (uuid <= 0)
		{
			return 0L;
		}
		Pending.TryRemove(uuid, out MarketProfilePersistRequest _);
		LastFaults.TryRemove(uuid, out string _);
		if (Purging.ContainsKey(uuid))
		{
			return GetGeneration(uuid);
		}
		Purging[uuid] = 0;
		long num = Generations.AddOrUpdate(uuid, 1L, (int _, long current) => current + 1);
		BlockResurrect(uuid, num);
		return num;
	}

	public static void EndPurge(int uuid)
	{
		if (uuid > 0)
		{
			Purging.TryRemove(uuid, out var _);
		}
	}

	public static void RunExclusive(int uuid, Action body, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uuid <= 0 || body == null)
		{
			return;
		}
		if (IsRageMainThread())
		{
			throw new InvalidOperationException($"MarketProfilePersistenceQueue.RunExclusive({uuid}) cannot run on the main thread");
		}
		using CancellationTokenSource cancellationTokenSource = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(cancellationTokenSource.Token))
		{
			using IDisposable disposable = Gates.TryAcquireAsync(uuid.ToString(CultureInfo.InvariantCulture), 30000, cancellationTokenSource.Token).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
				.GetResult();
			if (disposable == null)
			{
				throw new TimeoutException("Marketplace profile gate acquisition timed out");
			}
			cancellationTokenSource.Token.ThrowIfCancellationRequested();
			body();
		}
	}

	public static Task RunExclusiveAsync(int uuid, Func<Task> body, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uuid <= 0 || body == null)
		{
			return Task.CompletedTask;
		}
		if (IsRageMainThread())
		{
			return Task.Run(() => RunExclusiveAsyncCore(uuid, body, cancellationToken));
		}
		return RunExclusiveAsyncCore(uuid, body, cancellationToken);
	}

	private static async Task RunExclusiveAsyncCore(int uuid, Func<Task> body, CancellationToken cancellationToken)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			using IDisposable lease = await Gates.TryAcquireAsync(uuid.ToString(CultureInfo.InvariantCulture), 30000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			if (lease == null)
			{
				throw new TimeoutException("Marketplace profile gate acquisition timed out");
			}
			budget.Token.ThrowIfCancellationRequested();
			await body().ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void UpsertPendingRequest(MarketProfilePersistRequest request)
	{
		if (request == null || request.Uuid <= 0 || request.RequestedRevision <= 0)
		{
			return;
		}
		int uuid = request.Uuid;
		long requestedRevision = request.RequestedRevision;
		long generation = request.Generation;
		bool preferDeleteWhenEmpty = request.PreferDeleteWhenEmpty;
		lock (PendingAdmission)
		{
			if (!ProfileReservations.ContainsKey(request.Uuid))
			{
				if (ProfileReservations.Count >= AcceptedProfileLimit)
				{
					throw new InvalidOperationException("Marketplace persistence capacity exhausted; request was not accepted");
				}
				ProfileReservations[request.Uuid] = 0;
			}
			Pending.AddOrUpdate(uuid, (int _) => new MarketProfilePersistRequest
			{
				Uuid = uuid,
				RequestedRevision = requestedRevision,
				Generation = generation,
				PreferDeleteWhenEmpty = preferDeleteWhenEmpty
			}, (int _, MarketProfilePersistRequest existing) =>
			{
				if (existing.Generation != generation)
				{
					existing.Generation = generation;
					existing.RequestedRevision = requestedRevision;
					existing.PreferDeleteWhenEmpty = preferDeleteWhenEmpty;
					return existing;
				}
				if (requestedRevision > existing.RequestedRevision)
				{
					existing.RequestedRevision = requestedRevision;
				}
				if (preferDeleteWhenEmpty)
				{
					existing.PreferDeleteWhenEmpty = true;
				}
				return existing;
			});
		}
	}

	public static void Enqueue(int uuid, long requestedRevision, long generation, bool preferDeleteWhenEmpty = false)
	{
		if (uuid <= 0 || requestedRevision <= 0)
		{
			return;
		}
		Interlocked.Increment(ref _enqueueInFlight);
		try
		{
			long num = Volatile.Read(in _shutdownGeneration);
			if (Volatile.Read(in _started) != 0 && !IsPurging(uuid) && GetGeneration(uuid) == generation)
			{
				UpsertPendingRequest(new MarketProfilePersistRequest
				{
					Uuid = uuid,
					RequestedRevision = requestedRevision,
					Generation = generation,
					PreferDeleteWhenEmpty = preferDeleteWhenEmpty
				});
				if (Volatile.Read(in _shutdownGeneration) == num)
				{
					EnsureDrain(uuid);
				}
			}
		}
		finally
		{
			Interlocked.Decrement(ref _enqueueInFlight);
		}
	}

	public static Task FlushAsync(int timeoutMs = 15000)
	{
		return AwaitPersistAsync(0, timeoutMs);
	}

	public static Task FlushUuidAsync(int uuid, int timeoutMs = 15000)
	{
		return RequirePersistAsync(uuid, timeoutMs);
	}

	public static Task AwaitDrainAsync(int uuid, int timeoutMs = 15000)
	{
		return RequirePersistAsync(uuid, timeoutMs);
	}

	public static async Task RequirePersistAsync(int uuid, int timeoutMs = 15000)
	{
		switch (await AwaitPersistAsync(uuid, timeoutMs).ConfigureAwait(continueOnCapturedContext: false))
		{
		case MarketProfileFlushResult.Completed:
			return;
		case MarketProfileFlushResult.TimedOut:
			throw new TimeoutException($"marketplace profile persist timeout uuid={uuid}");
		}
		string text = ((uuid > 0 && LastFaults.TryGetValue(uuid, out string value)) ? value : null);
		throw new InvalidOperationException(string.Format("marketplace profile persist faulted uuid={0}: {1}", uuid, text ?? "unknown"));
	}

	public static async Task RequirePersistAsync(int uuid, long revision, long generation, int timeoutMs = 15000)
	{
		if (uuid <= 0 || revision <= 0)
		{
			await RequirePersistAsync(uuid, timeoutMs).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			if (GetCompletedRevision(uuid, generation) >= revision)
			{
				return;
			}
			Enqueue(uuid, revision, generation);
			DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(0, timeoutMs));
			while (DateTime.UtcNow < deadline)
			{
				if (LastFaults.TryGetValue(uuid, out string value))
				{
					throw new InvalidOperationException($"marketplace profile persist faulted uuid={uuid} rev={revision}: {value}");
				}
				if (GetCompletedRevision(uuid, generation) >= revision)
				{
					return;
				}
				await Task.Delay(20).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (LastFaults.TryGetValue(uuid, out string value2))
			{
				throw new InvalidOperationException($"marketplace profile persist faulted uuid={uuid} rev={revision}: {value2}");
			}
			if (GetCompletedRevision(uuid, generation) < revision)
			{
				throw new TimeoutException($"marketplace profile persist timeout uuid={uuid} rev={revision} gen={generation}");
			}
		}
	}

	public static async Task<MarketProfileFlushResult> AwaitPersistAsync(int uuid, int timeoutMs = 15000)
	{
		if (uuid > 0 && Pending.ContainsKey(uuid))
		{
			EnsureDrain(uuid);
		}
		DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(0, timeoutMs));
		while (DateTime.UtcNow < deadline)
		{
			if (uuid > 0)
			{
				if (LastFaults.ContainsKey(uuid))
				{
					return MarketProfileFlushResult.Faulted;
				}
				if (!Pending.ContainsKey(uuid) && !IsUuidDraining(uuid))
				{
					return MarketProfileFlushResult.Completed;
				}
			}
			else if (IsDrainIdle())
			{
				return MarketProfileFlushResult.Completed;
			}
			await Task.Delay(20).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (uuid > 0 && LastFaults.ContainsKey(uuid))
		{
			return MarketProfileFlushResult.Faulted;
		}
		if (uuid > 0)
		{
			if (!Pending.ContainsKey(uuid) && !IsUuidDraining(uuid))
			{
				return MarketProfileFlushResult.Completed;
			}
			return MarketProfileFlushResult.TimedOut;
		}
		if (IsDrainIdle())
		{
			return MarketProfileFlushResult.Completed;
		}
		return MarketProfileFlushResult.TimedOut;
	}

	private static long GetCompletedRevision(int uuid, long generation)
	{
		if (CompletedRevisions.TryGet(uuid, out CompletedWatermark value) && value.Generation == generation)
		{
			return value.Revision;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			UserProfile value2;
			return (Manager.UserProfiles.TryGetValue(uuid, out value2) && value2.Generation == generation) ? value2.LastAckedRevision : 0;
		}
	}

	private static void MarkCompleted(int uuid, long generation, long revision)
	{
		if (uuid <= 0 || generation < 0 || revision <= 0 || GetGeneration(uuid) != generation)
		{
			return;
		}
		lock (CompletedSync)
		{
			if (!CompletedRevisions.TryGet(uuid, out CompletedWatermark value) || value.Generation <= generation)
			{
				CompletedRevisions.Put(uuid, new CompletedWatermark
				{
					Generation = generation,
					Revision = ((value != null && value.Generation == generation) ? Math.Max(value.Revision, revision) : revision)
				}, TimeSpan.FromMinutes(30.0));
			}
		}
	}

	private static bool IsUuidDraining(int uuid)
	{
		return DrainOwners.ContainsKey(uuid);
	}

	private static void EnsureDrain(int uuid)
	{
		if (uuid <= 0 || Quarantined.ContainsKey(uuid) || !DrainOwners.TryAdd(uuid, 0))
		{
			return;
		}
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			DrainOwnedAsync(uuid);
		}
	}

	private static async Task DrainOwnedAsync(int uuid)
	{
		Interlocked.Increment(ref _activeDrains);
		bool acquired = false;
		bool sqlSlotAcquired = false;
		int retryDelayMs = 0;
		IDisposable gateLease = null;
		int value2;
		try
		{
			_ = 7;
			try
			{
				await QuarantineRecovery.Value.ConfigureAwait(continueOnCapturedContext: false);
				if (Quarantined.ContainsKey(uuid))
				{
					goto end_IL_0059;
				}
				using (CancellationTokenSource budget = SqlExecutionScope.CreateBudget())
				{
					using (SqlExecutionScope.Enter(budget.Token))
					{
						try
						{
							if (!(await SqlDrainGate.WaitAsync(30000, budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new TimeoutException("Marketplace global SQL drain admission timed out");
							}
							sqlSlotAcquired = true;
							Interlocked.Increment(ref _activeSqlDrains);
							gateLease = await Gates.TryAcquireAsync(uuid.ToString(CultureInfo.InvariantCulture), 30000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							if (gateLease == null)
							{
								throw new TimeoutException("Marketplace profile drain gate acquisition timed out");
							}
							acquired = true;
						}
						catch (Exception ex)
						{
							LastFaults[uuid] = ex.Message;
							retryDelayMs = RetryBackoff.DelayMs(RetryAttempts.AddOrUpdate(uuid, 1, (int _, int attempts) => Math.Min(32, attempts + 1)), uuid);
							Console.WriteLine($"[MarketPlace] PersistQueue uuid={uuid}: {ex}");
						}
						if (!acquired)
						{
							return;
						}
						MarketProfilePersistRequest inFlight = null;
						MarketProfilePersistSnapshot failedSnapshot = null;
						string value4;
						try
						{
							MarketProfilePersistRequest value;
							while (Pending.TryRemove(uuid, out value))
							{
								inFlight = value;
								budget.Token.ThrowIfCancellationRequested();
								if (IsPurging(uuid) || GetGeneration(uuid) != value.Generation)
								{
									inFlight = null;
									continue;
								}
								MarketProfilePersistSnapshot snapshot = await SnapshotOnMainAsync(value).ConfigureAwait(continueOnCapturedContext: false);
								if (snapshot == null)
								{
									inFlight = null;
									continue;
								}
								failedSnapshot = snapshot;
								PersistOutcome outcome = await PersistSqlAsync(snapshot).ConfigureAwait(continueOnCapturedContext: false);
								await ApplyOutcomeOnMainAsync(snapshot, outcome).ConfigureAwait(continueOnCapturedContext: false);
								RetryAttempts.TryRemove(uuid, out value2);
								if (outcome == PersistOutcome.Succeeded || outcome == PersistOutcome.Deleted)
								{
									if (QuarantineAwaitingAck.TryGetValue(uuid, out string value3))
									{
										await QuarantineJournal.AcknowledgeAsync(value3).ConfigureAwait(continueOnCapturedContext: false);
										QuarantineAwaitingAck.TryRemove(uuid, out value4);
									}
									MarkCompleted(uuid, snapshot.Generation, snapshot.Revision);
								}
								inFlight = null;
							}
							LastFaults.TryRemove(uuid, out value4);
						}
						catch (Exception ex2)
						{
							if (inFlight != null && !IsPurging(uuid) && GetGeneration(uuid) == inFlight.Generation)
							{
								UpsertPendingRequest(inFlight);
							}
							if (IsPurging(uuid) || (inFlight != null && GetGeneration(uuid) != inFlight.Generation))
							{
								LastFaults.TryRemove(uuid, out value4);
							}
							else
							{
								LastFaults[uuid] = ex2.Message;
							}
							if (failedSnapshot != null && IsPermanent(ex2))
							{
								if (!QuarantineAwaitingAck.TryRemove(uuid, out string quarantineId))
								{
									quarantineId = Guid.NewGuid().ToString("N");
									await QuarantineJournal.PutAsync(quarantineId, JsonConvert.SerializeObject(failedSnapshot)).ConfigureAwait(continueOnCapturedContext: false);
								}
								Quarantined[uuid] = quarantineId;
							}
							else
							{
								retryDelayMs = RetryBackoff.DelayMs(RetryAttempts.AddOrUpdate(uuid, 1, (int _, int attempts) => Math.Min(32, attempts + 1)), uuid);
							}
							Console.WriteLine($"[MarketPlace] PersistQueue uuid={uuid}: {ex2}");
						}
						finally
						{
							gateLease?.Dispose();
						}
					}
				}
				goto end_IL_0048;
				end_IL_0059:;
			}
			catch (Exception ex3)
			{
				LastFaults[uuid] = ex3.Message;
				retryDelayMs = RetryBackoff.DelayMs(RetryAttempts.AddOrUpdate(uuid, 1, (int _, int attempts) => Math.Min(32, attempts + 1)), uuid);
				Console.WriteLine($"[MarketPlace] Quarantine/drain fault uuid={uuid}: {ex3}");
				goto end_IL_0048;
			}
			end_IL_0048:;
		}
		finally
		{
			if (sqlSlotAcquired)
			{
				Interlocked.Decrement(ref _activeSqlDrains);
				SqlDrainGate.Release();
			}
			if (retryDelayMs > 0 && Pending.ContainsKey(uuid) && !Quarantined.ContainsKey(uuid))
			{
				await Task.Delay(retryDelayMs).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (!Pending.ContainsKey(uuid))
			{
				RetryAttempts.TryRemove(uuid, out value2);
			}
			DrainOwners.TryRemove(uuid, out var value5);
			lock (PendingAdmission)
			{
				if (!Pending.ContainsKey(uuid) && !Quarantined.ContainsKey(uuid) && !QuarantineAwaitingAck.ContainsKey(uuid))
				{
					ProfileReservations.TryRemove(uuid, out value5);
				}
			}
			Interlocked.Decrement(ref _activeDrains);
			if (Pending.ContainsKey(uuid))
			{
				EnsureDrain(uuid);
			}
		}
	}

	private static Task<MarketProfilePersistSnapshot?> SnapshotOnMainAsync(MarketProfilePersistRequest request)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			using (PlayerSyncLocks.AcquireCharacterLock(request.Uuid))
			{
				if (IsPurging(request.Uuid) || GetGeneration(request.Uuid) != request.Generation)
				{
					return (MarketProfilePersistSnapshot)null;
				}
				if (!Manager.UserProfiles.TryGetValue(request.Uuid, out UserProfile value) || value == null)
				{
					return (MarketProfilePersistSnapshot)null;
				}
				if (value.Generation != request.Generation)
				{
					return (MarketProfilePersistSnapshot)null;
				}
				List<StorageItem> list = value.Storage ?? new List<StorageItem>();
				return new MarketProfilePersistSnapshot
				{
					Uuid = request.Uuid,
					StorageJson = JsonConvert.SerializeObject(list),
					NextExpiry = (Manager.ComputeNextStorageExpiryAt(list) ?? Manager.StorageExpiryFarFuture),
					ExpectedVersion = value.StorageVersion,
					Revision = value.Revision,
					Generation = request.Generation,
					DeleteWhenEmpty = (request.PreferDeleteWhenEmpty && list.Count == 0)
				};
			}
		}, "SnapshotOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\MarketProfilePersistenceQueue.cs", 600);
	}

	private static bool MayWriteRow(MarketProfilePersistSnapshot snapshot)
	{
		if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation)
		{
			return false;
		}
		if (IsResurrectBlocked(snapshot.Uuid))
		{
			return false;
		}
		return true;
	}

	private static async Task<PersistOutcome> PersistSqlAsync(MarketProfilePersistSnapshot snapshot)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation)
		{
			return PersistOutcome.Stale;
		}
		if (snapshot.DeleteWhenEmpty)
		{
			if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation || IsResurrectBlocked(snapshot.Uuid))
			{
				return PersistOutcome.Stale;
			}
			using MySqlCommand deleteCmd = new MySqlCommand
			{
				CommandText = "DELETE FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid AND `storage_version` = @expected"
			};
			deleteCmd.Parameters.AddWithValue("@uuid", snapshot.Uuid);
			deleteCmd.Parameters.AddWithValue("@expected", snapshot.ExpectedVersion);
			int num = await MySQL.ExecuteAsync(deleteCmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation)
			{
				return PersistOutcome.Stale;
			}
			return (num > 0) ? PersistOutcome.Deleted : PersistOutcome.CasMiss;
		}
		if (!MayWriteRow(snapshot))
		{
			return PersistOutcome.Stale;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		PersistOutcome result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = await MarketProfileSql.TryCasWriteStorageAsync(connection, null, snapshot.Uuid, snapshot.StorageJson ?? "[]", snapshot.NextExpiry, snapshot.ExpectedVersion, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation)
			{
				result = PersistOutcome.Stale;
			}
			else if (IsResurrectBlocked(snapshot.Uuid))
			{
				result = PersistOutcome.Stale;
			}
			else if (flag)
			{
				result = PersistOutcome.Succeeded;
			}
			else
			{
				using MySqlCommand checkCmd = new MySqlCommand("SELECT `storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1");
				checkCmd.Parameters.AddWithValue("@uuid", snapshot.Uuid);
				using DataTable table = await MySQL.ReadAsync(checkCmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (IsPurging(snapshot.Uuid) || GetGeneration(snapshot.Uuid) != snapshot.Generation)
				{
					result = PersistOutcome.Stale;
				}
				else if (table == null || table.Rows.Count == 0)
				{
					if (!MayWriteRow(snapshot))
					{
						result = PersistOutcome.Stale;
					}
					else
					{
						using MySqlCommand deleteCmd = new MySqlCommand
						{
							CommandText = "INSERT INTO `e-dev_marketplace-profiles` (`uuid`, `storage`, `next_storage_expiry_at`, `storage_version`) VALUES (@uuid, @storage, @nextExpiry, 1)"
						};
						deleteCmd.Parameters.AddWithValue("@uuid", snapshot.Uuid);
						deleteCmd.Parameters.AddWithValue("@storage", snapshot.StorageJson ?? "[]");
						deleteCmd.Parameters.AddWithValue("@nextExpiry", snapshot.NextExpiry);
						int num2 = await MySQL.ExecuteAsync(deleteCmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						if (!IsPurging(snapshot.Uuid) && GetGeneration(snapshot.Uuid) == snapshot.Generation)
						{
							result = ((!IsResurrectBlocked(snapshot.Uuid)) ? ((num2 <= 0) ? PersistOutcome.CasMiss : PersistOutcome.Succeeded) : PersistOutcome.Stale);
						}
						else
						{
							result = PersistOutcome.Stale;
						}
					}
				}
				else
				{
					result = PersistOutcome.CasMiss;
				}
			}
		}
		return result;
	}

	private static Task ApplyOutcomeOnMainAsync(MarketProfilePersistSnapshot snapshot, PersistOutcome outcome)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (!IsPurging(snapshot.Uuid) && GetGeneration(snapshot.Uuid) == snapshot.Generation)
			{
				switch (outcome)
				{
				case PersistOutcome.Succeeded:
					Manager.OnProfilePersistSucceeded(snapshot.Uuid, snapshot.ExpectedVersion + 1, snapshot.Revision);
					break;
				case PersistOutcome.Deleted:
					Manager.OnProfilePersistDeleted(snapshot.Uuid, snapshot.Revision);
					break;
				case PersistOutcome.CasMiss:
					Manager.FlagProfileForReloadReconcile(snapshot.Uuid, snapshot.Generation);
					break;
				}
			}
		}, "ApplyOutcomeOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\MarketProfilePersistenceQueue.cs", 719);
	}
}
