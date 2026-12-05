using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class HostNoise
{
	private sealed class FilteringConsoleWriter : TextWriter
	{
		private readonly TextWriter _inner;

		private static readonly string[] _noise = new string[21]
		{
			"Unable to read data from the transport connection", "Reading from the stream has failed", "The operation was canceled", "A task was canceled", "The response ended prematurely", "An error occurred while sending the request", "Bot API Request timed out", "Duplicate entry", "Deadlock found when trying to get lock", "is not in the database",
			"AddressNotFoundException", "Colorful.ConsoleAccessException", "Windows Principal functionality is not supported", "Удаленный хост принудительно разорвал", "Подключение не установлено", "конечный компьютер отверг", "Операция ввода/вывода была прервана", "HttpRequestException", "SocketException (10054)", "SocketException (10061)",
			"SocketException (995)"
		};

		private static DateTime _filterLastLog = DateTime.MinValue;

		private const int FilterThrottleMinutes = 2;

		public override Encoding Encoding => _inner.Encoding;

		internal FilteringConsoleWriter(TextWriter inner)
		{
			_inner = inner;
		}

		public override void Write(string? value)
		{
			if (string.IsNullOrEmpty(value) || !ContainsNoise(value))
			{
				_inner.Write(value);
			}
		}

		public override void Write(object? value)
		{
			Write(value?.ToString() ?? string.Empty);
		}

		public override void WriteLine(string? value)
		{
			if (string.IsNullOrEmpty(value) || !ContainsNoise(value))
			{
				_inner.WriteLine(value);
			}
			else if (ShouldLogFiltered())
			{
				string arg;
				if (value.IndexOf("Duplicate entry", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					arg = "Duplicate key noise suppressed.";
				}
				else
				{
					arg = ((value.IndexOf("Deadlock found", StringComparison.OrdinalIgnoreCase) >= 0) ? "Deadlock noise suppressed." : "Transport/network error (repeated messages suppressed).");
				}
				_inner.WriteLine($"{DateTime.Now:HH:mm:ss.fff} | Info | HostNoise | {arg}");
			}
		}

		public override void WriteLine(object? value)
		{
			WriteLine(value?.ToString() ?? string.Empty);
		}

		public override void WriteLine()
		{
			_inner.WriteLine();
		}

		private static bool ContainsNoise(string s)
		{
			if (s.IndexOf(" | ", StringComparison.Ordinal) >= 0)
			{
				return false;
			}
			string text = s.Trim();
			if (text.Length == 0)
			{
				return false;
			}
			if (text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0)
			{
				return false;
			}
			string[] noise = _noise;
			foreach (string value in noise)
			{
				if (text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
			return false;
		}

		private static bool ShouldLogFiltered()
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if ((nowMsk - _filterLastLog).TotalMinutes < 2.0)
			{
				return false;
			}
			_filterLastLog = nowMsk;
			return true;
		}
	}

	private static readonly nLog Log = new nLog("HostNoise");

	private static DateTime _lastTransportErrorLog = DateTime.MinValue;

	private const int TransportErrorThrottleMinutes = 2;

	private static DateTime _lastHostNoiseLog = DateTime.MinValue;

	private const int HostNoiseThrottleMinutes = 10;

	private static readonly ConcurrentDictionary<string, DateTime> _formatExFirstChanceLog = new ConcurrentDictionary<string, DateTime>();

	private const int FormatExFirstChanceThrottleMinutes = 1;

	private const int FormatExFirstChanceMaxKeys = 256;

	private static readonly ConcurrentDictionary<string, DateTime> _invalidCastFirstChanceLog = new ConcurrentDictionary<string, DateTime>();

	private const int InvalidCastFirstChanceThrottleMinutes = 1;

	private const int InvalidCastFirstChanceMaxKeys = 256;

	private static readonly ConcurrentDictionary<string, DateTime> _overflowExFirstChanceLog = new ConcurrentDictionary<string, DateTime>();

	private const int OverflowExFirstChanceThrottleMinutes = 1;

	private const int OverflowExFirstChanceMaxKeys = 256;

	private static int _consoleEncodingConfigured;

	private static int _consoleWritersConfigured;

	public static void Install()
	{
		TrySetConsoleUtf8Encoding();
		TryConfigureConsoleWriters();
		AppDomain.CurrentDomain.FirstChanceException += OnFormatExceptionFirstChance;
		AppDomain.CurrentDomain.FirstChanceException += OnInvalidCastExceptionFirstChance;
		AppDomain.CurrentDomain.FirstChanceException += OnOverflowExceptionFirstChance;
		AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
		TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
	}

	public static void TrySetConsoleUtf8Encoding()
	{
		if (Interlocked.CompareExchange(ref _consoleEncodingConfigured, 1, 0) != 0)
		{
			return;
		}
		try
		{
			Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
		}
		catch
		{
		}
		if (!HasUsableConsole())
		{
			return;
		}
		try
		{
			Console.InputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
		}
		catch
		{
		}
	}

	public static void TryConfigureConsoleWriters()
	{
		if (Interlocked.CompareExchange(ref _consoleWritersConfigured, 1, 0) != 0)
		{
			return;
		}
		try
		{
			if (!(Console.Out is FilteringConsoleWriter))
			{
				Console.SetOut(new FilteringConsoleWriter(new BufferedConsoleWriter(Console.Out)));
			}
			if (!(Console.Error is FilteringConsoleWriter))
			{
				Console.SetError(new FilteringConsoleWriter(new BufferedConsoleWriter(Console.Error)));
			}
		}
		catch
		{
		}
	}

	private static void OnUnhandledException(object? sender, UnhandledExceptionEventArgs args)
	{
		try
		{
			if (args.ExceptionObject is Exception ex)
			{
				if (IsHostNoiseException(ex))
				{
					TryLogHostNoise("UnhandledException", ex);
				}
				else if (IsTransportConnectionError(ex) && TryLogTransportError())
				{
					Log.Write("UnhandledException: Transport connection error.");
				}
				else if (!IsTransportConnectionError(ex))
				{
					Log.Write($"UnhandledException: {ex}");
				}
			}
			else
			{
				Log.Write($"UnhandledException: {args.ExceptionObject}");
			}
		}
		catch
		{
		}
	}

	private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
	{
		try
		{
			AggregateException exception = args.Exception;
			if (exception == null)
			{
				args.SetObserved();
				return;
			}
			if (IsHostNoiseException(exception))
			{
				TryLogHostNoise("UnobservedTaskException", exception);
			}
			else if (IsTransportConnectionError(exception) && TryLogTransportError())
			{
				Log.Write("UnobservedTaskException: Transport connection error.");
			}
			else if (!IsTransportConnectionError(exception))
			{
				Log.Write($"UnobservedTaskException: {exception}");
			}
			args.SetObserved();
		}
		catch
		{
		}
	}

	public static bool IsTransportConnectionError(Exception? ex)
	{
		if (ex == null)
		{
			return false;
		}
		string text = ex.Message ?? "";
		if (text.IndexOf("Unable to read data from the transport connection", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (text.IndexOf("Reading from the stream has failed", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (text.IndexOf("The response ended prematurely", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (ex is AggregateException ex2)
		{
			foreach (Exception innerException in ex2.InnerExceptions)
			{
				if (IsTransportConnectionError(innerException))
				{
					return true;
				}
			}
			return false;
		}
		return IsTransportConnectionError(ex.InnerException);
	}

	public static bool IsHostNoiseException(Exception? ex)
	{
		if (ex == null)
		{
			return false;
		}
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			string text = ex2.GetType().FullName ?? "";
			string text2 = ex2.Message ?? "";
			string text3 = ex2.StackTrace ?? "";
			if (text.IndexOf("Colorful.ConsoleAccessException", StringComparison.Ordinal) >= 0)
			{
				return true;
			}
			if (text.IndexOf("MaxMind.GeoIP2.Exceptions.AddressNotFoundException", StringComparison.Ordinal) >= 0)
			{
				return true;
			}
			if (ex2 is PlatformNotSupportedException && text2.IndexOf("Windows Principal", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
			if (ex2 is FileNotFoundException && text3.IndexOf("MemoryMappedFile", StringComparison.Ordinal) >= 0)
			{
				return true;
			}
			if (ex2 is TaskCanceledException || ex2 is OperationCanceledException)
			{
				return true;
			}
			if (ex2 is MySqlException ex3 && (ex3.Number == 1062 || ex3.Number == 1213 || ex3.Number == 1205))
			{
				return true;
			}
			if (text2.IndexOf("Duplicate entry", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
			if (text2.IndexOf("Deadlock found", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
			if (ex2 is HttpRequestException)
			{
				return true;
			}
			if (ex2 is SocketException ex4 && (ex4.SocketErrorCode == SocketError.ConnectionReset || ex4.SocketErrorCode == SocketError.ConnectionRefused || ex4.SocketErrorCode == SocketError.OperationAborted || ex4.ErrorCode == 10054 || ex4.ErrorCode == 10061 || ex4.ErrorCode == 995))
			{
				return true;
			}
			if (IsNoiseNetworkMessage(text2))
			{
				return true;
			}
		}
		if (ex is AggregateException ex5)
		{
			foreach (Exception innerException in ex5.InnerExceptions)
			{
				if (IsHostNoiseException(innerException))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsNoiseNetworkMessage(string msg)
	{
		if (string.IsNullOrEmpty(msg))
		{
			return false;
		}
		if (msg.IndexOf("Unable to read data from the transport connection", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("Reading from the stream has failed", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("The response ended prematurely", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("An error occurred while sending the request", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("connection was closed", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("Удаленный хост принудительно разорвал", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("Подключение не установлено", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("конечный компьютер отверг", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (msg.IndexOf("Операция ввода/вывода была прервана", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		return false;
	}

	public static bool TryLogHostNoise(string kind, Exception ex)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if ((nowMsk - _lastHostNoiseLog).TotalMinutes < 10.0)
		{
			return false;
		}
		_lastHostNoiseLog = nowMsk;
		Log.Write(kind + ": host noise suppressed (" + ex.GetType().Name + ": " + ex.Message + ")", nLog.Type.Warn);
		return true;
	}

	private static bool IsAppStack(string? stack)
	{
		if (string.IsNullOrEmpty(stack))
		{
			return false;
		}
		if (stack.IndexOf("NeptuneEvo", StringComparison.OrdinalIgnoreCase) < 0 && stack.IndexOf("work/dotnet", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return stack.IndexOf("work\\dotnet", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	private static void LogFirstChance(string label, Exception ex, ConcurrentDictionary<string, DateTime> map, int throttleMinutes, int maxKeys)
	{
		string text = ex.ToString();
		if (!IsAppStack(text))
		{
			return;
		}
		string key = ((text.Length > 240) ? text.Substring(0, 240) : text);
		DateTime nowMsk = ServerTime.NowMsk;
		if (map.TryGetValue(key, out var value) && (nowMsk - value).TotalMinutes < (double)throttleMinutes)
		{
			return;
		}
		map[key] = nowMsk;
		if (map.Count > maxKeys)
		{
			DateTime dateTime = nowMsk.AddMinutes(-throttleMinutes * 5);
			foreach (KeyValuePair<string, DateTime> item in map)
			{
				if (item.Value < dateTime)
				{
					map.TryRemove(item.Key, out var _);
				}
			}
		}
		Log.Write(label + " FirstChance: " + text, nLog.Type.Warn);
	}

	private static void OnFormatExceptionFirstChance(object? sender, FirstChanceExceptionEventArgs args)
	{
		try
		{
			if (args.Exception is FormatException ex)
			{
				LogFirstChance("FormatException", ex, _formatExFirstChanceLog, 1, 256);
			}
		}
		catch
		{
		}
	}

	private static void OnInvalidCastExceptionFirstChance(object? sender, FirstChanceExceptionEventArgs args)
	{
		try
		{
			if (args.Exception is InvalidCastException ex)
			{
				LogFirstChance("InvalidCastException", ex, _invalidCastFirstChanceLog, 1, 256);
			}
		}
		catch
		{
		}
	}

	private static void OnOverflowExceptionFirstChance(object? sender, FirstChanceExceptionEventArgs args)
	{
		try
		{
			if (args.Exception is OverflowException ex)
			{
				LogFirstChance("OverflowException", ex, _overflowExFirstChanceLog, 1, 256);
			}
		}
		catch
		{
		}
	}

	private static bool TryLogTransportError()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if ((nowMsk - _lastTransportErrorLog).TotalMinutes < 2.0)
		{
			return false;
		}
		_lastTransportErrorLog = nowMsk;
		return true;
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetConsoleWindow();

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr GetStdHandle(int nStdHandle);

	private static bool HasUsableConsole()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return false;
		}
		try
		{
			if (GetConsoleWindow() == IntPtr.Zero)
			{
				return false;
			}
			IntPtr stdHandle = GetStdHandle(-11);
			if (stdHandle == IntPtr.Zero || stdHandle == new IntPtr(-1))
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}
}
