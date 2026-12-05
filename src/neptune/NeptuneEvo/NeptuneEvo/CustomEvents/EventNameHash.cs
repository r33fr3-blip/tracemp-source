using System.Text;
using NeptuneEvo.CustomEvents.Generated;

namespace NeptuneEvo.CustomEvents;

public static class EventNameHash
{
	public const string Salt = "NeptuneTac.EventSalt.v1";

	public static string Normalize(string logical)
	{
		if (logical == null)
		{
			return string.Empty;
		}
		return logical.Trim();
	}

	public static uint ToWireUInt(string logical)
	{
		string text = Normalize(logical);
		string s = "NeptuneTac.EventSalt.v1\0" + text;
		byte[] bytes = Encoding.UTF8.GetBytes(s);
		uint num = 2166136261u;
		for (int i = 0; i < bytes.Length; i++)
		{
			num ^= bytes[i];
			num *= 16777619;
		}
		return num;
	}

	public static string ToWire(string logical)
	{
		return ToWireUInt(logical).ToString();
	}

	public static uint ToSessionWireUInt(string baseWire, string sessionSalt)
	{
		string s = (sessionSalt ?? string.Empty) + "\0" + (baseWire ?? string.Empty);
		byte[] bytes = Encoding.UTF8.GetBytes(s);
		uint num = 2166136261u;
		for (int i = 0; i < bytes.Length; i++)
		{
			num ^= bytes[i];
			num *= 16777619;
		}
		return num;
	}

	public static string ToSessionWire(string baseWire, string sessionSalt)
	{
		return ToSessionWireUInt(baseWire, sessionSalt).ToString();
	}

	public static bool IsFixedBaseLogical(string logical)
	{
		if (string.IsNullOrEmpty(logical))
		{
			return true;
		}
		return FixedBaseEvents.IsFixedBaseLogical(logical);
	}

	public static bool AllowsPlaintextPayload(string logical)
	{
		if (string.IsNullOrEmpty(logical))
		{
			return true;
		}
		if (IsFixedBaseLogical(logical))
		{
			return true;
		}
		return PayloadPlaintextEvents.IsAllowPlaintextLogical(logical);
	}

	public static bool MustSealPayload(bool payloadKeyPresent, string logical)
	{
		if (payloadKeyPresent)
		{
			return !AllowsPlaintextPayload(logical);
		}
		return false;
	}

	public static string ToTransportWire(string logical, string baseWire, string sessionSalt)
	{
		if (IsFixedBaseLogical(logical) || string.IsNullOrEmpty(sessionSalt))
		{
			return baseWire;
		}
		return ToSessionWire(baseWire, sessionSalt);
	}
}
