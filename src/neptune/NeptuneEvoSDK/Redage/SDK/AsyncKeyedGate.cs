using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class AsyncKeyedGate
{
	private sealed class Entry
	{
		public readonly SemaphoreSlim Semaphore = new SemaphoreSlim(1, 1);

		public int References;
	}

	private sealed class Lease : IDisposable
	{
		private AsyncKeyedGate? owner;

		private readonly string key;

		private readonly Entry entry;

		public Lease(AsyncKeyedGate owner, string key, Entry entry)
		{
			this.owner = owner;
			this.key = key;
			this.entry = entry;
		}

		public void Dispose()
		{
			Interlocked.Exchange(ref owner, null)?.Release(key, entry, acquired: true);
		}
	}

	private readonly object sync = new object();

	private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

	public int Count
	{
		get
		{
			lock (sync)
			{
				return entries.Count;
			}
		}
	}

	public async Task<IDisposable?> TryAcquireAsync(string key, int timeoutMs, CancellationToken cancellationToken = default(CancellationToken))
	{
		Entry entry;
		lock (sync)
		{
			if (!entries.TryGetValue(key, out entry))
			{
				Dictionary<string, Entry> dictionary = entries;
				Entry value;
				entry = (value = new Entry());
				dictionary.Add(key, value);
			}
			entry.References++;
		}
		bool acquired = false;
		try
		{
			acquired = await entry.Semaphore.WaitAsync(Math.Max(0, timeoutMs), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			return acquired ? new Lease(this, key, entry) : null;
		}
		finally
		{
			if (!acquired)
			{
				Release(key, entry, acquired: false);
			}
		}
	}

	private void Release(string key, Entry entry, bool acquired)
	{
		if (acquired)
		{
			entry.Semaphore.Release();
		}
		lock (sync)
		{
			if (--entry.References == 0)
			{
				entries.Remove(key);
				entry.Semaphore.Dispose();
			}
		}
	}
}
