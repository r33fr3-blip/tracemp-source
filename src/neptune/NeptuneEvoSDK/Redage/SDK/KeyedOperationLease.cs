using System;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class KeyedOperationLease
{
	private readonly AsyncKeyedGate gate;

	private readonly string key;

	private readonly Func<bool>? valid;

	private IDisposable? held;

	private int started;

	public KeyedOperationLease(AsyncKeyedGate gate, string key, Func<bool>? valid = null)
	{
		this.gate = gate ?? throw new ArgumentNullException("gate");
		if (string.IsNullOrWhiteSpace(key))
		{
			throw new ArgumentException("Gate key required", "key");
		}
		this.key = key;
		this.valid = valid;
	}

	public async Task WaitAsync()
	{
		if (Interlocked.CompareExchange(ref started, 1, 0) != 0)
		{
			throw new InvalidOperationException("Each operation requires a fresh lease");
		}
		try
		{
			held = (await gate.TryAcquireAsync(key, 30000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new TimeoutException("Purchase gate busy");
			if (valid != null && !valid())
			{
				throw new OperationCanceledException("Purchase session changed");
			}
		}
		catch
		{
			Release();
			throw;
		}
	}

	public void Release()
	{
		Interlocked.Exchange(ref held, null)?.Dispose();
	}
}
