using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Chars;

public sealed class LazyItemStore
{
	public delegate void EnsureLoadedHandler(string locationName);

	private const int KnownEmptyTtlSeconds = 300;

	private const int KnownEmptyMaxEntries = 10000;

	private const int KnownEmptySweepBatch = 500;

	private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>> _map = new ConcurrentDictionary<string, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>>();

	private readonly ConcurrentDictionary<string, long> _knownEmpty = new ConcurrentDictionary<string, long>();

	private readonly ConcurrentDictionary<string, byte> _recentlyUsed = new ConcurrentDictionary<string, byte>();

	private readonly ConcurrentDictionary<string, byte> _loading = new ConcurrentDictionary<string, byte>();

	private readonly ConcurrentDictionary<string, long> _revisions = new ConcurrentDictionary<string, long>();

	private long _revision;

	public EnsureLoadedHandler? EnsureLoadedCallback { get; set; }

	public ConcurrentDictionary<string, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>> Raw => _map;

	public ICollection<string> LoadedKeys => _map.Keys;

	public ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> this[string key]
	{
		get
		{
			EnsureLoadedCallback?.Invoke(key);
			Touch(key);
			if (_map.TryGetValue(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value))
			{
				return value;
			}
			return new ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>();
		}
		set
		{
			_map[key] = value;
			ClearKnownEmpty(key);
			Touch(key);
			MarkChanged(key);
		}
	}

	public IEnumerable<string> KnownEmptyKeys => _knownEmpty.Keys;

	private static long NowMs()
	{
		return Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
	}

	public bool ContainsKey(string key)
	{
		EnsureLoadedCallback?.Invoke(key);
		Touch(key);
		return _map.ContainsKey(key);
	}

	public bool TryGetValue(string? key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>? value)
	{
		value = null;
		if (key == null)
		{
			return false;
		}
		EnsureLoadedCallback?.Invoke(key);
		Touch(key);
		return _map.TryGetValue(key, out value);
	}

	public bool TryAdd(string key, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value)
	{
		bool flag = _map.TryAdd(key, value);
		if (flag || _map.ContainsKey(key))
		{
			ClearKnownEmpty(key);
		}
		if (flag)
		{
			Touch(key);
			MarkChanged(key);
		}
		return flag;
	}

	public bool TryRemove(string key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>? value)
	{
		bool flag = _map.TryRemove(key, out value);
		if (flag)
		{
			MarkChanged(key);
		}
		ForgetMeta(key);
		return flag;
	}

	public void MarkKnownEmpty(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_knownEmpty[key] = NowMs();
			if (_knownEmpty.Count > 10000)
			{
				SweepKnownEmpty(force: true);
			}
		}
	}

	public bool IsLoading(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			return _loading.ContainsKey(key);
		}
		return false;
	}

	public void BeginLoading(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_loading[key] = 0;
		}
	}

	public void EndLoading(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_loading.TryRemove(key, out var _);
		}
	}

	public bool IsKnownEmpty(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		if (!_knownEmpty.TryGetValue(key, out var value))
		{
			return false;
		}
		if (NowMs() - value <= 300000)
		{
			return true;
		}
		_knownEmpty.TryRemove(key, out var _);
		return false;
	}

	public void ClearKnownEmpty(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_knownEmpty.TryRemove(key, out var _);
		}
	}

	public void Touch(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_recentlyUsed[key] = 0;
		}
	}

	public bool ConsumeRecentlyUsed(string key)
	{
		byte value;
		if (!string.IsNullOrEmpty(key))
		{
			return _recentlyUsed.TryRemove(key, out value);
		}
		return false;
	}

	public void ForgetMeta(string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			_knownEmpty.TryRemove(key, out var value);
			_recentlyUsed.TryRemove(key, out var _);
			_revisions.TryRemove(key, out value);
		}
	}

	public long GetRevision(string key)
	{
		if (string.IsNullOrEmpty(key) || !_revisions.TryGetValue(key, out var value))
		{
			return 0L;
		}
		return value;
	}

	public long MarkChanged(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return 0L;
		}
		long num = Interlocked.Increment(ref _revision);
		_revisions[key] = num;
		return num;
	}

	public bool TryGetRaw(string key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>? value)
	{
		return _map.TryGetValue(key, out value);
	}

	public void SweepKnownEmpty(bool force = false)
	{
		try
		{
			long num = NowMs();
			long num2 = 300000L;
			int num3 = 0;
			foreach (KeyValuePair<string, long> item in _knownEmpty)
			{
				if (num3 < 500 || force)
				{
					bool flag = num - item.Value > num2;
					bool flag2 = force && _knownEmpty.Count > 10000;
					if ((flag | flag2) && _knownEmpty.TryRemove(item.Key, out var _))
					{
						num3++;
					}
					if (force && _knownEmpty.Count <= 5000)
					{
						break;
					}
					continue;
				}
				break;
			}
		}
		catch
		{
		}
	}
}
