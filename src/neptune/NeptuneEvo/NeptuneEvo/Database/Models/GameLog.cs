using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class GameLog
{
	private static readonly nLog Log = new nLog("Database.GameLog");

	public static void Start()
	{
		WorkerLifecycle.Start("GameLog", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushAsync(cancellationToken);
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

	public static async Task FlushAsync(CancellationToken cancellationToken = default(CancellationToken), int batchSize = 256)
	{
		await NeptuneEvo.Core.GameLog.Save(cancellationToken, batchSize);
	}
}
