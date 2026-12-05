using System;

namespace NeptuneEvo.CustomEvents;

public sealed class EventPayloadC2sNonceWindow
{
	public const int WindowSize = 128;

	private ulong _maxSeen;

	private readonly ulong[] _bits = new ulong[2];

	public ulong MaxSeen => _maxSeen;

	public void Reset()
	{
		_maxSeen = 0uL;
		Array.Clear(_bits, 0, _bits.Length);
	}

	public EventPayloadNonceAccept TryAccept(ulong counter)
	{
		if (counter == 0L)
		{
			return EventPayloadNonceAccept.BadNonce;
		}
		if (_maxSeen == 0L)
		{
			_maxSeen = counter;
			SetBit(0);
			return EventPayloadNonceAccept.Ok;
		}
		if (counter > _maxSeen)
		{
			ulong num = counter - _maxSeen;
			if (num >= 128)
			{
				Array.Clear(_bits, 0, _bits.Length);
			}
			else
			{
				ShiftBits((int)num);
			}
			_maxSeen = counter;
			SetBit(0);
			return EventPayloadNonceAccept.Ok;
		}
		ulong num2 = _maxSeen - counter;
		if (num2 >= 128)
		{
			return EventPayloadNonceAccept.WindowRewind;
		}
		int num3 = (int)num2;
		if (GetBit(num3))
		{
			return EventPayloadNonceAccept.ExactReplay;
		}
		SetBit(num3);
		return EventPayloadNonceAccept.Ok;
	}

	private bool GetBit(int index)
	{
		return (_bits[index >> 6] & (ulong)(1L << index)) != 0;
	}

	private void SetBit(int index)
	{
		_bits[index >> 6] |= (ulong)(1L << index);
	}

	private void ShiftBits(int shift)
	{
		ulong[] array = (ulong[])_bits.Clone();
		Array.Clear(_bits, 0, _bits.Length);
		for (int i = shift; i < 128; i++)
		{
			int num = i - shift;
			if ((array[num >> 6] & (ulong)(1L << num)) != 0L)
			{
				SetBit(i);
			}
		}
	}
}
