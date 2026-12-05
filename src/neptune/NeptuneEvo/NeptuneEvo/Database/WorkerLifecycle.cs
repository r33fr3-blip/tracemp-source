using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using Redage.SDK;

namespace NeptuneEvo.Database;

public static class WorkerLifecycle
{
	private static readonly BackgroundWorkerGroup Workers = new BackgroundWorkerGroup(Admin.LifetimeToken);

	public static int ActiveCount => Workers.ActiveCount;

	public static void Start(string name, Func<CancellationToken, Task> worker)
	{
		Workers.Start(name, worker);
	}

	public static Task<bool> DrainAsync(TimeSpan timeout)
	{
		return Workers.DrainAsync(timeout);
	}
}
