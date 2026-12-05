using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Redage.SDK;

public class nLog
{
	private sealed class FileEntry
	{
		public DateTime At;

		public string Line = "";

		public bool EventParser;
	}

	public enum Type
	{
		Info,
		Warn,
		Error,
		Success
	}

	private static readonly TimeZoneInfo MskTimeZone = TimeZoneInfo.FindSystemTimeZoneById(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Russian Standard Time" : "Europe/Moscow");

	private static readonly object _fileLogLock = new object();

	private static string? _logDirectory;

	private static volatile bool _canWriteToConsole = true;

	private static readonly BlockingCollection<FileEntry> FileEntries = new BlockingCollection<FileEntry>(8192);

	private static long _droppedFileEntries;

	private static int _pendingFileEntries;

	private static readonly Thread FileWriter = StartFileWriter();

	private static readonly BlockingCollection<string> ConsoleEntries = new BlockingCollection<string>(2048);

	private static long _droppedConsoleEntries;

	private static readonly Thread ConsoleWriter = StartConsoleWriter();

	private static DateTime NowMskWall => TimeZoneInfo.ConvertTime(DateTime.Now.ToUniversalTime(), MskTimeZone);

	public static long DroppedConsoleEntries => Interlocked.Read(ref _droppedConsoleEntries);

	public string? Reference { get; set; }

	public bool CanDebug { get; set; }

	private static Thread StartConsoleWriter()
	{
		Thread thread = new Thread(() =>
		{
			foreach (string item in ConsoleEntries.GetConsumingEnumerable())
			{
				TryConsoleWriteLine(item);
			}
		});
		thread.IsBackground = true;
		thread.Name = "ServerConsoleWriter";
		thread.Start();
		return thread;
	}

	private static void EnqueueConsole(string line)
	{
		if (line.Length > 4096)
		{
			line = line.Substring(0, 4096) + " [console truncated; see file log]";
		}
		if (_canWriteToConsole && !ConsoleEntries.TryAdd(line))
		{
			Interlocked.Increment(ref _droppedConsoleEntries);
		}
	}

	private static Thread StartFileWriter()
	{
		Thread thread = new Thread(DrainFileEntries);
		thread.IsBackground = true;
		thread.Name = "ServerLogWriter";
		thread.Start();
		AppDomain.CurrentDomain.ProcessExit += (object? _, EventArgs __) =>
		{
			FlushFileLogs();
		};
		return thread;
	}

	public static bool FlushFileLogs(int timeoutMs = 1500)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (Volatile.Read(ref _pendingFileEntries) != 0)
		{
			if (stopwatch.ElapsedMilliseconds >= timeoutMs)
			{
				return false;
			}
			Thread.Sleep(10);
		}
		return true;
	}

