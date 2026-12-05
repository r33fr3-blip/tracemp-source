using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyWriteCoordinator
{
	public sealed class EconomyBusyException : Exception
	{
		public EconomyBusyException(string message)
			: base(message)
		{
		}
	}

	private static readonly AsyncKeyedGate Gates = new AsyncKeyedGate();

	private static readonly AsyncLocal<HashSet<string>?> HeldKeys = new AsyncLocal<HashSet<string>>();

	public const int DefaultAcquireTimeoutMs = 5000;

	public static int ActiveGateCount => Gates.Count;

	public static string Character(int uuid)
	{
		return $"character:{uuid}";
	}

	public static string Bank(int id)
	{
		return $"bank:{id}";
	}

	public static string Fraction(int id)
	{
		return $"fraction:{id}";
	}

	public static string House(int id)
	{
		return $"house:{id}";
	}

	public static string Business(int id)
	{
		return $"business:{id}";
	}

	public static string Atm(int id)
	{
		return $"atm:{id}";
	}

	public static string Vehicle(int id)
	{
		return $"vehicle:{id}";
	}

	public static string Auction(int id)
	{
		return $"auction:{id}";
	}

	public static string Container(int id)
	{
		return $"container:{id}";
	}

	public static IReadOnlyList<string> OrderedKeys(IEnumerable<string> keys)
	{
		return keys.Where((string k) => !string.IsNullOrEmpty(k)).Distinct(StringComparer.Ordinal).OrderBy((string k) => k, StringComparer.Ordinal)
			.ToList();
	}

	public static bool IsHeld(string key)
	{
		return HeldKeys.Value?.Contains(key) ?? false;
	}

	public static bool HasAnyHeld()
	{
		HashSet<string> value = HeldKeys.Value;
		if (value != null)
		{
			return value.Count > 0;
		}
		return false;
	}

	public static HashSet<string>? CaptureHeld()
	{
		HashSet<string> value = HeldKeys.Value;
		if (value == null || value.Count == 0)
		{
			return null;
		}
		return new HashSet<string>(value, StringComparer.Ordinal);
	}

	public static HashSet<string>? InstallHeldOverlay(IEnumerable<string>? parentKeys)
	{
		HashSet<string> value = HeldKeys.Value;
		if (parentKeys == null)
		{
			return value;
		}
		HashSet<string> hashSet = ((value != null) ? new HashSet<string>(value, StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal));
		bool flag = false;
		foreach (string parentKey in parentKeys)
		{
			if (!string.IsNullOrEmpty(parentKey) && hashSet.Add(parentKey))
			{
				flag = true;
			}
		}
		if (!flag && value != null)
		{
			return value;
		}
		HeldKeys.Value = hashSet;
		return value;
	}

	public static void RestoreHeld(HashSet<string>? previous)
	{
		HeldKeys.Value = previous;
	}

	public static bool AreHeld(IEnumerable<string> keys)
	{
		HashSet<string> value = HeldKeys.Value;
		if (value == null)
		{
			return false;
		}
		foreach (string item in OrderedKeys(keys))
		{
			if (!value.Contains(item))
			{
				return false;
			}
		}
		return true;
	}

	public static void AssertHeld(params string[] keys)
	{
		if (keys == null || keys.Length == 0 || AreHeld(keys))
		{
			return;
		}
		IReadOnlyList<string> source = OrderedKeys(keys);
		HashSet<string> held = HeldKeys.Value;
		IReadOnlyList<string> readOnlyList;
		if (held != null && held.Count != 0)
		{
			readOnlyList = OrderedKeys(held);
		}
		else
		{
			IReadOnlyList<string> readOnlyList2 = Array.Empty<string>();
			readOnlyList = readOnlyList2;
		}
		IReadOnlyList<string> values = readOnlyList;
		List<string> values2 = source.Where((string k) => held == null || !held.Contains(k)).ToList();
		throw new InvalidOperationException("economy keys not held: missing=[" + string.Join(", ", values2) + "] held=[" + string.Join(", ", values) + "]");
	}

	public static void Run(IEnumerable<string> keys, Action action)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("EconomyWriteCoordinator.Run cannot run on Main thread");
		}
		IReadOnlyList<string> readOnlyList = OrderedKeys(keys ?? Array.Empty<string>());
		if (readOnlyList.Count == 0 || AreHeld(readOnlyList))
		{
			action();
			return;
		}
		throw new InvalidOperationException("EconomyWriteCoordinator.Run cannot acquire gates synchronously; use RunAsync");
	}

	public static T Run<T>(IEnumerable<string> keys, Func<T> action)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("EconomyWriteCoordinator.Run cannot run on Main thread");
		}
		IReadOnlyList<string> readOnlyList = OrderedKeys(keys ?? Array.Empty<string>());
		if (readOnlyList.Count == 0 || AreHeld(readOnlyList))
		{
			return action();
		}
		throw new InvalidOperationException("EconomyWriteCoordinator.Run cannot acquire gates synchronously; use RunAsync");
	}

	public static async Task RunAsync(IEnumerable<string> keys, Func<Task> action)
	{
		await RunAsync(keys, async () =>
		{
			await action().ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, 5000).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RunAsync(IEnumerable<string> keys, Func<Task> action, int timeoutMs, CancellationToken cancellationToken = default(CancellationToken))
	{
		await RunAsync(keys, async () =>
		{
			await action().ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, timeoutMs, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<bool> TryRunAsync(IEnumerable<string> keys, Func<Task> action, int timeoutMs, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		cancellationToken.ThrowIfCancellationRequested();
		IReadOnlyList<string> readOnlyList = OrderedKeys(keys ?? Array.Empty<string>());
		if (readOnlyList.Count == 0)
		{
			await action().ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		if (AreHeld(readOnlyList))
		{
			await action().ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		cancellationToken.ThrowIfCancellationRequested();
		long deadline = Environment.TickCount64 + Math.Max(0, timeoutMs);
		List<IDisposable> acquired = new List<IDisposable>(readOnlyList.Count);
		HashSet<string> previous = HeldKeys.Value;
		HashSet<string> next = ((previous != null) ? new HashSet<string>(previous, StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal));
		try
		{
			foreach (string key in readOnlyList)
			{
				if (previous != null && previous.Contains(key))
				{
					next.Add(key);
					continue;
				}
				int timeoutMs2 = (int)Math.Max(0L, Math.Min(2147483647L, deadline - Environment.TickCount64));
				IDisposable disposable = await Gates.TryAcquireAsync(key, timeoutMs2, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				if (disposable == null)
				{
					return false;
				}
				acquired.Add(disposable);
				next.Add(key);
			}
			HeldKeys.Value = next;
			await action().ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		finally
		{
			HeldKeys.Value = previous;
			for (int num = acquired.Count - 1; num >= 0; num--)
			{
				acquired[num].Dispose();
			}
		}
	}

	public static Task<T> RunAsync<T>(IEnumerable<string> keys, Func<Task<T>> action)
	{
		return RunAsync(keys, action, 5000);
	}

	public static async Task<T> RunAsync<T>(IEnumerable<string> keys, Func<Task<T>> action, int timeoutMs, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		cancellationToken.ThrowIfCancellationRequested();
		IReadOnlyList<string> ordered = OrderedKeys(keys ?? Array.Empty<string>());
		if (ordered.Count == 0)
		{
			return await action().ConfigureAwait(continueOnCapturedContext: false);
		}
		if (AreHeld(ordered))
		{
			return await action().ConfigureAwait(continueOnCapturedContext: false);
		}
		cancellationToken.ThrowIfCancellationRequested();
		long deadline = Environment.TickCount64 + Math.Max(0, timeoutMs);
		List<IDisposable> acquired = new List<IDisposable>(ordered.Count);
		HashSet<string> previous = HeldKeys.Value;
		HashSet<string> next = ((previous != null) ? new HashSet<string>(previous, StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal));
		try
		{
			foreach (string key in ordered)
			{
				if (previous != null && previous.Contains(key))
				{
					next.Add(key);
					continue;
				}
				int timeoutMs2 = (int)Math.Max(0L, Math.Min(2147483647L, deadline - Environment.TickCount64));
				IDisposable disposable = await Gates.TryAcquireAsync(key, timeoutMs2, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				if (disposable == null)
				{
					throw new EconomyBusyException(string.Format("economy lock busy timeoutMs={0} keys=[{1}]", timeoutMs, string.Join(", ", ordered)));
				}
				acquired.Add(disposable);
				next.Add(key);
			}
			HeldKeys.Value = next;
			return await action().ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			HeldKeys.Value = previous;
			for (int num = acquired.Count - 1; num >= 0; num--)
			{
				acquired[num].Dispose();
			}
		}
	}
}
