using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Database;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class PlayerSaveCoordinator
{
	private sealed class SaveState
	{
		public long Generation;

		public long SuccessfulGeneration;

		public string? AppearanceOperation;

		public string? PunishmentOperation;

		public string? WeddingOperation;

		public string? PunishmentOverrideOperation;

		public int PendingWrites;

		public PunishmentWriteLease? WriteReservation;

		public Dictionary<byte, (long Generation, long FenceGeneration, string? WriteId)>? PartialWrites;
	}

	private sealed class PunishmentWriteLease : IDisposable
	{
		private readonly SaveState state;

		private readonly int uuid;

		private Func<CancellationToken, Task>? projection;

		private Func<CancellationToken, Task>? published;

		private byte punishment;

		private long generation;

		private int running;

		private bool acknowledged;

		private bool disposeRequested;

		private bool released;

		public bool CustodyOverride;

		public string Key { get; } = Guid.NewGuid().ToString("N");

		public int Uuid => uuid;

		public bool HasProjection
		{
			get
			{
				lock (state)
				{
					return projection != null;
				}
			}
		}

		public bool IsFullSave
		{
			get
			{
				lock (state)
				{
					return projection != null && punishment == 0;
				}
			}
		}

		public byte PendingPunishment
		{
			get
			{
				lock (state)
				{
					return (byte)((projection != null && !acknowledged) ? punishment : 0);
				}
			}
		}

		public PunishmentWriteLease(SaveState state, int uuid)
		{
			this.state = state;
			this.uuid = uuid;
		}

		public void Dispose()
		{
			lock (state)
			{
				disposeRequested = true;
				if (!released && (projection == null || acknowledged))
				{
					released = true;
					if (state.WriteReservation == this)
					{
						state.WriteReservation = null;
						Volatile.Write(ref state.PendingWrites, 0);
					}
					ProjectionRetries.Remove(Key);
				}
			}
		}

		public Task PublishAsync(byte kind, long saveGeneration, Func<CancellationToken, Task> apply, Func<CancellationToken, Task>? after, CancellationToken ct)
		{
			lock (state)
			{
				if (released || projection != null || state.WriteReservation != this)
				{
					throw new InvalidOperationException("Partial projection reservation changed");
				}
				punishment = kind;
				generation = saveGeneration;
				projection = apply;
				published = after;
				if (kind != 0)
				{
					SaveState saveState = state;
					if (saveState.PartialWrites == null)
					{
						saveState.PartialWrites = new Dictionary<byte, (long, long, string)>();
					}
					state.PartialWrites[kind] = (saveGeneration, Interlocked.Increment(ref _generation), Key);
				}
				Interlocked.Exchange(ref running, 1);
			}
			return ApplyAsync(ct);
		}

		public async Task<bool> RetryAsync(CancellationToken ct, bool boundPublication = false)
		{
			lock (state)
			{
				if (released || acknowledged)
				{
					return true;
				}
				if (projection == null)
				{
					return false;
				}
			}
			if (Interlocked.CompareExchange(ref running, 1, 0) != 0)
			{
				return false;
			}
			using (SqlExecutionScope.Enter(ct))
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
				using (SqlExecutionScope.Enter(budget.Token))
				{
					return await ApplyAsync(budget.Token, boundPublication).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}

		private async Task<bool> ApplyAsync(CancellationToken ct, bool boundPublication = false)
		{
			Interlocked.Increment(ref _projectionInFlight);
			try
			{
				lock (state)
				{
					if (released || acknowledged)
					{
						return true;
					}
				}
				await projection(ct).ConfigureAwait(continueOnCapturedContext: false);
				Func<CancellationToken, Task> func;
				lock (state)
				{
					if (punishment != 0)
					{
						state.PartialWrites[punishment] = (generation, Interlocked.Increment(ref _generation), Key);
					}
					acknowledged = true;
					func = published;
					published = null;
				}
				if (func != null)
				{
					using (SqlExecutionScope.Enter(CancellationToken.None))
					{
						using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(boundPublication ? ct : CancellationToken.None, 10000);
						using (SqlExecutionScope.Enter(budget.Token))
						{
							_ = 1;
							try
							{
								await func(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception ex)
							{
								Log.Write($"Save publication uuid={uuid} kind={punishment}: {ex.GetType().Name}");
							}
						}
					}
				}
				return true;
			}
			finally
			{
				Interlocked.Exchange(ref running, 0);
				lock (state)
				{
					if (disposeRequested)
					{
						Dispose();
					}
				}
				Interlocked.Decrement(ref _projectionInFlight);
			}
		}
	}

	private static readonly ConcurrentDictionary<int, SaveState> States = new ConcurrentDictionary<int, SaveState>();

	private static readonly AsyncKeyedGate Gates = new AsyncKeyedGate();

	private static readonly AsyncLocal<(int Uuid, long Generation)?> CurrentSnapshot = new AsyncLocal<(int, long)?>();

	private static readonly AsyncLocal<(byte Punishment, long Generation, PunishmentWriteLease? Reservation)?> CurrentPartial = new AsyncLocal<(byte, long, PunishmentWriteLease)?>();

	private static readonly KeyedRetryBuffer<PunishmentWriteLease> ProjectionRetries = new KeyedRetryBuffer<PunishmentWriteLease>(1024, 2);

	private static readonly CancellationTokenSource ProjectionStop = new CancellationTokenSource();

	private static readonly nLog Log = new nLog("Players.PlayerSaveCoordinator");

	private static long _generation;

	private static int _projectionWorkerStarted;

	private static int _projectionWorkerRunning;

	private static int _projectionInFlight;

	public static int ActiveGateCount => Gates.Count;

	public static int ProjectionPendingCount => ProjectionRetries.Count;

	public static int ProjectionInFlightCount => Volatile.Read(in _projectionInFlight);

	public static bool ProjectionRetryWorkerRunning => Volatile.Read(in _projectionWorkerRunning) != 0;

	public static void StartProjectionRetries()
	{
		if (ProjectionStop.IsCancellationRequested || Interlocked.Exchange(ref _projectionWorkerStarted, 1) != 0)
		{
			return;
		}
		WorkerLifecycle.Start("PlayerSaveProjections", async (CancellationToken lifetime) =>
		{
			Interlocked.Exchange(ref _projectionWorkerRunning, 1);
			try
			{
				using CancellationTokenSource stopped = CancellationTokenSource.CreateLinkedTokenSource(lifetime, ProjectionStop.Token);
				while (!stopped.IsCancellationRequested)
				{
					await RetryPartialProjectionsAsync(stopped.Token).ConfigureAwait(continueOnCapturedContext: false);
					await Task.Delay(1000, stopped.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (OperationCanceledException) when (ProjectionStop.IsCancellationRequested || lifetime.IsCancellationRequested)
			{
			}
			finally
			{
				Interlocked.Exchange(ref _projectionWorkerRunning, 0);
			}
		});
	}

	public static void StopProjectionRetries()
	{
		ProjectionStop.Cancel();
	}

	public static async Task<bool> DrainProjectionsAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken), Task? pendingWork = null)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, (int)Math.Max(1.0, Math.Min(2147483647.0, timeout.TotalMilliseconds)));
		using (SqlExecutionScope.Enter(budget.Token))
		{
			_ = 1;
			try
			{
				while (!budget.IsCancellationRequested)
				{
					await ProjectionRetries.DrainAsync((PunishmentWriteLease reservation, CancellationToken ct) => reservation.RetryAsync(ct, boundPublication: true), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!budget.IsCancellationRequested && ProjectionPendingCount == 0 && ProjectionInFlightCount == 0 && (pendingWork?.IsCompleted ?? true))
					{
						return true;
					}
					await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (OperationCanceledException) when (budget.IsCancellationRequested)
			{
			}
			return false;
		}
	}

	public static bool TryBeginAppearance(int uuid, string operationId)
	{
		if (uuid <= 0 || !Guid.TryParseExact(operationId, "N", out var _))
		{
			return false;
		}
		SaveState orAdd = States.GetOrAdd(uuid, (int _) => new SaveState());
		lock (orAdd)
		{
			if (orAdd.AppearanceOperation != null || orAdd.PunishmentOperation != null || orAdd.WeddingOperation != null || orAdd.PendingWrites != 0)
			{
				return false;
			}
			Volatile.Write(ref orAdd.AppearanceOperation, operationId);
			return true;
		}
	}

	public static bool IsAppearancePending(int uuid)
	{
		if (uuid > 0 && States.TryGetValue(uuid, out SaveState value))
		{
			return Volatile.Read(in value.AppearanceOperation) != null;
		}
		return false;
	}

	public static bool TryBeginPunishment(int uuid, string operationId)
	{
		if (uuid <= 0 || !Guid.TryParseExact(operationId, "N", out var _))
		{
			return false;
		}
		SaveState orAdd = States.GetOrAdd(uuid, (int _) => new SaveState());
		lock (orAdd)
		{
			if (orAdd.AppearanceOperation != null || orAdd.PunishmentOperation != null || orAdd.WeddingOperation != null || orAdd.PendingWrites != 0)
			{
				return false;
			}
			Volatile.Write(ref orAdd.PunishmentOperation, operationId);
			return true;
		}
	}

	public static string? GetPendingPunishmentOperation(int uuid)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return null;
		}
		return Volatile.Read(in value.PunishmentOperation);
	}

	public static bool IsPunishmentPending(int uuid)
	{
		return GetPendingPunishmentOperation(uuid) != null;
	}

	public static bool TryBeginWedding(int uuid, string operationId)
	{
		if (uuid <= 0 || !Guid.TryParseExact(operationId, "N", out var _))
		{
			return false;
		}
		SaveState orAdd = States.GetOrAdd(uuid, (int _) => new SaveState());
		lock (orAdd)
		{
			if (orAdd.AppearanceOperation != null || orAdd.PunishmentOperation != null || orAdd.WeddingOperation != null || orAdd.PendingWrites != 0)
			{
				return false;
			}
			Volatile.Write(ref orAdd.WeddingOperation, operationId);
			return true;
		}
	}

	public static bool EndWedding(int uuid, string operationId)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.WeddingOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			Volatile.Write(ref value.WeddingOperation, null);
			return true;
		}
	}

	public static bool IsCharacterOperationPending(int uuid)
	{
		if (uuid > 0 && States.TryGetValue(uuid, out SaveState value))
		{
			if (Volatile.Read(in value.AppearanceOperation) == null && Volatile.Read(in value.PunishmentOperation) == null && Volatile.Read(in value.WeddingOperation) == null)
			{
				return Volatile.Read(in value.PendingWrites) != 0;
			}
			return true;
		}
		return false;
	}

	public static bool ConfirmPunishmentCommit(int uuid, string operationId, long generation)
	{
		if (uuid <= 0 || generation <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.PunishmentOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			Advance(ref value.SuccessfulGeneration, generation);
			return true;
		}
	}

	public static bool EndPunishment(int uuid, string operationId)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.PunishmentOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			Volatile.Write(ref value.PunishmentOperation, null);
			value.PunishmentOverrideOperation = null;
			return true;
		}
	}

	public static bool MarkPunishmentOverride(int uuid, string operationId)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.PunishmentOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			value.PunishmentOverrideOperation = operationId;
			return true;
		}
	}

	public static bool IsPunishmentOverride(int uuid, string operationId)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			return string.Equals(value.PunishmentOperation, operationId, StringComparison.Ordinal) && string.Equals(value.PunishmentOverrideOperation, operationId, StringComparison.Ordinal);
		}
	}

	public static bool MarkCustodyOverride(int uuid)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (value.WriteReservation != null)
			{
				value.WriteReservation.CustodyOverride = true;
				return true;
			}
			if (value.PunishmentOperation == null)
			{
				return false;
			}
			value.PunishmentOverrideOperation = value.PunishmentOperation;
			return true;
		}
	}

	public static bool IsCustodyOverride(int uuid)
	{
		return GetCustodyOverrideWriteId(uuid) != null;
	}

	public static string? GetCustodyOverrideWriteId(int uuid)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return null;
		}
		lock (value)
		{
			PunishmentWriteLease? writeReservation = value.WriteReservation;
			return (writeReservation != null && writeReservation.CustodyOverride) ? value.WriteReservation.Key : null;
		}
	}

	public static IDisposable? TryReservePunishmentWrite(int uuid)
	{
		if (uuid <= 0)
		{
			return null;
		}
		SaveState orAdd = States.GetOrAdd(uuid, (int _) => new SaveState());
		lock (orAdd)
		{
			if (orAdd.AppearanceOperation != null || orAdd.PunishmentOperation != null || orAdd.WeddingOperation != null || orAdd.PendingWrites != 0)
			{
				return null;
			}
			PunishmentWriteLease punishmentWriteLease = new PunishmentWriteLease(orAdd, uuid);
			if (!ProjectionRetries.TryAdd(punishmentWriteLease.Key, punishmentWriteLease))
			{
				return null;
			}
			orAdd.WriteReservation = punishmentWriteLease;
			Volatile.Write(ref orAdd.PendingWrites, 1);
			return punishmentWriteLease;
		}
	}

	public static Task PublishPartialProjectionAsync(Func<CancellationToken, Task> projection, CancellationToken cancellationToken = default(CancellationToken), Func<CancellationToken, Task>? published = null)
	{
		if (projection == null)
		{
			throw new ArgumentNullException("projection");
		}
		(byte, long, PunishmentWriteLease)? value = CurrentPartial.Value;
		if (!value.HasValue || value.Value.Item3 == null)
		{
			throw new InvalidOperationException("Partial projection requires a reserved partial save");
		}
		return value.Value.Item3.PublishAsync(value.Value.Item1, value.Value.Item2, projection, published, cancellationToken);
	}

	public static Task PublishFullSaveAsync(int uuid, IDisposable reservation, long generation, Func<CancellationToken, Task> persist, CancellationToken ct = default(CancellationToken), Func<CancellationToken, Task>? published = null)
	{
		if (uuid <= 0 || generation <= 0)
		{
			throw new ArgumentException("Invalid full save source");
		}
		if (persist == null)
		{
			throw new ArgumentNullException("persist");
		}
		PunishmentWriteLease write = reservation as PunishmentWriteLease;
		if (write == null || write.Uuid != uuid)
		{
			throw new InvalidOperationException("Full save requires its exact reservation");
		}
		return write.PublishAsync(0, generation, async (CancellationToken token) =>
		{
			PlayerSaveResult playerSaveResult = await RunAsync(uuid, generation, persist, token, 30000, null, null, 0, write).ConfigureAwait(continueOnCapturedContext: false);
			if (playerSaveResult != PlayerSaveResult.Saved)
			{
				throw new InvalidOperationException($"Full snapshot persistence deferred: {playerSaveResult}");
			}
		}, published, ct);
	}

	public static Task RetryPartialProjectionsAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		return ProjectionRetries.DrainAsync((PunishmentWriteLease reservation, CancellationToken ct) => reservation.RetryAsync(ct), cancellationToken);
	}

	public static byte GetProtectedPunishments(int uuid, string? custodyOverrideWriteId = null)
	{
		(int, long)? value = CurrentSnapshot.Value;
		if (!States.TryGetValue(uuid, out SaveState value2))
		{
			return 0;
		}
		byte b = 0;
		lock (value2)
		{
			byte b2 = value2.WriteReservation?.PendingPunishment ?? 0;
			if (b2 != 0)
			{
				b |= (byte)(1 << (int)b2);
			}
			if (!value.HasValue || value.Value.Item1 != uuid)
			{
				return b;
			}
			if (value2.PartialWrites == null)
			{
				return b;
			}
			foreach (KeyValuePair<byte, (long, long, string)> partialWrite in value2.PartialWrites)
			{
				if ((partialWrite.Key != 6 || partialWrite.Value.Item3 == null || !string.Equals(partialWrite.Value.Item3, custodyOverrideWriteId, StringComparison.Ordinal)) && partialWrite.Value.Item2 > value.Value.Item2)
				{
					b |= (byte)(1 << (int)partialWrite.Key);
				}
			}
			return b;
		}
	}

	public static Task<PlayerSaveResult> RunPartialAsync(int uuid, byte punishment, long generation, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default(CancellationToken), int timeoutMs = 30000)
	{
		return RunAsync(uuid, generation, action, cancellationToken, timeoutMs, null, null, punishment);
	}

	public static bool ConfirmAppearanceCommit(int uuid, string operationId, long generation)
	{
		if (uuid <= 0 || generation <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.AppearanceOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			Advance(ref value.SuccessfulGeneration, generation);
			return true;
		}
	}

	public static bool EndAppearance(int uuid, string operationId)
	{
		if (uuid <= 0 || !States.TryGetValue(uuid, out SaveState value))
		{
			return false;
		}
		lock (value)
		{
			if (!string.Equals(value.AppearanceOperation, operationId, StringComparison.Ordinal))
			{
				return false;
			}
			Volatile.Write(ref value.AppearanceOperation, null);
			return true;
		}
	}

	public static long Begin(int uuid)
	{
		if (uuid <= 0)
		{
			return 0L;
		}
		SaveState orAdd = States.GetOrAdd(uuid, (int _) => new SaveState());
		long num = Interlocked.Increment(ref _generation);
		Advance(ref orAdd.Generation, num);
		return num;
	}

	private static void Advance(ref long target, long value)
	{
		long num;
		do
		{
			num = Volatile.Read(in target);
		}
		while (num < value && Interlocked.CompareExchange(ref target, value, num) != num);
	}

	public static async Task<PlayerSaveResult> RunAsync(int uuid, long generation, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default(CancellationToken), int timeoutMs = 30000, string? appearanceOperationId = null, string? punishmentOperationId = null, byte partialPunishment = 0, IDisposable? fullWriteReservation = null)
	{
		if (uuid > 0 && generation > 0 && action != null)
		{
			switch (partialPunishment)
			{
			case 0:
			case 4:
			case 5:
			case 6:
			case 7:
			{
				SaveState state = States.GetOrAdd(uuid, (int _) => new SaveState());
				using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { cancellationToken });
				timeout.CancelAfter(Math.Max(1, timeoutMs));
				(int Uuid, long Generation)? previousSnapshot = CurrentSnapshot.Value;
				(byte Punishment, long Generation, PunishmentWriteLease? Reservation)? previousPartial = CurrentPartial.Value;
				try
				{
					using IDisposable lease = await Gates.TryAcquireAsync(uuid.ToString(), Math.Max(1, timeoutMs), timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (lease == null)
					{
						return PlayerSaveResult.TimedOut;
					}
					timeout.Token.ThrowIfCancellationRequested();
					if (partialPunishment == 0 && generation <= Volatile.Read(in state.SuccessfulGeneration))
					{
						return PlayerSaveResult.Superseded;
					}
					lock (state)
					{
						if (state.WeddingOperation != null)
						{
							return PlayerSaveResult.Failed;
						}
						bool flag = partialPunishment == 0 && fullWriteReservation is PunishmentWriteLease punishmentWriteLease && punishmentWriteLease.Uuid == uuid && state.WriteReservation == punishmentWriteLease && punishmentWriteLease.IsFullSave;
						if (fullWriteReservation != null && !flag)
						{
							return PlayerSaveResult.Failed;
						}
						if (state.PendingWrites != 0 && !flag && (partialPunishment == 0 || (state.WriteReservation?.IsFullSave ?? false)))
						{
							return PlayerSaveResult.Failed;
						}
						if (partialPunishment != 0 && state.PartialWrites != null && state.PartialWrites.TryGetValue(partialPunishment, out (long, long, string) value) && generation <= value.Item1)
						{
							return PlayerSaveResult.Superseded;
						}
					}
					string text = Volatile.Read(in state.AppearanceOperation);
					if (text != null && !string.Equals(text, appearanceOperationId, StringComparison.Ordinal))
					{
						return PlayerSaveResult.Failed;
					}
					string text2 = Volatile.Read(in state.PunishmentOperation);
					if (text2 != null && !string.Equals(text2, punishmentOperationId, StringComparison.Ordinal))
					{
						return PlayerSaveResult.Failed;
					}
					CurrentSnapshot.Value = ((partialPunishment == 0) ? new (int, long)?((uuid, generation)) : (((int, long)?)null));
					CurrentPartial.Value = ((partialPunishment == 0) ? (((byte, long, PunishmentWriteLease)?)null) : new (byte, long, PunishmentWriteLease)?((partialPunishment, generation, state.WriteReservation)));
					using (SqlExecutionScope.Enter(timeout.Token))
					{
						await action(timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
						if (partialPunishment == 0)
						{
							Advance(ref state.SuccessfulGeneration, generation);
						}
						else
						{
							(byte, long, PunishmentWriteLease)? value2 = CurrentPartial.Value;
							if (!value2.HasValue || value2.GetValueOrDefault().Item3?.HasProjection != true)
							{
								lock (state)
								{
									SaveState saveState = state;
									if (saveState.PartialWrites == null)
									{
										saveState.PartialWrites = new Dictionary<byte, (long, long, string)>();
									}
									state.PartialWrites[partialPunishment] = (generation, Interlocked.Increment(ref _generation), state.WriteReservation?.Key);
								}
							}
						}
						return PlayerSaveResult.Saved;
					}
				}
				catch (OperationCanceledException)
				{
					return cancellationToken.IsCancellationRequested ? PlayerSaveResult.Failed : PlayerSaveResult.TimedOut;
				}
				catch (SaveReplayConflict)
				{
					return PlayerSaveResult.Conflict;
				}
				catch (InvalidDataException)
				{
					return PlayerSaveResult.Invalid;
				}
				catch (ArgumentException)
				{
					return PlayerSaveResult.Invalid;
				}
				catch
				{
					return PlayerSaveResult.Failed;
				}
				finally
				{
					CurrentSnapshot.Value = previousSnapshot;
					CurrentPartial.Value = previousPartial;
				}
			}
			}
		}
		return PlayerSaveResult.Failed;
	}

	public static bool TryRetire(int uuid, long generation)
	{
		if (uuid > 0 && States.TryGetValue(uuid, out SaveState value) && Volatile.Read(in value.Generation) == generation)
		{
			return Volatile.Read(in value.SuccessfulGeneration) >= generation;
		}
		return false;
	}
}
