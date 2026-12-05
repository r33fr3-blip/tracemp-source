using System;
using System.Threading;

namespace Redage.SDK;

public static class SqlExecutionScope
{
	private sealed class Scope : IDisposable
	{
		private readonly CancellationToken previous;

		public Scope(CancellationToken token)
		{
			previous = Current.Value;
			Current.Value = token;
		}

		public void Dispose()
		{
			Current.Value = previous;
		}
	}

	private static readonly AsyncLocal<CancellationToken> Current = new AsyncLocal<CancellationToken>();

	public static CancellationToken CurrentToken => Current.Value;

	public static IDisposable Enter(CancellationToken token)
	{
		return new Scope(token);
	}

	public static CancellationTokenSource CreateBudget(CancellationToken token = default(CancellationToken), int budgetMs = 30000)
	{
		CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(Current.Value, token);
		cancellationTokenSource.CancelAfter(Math.Max(1, budgetMs));
		return cancellationTokenSource;
	}
}
