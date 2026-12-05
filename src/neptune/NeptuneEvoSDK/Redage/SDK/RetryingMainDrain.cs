using System;
using System.Threading;

namespace Redage.SDK;

public sealed class RetryingMainDrain : IDisposable
{
	private readonly string key;

	private readonly Func<bool> hasWork;

	private readonly Action drain;

	private readonly Timer retry;

	private int scheduled;

	private int disposed;

	private long rejected;

	public long RejectedCount => Interlocked.Read(ref rejected);

	public RetryingMainDrain(string key, Func<bool> hasWork, Action drain)
	{
		this.key = key;
		this.hasWork = hasWork;
		this.drain = drain;
		retry = new Timer((object? _) =>
		{
			Schedule();
		}, null, 250, 250);
	}

	public void Schedule()
	{
		if (Volatile.Read(ref disposed) != 0 || !hasWork() || Interlocked.CompareExchange(ref scheduled, 1, 0) != 0)
		{
			return;
		}
		try
		{
			MainThreadDispatcher.EnqueueBackground(key, () =>
			{
				Interlocked.Exchange(ref scheduled, 0);
				if (Volatile.Read(ref disposed) != 0)
				{
					return;
				}
				try
				{
					drain();
				}
				finally
				{
					Schedule();
				}
			}, key);
		}
		catch (InvalidOperationException)
		{
			Interlocked.Increment(ref rejected);
			Interlocked.Exchange(ref scheduled, 0);
		}
	}

	public void Dispose()
	{
		Interlocked.Exchange(ref disposed, 1);
		retry.Dispose();
	}
}
