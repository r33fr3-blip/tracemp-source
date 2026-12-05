using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NeptuneEvo.Utils;

public sealed class ReliableWriteBuffer<T>
{
	private readonly object gate = new object();

	private readonly Queue<T> pending = new Queue<T>();

	private readonly SemaphoreSlim consumer = new SemaphoreSlim(1, 1);

	private readonly int capacity;

	private readonly Func<T, long> sizeOf;

	private readonly long maxBytes;

	private long bytes;

	private readonly Queue<long> weights = new Queue<long>();

	private long rejected;

	public int Count
	{
		get
		{
			lock (gate)
			{
				return pending.Count;
			}
		}
	}

	public long EstimatedBytes
	{
		get
		{
			lock (gate)
			{
				return bytes;
			}
		}
	}

	public long RejectedCount => Interlocked.Read(in rejected);

	public ReliableWriteBuffer(int capacity = 8192, Func<T, long>? sizeOf = null, long maxBytes = long.MaxValue)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		if (maxBytes <= 0)
		{
			throw new ArgumentOutOfRangeException("maxBytes");
		}
		this.capacity = capacity;
		this.sizeOf = sizeOf ?? ((Func<T, long>)((T _) => 1L));
		this.maxBytes = maxBytes;
	}

	public T[] Snapshot()
	{
		lock (gate)
		{
			return pending.ToArray();
		}
	}

	public bool TryAdd(T item)
	{
		long num = sizeOf(item);
		if (num < 0)
		{
			throw new InvalidOperationException("Negative write buffer weight");
		}
		lock (gate)
		{
			if (pending.Count >= capacity || num > maxBytes - bytes)
			{
				Interlocked.Increment(ref rejected);
				return false;
			}
			pending.Enqueue(item);
			weights.Enqueue(num);
			bytes += num;
			return true;
		}
	}

	public void Add(T item)
	{
		if (!TryAdd(item))
		{
			throw new InvalidOperationException($"Write buffer full (capacity={capacity}); item was not accepted");
		}
	}

	public async Task FlushAsync(Func<T, Task> write, int batchSize = 256, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (write == null)
		{
			throw new ArgumentNullException("write");
		}
		await consumer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			for (int index = 0; index < batchSize; index++)
			{
				cancellationToken.ThrowIfCancellationRequested();
				T arg;
				lock (gate)
				{
					if (pending.Count == 0)
					{
						break;
					}
					arg = pending.Peek();
				}
				await write(arg).ConfigureAwait(continueOnCapturedContext: false);
				lock (gate)
				{
					pending.Dequeue();
					bytes -= weights.Dequeue();
				}
			}
		}
		finally
		{
			consumer.Release();
		}
	}
}
