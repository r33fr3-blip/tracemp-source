using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Redage.SDK;

public sealed class PostCommitBuffer<TKey, TValue> where TKey : class
{
	private readonly ConditionalWeakTable<TKey, List<TValue>> pending = new ConditionalWeakTable<TKey, List<TValue>>();

	public void Add(TKey transaction, TValue value)
	{
		List<TValue> orCreateValue = pending.GetOrCreateValue(transaction);
		lock (orCreateValue)
		{
			orCreateValue.Add(value);
		}
	}

	public void PublishCommitted(TKey transaction, Action<TValue> publish)
	{
		if (!pending.TryGetValue(transaction, out List<TValue> value))
		{
			return;
		}
		lock (value)
		{
			pending.Remove(transaction);
			foreach (TValue item in value)
			{
				publish(item);
			}
		}
	}

	public void Discard(TKey transaction)
	{
		pending.Remove(transaction);
	}
}
