using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using LinqToDB.Async;
using LinqToDB.Linq;
using Redage.SDK;

namespace LinqToDB;

public static class LinqToDBAsyncCompatibility
{
	private static async Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> query, CancellationToken cancellationToken)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		budget.Token.ThrowIfCancellationRequested();
		return await query(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task<int> UpdateScopedAsync<T>(this IUpdatable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return ExecuteAsync((CancellationToken token) => source.UpdateAsync(token), cancellationToken);
	}

	public static async Task<T> FirstOrDefaultAsync<T>(this IQueryable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return await ExecuteAsync((CancellationToken token) => AsyncExtensions.FirstOrDefaultAsync(source, token), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<T> FirstOrDefaultAsync<T>(this IQueryable<T> source, Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		return await ExecuteAsync((CancellationToken token) => AsyncExtensions.FirstOrDefaultAsync(source, predicate, token), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task<List<T>> ToListAsync<T>(this IQueryable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.ToListAsync(source, token), cancellationToken);
	}

	public static Task<T[]> ToArrayAsync<T>(this IQueryable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.ToArrayAsync(source, token), cancellationToken);
	}

	public static Task<bool> AnyAsync<T>(this IQueryable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.AnyAsync(source, token), cancellationToken);
	}

	public static Task<bool> AnyAsync<T>(this IQueryable<T> source, Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.AnyAsync(source, predicate, token), cancellationToken);
	}

	public static Task<int> CountAsync<T>(this IQueryable<T> source, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.CountAsync(source, token), cancellationToken);
	}

	public static Task<int> CountAsync<T>(this IQueryable<T> source, Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		return ExecuteAsync((CancellationToken token) => AsyncExtensions.CountAsync(source, predicate, token), cancellationToken);
	}
}
