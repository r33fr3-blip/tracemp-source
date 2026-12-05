using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.CustomEvents;

public static class EventRateBudget
{
	private sealed class PlayerBudget
	{
		public readonly object Gate = new object();

		public int ShortUsed;

		public int LongUsed;

		public DateTime ShortStartMsk = DateTime.MinValue;

		public DateTime LongStartMsk = DateTime.MinValue;

		public int AdminShortUsed;

		public int AdminLongUsed;

		public DateTime AdminShortStartMsk = DateTime.MinValue;

		public DateTime AdminLongStartMsk = DateTime.MinValue;

		public int FloodHits;

		public DateTime FloodWindowStartMsk = DateTime.MinValue;

		public int AdminFloodHits;

		public DateTime AdminFloodWindowStartMsk = DateTime.MinValue;

		public readonly string[] Recent = new string[8];

		public int RecentCount;

		public int RecentIndex;
	}

	private const int ShortWindowMs = 1000;

	private const int LongWindowMs = 10000;

	private const int ShortBudget = 120;

	private const int LongBudget = 600;

	private const int AdminShortBudget = 120;

	private const int AdminLongBudget = 600;

	private const int FloodKickThreshold = 8;

	private const int FloodKickWindowSeconds = 30;

	private const int RecentCap = 8;

	private static readonly ConcurrentDictionary<int, PlayerBudget> _budgets = new ConcurrentDictionary<int, PlayerBudget>();

	private static readonly HashSet<string> EconomyMutate = new HashSet<string>(StringComparer.Ordinal)
	{
		"server.atm.action", "server.atm.buy", "server.marketPlace.buy", "server.marketPlace.create_lot", "server.marketPlace.auction.setBet", "server.rentcar.buy", "server.sm.shop", "server.clothes.buy", "server.custom.buy", "server.weaponshop.buy",
		"server.fractions.crafting.do", "server.donatepack.donate", "server.buySlots"
	};

	public static void ClearPlayer(int playerId)
	{
		_budgets.TryRemove(playerId, out PlayerBudget _);
	}

	public static bool IsAdminControlEvent(string eventName)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return false;
		}
		if (EventSecurityPolicy.IsAdminOnlyEvent(eventName))
		{
			return true;
		}
		if (eventName.Equals("invisible", StringComparison.Ordinal) || eventName.Equals("invisible.pos", StringComparison.Ordinal) || eventName.Equals("admin.worldFly.exit", StringComparison.Ordinal) || eventName.Equals("admin.tpWaypoint", StringComparison.Ordinal) || eventName.Equals("server.playersOnline.view", StringComparison.Ordinal))
		{
			return true;
		}
		return false;
	}

	public static bool IsExitControlEvent(string eventName, object?[]? payload)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return false;
		}
		if (eventName.Equals("UnSpectate", StringComparison.Ordinal) || eventName.Equals("UnVanish", StringComparison.Ordinal) || eventName.Equals("admin.worldFly.exit", StringComparison.Ordinal))
		{
			return true;
		}
		if (!eventName.Equals("invisible", StringComparison.Ordinal) || payload == null || payload.Length < 1)
		{
			return false;
		}
		object obj = payload[0];
		if (obj is bool flag)
		{
			return !flag;
		}
		if (obj is int num)
		{
			return num == 0;
		}
		if (obj is string text)
		{
			if (!text.Equals("false", StringComparison.OrdinalIgnoreCase))
			{
				return text == "0";
			}
			return true;
		}
		return false;
	}

	public static int WeightFor(string eventName)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return 2;
		}
		if (IsAdminControlEvent(eventName))
		{
			return 4;
		}
		if (EconomyMutate.Contains(eventName) || eventName.StartsWith("server.donate.", StringComparison.Ordinal) || eventName.IndexOf("moneyOperation", StringComparison.Ordinal) >= 0)
		{
			return 8;
		}
		if (PayloadPlaintextEvents.IsAllowPlaintextLogical(eventName))
		{
			return 1;
		}
		return 2;
	}

	public static bool TryConsume(ExtPlayer player, string eventName, out bool kickThreshold)
	{
		return TryConsume(player, eventName, null, out kickThreshold);
	}

	public static bool TryConsume(ExtPlayer player, string eventName, object?[]? payload, out bool kickThreshold)
	{
		kickThreshold = false;
		if (player == null)
		{
			return true;
		}
		if (IsExitControlEvent(eventName, payload))
		{
			return true;
		}
		int num = WeightFor(eventName);
		bool flag = IsAdminControlEvent(eventName);
		DateTime nowMsk = ServerTime.NowMsk;
		PlayerBudget orAdd = _budgets.GetOrAdd(player.Value, (int _) => new PlayerBudget());
		lock (orAdd.Gate)
		{
			NoteRecent(orAdd, eventName);
			if (flag)
			{
				ResetWindow(ref orAdd.AdminShortStartMsk, ref orAdd.AdminShortUsed, nowMsk, 1000);
				ResetWindow(ref orAdd.AdminLongStartMsk, ref orAdd.AdminLongUsed, nowMsk, 10000);
				if (orAdd.AdminShortUsed + num > 120 || orAdd.AdminLongUsed + num > 600)
				{
					kickThreshold = HitFlood(ref orAdd.AdminFloodWindowStartMsk, ref orAdd.AdminFloodHits, nowMsk);
					return false;
				}
				orAdd.AdminShortUsed += num;
				orAdd.AdminLongUsed += num;
				return true;
			}
			ResetWindow(ref orAdd.ShortStartMsk, ref orAdd.ShortUsed, nowMsk, 1000);
			ResetWindow(ref orAdd.LongStartMsk, ref orAdd.LongUsed, nowMsk, 10000);
			if (orAdd.ShortUsed + num > 120 || orAdd.LongUsed + num > 600)
			{
				kickThreshold = HitFlood(ref orAdd.FloodWindowStartMsk, ref orAdd.FloodHits, nowMsk);
				return false;
			}
			orAdd.ShortUsed += num;
			orAdd.LongUsed += num;
			return true;
		}
	}

	public static string Describe(ExtPlayer player)
	{
		if (player == null || !_budgets.TryGetValue(player.Value, out PlayerBudget value))
		{
			return "budget=n/a";
		}
		lock (value.Gate)
		{
			int num = Math.Min(value.RecentCount, 8);
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				int num2 = (value.RecentIndex - num + i + 8) % 8;
				array[i] = value.Recent[num2];
			}
			return string.Format("game={0}/{1},{2}/{3} admin={4}/{5},{6}/{7} recent={8}", value.ShortUsed, 120, value.LongUsed, 600, value.AdminShortUsed, 120, value.AdminLongUsed, 600, string.Join(",", array));
		}
	}

	private static void ResetWindow(ref DateTime start, ref int used, DateTime now, int windowMs)
	{
		if (start == DateTime.MinValue || (now - start).TotalMilliseconds >= (double)windowMs)
		{
			start = now;
			used = 0;
		}
	}

	private static bool HitFlood(ref DateTime windowStart, ref int hits, DateTime now)
	{
		if (windowStart == DateTime.MinValue || (now - windowStart).TotalSeconds >= 30.0)
		{
			windowStart = now;
			hits = 0;
		}
		hits++;
		return hits >= 8;
	}

	private static void NoteRecent(PlayerBudget state, string eventName)
	{
		state.Recent[state.RecentIndex] = eventName ?? string.Empty;
		state.RecentIndex = (state.RecentIndex + 1) % 8;
		if (state.RecentCount < 8)
		{
			state.RecentCount++;
		}
	}
}
