using System;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Linq;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public static class AccountModels
{
	private static readonly nLog Log = new nLog("Database.AccountModels");

	private static readonly ReliableWriteBuffer<IUpdatable<Characters>> DBListUpdate = new ReliableWriteBuffer<IUpdatable<Characters>>();

	public static void UpdateCustom(this IUpdatable<Characters> source)
	{
		DBListUpdate.Add(source);
	}

	public static void Start()
	{
		WorkerLifecycle.Start("AccountModels", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await using (ServerDb.OpenMain())
				{
					await DBListUpdate.FlushAsync(async (IUpdatable<Characters> update) =>
					{
						await update.UpdateAsync().ConfigureAwait(continueOnCapturedContext: false);
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write("LogsWorker Exception: " + ex.ToString());
			}
			await Task.Delay(5000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}
}
