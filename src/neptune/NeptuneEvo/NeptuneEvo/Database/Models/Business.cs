using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Business
{
	private static readonly nLog Log = new nLog("Database.Business");

	public static bool HasPending
	{
		get
		{
			if (!BusinessManager.BizList.Values.Any((NeptuneEvo.Core.Business b) => b.IsSave))
			{
				return NeptuneEvo.Businesses.History.Repository.IsCountInsertHistory();
			}
			return true;
		}
	}

	public static void Start()
	{
		WorkerLifecycle.Start("Business", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				using (SqlExecutionScope.Enter(cancellationToken))
				{
					await FlushAsync();
				}
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			await Task.Delay(30000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task FlushAsync(ServerBD? db = null)
	{
		List<int> businessId = (from b in BusinessManager.BizList
			where b.Value.IsSave
			select b.Key).ToList();
		if (!NeptuneEvo.Businesses.History.Repository.IsCountInsertHistory() && businessId.Count == 0)
		{
			return;
		}
		bool ownDb = db == null;
		if (db == null)
		{
			db = ServerDb.OpenMain();
		}
		try
		{
			await NeptuneEvo.Businesses.History.Repository.InsertHistory(db);
			foreach (int item in businessId)
			{
				await BusinessManager.BizList[item].Save(db);
			}
		}
		finally
		{
			if (ownDb)
			{
				await db.DisposeAsync();
			}
		}
	}
}
