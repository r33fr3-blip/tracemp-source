using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using NeptuneEvo.Utils;
using Newtonsoft.Json;

namespace NeptuneEvo.CustomEvents;

public static class AsyncEventLog
{
	private sealed class DeferredEventLog
	{
		public string FileName = "";

		public string PlayerName = "";

		public int PlayerId;

		public string EventName = "";

		public object?[] SafeParams = Array.Empty<object>();

		public int MaxParamsChars;

		public DateTime Timestamp;
	}

	private const int QueueCapacity = 50000;

	private const int BatchFlushLines = 256;

	private const int FlushIntervalMs = 250;

	public static readonly string[] DayLogFiles;

	private static readonly BlockingCollection<(string FileName, string Line)> Queue;

	private static readonly BlockingCollection<DeferredEventLog> DeferredQueue;

	private static long _dropped;

	private static long _truncatedOversize;

	private static long _transportChunked;

	private static long _transportDropped;

	private static string? _cachedDate;

	private static string? _cachedDir;

	private static readonly object DirLock;

	private static readonly ConcurrentDictionary<string, long> OversizeLogTicks;

	private static readonly ConcurrentDictionary<string, int> OversizeAggCounts;

	private const int OversizeLogIntervalMs = 30000;

	private static readonly Thread Worker;

	public static long DroppedCount => Interlocked.Read(in _dropped);

	public static long OversizeTruncatedCount => Interlocked.Read(in _truncatedOversize);

	public static long LogTruncatedCount => OversizeTruncatedCount;

	public static long OversizeDroppedCount => OversizeTruncatedCount;

	public static long TransportChunkedCount => Interlocked.Read(in _transportChunked);

	public static long TransportDroppedCount => Interlocked.Read(in _transportDropped);

	static AsyncEventLog()
	{
		DayLogFiles = new string[5] { "CustomEventsFromPlayers.txt", "CustomEventsToPlayers.txt", "CustomEventSecurity.txt", "client_events.txt", "PvPDamageReject.txt" };
		Queue = new BlockingCollection<(string, string)>(50000);
		DeferredQueue = new BlockingCollection<DeferredEventLog>(50000);
		DirLock = new object();
		OversizeLogTicks = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
		OversizeAggCounts = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
		Worker = new Thread(WorkerLoop)
		{
			IsBackground = true,
			Name = "AsyncEventLog"
		};
		Worker.Start();
		try
		{
			EnsureDayLogFiles();
		}
		catch
		{
		}
	}

	public static void NoteTransportChunked()
	{
		Interlocked.Increment(ref _transportChunked);
	}

	public static void NoteTransportDropped()
	{
		Interlocked.Increment(ref _transportDropped);
	}

	public static void Enqueue(string fileName, string line)
	{
		if (!string.IsNullOrEmpty(fileName) && line != null && !Queue.TryAdd((fileName, line)))
		{
			Interlocked.Increment(ref _dropped);
		}
	}

	public static void EnqueuePlayerEvent(string fileName, string playerName, int playerId, string eventName, object?[] safeParams, int maxParamsChars)
	{
		if (!string.IsNullOrEmpty(fileName) && !string.IsNullOrEmpty(eventName))
		{
			DeferredEventLog item = new DeferredEventLog
			{
				FileName = fileName,
				PlayerName = (playerName ?? "?"),
				PlayerId = playerId,
				EventName = eventName,
				SafeParams = (safeParams ?? Array.Empty<object>()),
				MaxParamsChars = maxParamsChars,
				Timestamp = DateTime.Now
			};
			if (!DeferredQueue.TryAdd(item))
			{
				Interlocked.Increment(ref _dropped);
			}
		}
	}

	public static void EnsureDayLogFiles()
	{
		SeedDayLogFiles(GetLogDirectoryCached());
	}

	public static void FlushForTests(int timeoutMs = 5000)
	{
		DateTime dateTime = ServerTime.NowMsk.AddMilliseconds(timeoutMs);
		while ((Queue.Count > 0 || DeferredQueue.Count > 0) && ServerTime.NowMsk < dateTime)
		{
			Thread.Sleep(20);
		}
		Thread.Sleep(300);
	}

	public static void ResetDroppedForTests()
	{
		Interlocked.Exchange(ref _dropped, 0L);
		Interlocked.Exchange(ref _truncatedOversize, 0L);
		Interlocked.Exchange(ref _transportChunked, 0L);
		Interlocked.Exchange(ref _transportDropped, 0L);
	}

	private static string GetLogDirectoryCached()
	{
		string text = DateTime.Now.ToString("yyyy-MM-dd");
		if (_cachedDate == text && _cachedDir != null)
		{
			return _cachedDir;
		}
		lock (DirLock)
		{
			if (_cachedDate == text && _cachedDir != null)
			{
				return _cachedDir;
			}
			string fullPath = Path.GetFullPath(Path.Combine("logs", text));
			if (!Directory.Exists(fullPath))
			{
				Directory.CreateDirectory(fullPath);
			}
			_cachedDate = text;
			_cachedDir = fullPath;
			SeedDayLogFiles(fullPath);
			return fullPath;
		}
	}

	private static void SeedDayLogFiles(string dir)
	{
		string[] dayLogFiles = DayLogFiles;
		foreach (string text in dayLogFiles)
		{
			string path = Path.Combine(dir, text);
			if (!File.Exists(path))
			{
				try
				{
					File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | log_open | {text}{Environment.NewLine}", Encoding.UTF8);
				}
				catch (Exception ex)
				{
					Console.WriteLine("AsyncEventLog.SeedDayLogFiles(" + text + "): " + ex.Message);
				}
			}
		}
	}

