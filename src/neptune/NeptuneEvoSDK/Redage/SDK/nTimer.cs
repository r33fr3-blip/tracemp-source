using System;

namespace Redage.SDK;

public class nTimer
{
	public string? ID { get; }

	public string? DiagnosticId { get; }

	public int MS { get; set; }

	public DateTime Next { get; private set; }

	public Action? action { get; set; }

	public bool isOnce { get; set; }

	public bool isTask { get; set; }

	public bool isNapiTask { get; set; }

	public bool isFinished { get; set; }

	internal long NextTickMs { get; set; }

	internal long ScheduleSeq { get; set; }

	public nTimer(Action action_, string id_, int ms_, bool isonce_ = false, bool istask_ = false, bool isnapitask_ = false, string? diagnosticId_ = null)
	{
		action = action_;
		ID = id_;
		DiagnosticId = diagnosticId_ ?? id_;
		MS = ms_;
		Next = DateTime.Now.AddMilliseconds(MS);
		NextTickMs = Environment.TickCount64 + Math.Max(0, MS);
		isOnce = isonce_;
		isTask = istask_;
		isNapiTask = isnapitask_;
		isFinished = false;
	}

	internal void Postpone(int delayMs)
	{
		if (delayMs < 1)
		{
			delayMs = 1;
		}
		NextTickMs = Environment.TickCount64 + delayMs;
		Next = DateTime.Now.AddMilliseconds(delayMs);
	}

	internal void AdvanceNext()
	{
		long tickCount = Environment.TickCount64;
		Next = DateTime.Now.AddMilliseconds(MS);
		NextTickMs += Math.Max(0, MS);
		if (MS > 0)
		{
			long num = tickCount - NextTickMs;
			if (num > 0)
			{
				long num2 = num / MS + 1;
				NextTickMs += num2 * MS;
				Next = DateTime.Now.AddMilliseconds(NextTickMs - tickCount);
			}
		}
	}

	public void Elapsed()
	{
		try
		{
			if (!Timers.IsLive(this) || NextTickMs > Environment.TickCount64)
			{
				return;
			}
			if (isNapiTask)
			{
				if (action != null)
				{
					if (Timers.ShouldSkipNapiEnqueue(this))
					{
						Timers.SkipOrDeferNapi(this);
					}
					else if ((ID == "mainSchedulerPulse") ? MainThreadDispatcher.TryEnqueueCriticalReserved(action, DiagnosticId) : (MainThreadDispatcher.EnqueueCriticalMany(new (Action, string, long)[1] { (action, DiagnosticId, MainThreadLagTracker.BeginEnqueue()) }) > 0))
					{
						Timers.Consume(this);
					}
					else
					{
						Timers.Defer(this);
					}
				}
			}
			else if (isTask)
			{
				if (!Timers.TryEnqueueTask(this))
				{
					Timers.Defer(this);
				}
			}
			else if (Timers.Consume(this))
			{
				action?.Invoke();
			}
		}
		catch (Exception ex)
		{
			Timers.Log.Write($"Elapsed({ID},MS:{MS},ONCE:{isOnce},From:{action?.Target}) Exception: {ex}");
		}
	}
}
