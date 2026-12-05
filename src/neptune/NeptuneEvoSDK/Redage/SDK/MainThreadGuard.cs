using System;
using System.Threading;

namespace Redage.SDK;

public static class MainThreadGuard
{
	[ThreadStatic]
	private static int _dispatchDepth;

	public static bool IsRageMainThread => Thread.CurrentThread.Name == "Main";

	public static bool IsDispatcherContext => _dispatchDepth > 0;

	public static bool IsOnMainThread
	{
		get
		{
			if (!IsRageMainThread)
			{
				return IsDispatcherContext;
			}
			return true;
		}
	}

	public static void EnterDispatchExecution()
	{
		_dispatchDepth++;
	}

	public static void LeaveDispatchExecution()
	{
		if (_dispatchDepth > 0)
		{
			_dispatchDepth--;
		}
	}

	public static void EnsureMain(string id)
	{
	}
}