	private static void WorkerLoop()
	{
		Dictionary<string, StringBuilder> dictionary = new Dictionary<string, StringBuilder>(StringComparer.Ordinal);
		long num = Environment.TickCount64;
		int pendingLines = 0;
		while (true)
		{
			try
			{
				int num2 = (int)Math.Max(1L, 250 - (Environment.TickCount64 - num));
				bool flag = false;
				if (DeferredQueue.TryTake(out DeferredEventLog item, 0))
				{
					flag = true;
					AppendDeferred(dictionary, item, ref pendingLines);
					while (DeferredQueue.TryTake(out item) && pendingLines < 256)
					{
						AppendDeferred(dictionary, item, ref pendingLines);
					}
				}
				if (Queue.TryTake(out (string, string) item2, (!flag) ? num2 : 0))
				{
					AppendLine(dictionary, item2.Item1, item2.Item2, ref pendingLines);
					while (Queue.TryTake(out item2) && pendingLines < 256)
					{
						AppendLine(dictionary, item2.Item1, item2.Item2, ref pendingLines);
					}
				}
				else if (!flag)
				{
					while (DeferredQueue.TryTake(out item) && pendingLines < 256)
					{
						AppendDeferred(dictionary, item, ref pendingLines);
					}
				}
				long tickCount = Environment.TickCount64;
				if (pendingLines > 0 && (pendingLines >= 256 || tickCount - num >= 250))
				{
					FlushBuffers(dictionary);
					dictionary.Clear();
					pendingLines = 0;
					num = tickCount;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("AsyncEventLog.WorkerLoop: " + ex.Message);
				Thread.Sleep(250);
			}
		}
	}

	private static void AppendLine(Dictionary<string, StringBuilder> buffers, string fileName, string line, ref int pendingLines)
	{
		if (!buffers.TryGetValue(fileName, out StringBuilder value))
		{
			value = (buffers[fileName] = new StringBuilder(4096));
		}
		value.Append(line);
		if (!line.EndsWith("\n", StringComparison.Ordinal) && !line.EndsWith("\r", StringComparison.Ordinal))
		{
			value.Append(Environment.NewLine);
		}
		pendingLines++;
	}

	private static void AppendDeferred(Dictionary<string, StringBuilder> buffers, DeferredEventLog deferred, ref int pendingLines)
	{
		try
		{
			string text;
			try
			{
				text = JsonConvert.SerializeObject(deferred.SafeParams, new JsonSerializerSettings
				{
					ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
					MaxDepth = 3
				});
			}
			catch
			{
				text = "[serialize_error]";
			}
			if (deferred.MaxParamsChars > 0 && text != null && text.Length > deferred.MaxParamsChars)
			{
				Interlocked.Increment(ref _truncatedOversize);
				int num = deferred.SafeParams?.Length ?? 0;
				string text2 = StableHash8(text);
				MaybeLogOversize(deferred.EventName, text.Length, num, text2, deferred.PlayerId);
				text = $"{{meta:event={deferred.EventName},playerId={deferred.PlayerId},paramsLen={text.Length},argCount={num},hash={text2}}}";
			}
			string line = $"{deferred.Timestamp:yyyy-MM-dd HH:mm:ss} | Player: {deferred.PlayerName} ({deferred.PlayerId}) | Event: {deferred.EventName} | Params: {text ?? string.Empty}";
			AppendLine(buffers, deferred.FileName, line, ref pendingLines);
		}
		catch (Exception ex)
		{
			Console.WriteLine("AsyncEventLog.AppendDeferred: " + ex.Message);
		}
	}

	private static string StableHash8(string value)
	{
		uint num = 2166136261u;
		for (int i = 0; i < value.Length; i++)
		{
			num ^= value[i];
			num *= 16777619;
		}
		return (num & 0xFFFFFFFFu).ToString("x8");
	}

	private static void MaybeLogOversize(string eventName, int paramsLen, int argCount, string hash, int playerId)
	{
		if (!Main.ServerSettings.MainThreadLogEnabled)
		{
			return;
		}
		string text = (string.IsNullOrEmpty(eventName) ? "?" : eventName);
		OversizeAggCounts.AddOrUpdate(text, 1, (string _, int n) => n + 1);
		long tickCount = Environment.TickCount64;
		long orAdd = OversizeLogTicks.GetOrAdd(text, 0L);
		if (tickCount - orAdd >= 30000 && OversizeLogTicks.TryUpdate(text, tickCount, orAdd))
		{
			OversizeAggCounts.TryRemove(text, out var value);
			if (value < 1)
			{
				value = 1;
			}
			Console.WriteLine($"AsyncEventLog truncated event={text} count={value} paramsLen={paramsLen} argCount={argCount} hash={hash} lastPlayerId={playerId}");
		}
	}

	private static void FlushBuffers(Dictionary<string, StringBuilder> buffers)
	{
		if (buffers.Count == 0)
		{
			return;
		}
		string logDirectoryCached = GetLogDirectoryCached();
		foreach (KeyValuePair<string, StringBuilder> buffer in buffers)
		{
			try
			{
				File.AppendAllText(Path.Combine(logDirectoryCached, buffer.Key), buffer.Value.ToString(), Encoding.UTF8);
			}
			catch (Exception ex)
			{
				Console.WriteLine("AsyncEventLog.FlushBuffers(" + buffer.Key + "): " + ex.Message);
			}
		}
	}
}
