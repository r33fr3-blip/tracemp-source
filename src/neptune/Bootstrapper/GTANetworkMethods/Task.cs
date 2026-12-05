using System;
using System.Threading.Tasks;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Task : Clean
{
	public void Run(Action task, long delayTime = 0L)
	{
		TaskMngr.Run(task, delayTime);
	}

	public Task<object> WaitForMainThread(long delayTime = 0L)
	{
		TaskCompletionSource<object> tsk = new TaskCompletionSource<object>();
		NAPI.Task.Run(() =>
		{
			tsk.SetResult(null);
		}, delayTime);
		return tsk.Task;
	}
}
