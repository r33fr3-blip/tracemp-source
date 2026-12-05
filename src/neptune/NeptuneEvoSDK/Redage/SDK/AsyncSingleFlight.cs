using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class AsyncSingleFlight<TKey, TValue> where TKey : notnull
{
	private readonly ConcurrentDictionary<TKey, Lazy<Task<TValue>>> _pending = new ConcurrentDictionary<TKey, Lazy<Task<TValue>>>();

	public int Count => _pending.Count;

	public async Task<TValue> RunAsync(TKey key, Func<Task<TValue>> loader)
	{
		if (loader == null)
		{
			throw new ArgumentNullException("loader");
		}
		Lazy<Task<TValue>> flight = _pending.GetOrAdd(key, (TKey _) => new Lazy<Task<TValue>>(loader, LazyThreadSafetyMode.ExecutionAndPublication));
		try
		{
			return await flight.Value.ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			((ICollection<KeyValuePair<TKey, Lazy<Task<TValue>>>>)_pending).Remove(new KeyValuePair<TKey, Lazy<Task<TValue>>>(key, flight));
		}
	}
}
