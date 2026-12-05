using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class LatestWriteBuffer<T>
{
	private sealed class Entry
	{
		public T Value;

		public long Version;

		public long Next;

		public int Bytes;

		public int Failures;

		public int Running;

		public LinkedListNode<string>? Node;
	}

	private readonly object sync = new object();

	private readonly Dictionary<string, Entry> pending = new Dictionary<string, Entry>(StringComparer.Ordinal);

	private readonly LinkedList<string> order = new LinkedList<string>();

	private readonly SemaphoreSlim workers;

	private readonly int capacity;

	private readonly long byteCapacity;

	private long bytes;

	private readonly Func<T, int> size;

	private readonly Func<long> clock;

	private long rejected;

	private long failed;

	private long completed;

	public int Count
	{
		get
		{
			lock (sync)
			{
				return pending.Count;
			}
		}
	}

	public long Rejected => Interlocked.Read(ref rejected);

	public long Failed => Interlocked.Read(ref failed);

	public long Completed => Interlocked.Read(ref completed);

	public LatestWriteBuffer(int capacity, long byteCapacity, int parallelism, Func<T, int> size, Func<long>? clock = null)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		if (byteCapacity <= 0)
		{
			throw new ArgumentOutOfRangeException("byteCapacity");
		}
		if (parallelism <= 0)
		{
			throw new ArgumentOutOfRangeException("parallelism");
		}
		this.capacity = capacity;
		this.byteCapacity = byteCapacity;
		workers = new SemaphoreSlim(parallelism, parallelism);
		this.size = size ?? throw new ArgumentNullException("size");
		this.clock = clock ?? ((Func<long>)(() => Environment.TickCount64));
	}

	public bool ContainsKey(string key)
	{
		lock (sync)
		{
			return pending.ContainsKey(key);
		}
	}

	public bool TrySetMany(IReadOnlyDictionary<string, T> values)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, T> value3 in values)
		{
			if (string.IsNullOrWhiteSpace(value3.Key))
			{
				throw new ArgumentException("Snapshot key required", "values");
			}
			dictionary.Add(value3.Key, size(value3.Value));
		}
		lock (sync)
		{
			long num = bytes;
			int num2 = pending.Count;
			foreach (KeyValuePair<string, int> item in dictionary)
			{
				if (item.Value < 0 || item.Value > 524288)
				{
					Interlocked.Increment(ref rejected);
					return false;
				}
				if (pending.TryGetValue(item.Key, out Entry value))
				{
					num -= value.Bytes;
				}
				else
				{
					num2++;
				}
				num += item.Value;
			}
			if (num > byteCapacity || num2 > capacity)
			{
				Interlocked.Increment(ref rejected);
				return false;
			}
			foreach (KeyValuePair<string, T> value4 in values)
			{
				if (!pending.TryGetValue(value4.Key, out Entry value2))
				{
					value2 = new Entry();
					pending.Add(value4.Key, value2);
					value2.Node = order.AddLast(value4.Key);
				}
				value2.Bytes = dictionary[value4.Key];
				value2.Value = value4.Value;
				value2.Version++;
			}
			bytes = num;
			return true;
		}
	}

	public bool TrySet(string key, T value)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			throw new ArgumentException("Snapshot key required", "key");
		}
		int num = size(value);
		lock (sync)
		{
			pending.TryGetValue(key, out Entry value2);
			if (num < 0 || num > 524288 || num > byteCapacity - (bytes - (value2?.Bytes ?? 0)) || (value2 == null && pending.Count >= capacity))
			{
				Interlocked.Increment(ref rejected);
				return false;
			}
			if (value2 == null)
			{
				value2 = new Entry();
				pending.Add(key, value2);
				value2.Node = order.AddLast(key);
			}
			bytes += num - value2.Bytes;
			value2.Bytes = num;
			value2.Value = value;
			value2.Version++;
			return true;
		}
	}

	public async Task DrainAsync(Func<T, CancellationToken, Task> apply, CancellationToken ct = default(CancellationToken))
	{
		List<Task> list = new List<Task>();
		List<string> list2 = new List<string>();
		lock (sync)
		{
			int num = Math.Min(64, order.Count);
			for (int i = 0; i < num; i++)
			{
				LinkedListNode<string> first = order.First;
				list2.Add(first.Value);
				order.RemoveFirst();
				order.AddLast(first);
			}
		}
		foreach (string item in list2)
		{
			list.Add(RunAsync(item, apply, ct));
		}
		await Task.WhenAll(list).ConfigureAwait(continueOnCapturedContext: false);
	}

	private async Task RunAsync(string key, Func<T, CancellationToken, Task> apply, CancellationToken ct)
	{
		Entry entry;
		T value;
		long version;
		lock (sync)
		{
			if (!pending.TryGetValue(key, out entry) || entry.Running != 0 || clock() < entry.Next)
			{
				return;
			}
			entry.Running = 1;
			value = entry.Value;
			version = entry.Version;
		}
		bool held = false;
		try
		{
			held = await workers.WaitAsync(0, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!held)
			{
				return;
			}
			await apply(value, ct).ConfigureAwait(continueOnCapturedContext: false);
			lock (sync)
			{
				if (entry.Version == version)
				{
					pending.Remove(key);
					order.Remove(entry.Node);
					bytes -= entry.Bytes;
				}
				else
				{
					entry.Next = 0L;
					entry.Failures = 0;
				}
			}
			Interlocked.Increment(ref completed);
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
		}
		catch
		{
			Interlocked.Increment(ref failed);
			lock (sync)
			{
				entry.Next = clock() + RetryBackoff.DelayMs(Math.Min(30, ++entry.Failures), key.GetHashCode());
			}
		}
		finally
		{
			if (held)
			{
				workers.Release();
			}
			lock (sync)
			{
				entry.Running = 0;
			}
		}
	}
}
