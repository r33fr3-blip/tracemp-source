using System;
using System.Text;
using System.Threading;

namespace Redage.SDK;

public static class MainThreadFlightTracker
{
	public enum Kind
	{
		Timer = 1,
		SetMainTask,
		RunOnMain,
		CustomEvent
	}

	public readonly struct FlightRecord(long seq, long parentSeq, int depth, long startedTick, long endedTick, long enqueueTick, long durationMs, long queueDelayMs, Kind kind, string id)
	{
		public readonly long Seq = seq;

		public readonly long ParentSeq = parentSeq;

		public readonly int Depth = depth;

		public readonly long StartedTick = startedTick;

		public readonly long EndedTick = endedTick;

		public readonly long EnqueueTick = enqueueTick;

		public readonly long DurationMs = durationMs;

		public readonly long QueueDelayMs = queueDelayMs;

		public readonly Kind KindValue = kind;

		public readonly string Id = id ?? string.Empty;
	}

	private struct Frame
	{
		public long Seq;

		public long ParentSeq;

		public int Depth;

		public Kind KindValue;

		public string Id;

		public long EnqueueTick;

		public long StartedTick;
	}

	public const int RingSize = 64;

	private static long _mainHeartbeatTick;

	private static long _schedulerPulseTick;

	private static long _flightSeq;

	private static int _mismatch;

	private static int _mainPending;

	private static int _mainRunning;

	private static long _oldestPendingTick;

	private static readonly object StateLock = new object();

	private static Frame[] _stack = new Frame[16];

	private static int _depth;

	private static readonly FlightRecord[] Ring = new FlightRecord[64];

	private static int _ringWrite;

	public static int MismatchCount => Volatile.Read(ref _mismatch);

	public static int MainPending => Volatile.Read(ref _mainPending);

	public static int MainRunning => Volatile.Read(ref _mainRunning);

	public static void TouchMainHeartbeat()
	{
		Interlocked.Exchange(ref _mainHeartbeatTick, Environment.TickCount64);
	}

	public static void TouchSchedulerPulse()
	{
		long tickCount = Environment.TickCount64;
		Interlocked.Exchange(ref _schedulerPulseTick, tickCount);
		Interlocked.Exchange(ref _mainHeartbeatTick, tickCount);
	}

