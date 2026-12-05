using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class KeyedRetryBuffer<T>
{
	private sealed class Entry
	{
		public T Item;

		public int Running;

		public int Failures;

		public long Next;
	}

	private readonly ConcurrentDictionary<string, Entry> pending = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

	private readonly object admission = new object();

	private readonly SemaphoreSlim workers;

	private readonly int capacity;

	private readonly Func<long> clock;

	public int Count => pending.Count;

	public KeyedRetryBuffer(int capacity, int parallelism, Func<long>? clock = null)
	{
		if (capacity < 1 || parallelism < 1)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		this.capacity = capacity;
		workers = new SemaphoreSlim(parallelism, parallelism);
		this.clock = clock ?? ((Func<long>)(() => Environment.TickCount64));
	}

	public bool TryAdd(string key, T item)
	{
		lock (admission)
		{
			if (pending.ContainsKey(key))
			{
				return true;
			}
			if (pending.Count >= capacity)
			{
				return false;
			}
			return pending.TryAdd(key, new Entry
			{
				Item = item
			});
		}
	}

	public Task DrainAsync(Func<T, CancellationToken, Task<bool>> apply, CancellationToken ct = default(CancellationToken))
	{
		return Task.WhenAll(from pair in pending.ToArray()
			select RunAsync(pair.Key, pair.Value, apply, ct));
	}

	public bool Remove(string key)
	{
		lock (admission)
		{
			Entry value;
			return pending.TryRemove(key, out value);
		}
	}

	private async Task RunAsync(string key, Entry entry, Func<T, CancellationToken, Task<bool>> apply, CancellationToken ct)
	{
		if (clock() < Interlocked.Read(ref entry.Next) || Interlocked.CompareExchange(ref entry.Running, 1, 0) != 0)
		{
			return;
		}
		bool reserved = false;
		try
		{
			reserved = await workers.WaitAsync(0, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!reserved)
			{
				return;
			}
			lock (admission)
			{
				if (!pending.TryGetValue(key, out Entry value) || value != entry)
				{
					return;
				}
			}
			if (await apply(entry.Item, ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				lock (admission)
				{
					if (pending.TryGetValue(key, out Entry value2) && value2 == entry)
					{
						pending.TryRemove(key, out Entry _);
					}
					return;
				}
			}
			Backoff();
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
		}
		catch
		{
			Backoff();
		}
		finally
		{
			if (reserved)
			{
				workers.Release();
			}
			Interlocked.Exchange(ref entry.Running, 0);
		}
		void Backoff()
		{
			int failures = Math.Min(30, ++entry.Failures);
			Interlocked.Exchange(ref entry.Next, clock() + RetryBackoff.DelayMs(failures, key.GetHashCode()));
		}
	}
}
