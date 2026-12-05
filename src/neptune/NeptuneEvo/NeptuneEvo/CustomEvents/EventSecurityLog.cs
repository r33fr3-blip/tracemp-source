using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.CustomEvents;

public static class EventSecurityLog
{
	private sealed class ThrottleState
	{
		public DateTime LastWriteMsk;

		public int Dropped;
	}

	private static readonly ConcurrentDictionary<string, ThrottleState> _throttle = new ConcurrentDictionary<string, ThrottleState>();

	private static readonly ConcurrentDictionary<string, long> _dayReasonCounts = new ConcurrentDictionary<string, long>();

	private static readonly ConcurrentDictionary<string, long> _dayOpsCounts = new ConcurrentDictionary<string, long>();

	private static string _dayKey = string.Empty;

	private static readonly object _dayLock = new object();

	private static readonly HashSet<string> OperationalReasons = new HashSet<string>(StringComparer.Ordinal) { "disconnect_race", "entity_unresolved", "token_resync_sent", "token_reissue_empty" };

	public static void TrackOnly(string reason, string? details = null)
	{
		try
		{
			string text = reason ?? string.Empty;
			TrackDayReason(text);
			if (!string.IsNullOrEmpty(details) && details.StartsWith("reasonDetail=", StringComparison.Ordinal))
			{
				string text2 = details.Substring("reasonDetail=".Length);
				int num = text2.IndexOf(' ');
				if (num > 0)
				{
					text2 = text2.Substring(0, num);
				}
				if (!string.IsNullOrEmpty(text2))
				{
					TrackDayReason("detail:" + text2, text);
				}
			}
		}
		catch
		{
		}
	}

	public static void Write(ExtPlayer? player, string reason, string eventName, string? details = null, string? action = null)
	{
		try
		{
			string text = player?.Name ?? "Unknown";
			int num = player?.Value ?? (-1);
			string text2 = player?.Address ?? "N/A";
			string text3 = reason ?? string.Empty;
			string text4 = eventName ?? string.Empty;
			TrackDayReason(text3);
			if (!string.IsNullOrEmpty(details) && details.StartsWith("reasonDetail=", StringComparison.Ordinal))
			{
				string text5 = details.Substring("reasonDetail=".Length);
				int num2 = text5.IndexOf(' ');
				if (num2 > 0)
				{
					text5 = text5.Substring(0, num2);
				}
				if (!string.IsNullOrEmpty(text5))
				{
					TrackDayReason("detail:" + text5, text3);
				}
			}
			string key = $"{num}|{text3}|{text4}";
			DateTime nowMsk = ServerTime.NowMsk;
			ThrottleState orAdd = _throttle.GetOrAdd(key, (string _) => new ThrottleState());
			lock (orAdd)
			{
				int num3 = 5;
				if (num3 > 0 && (nowMsk - orAdd.LastWriteMsk).TotalSeconds < (double)num3)
				{
					orAdd.Dropped++;
					return;
				}
				int dropped = orAdd.Dropped;
				orAdd.Dropped = 0;
				orAdd.LastWriteMsk = nowMsk;
				string text6 = (string.IsNullOrEmpty(details) ? string.Empty : (" | " + details));
				string text7 = (string.IsNullOrEmpty(action) ? string.Empty : (" | action=" + action));
				string text8 = ((dropped > 0) ? $" | dropped={dropped}" : string.Empty);
				string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | player({text}:{num}) | {text3} | event={text4} | ip={text2}{text7}{text6}{text8}";
				AsyncEventLog.Enqueue("CustomEventSecurity.txt", line);
			}
		}
		catch
		{
		}
	}

	public static void ClearPlayer(int playerId)
	{
		string value = playerId + "|";
		foreach (string key in _throttle.Keys)
		{
			if (key.StartsWith(value, StringComparison.Ordinal))
			{
				_throttle.TryRemove(key, out ThrottleState _);
			}
		}
	}

	public static void WriteDaySummaryIfNeeded()
	{
		try
		{
			string text = DateTime.Now.ToString("yyyy-MM-dd");
			lock (_dayLock)
			{
				if (!(_dayKey == text))
				{
					FlushDaySummaryUnlocked();
					_dayKey = text;
					_dayReasonCounts.Clear();
					_dayOpsCounts.Clear();
				}
			}
		}
		catch
		{
		}
	}

	private static void TrackDayReason(string reason, string? parentReason = null)
	{
		try
		{
			string text = DateTime.Now.ToString("yyyy-MM-dd");
			lock (_dayLock)
			{
				if (_dayKey != text)
				{
					FlushDaySummaryUnlocked();
					_dayKey = text;
					_dayReasonCounts.Clear();
					_dayOpsCounts.Clear();
				}
			}
			string text2 = reason ?? "unknown";
			((OperationalReasons.Contains(text2) || (parentReason != null && OperationalReasons.Contains(parentReason))) ? _dayOpsCounts : _dayReasonCounts).AddOrUpdate(text2, 1L, (string _, long v) => v + 1);
		}
		catch
		{
		}
	}

	private static void FlushDaySummaryUnlocked()
	{
		if (!string.IsNullOrEmpty(_dayKey))
		{
			if (!_dayReasonCounts.IsEmpty)
			{
				AsyncEventLog.Enqueue("CustomEventSecurity.txt", $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | day_summary | {_dayKey} | {JoinCounts(_dayReasonCounts)}");
			}
			if (!_dayOpsCounts.IsEmpty)
			{
				AsyncEventLog.Enqueue("CustomEventSecurity.txt", $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | day_ops | {_dayKey} | {JoinCounts(_dayOpsCounts)}");
			}
		}
	}

	private static string JoinCounts(ConcurrentDictionary<string, long> counts)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, long> count in counts)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(count.Key).Append('=').Append(count.Value);
		}
		return stringBuilder.ToString();
	}
}
