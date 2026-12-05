using System;
using System.Collections.Generic;

namespace Redage.SDK;

public sealed class BoundedTtlCache<TKey, TValue> where TKey : notnull
{
	private sealed class Entry
	{
		public TKey Key;

		public TValue Value;

		public long ExpiresAt;

		public Entry(TKey key, TValue value, long expiresAt)
		{
			Key = key;
			Value = value;
			ExpiresAt = expiresAt;
		}
	}

	private readonly object _sync = new object();

	private readonly Dictionary<TKey, Entry> _entries;

	private readonly Queue<Entry> _order = new Queue<Entry>();

	private readonly int _capacity;

	private readonly Func<long> _clock;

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

	public BoundedTtlCache(int capacity, IEqualityComparer<TKey>? comparer = null, Func<long>? monotonicClock = null)
	{
		if (capacity < 1)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		_capacity = capacity;
		_entries = new Dictionary<TKey, Entry>(comparer);
		_clock = monotonicClock ?? ((Func<long>)(() => Environment.TickCount64));
	}

	public void Put(TKey key, TValue value, TimeSpan ttl)
	{
		Entry entry = new Entry(key, value, _clock() + (long)Math.Max(1.0, Math.Min(2147483647.0, ttl.TotalMilliseconds)));
		lock (_sync)
		{
			_entries[key] = entry;
			_order.Enqueue(entry);
			while (_order.Count > _capacity)
			{
				Entry entry2 = _order.Dequeue();
				if (_entries.TryGetValue(entry2.Key, out Entry value2) && value2 == entry2)
				{
					_entries.Remove(entry2.Key);
				}
			}
		}
	}

	public bool TryGet(TKey key, out TValue value)
	{
		lock (_sync)
		{
			if (_entries.TryGetValue(key, out Entry value2))
			{
				if (value2.ExpiresAt > _clock())
				{
					value = value2.Value;
					return true;
				}
				_entries.Remove(key);
			}
			value = default;
			return false;
		}
	}

	public bool TryRemove(TKey key, out TValue value)
	{
		lock (_sync)
		{
			if (_entries.TryGetValue(key, out Entry value2))
			{
				_entries.Remove(key);
				value = value2.Value;
				return true;
			}
			value = default;
			return false;
		}
	}

	public bool RemoveIfValue(TKey key, TValue expected)
	{
		lock (_sync)
		{
			if (!_entries.TryGetValue(key, out Entry value) || !EqualityComparer<TValue>.Default.Equals(value.Value, expected))
			{
				return false;
			}
			return _entries.Remove(key);
		}
	}
}