	private static void DrainFileEntries()
	{
		foreach (FileEntry item2 in FileEntries.GetConsumingEnumerable())
		{
			List<FileEntry> list = new List<FileEntry> { item2 };
			FileEntry item;
			while (list.Count < 256 && FileEntries.TryTake(out item))
			{
				list.Add(item);
			}
			long num = Interlocked.Exchange(ref _droppedFileEntries, 0L);
			for (int i = 0; i < 3; i++)
			{
				try
				{
					Directory.CreateDirectory("logs");
					Dictionary<string, StringBuilder> dictionary = new Dictionary<string, StringBuilder>();
					foreach (FileEntry item3 in list)
					{
						string text = Path.Combine("logs", $"server-{item3.At:yyyy-MM-dd}.log");
						int num2 = 1;
						while (File.Exists(text) && new FileInfo(text).Length >= 33554432)
						{
							text = Path.Combine("logs", $"server-{item3.At:yyyy-MM-dd}.{num2}.log");
							num2++;
						}
						if (!dictionary.TryGetValue(text, out var value))
						{
							value = (dictionary[text] = new StringBuilder());
						}
						value.Append(item3.At.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(' ').AppendLine(item3.Line);
					}
					if (num > 0)
					{
						using Dictionary<string, StringBuilder>.ValueCollection.Enumerator enumerator3 = dictionary.Values.GetEnumerator();
						if (enumerator3.MoveNext())
						{
							enumerator3.Current.AppendLine($"Logger | dropped={num} file queue full or disk write failed");
						}
					}
					foreach (KeyValuePair<string, StringBuilder> item4 in dictionary)
					{
						File.AppendAllText(item4.Key, item4.Value.ToString(), Encoding.UTF8);
					}
					foreach (FileEntry item5 in list)
					{
						if (item5.EventParser)
						{
							WriteToFile(item5.Line);
						}
					}
				}
				catch
				{
					if (i == 2)
					{
						Interlocked.Add(ref _droppedFileEntries, num + list.Count);
					}
					else
					{
						Thread.Sleep(250);
					}
					continue;
				}
				break;
			}
			Interlocked.Add(ref _pendingFileEntries, -list.Count);
		}
	}

	private void EnqueueFile(string line)
	{
		Interlocked.Increment(ref _pendingFileEntries);
		if (!FileEntries.TryAdd(new FileEntry
		{
			At = NowMskWall,
			Line = line,
			EventParser = (Reference == "EventParser")
		}))
		{
			Interlocked.Decrement(ref _pendingFileEntries);
			Interlocked.Increment(ref _droppedFileEntries);
		}
	}

	public nLog(string? _reference = null, bool _canDebug = false)
	{
		if (_reference == null)
		{
			_reference = "Logger";
		}
		Reference = _reference;
		CanDebug = _canDebug;
	}

	public void Write(string text, Type logType = Type.Info)
	{
		string text2 = NowMskWall.ToString("HH':'mm':'ss.fff") + " | ";
		switch (logType)
		{
		default:
			return;
		case Type.Error:
			text2 += "Error";
			break;
		case Type.Warn:
			text2 += "Warn";
			break;
		case Type.Info:
			text2 += "Info";
			break;
		case Type.Success:
			text2 += "Succ";
			break;
		}
		string line = text2 + " | " + Reference + " | " + text;
		EnqueueFile(line);
		EnqueueConsole(line);
	}

	private static void TryConsoleWriteLine(string text)
	{
		if (!_canWriteToConsole)
		{
			return;
		}
		try
		{
			Console.WriteLine(text);
		}
		catch (IOException)
		{
			_canWriteToConsole = false;
		}
		catch (ObjectDisposedException)
		{
			_canWriteToConsole = false;
		}
		catch (InvalidOperationException)
		{
			_canWriteToConsole = false;
		}
		catch (Exception)
		{
			_canWriteToConsole = false;
		}
	}

	private static void WriteToFile(string logLine)
	{
		try
		{
			if (_logDirectory == null)
			{
				_logDirectory = "logs";
				if (!Directory.Exists(_logDirectory))
				{
					Directory.CreateDirectory(_logDirectory);
				}
			}
			string path = Path.Combine(_logDirectory, "EventParser.txt");
			string text = $"{NowMskWall:yyyy-MM-dd HH:mm:ss}: {logLine}";
			lock (_fileLogLock)
			{
				File.AppendAllText(path, text + Environment.NewLine, Encoding.UTF8);
			}
		}
		catch
		{
		}
	}

	public void Debug(string text, Type logType = Type.Info)
	{
		if (CanDebug)
		{
			string text2 = NowMskWall.ToString("HH':'mm':'ss.fff") + " | ";
			switch (logType)
			{
			default:
				return;
			case Type.Error:
				text2 += "Error";
				break;
			case Type.Warn:
				text2 += "Warn";
				break;
			case Type.Info:
				text2 += "Info";
				break;
			case Type.Success:
				text2 += "Succ";
				break;
			}
			string line = text2 + " | " + Reference + " | " + text;
			EnqueueFile(line);
			EnqueueConsole(line);
		}
	}
}
