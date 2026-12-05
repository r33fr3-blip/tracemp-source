using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using Redage.SDK;

namespace NeptuneEvo.Anticheat;

public static class TacLog
{
	private static readonly nLog Log = new nLog("Anticheat.TacLog");

	private const string RelativePath = "logs/TacAnticheat.txt";

	private const long MaxFileBytes = 8388608L;

	private const int MaxQueueSize = 5000;

	private const int FlushIntervalMs = 1000;

	private static readonly BoundedPendingQueue<string> Queue = new BoundedPendingQueue<string>(5000, (string line) => (long)line.Length * 2L, 16777216L);

	private static int _workerStarted;

	private static readonly SemaphoreSlim Signal = new SemaphoreSlim(0, int.MaxValue);

	private static readonly object FileLock = new object();

	public static long RejectedCount => Queue.RejectedCount;

	public static void Start()
	{
		EnsureWorker();
	}

	private static void EnsureWorker()
	{
		if (Interlocked.CompareExchange(ref _workerStarted, 1, 0) == 0 && Trigger.SetLifecycleTask(WorkerLoopAsync, -1, Admin.LifetimeToken, 0, TaskQueueWorkPolicy.DropTelemetry, "EnsureWorker", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AnticheatEternal\\TacLog.cs", 33) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _workerStarted, 0);
			Log.Write("TacLog SetLifecycleTask admit rejected");
		}
	}

	public static void Write(string line)
	{
		try
		{
			EnsureWorker();
			line = line ?? "";
			if (line.Length > 4000)
			{
				line = line.Substring(0, 4000);
			}
			string item = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line;
			Queue.Enqueue(item);
			if (Queue.Count >= 20)
			{
				Signal.Release();
			}
		}
		catch (InvalidOperationException)
		{
		}
		catch (Exception arg)
		{
			Log.Write($"TacLog.Write Exception: {arg}");
		}
	}

	private static async Task WorkerLoopAsync(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			try
			{
				await Signal.WaitAsync(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				Flush();
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (Exception arg)
			{
				Log.Write($"WorkerLoop Exception: {arg}");
				try
				{
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_00c3;
				}
				catch (OperationCanceledException)
				{
				}
				break;
				end_IL_00c3:;
			}
		}
		Flush();
	}

	private static void Flush()
	{
		if (Queue.IsEmpty)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		int i;
		for (i = 0; i < 500; i++)
		{
			if (!Queue.TryDequeue(out string item))
			{
				break;
			}
			stringBuilder.AppendLine(item);
		}
		if (i == 0)
		{
			return;
		}
		lock (FileLock)
		{
			try
			{
				string directoryName = Path.GetDirectoryName("logs/TacAnticheat.txt");
				if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				RotateIfNeeded();
				File.AppendAllText("logs/TacAnticheat.txt", stringBuilder.ToString(), Encoding.UTF8);
			}
			catch (Exception arg)
			{
				Log.Write($"Flush Exception: {arg}");
			}
		}
	}

	private static void RotateIfNeeded()
	{
		try
		{
			if (File.Exists("logs/TacAnticheat.txt") && new FileInfo("logs/TacAnticheat.txt").Length >= 8388608)
			{
				string text = DateTime.Now.ToString("yyyyMMdd_HHmmss");
				string text2 = "logs/TacAnticheat_" + text + ".txt";
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
				File.Move("logs/TacAnticheat.txt", text2);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RotateIfNeeded Exception: {arg}");
		}
	}
}
