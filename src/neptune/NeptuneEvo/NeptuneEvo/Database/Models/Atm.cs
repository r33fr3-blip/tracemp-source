using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.History;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Debugs;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Atm
{
	private static readonly nLog Log = new nLog("Database.Atm");

	public static void Start()
	{
		WorkerLifecycle.Start("Atm", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushAsync(null, cancellationToken);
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

	public static async Task FlushAsync(ServerBD? db = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		using (SqlExecutionScope.Enter(cancellationToken))
		{
			List<uint> atmIds = (from a in NeptuneEvo.Atms.Repository.AtmById.Values
				where a.IsSave
				select a.Id).ToList();
			if (!NeptuneEvo.Atms.History.Repository.IsCountInsertHistory() && atmIds.Count == 0)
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
				await NeptuneEvo.Atms.History.Repository.InsertHistory(db);
				foreach (uint item in atmIds)
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (NeptuneEvo.Atms.Repository.AtmById.TryGetValue(item, out AtmData value))
					{
						await value.Save(db);
					}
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
}
