using System;
using System.Diagnostics;
using System.Runtime;
using System.Text;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class MemoryProbe
{
	private static readonly nLog Log = new nLog("MemoryProbe");

	private static long _lastWorkingSet;

	private static long _lastHeap;

	private static long _lastTimestamp;

	private const long ZeroMbBytes = 524288L;

	public static void LogGcMode()
	{
		try
		{
			ResetStepClock();
			bool flag = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOTNET_gcServer"));
			bool flag2 = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COMPlus_gcServer"));
			bool isServerGC = GCSettings.IsServerGC;
			Log.Write(string.Format("[MEM] GC mode: IsServerGC={0} LatencyMode={1} Processors={2} envDotnetGcServer={3} envCompluGcServer={4}", isServerGC, GCSettings.LatencyMode, Environment.ProcessorCount, flag ? "set" : "missing", flag2 ? "set" : "missing"));
			if ((flag | flag2) && !isServerGC)
			{
				Log.Write("[MEM] GC warning: gcServer env present but IsServerGC=False (RAGE host may ignore/override; GC cannot change after process start)", nLog.Type.Warn);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LogGcMode Exception: {arg}");
		}
	}

	public static void ResetStepClock()
	{
		_lastTimestamp = 0L;
		_lastWorkingSet = 0L;
		_lastHeap = 0L;
	}

	public static string TakeStepMsSuffix()
	{
		return SampleAndFormatSuffix();
	}

	public static void Checkpoint(string step)
	{
		try
		{
			Log.Write("[MEM] " + step + ":" + SampleAndFormatSuffix());
		}
		catch (Exception arg)
		{
			Log.Write($"Checkpoint({step}) Exception: {arg}");
		}
	}

	public static void LogLiveHeap(string step)
	{
		try
		{
			Log.Write("[MEM] " + step + ":" + SampleAndFormatSuffix());
		}
		catch (Exception arg)
		{
			Log.Write($"LogLiveHeap({step}) Exception: {arg}");
		}
	}

	[Obsolete("Forced full GC stalls the process; use Checkpoint/LogLiveHeap.")]
	public static void LogForcedHeap(string step)
	{
		LogLiveHeap(step);
	}

	private static string SampleAndFormatSuffix()
	{
		using Process process = Process.GetCurrentProcess();
		process.Refresh();
		long workingSet = process.WorkingSet64;
		long totalMemory = GC.GetTotalMemory(forceFullCollection: false);
		long bytes = ((_lastWorkingSet == 0L) ? workingSet : (workingSet - _lastWorkingSet));
		long bytes2 = ((_lastHeap == 0L) ? totalMemory : (totalMemory - _lastHeap));
		_lastWorkingSet = workingSet;
		_lastHeap = totalMemory;
		StringBuilder stringBuilder = new StringBuilder(64);
		stringBuilder.Append(" WS=").Append(FormatMb(workingSet));
		AppendDelta(stringBuilder, bytes);
		stringBuilder.Append(" Private=").Append(FormatMb(process.PrivateMemorySize64));
		stringBuilder.Append(" Heap=").Append(FormatMb(totalMemory));
		AppendDelta(stringBuilder, bytes2);
		long timestamp = Stopwatch.GetTimestamp();
		if (_lastTimestamp != 0L)
		{
			long num = (timestamp - _lastTimestamp) * 1000 / Stopwatch.Frequency;
			if (num > 0)
			{
				stringBuilder.Append(" [").Append(num).Append("ms]");
			}
		}
		_lastTimestamp = timestamp;
		return stringBuilder.ToString();
	}

	private static string FormatMb(long bytes)
	{
		return $"{(double)bytes / 1048576.0:F1}MB";
	}

	private static void AppendDelta(StringBuilder sb, long bytes)
	{
		if (Math.Abs(bytes) >= 524288)
		{
			string value = ((bytes >= 0) ? "+" : "");
			sb.Append(" (").Append(value).Append(FormatMb(bytes))
				.Append(')');
		}
	}
}
