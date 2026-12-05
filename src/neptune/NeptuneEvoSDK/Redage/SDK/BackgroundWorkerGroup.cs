using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class BackgroundWorkerGroup
{
	private readonly object _sync = new object();

	private readonly Dictionary<string, Task> _workers = new Dictionary<string, Task>(StringComparer.Ordinal);

	private readonly CancellationToken _lifetime;

	private readonly nLog _log = new nLog("BackgroundWorkers");

	public int ActiveCount
	{
		get
		{
			lock (_sync)
			{
				return Enumerable.Count(_workers.Values, (Task worker) => !worker.IsCompleted);
			}
		}
	}

	public BackgroundWorkerGroup(CancellationToken lifetime)
	{
		_lifetime = lifetime;
	}

	public bool Start(string name, Func<CancellationToken, Task> worker)
	{
		if (worker == null)
		{
			throw new ArgumentNullException("worker");
		}
		lock (_sync)
		{
			if (_lifetime.IsCancellationRequested || (_workers.TryGetValue(name, out Task value) && !value.IsCompleted))
			{
				return false;
			}
			_workers[name] = Task.Run(async () =>
			{
				using (SqlExecutionScope.Enter(_lifetime))
				{
					try
					{
						await worker(_lifetime).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
					{
					}
					catch (Exception arg)
					{
						_log.Write($"worker={name} failed: {arg}", nLog.Type.Error);
					}
				}
			});
			return true;
		}
	}

	public async Task<bool> DrainAsync(TimeSpan timeout)
	{
		Task[] tasks;
		lock (_sync)
		{
			tasks = _workers.Values.ToArray();
		}
		Task all = Task.WhenAll(tasks);
		using CancellationTokenSource delayCancellation = new CancellationTokenSource();
		Task task = Task.Delay(timeout, delayCancellation.Token);
		if (await Task.WhenAny(all, task).ConfigureAwait(continueOnCapturedContext: false) != all)
		{
			return false;
		}
		delayCancellation.Cancel();
		await all.ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}
}
