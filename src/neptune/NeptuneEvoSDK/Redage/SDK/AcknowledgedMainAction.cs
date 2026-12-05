using System;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class AcknowledgedMainAction
{
	private readonly Action action;

	private readonly CancellationToken token;

	private int started;

	public readonly TaskCompletionSource<bool> Completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	public AcknowledgedMainAction(Action action, CancellationToken token)
	{
		this.action = action;
		this.token = token;
	}

	public void Run()
	{
		if (Interlocked.Exchange(ref started, 1) != 0)
		{
			return;
		}
		try
		{
			token.ThrowIfCancellationRequested();
			action();
			Completion.TrySetResult(result: true);
		}
		catch (Exception exception)
		{
			Completion.TrySetException(exception);
		}
	}
}
