using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using LinqToDB.Data;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class SqlSaveTransaction
{
	public static async Task RunAsync(DataConnection db, Func<CancellationToken, Task> save, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (db == null)
		{
			throw new ArgumentNullException("db");
		}
		if (save == null)
		{
			throw new ArgumentNullException("save");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			await using DataConnectionTransaction transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				await save(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				budget.Token.ThrowIfCancellationRequested();
				await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
				try
				{
					await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				throw;
			}
		}
	}
}
