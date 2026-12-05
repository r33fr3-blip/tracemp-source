using System;
using System.Collections.Generic;
using System.Threading;

namespace Redage.SDK;

public sealed class SyncKeyedGate
{
	private sealed class Entry
	{
		public readonly object Monitor = new object();

		public int References;
	}

	private sealed class Lease : IDisposable
	{
		private SyncKeyedGate? owner;

		private readonly string key;

		private readonly Entry entry;

		public Lease(SyncKeyedGate owner, string key, Entry entry)
		{
			this.owner = owner;
			this.key = key;
			this.entry = entry;
		}

		public void Dispose()
		{
			SyncKeyedGate syncKeyedGate = owner;
			if (syncKeyedGate != null)
			{
				syncKeyedGate.Release(key, entry, entered: true);
				owner = null;
			}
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

	public IDisposable Acquire(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		Entry value;
		lock (sync)
		{
			if (!entries.TryGetValue(key, out value))
			{
				entries.Add(key, value = new Entry());
			}
			value.References++;
		}
		bool lockTaken = false;
		try
		{
			Monitor.Enter(value.Monitor, ref lockTaken);
			return new Lease(this, key, value);
		}
		finally
		{
			if (!lockTaken)
			{
				Release(key, value, entered: false);
			}
		}
	}

	public bool TryRetire(string key)
	{
		lock (sync)
		{
			return !entries.ContainsKey(key);
		}
	}

	private void Release(string key, Entry entry, bool entered)
	{
		if (entered)
		{
			Monitor.Exit(entry.Monitor);
		}
		lock (sync)
		{
			if (--entry.References == 0)
			{
				entries.Remove(key);
			}
		}
	}
}
