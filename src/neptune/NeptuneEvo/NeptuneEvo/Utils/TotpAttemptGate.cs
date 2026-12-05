using System;
using System.Collections.Generic;

namespace NeptuneEvo.Utils;

public static class TotpAttemptGate
{
	private static readonly object Sync = new object();

	private static readonly Dictionary<string, List<DateTime>> Buckets = new Dictionary<string, List<DateTime>>(StringComparer.Ordinal);

	public static bool Allow(string key, int maxAttempts, int windowSeconds, out int waitSeconds)
	{
		if (Peek(key, maxAttempts, windowSeconds, out waitSeconds))
		{
			return Record(key);
		}
		return false;
	}

	public static bool Peek(string key, int maxAttempts, int windowSeconds, out int waitSeconds)
	{
		waitSeconds = 0;
		if (string.IsNullOrEmpty(key) || maxAttempts < 1 || windowSeconds < 1)
		{
			return true;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		TimeSpan timeSpan = TimeSpan.FromSeconds((double)windowSeconds);
		lock (Sync)
		{
			if (!Buckets.TryGetValue(key, out List<DateTime> value))
			{
				return true;
			}
			for (int num = value.Count - 1; num >= 0; num--)
			{
				if (nowMsk - value[num] > timeSpan)
				{
					value.RemoveAt(num);
				}
			}
			if (value.Count == 0)
			{
				Buckets.Remove(key);
				return true;
			}
			if (value.Count >= maxAttempts)
			{
				DateTime dateTime = value[0];
				waitSeconds = Math.Max(1, windowSeconds - (int)Math.Floor((nowMsk - dateTime).TotalSeconds));
				return false;
			}
			return true;
		}
	}

	public static bool Record(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return true;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		lock (Sync)
		{
			if (!Buckets.TryGetValue(key, out List<DateTime> value))
			{
				value = new List<DateTime>(4);
				Buckets[key] = value;
			}
			value.Add(nowMsk);
			return true;
		}
	}

	public static void Reset(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return;
		}
		lock (Sync)
		{
			Buckets.Remove(key);
		}
	}
}
