using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class DurableWorkRegistry
{
	private sealed class Entry
	{
		public string Key = "";

		public Func<CancellationToken, Task<bool>> Work = (CancellationToken _) => Task.FromResult(result: false);

		public long CreatedTick;

		public long NextAttemptTick;

		public int Attempts;

		public int InFlight;

		public int MaxAttempts;

		public int MaxLoginAttempts;

		public int LoginAttempts;

		public int OwnerUuid;

		public Action<string>? OnTerminal;
	}

	internal const int DefaultMaxAttempts = 20;

	private static readonly nLog Log = new nLog("Core.DurableWorkRegistry");

	private static readonly ConcurrentDictionary<string, Entry> Pending = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, Entry> LoginPending = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, Entry> Terminal = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

	private static readonly Timer RetryTimer = new Timer((object? _) =>
	{
		ScheduleDue();
	}, null, TimeSpan.FromSeconds(1.0), TimeSpan.FromSeconds(1.0));

	private static long _completed;

	private static long _retried;

	private static long _rejected;

	public static int PendingCount => Pending.Count;

	public static int LoginPendingCount => LoginPending.Count;

	public static int TerminalCount => Terminal.Count;

	public static bool IsTerminal(string key)
	{
		if (!string.IsNullOrWhiteSpace(key))
		{
			return Terminal.ContainsKey(key);
		}
		return false;
	}

	public static bool IsInFlight(string key)
	{
		if (!string.IsNullOrWhiteSpace(key))
		{
			if (!Pending.ContainsKey(key))
			{
				return LoginPending.ContainsKey(key);
			}
			return true;
		}
		return false;
	}

	public static bool Enqueue(string key, Func<CancellationToken, Task<bool>> work)
	{
		return Enqueue(key, work, default);
	}

	public static bool Enqueue(string key, Func<CancellationToken, Task<bool>> work, DurableWorkOptions options)
	{
		if (string.IsNullOrWhiteSpace(key) || work == null || Terminal.ContainsKey(key))
		{
			return false;
		}
		Entry entry = new Entry
		{
			Key = key,
			Work = work,
			CreatedTick = Environment.TickCount64,
			NextAttemptTick = Environment.TickCount64,
			MaxAttempts = options.ResolveMaxAttempts(),
			MaxLoginAttempts = Math.Max(0, options.MaxLoginAttempts),
			OwnerUuid = options.OwnerUuid,
			OnTerminal = options.OnTerminal
		};
		if (!Pending.TryAdd(key, entry))
		{
			return true;
		}
		Schedule(entry);
		return true;
	}

	public static void ProcessLoginRetries(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		string[] array = LoginPending.Keys.ToArray();
		foreach (string text in array)
		{
			if (LoginPending.TryGetValue(text, out Entry entry) && (entry.OwnerUuid <= 0 || entry.OwnerUuid == uuid) && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
			{
				bool success = false;
				try
				{
					success = await entry.Work(ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"durable login retry failed key={entry.Key}: {arg}", nLog.Type.Error);
				}
				Entry value;
				if (success)
				{
					LoginPending.TryRemove(entry.Key, out value);
					Interlocked.Increment(ref _completed);
				}
				else
				{
					int num = Interlocked.Increment(ref entry.LoginAttempts);
					if (num >= entry.MaxLoginAttempts && LoginPending.TryRemove(entry.Key, out value))
					{
						Terminal[entry.Key] = entry;
						Log.Write($"durable work terminal key={entry.Key} loginAttempts={num}", nLog.Type.Error);
					}
				}
			}, "login-retry:" + text, -1, default, 0, TaskQueueWorkPolicy.MustRun, "ProcessLoginRetries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DurableWorkRegistry.cs", 189) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("durable login retry admit rejected key=" + entry.Key, nLog.Type.Warn);
			}
		}
	}

	private static void ScheduleDue()
	{
		long tickCount = Environment.TickCount64;
		foreach (Entry value in Pending.Values)
		{
			if (Volatile.Read(in value.NextAttemptTick) <= tickCount)
			{
				Schedule(value);
			}
		}
	}

	private static void Schedule(Entry entry)
	{
		if (Interlocked.CompareExchange(ref entry.InFlight, 1, 0) == 0 && Trigger.SetDurabilityTask((CancellationToken ct) => RunAsync(entry, ct), entry.Key, -1, default, 0, TaskQueueWorkPolicy.MustRun, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DurableWorkRegistry.cs", 294) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref entry.InFlight, 0);
			Interlocked.Increment(ref _rejected);
			Delay(entry);
		}
	}

	private static async Task RunAsync(Entry entry, CancellationToken cancellationToken)
	{
		bool success = false;
		try
		{
			success = await entry.Work(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception arg)
		{
			Log.Write($"durable work failed key={entry.Key}: {arg}", nLog.Type.Error);
		}
		finally
		{
			Interlocked.Exchange(ref entry.InFlight, 0);
		}
		Entry value;
		if (success)
		{
			Pending.TryRemove(entry.Key, out value);
			LoginPending.TryRemove(entry.Key, out value);
			Interlocked.Increment(ref _completed);
			return;
		}
		int num = Interlocked.Increment(ref entry.Attempts);
		if (num >= entry.MaxAttempts)
		{
			if (Pending.TryRemove(entry.Key, out value))
			{
				MoveToTerminalOrLoginPending(entry, num);
			}
		}
		else
		{
			Interlocked.Increment(ref _retried);
			Delay(entry);
		}
	}

	private static void MoveToTerminalOrLoginPending(Entry entry, int sessionAttempts)
	{
		try
		{
			entry.OnTerminal?.Invoke(entry.Key);
		}
		catch (Exception arg)
		{
			Log.Write($"durable OnTerminal key={entry.Key}: {arg}", nLog.Type.Error);
		}
		if (entry.MaxLoginAttempts > 0 && entry.LoginAttempts < entry.MaxLoginAttempts)
		{
			entry.Attempts = 0;
			LoginPending[entry.Key] = entry;
			Log.Write($"durable work login-retry key={entry.Key} sessionAttempts={sessionAttempts}", nLog.Type.Warn);
		}
		else
		{
			Terminal[entry.Key] = entry;
			Log.Write($"durable work terminal key={entry.Key} attempts={sessionAttempts}", nLog.Type.Error);
		}
	}

	private static void Delay(Entry entry)
	{
		int num = Math.Min(6, Math.Max(0, Volatile.Read(in entry.Attempts)));
		int num2 = Math.Min(30000, 500 * (1 << num));
		Volatile.Write(ref entry.NextAttemptTick, Environment.TickCount64 + num2);
	}

	public static async Task<bool> DrainAllAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken))
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (stopwatch.Elapsed < timeout)
		{
			cancellationToken.ThrowIfCancellationRequested();
			foreach (Entry value in Pending.Values)
			{
				Volatile.Write(ref value.NextAttemptTick, Environment.TickCount64);
				Schedule(value);
			}
			if (Pending.IsEmpty && LoginPending.IsEmpty)
			{
				return Terminal.IsEmpty;
			}
			await Task.Delay(25, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return Pending.IsEmpty && LoginPending.IsEmpty && Terminal.IsEmpty;
	}

	public static long OldestAgeMs()
	{
		if (Pending.IsEmpty && LoginPending.IsEmpty)
		{
			return 0L;
		}
		long num = long.MaxValue;
		foreach (Entry value in Pending.Values)
		{
			num = Math.Min(num, value.CreatedTick);
		}
		foreach (Entry value2 in LoginPending.Values)
		{
			num = Math.Min(num, value2.CreatedTick);
		}
		if (num == long.MaxValue)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static string FormatMetrics()
	{
		string text = (Terminal.IsEmpty ? "-" : string.Join(",", Terminal.Keys.Take(3)));
		return $"pending={Pending.Count} loginPending={LoginPending.Count} terminal={Terminal.Count} terminalSample={text} oldest={OldestAgeMs()}ms completed={Interlocked.Read(in _completed)} retried={Interlocked.Read(in _retried)} rejected={Interlocked.Read(in _rejected)}";
	}
}