	public static long MainHeartbeatAgeMs()
	{
		long num = Interlocked.Read(ref _mainHeartbeatTick);
		if (num == 0L)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static long SchedulerPulseAgeMs()
	{
		long num = Interlocked.Read(ref _schedulerPulseTick);
		if (num == 0L)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static long OldestPendingAgeMs()
	{
		if (Volatile.Read(ref _mainPending) <= 0)
		{
			return 0L;
		}
		long num = Interlocked.Read(ref _oldestPendingTick);
		if (num == 0L)
		{
			return 0L;
		}
		return Math.Max(0L, Environment.TickCount64 - num);
	}

	public static long ActiveFrameAgeMs()
	{
		lock (StateLock)
		{
			if (_depth <= 0)
			{
				return 0L;
			}
			long startedTick = _stack[_depth - 1].StartedTick;
			return (startedTick > 0) ? Math.Max(0L, Environment.TickCount64 - startedTick) : 0;
		}
	}

	public static void EnterMainQueue(long enqueueTick)
	{
		Interlocked.Increment(ref _mainPending);
		long num = ((enqueueTick > 0) ? enqueueTick : Environment.TickCount64);
		long num2;
		do
		{
			num2 = Interlocked.Read(ref _oldestPendingTick);
		}
		while ((num2 == 0L || num - num2 < 0) && Interlocked.CompareExchange(ref _oldestPendingTick, num, num2) != num2);
	}

	public static void EnterMainRun()
	{
		if (Interlocked.Decrement(ref _mainPending) <= 0)
		{
			Interlocked.Exchange(ref _oldestPendingTick, 0L);
		}
		Interlocked.Increment(ref _mainRunning);
	}

	public static void LeaveMainRun()
	{
		Interlocked.Decrement(ref _mainRunning);
	}

	public static void AbandonMainQueue()
	{
		if (Interlocked.Decrement(ref _mainPending) <= 0)
		{
			Interlocked.Exchange(ref _oldestPendingTick, 0L);
		}
	}

	public static string FormatCaller(string? member, string? file, int line)
	{
		string text = "?";
		if (!string.IsNullOrEmpty(file))
		{
			string text2 = file.Replace('\\', '/');
			string text3 = "NeptuneEvo/";
			int num = text2.LastIndexOf(text3, StringComparison.OrdinalIgnoreCase);
			text = ((num >= 0) ? text2.Substring(num + text3.Length) : text2.Substring(text2.LastIndexOf('/') + 1));
			if (text.Length == 0)
			{
				text = "?";
			}
		}
		string text4 = (string.IsNullOrEmpty(member) ? "?" : member);
		if (line <= 0)
		{
			return text + "#" + text4;
		}
		return $"{text}:{line}#{text4}";
	}

	public static long Begin(Kind kind, string? id, long enqueueTick = 0L)
	{
		long tickCount = Environment.TickCount64;
		string id2 = (string.IsNullOrEmpty(id) ? "?" : id);
		long enqueueTick2 = ((enqueueTick > 0) ? enqueueTick : tickCount);
		lock (StateLock)
		{
			long num = ++_flightSeq;
			if (_depth == _stack.Length)
			{
				Frame[] array = new Frame[_stack.Length * 2];
				Array.Copy(_stack, array, _stack.Length);
				_stack = array;
			}
			long parentSeq = ((_depth > 0) ? _stack[_depth - 1].Seq : 0);
			_stack[_depth] = new Frame
			{
				Seq = num,
				ParentSeq = parentSeq,
				Depth = _depth,
				KindValue = kind,
				Id = id2,
				EnqueueTick = enqueueTick2,
				StartedTick = tickCount
			};
			_depth++;
			TouchMainHeartbeat();
			return num;
		}
	}

	public static void End(long seq, Kind kind, string? id, long enqueueTick)
	{
		long tickCount = Environment.TickCount64;
		string text = (string.IsNullOrEmpty(id) ? "?" : id);
		lock (StateLock)
		{
			if (_depth <= 0 || _stack[_depth - 1].Seq != seq)
			{
				_mismatch++;
				return;
			}
			Frame frame = _stack[_depth - 1];
			_depth--;
			_stack[_depth] = default;
			long num = ((frame.StartedTick > 0) ? frame.StartedTick : tickCount);
			long num2;
			if (frame.EnqueueTick > 0)
			{
				num2 = frame.EnqueueTick;
			}
			else
			{
				num2 = ((enqueueTick > 0) ? enqueueTick : num);
			}
			long durationMs = Math.Max(0L, tickCount - num);
			long queueDelayMs = Math.Max(0L, num - num2);
			Ring[_ringWrite & 0x3F] = new FlightRecord(frame.Seq, frame.ParentSeq, frame.Depth, num, tickCount, num2, durationMs, queueDelayMs, (frame.KindValue == 0) ? kind : frame.KindValue, string.IsNullOrEmpty(frame.Id) ? text : frame.Id);
			_ringWrite++;
			TouchMainHeartbeat();
		}
	}

	public static string CurrentFlight()
	{
		lock (StateLock)
		{
			if (_depth <= 0)
			{
				return "-";
			}
			Frame frame = _stack[_depth - 1];
			long num = ((frame.StartedTick > 0) ? Math.Max(0L, Environment.TickCount64 - frame.StartedTick) : 0);
			return $"{frame.KindValue}:{frame.Id}:age={num}ms";
		}
	}

	public static string FormatChain()
	{
		lock (StateLock)
		{
			return FormatChainLocked();
		}
	}

	public static FlightRecord[] SnapshotRecent(int max = 16)
	{
		if (max < 1)
		{
			max = 1;
		}
		if (max > 64)
		{
			max = 64;
		}
		lock (StateLock)
		{
			int val = Math.Min(_ringWrite, 64);
			int num = Math.Min(max, val);
			FlightRecord[] array = new FlightRecord[num];
			for (int i = 0; i < num; i++)
			{
				int num2 = (_ringWrite - num + i) & 0x3F;
				array[i] = Ring[num2];
			}
			return array;
		}
	}

	public static string FormatSnapshot(int max = 8)
	{
		lock (StateLock)
		{
			string text = ((_depth <= 0) ? "-" : FormatLeafLocked());
			string text2 = FormatChainLocked();
			if (max < 1)
			{
				max = 1;
			}
			if (max > 64)
			{
				max = 64;
			}
			int val = Math.Min(_ringWrite, 64);
			int num = Math.Min(max, val);
			if (num == 0)
			{
				return $"current={text} chain={text2} mismatch={_mismatch} recent=-";
			}
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				int num2 = (_ringWrite - num + i) & 0x3F;
				FlightRecord flightRecord = Ring[num2];
				array[i] = $"{flightRecord.KindValue}:{flightRecord.Id}:d={flightRecord.DurationMs}";
			}
			return string.Format("current={0} chain={1} mismatch={2} recent={3}", text, text2, _mismatch, string.Join(",", array));
		}
	}

	public static void ResetForTests()
	{
		lock (StateLock)
		{
			_flightSeq = 0L;
			_depth = 0;
			_mismatch = 0;
			_ringWrite = 0;
			Array.Clear(_stack, 0, _stack.Length);
			Array.Clear(Ring, 0, Ring.Length);
		}
		Interlocked.Exchange(ref _mainHeartbeatTick, 0L);
		Interlocked.Exchange(ref _schedulerPulseTick, 0L);
		Interlocked.Exchange(ref _mainPending, 0);
		Interlocked.Exchange(ref _mainRunning, 0);
		Interlocked.Exchange(ref _oldestPendingTick, 0L);
	}

	private static string FormatLeafLocked()
	{
		Frame frame = _stack[_depth - 1];
		long num = ((frame.StartedTick > 0) ? Math.Max(0L, Environment.TickCount64 - frame.StartedTick) : 0);
		return $"{frame.KindValue}:{frame.Id}:age={num}ms";
	}

	private static string FormatChainLocked()
	{
		if (_depth <= 0)
		{
			return "-";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < _depth; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append('>');
			}
			stringBuilder.Append(_stack[i].KindValue);
			stringBuilder.Append(':');
			stringBuilder.Append(_stack[i].Id);
		}
		return stringBuilder.ToString();
	}
}
