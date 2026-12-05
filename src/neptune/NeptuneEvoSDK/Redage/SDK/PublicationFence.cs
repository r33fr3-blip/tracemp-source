using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Redage.SDK;

public sealed class PublicationFence<TKey> where TKey : notnull
{
	internal sealed class Entry
	{
		public long Version;

		public int Users;
	}

	public sealed class Lease : IDisposable
	{
		private PublicationFence<TKey>? _owner;

		private readonly (TKey Key, Entry Entry, long Version)[] _stamps;

		internal Lease(PublicationFence<TKey> owner, (TKey, Entry, long)[] stamps)
		{
			_owner = owner;
			_stamps = stamps;
		}

		public bool TryPublish(Action publish)
		{
			PublicationFence<TKey> publicationFence = Volatile.Read(ref _owner);
			if (publicationFence == null)
			{
				return false;
			}
			lock (publicationFence._sync)
			{
				if (_owner == null || _stamps.Any(((TKey Key, Entry Entry, long Version) stamp) => stamp.Entry.Version != stamp.Version))
				{
					return false;
				}
				publish();
				return true;
			}
		}

		public void Dispose()
		{
			PublicationFence<TKey> publicationFence = Interlocked.Exchange(ref _owner, null);
			if (publicationFence == null)
			{
				return;
			}
			lock (publicationFence._sync)
			{
				(TKey, Entry, long)[] stamps = _stamps;
				for (int i = 0; i < stamps.Length; i++)
				{
					(TKey, Entry, long) tuple = stamps[i];
					if (--tuple.Item2.Users == 0)
					{
						publicationFence._entries.Remove(tuple.Item1);
					}
				}
			}
		}
	}

	private readonly object _sync = new object();

	private readonly Dictionary<TKey, Entry> _entries = new Dictionary<TKey, Entry>();

	public int Count
	{
		get
		{
			lock (_sync)
			{
				return _entries.Count;
			}
		}
	}

	public Lease Begin(IEnumerable<TKey> keys)
	{
		TKey[] source = keys.Distinct().ToArray();
		lock (_sync)
		{
			(TKey, Entry, long)[] stamps = source.Select((TKey key) =>
			{
				if (!_entries.TryGetValue(key, out Entry value))
				{
					_entries.Add(key, value = new Entry());
				}
				value.Users++;
				return (key: key, entry: value, Version: value.Version);
			}).ToArray();
			return new Lease(this, stamps);
		}
	}

	public void Mutate(IEnumerable<TKey> keys, Action mutation)
	{
		lock (_sync)
		{
			foreach (TKey item in keys.Distinct())
			{
				if (_entries.TryGetValue(item, out Entry value))
				{
					value.Version++;
				}
			}
			mutation();
		}
	}
}
