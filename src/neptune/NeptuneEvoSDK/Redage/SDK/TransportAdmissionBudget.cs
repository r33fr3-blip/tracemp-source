using System;
using System.Collections.Generic;

namespace Redage.SDK;

public sealed class TransportAdmissionBudget
{
	private sealed class State
	{
		public long Generation;

		public long At;

		public double Packets = 512.0;

		public double Chars = 2097152.0;

		public double ControlPackets = 16.0;

		public double ControlChars = 65536.0;
	}

	private readonly object gate = new object();

	private readonly Dictionary<int, State> states = new Dictionary<int, State>();

	private readonly Func<long> clock;

	public const int MaxOwners = 8192;

	public const int PacketBurst = 512;

	public const int PacketsPerSecond = 128;

	public const int CharBurst = 2097152;

	public const int CharsPerSecond = 524288;

	public TransportAdmissionBudget(Func<long>? clock = null)
	{
		this.clock = clock ?? ((Func<long>)(() => Environment.TickCount64));
	}

	public bool TryConsume(int owner, long generation, long characters, bool control = false)
	{
		if (characters < 0 || characters > 2097152)
		{
			return false;
		}
		lock (gate)
		{
			long num = clock();
			if (!states.TryGetValue(owner, out State value))
			{
				if (states.Count >= 8192)
				{
					return false;
				}
				states.Add(owner, value = new State
				{
					Generation = generation,
					At = num
				});
			}
			else if (value.Generation != generation)
			{
				Dictionary<int, State> dictionary = states;
				State state = new State
				{
					Generation = generation,
					At = num
				};
				value = state;
				dictionary[owner] = state;
			}
			double num2 = (double)Math.Max(0L, num - value.At) / 1000.0;
			value.At = num;
			value.Packets = Math.Min(512.0, value.Packets + num2 * 128.0);
			value.Chars = Math.Min(2097152.0, value.Chars + num2 * 524288.0);
			value.ControlPackets = Math.Min(16.0, value.ControlPackets + num2 * 8.0);
			value.ControlChars = Math.Min(65536.0, value.ControlChars + num2 * 32768.0);
			if (control && value.ControlPackets >= 1.0 && value.ControlChars >= (double)characters)
			{
				value.ControlPackets--;
				value.ControlChars -= characters;
				return true;
			}
			if (value.Packets < 1.0 || value.Chars < (double)characters)
			{
				return false;
			}
			value.Packets--;
			value.Chars -= characters;
			return true;
		}
	}

	public void ClearOwner(int owner)
	{
		lock (gate)
		{
			states.Remove(owner);
		}
	}

	public void Clear()
	{
		lock (gate)
		{
			states.Clear();
		}
	}
}
