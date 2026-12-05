using System;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Debugs;
using NeptuneEvo.Players.Phone.Messages;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Phone
{
	private static readonly nLog Log = new nLog("Database.Phone");

	public static void Start()
	{
		WorkerLifecycle.Start("Phone", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushAsync(null, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			await Task.Delay(5000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task FlushAsync(ServerBD? db = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (!NeptuneEvo.Players.Phone.Messages.Repository.IsCountUpdateMessages())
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
			await NeptuneEvo.Players.Phone.Messages.Repository.UpdateMessages(db, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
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
