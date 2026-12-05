using System;
using System.Collections.Generic;

namespace Redage.SDK;

public static class MainBatchSlice
{
	public static void Run<T>(IReadOnlyList<T> items, ref int cursor, int countLimit, int budgetMs, Action<T> apply, Action<T, Exception> failed, Func<long>? clock = null)
	{
		Func<long> func = clock ?? ((Func<long>)(() => Environment.TickCount64));
		int num = Math.Min(items.Count, cursor + countLimit);
		long num2 = func() + budgetMs;
		while (cursor < num)
		{
			T val = items[cursor++];
			try
			{
				apply(val);
			}
			catch (Exception arg)
			{
				failed(val, arg);
			}
			if (func() >= num2)
			{
				break;
			}
		}
	}
}
