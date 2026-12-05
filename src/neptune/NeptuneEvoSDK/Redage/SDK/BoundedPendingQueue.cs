using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class BoundedPendingQueue<T>
{
	private readonly object gate = new object();

	private readonly Queue<(T Item, long Bytes)> items = new Queue<(T, long)>();

	private readonly int capacity;

	private readonly long byteLimit;

	private readonly Func<T, long> estimate;

	private long bytes;

	private long rejected;

	private Task writerTail = Task.CompletedTask;

	private int waitingWriters;

	public int WaitingWriters
	{
		get
		{
			lock (gate)
			{
				return waitingWriters;
			}
		}
	}

	public bool IsEmpty
	{
		get
		{
			lock (gate)
			{
				return items.Count == 0;
			}
		}
	}

	public int Count
	{
		get
		{
			lock (gate)
			{
				return items.Count;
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

	public long RejectedCount => Interlocked.Read(ref rejected);

	public BoundedPendingQueue(int capacity, Func<T, long>? estimate = null, long byteLimit = long.MaxValue)
	{
		if (capacity < 1 || byteLimit < 1)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		this.capacity = capacity;
		this.estimate = estimate ?? ((Func<T, long>)((T _) => 1L));
		this.byteLimit = byteLimit;
	}

	public void Enqueue(T item)
	{
		long num = estimate(item);
		if (num < 0)
		{
			throw new ArgumentException("Negative queue weight");
		}
		lock (gate)
		{
			if (items.Count >= capacity || num > byteLimit - bytes)
			{
				Interlocked.Increment(ref rejected);
				throw new InvalidOperationException("Pending queue full; new work was not accepted");
			}
			items.Enqueue((item, num));
			bytes += num;
		}
	}

	public async Task EnqueueAsync(T item, CancellationToken ct = default(CancellationToken))
	{
		TaskCompletionSource<bool> released = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Task task;
		lock (gate)
		{
			if (waitingWriters >= capacity)
			{
				Interlocked.Increment(ref rejected);
				throw new InvalidOperationException("Pending producer capacity exhausted; item was not accepted");
			}
			waitingWriters++;
			task = writerTail;
			writerTail = released.Task;
		}
		try
		{
			await task.ConfigureAwait(continueOnCapturedContext: false);
			while (true)
			{
				ct.ThrowIfCancellationRequested();
				try
				{
					Enqueue(item);
					break;
				}
				catch (InvalidOperationException)
				{
					await Task.Delay(25, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
		finally
		{
			lock (gate)
			{
				waitingWriters--;
			}
			released.TrySetResult(result: true);
		}
	}

	public bool TryDequeue(out T item)
	{
		lock (gate)
		{
			if (items.Count == 0)
			{
				item = default;
				return false;
			}
			(T, long) tuple = items.Dequeue();
			bytes -= tuple.Item2;
			(item, _) = tuple;
			return true;
		}
	}
}
