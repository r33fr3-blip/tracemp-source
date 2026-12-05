using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class FinesLogHelper
{
	private static readonly nLog Log = new nLog("Fractions.Cctv.FinesLog");

	private const int DefaultLimit = 20;

	private const int TopOfficersLimit = 5;

	public static object BuildStatsEnvelope(int fractionId, int recentLimit = 20)
	{
		var result = new
		{
			totals = new
			{
				countToday = 0,
				amountToday = 0,
				countWeek = 0,
				amountWeek = 0
			},
			byMode = new List<object>(),
			byOfficer = new List<object>(),
			recent = new List<object>()
		};
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			IQueryable<CctvFinesLogs> source = serverBD.CctvFinesLog.AsQueryable();
			if (fractionId > 0)
			{
				source = source.Where((CctvFinesLogs f) => f.FractionId == fractionId);
			}
			List<CctvFinesLogs> source2 = source.ToList();
			DateTime todayStart = ServerTime.NowMsk.Date;
			DateTime weekStart = todayStart.AddDays(-7.0);
			List<CctvFinesLogs> list = source2.Where((CctvFinesLogs f) => f.CreatedAt >= todayStart).ToList();
			List<CctvFinesLogs> list2 = source2.Where((CctvFinesLogs f) => f.CreatedAt >= weekStart).ToList();
			var totals = new
			{
				countToday = list.Count,
				amountToday = ((IEnumerable<CctvFinesLogs>)list).Sum((Func<CctvFinesLogs, long>)((CctvFinesLogs f) => f.Amount)),
				countWeek = list2.Count,
				amountWeek = ((IEnumerable<CctvFinesLogs>)list2).Sum((Func<CctvFinesLogs, long>)((CctvFinesLogs f) => f.Amount))
			};
			List<object> byMode = (from f in list2
				group f by (!string.Equals(f.Mode, "auto", StringComparison.OrdinalIgnoreCase)) ? "Ручной" : "Авто" into g
				select new
				{
					mode = g.Key,
					count = g.Count(),
					amount = ((IEnumerable<CctvFinesLogs>)g).Sum((Func<CctvFinesLogs, long>)((CctvFinesLogs x) => x.Amount))
				} into x
				orderby x.amount descending
				select x).Cast<object>().ToList();
			List<object> byOfficer = (from f in list2
				group f by f.OfficerUuid into g
				select new
				{
					officerUuid = g.Key,
					officer = ResolveOfficerName(g.Key),
					count = g.Count(),
					amount = ((IEnumerable<CctvFinesLogs>)g).Sum((Func<CctvFinesLogs, long>)((CctvFinesLogs x) => x.Amount))
				} into x
				orderby x.amount descending
				select x).Take(5).Cast<object>().ToList();
			List<object> recent = source2.OrderByDescending((CctvFinesLogs f) => f.CreatedAt).Take((recentLimit > 0) ? recentLimit : 20).Select(MapLogRow)
				.Cast<object>()
				.ToList();
			return new { totals, byMode, byOfficer, recent };
		}
		catch (Exception arg)
		{
			Log.Write($"BuildStatsEnvelope Exception: {arg}");
			return result;
		}
	}

	public static List<object> BuildRecentRows(int fractionId, int limit = 20)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			IQueryable<CctvFinesLogs> source = serverBD.CctvFinesLog.AsQueryable();
			if (fractionId > 0)
			{
				source = source.Where((CctvFinesLogs f) => f.FractionId == fractionId);
			}
			return source.OrderByDescending((CctvFinesLogs f) => f.CreatedAt).Take((limit > 0) ? limit : 20).ToList()
				.Select(MapLogRow)
				.Cast<object>()
				.ToList();
		}
		catch (Exception arg)
		{
			Log.Write($"BuildRecentRows Exception: {arg}");
			return new List<object>();
		}
	}

	public static Dictionary<uint, long> SumAmountsBySector(int fractionId)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			DateTime todayStart = ServerTime.NowMsk.Date;
			return (from f in serverBD.CctvFinesLog.Where((CctvFinesLogs f) => f.CreatedAt >= todayStart).ToList()
				group f by f.SectorId).ToDictionary((IGrouping<uint, CctvFinesLogs> g) => g.Key, (IGrouping<uint, CctvFinesLogs> g) => ((IEnumerable<CctvFinesLogs>)g).Sum((Func<CctvFinesLogs, long>)((CctvFinesLogs x) => x.Amount)));
		}
		catch (Exception arg)
		{
			Log.Write($"SumAmountsBySector Exception: {arg}");
			return new Dictionary<uint, long>();
		}
	}

	private static object MapLogRow(CctvFinesLogs log)
	{
		string mode = (string.Equals(log.Mode, "auto", StringComparison.OrdinalIgnoreCase) ? "Авто" : "Ручной");
		return new
		{
			plate = (log.Plate ?? "—"),
			speed = log.Speed,
			amount = log.Amount,
			mode = mode,
			sectorId = log.SectorId,
			date = log.CreatedAt.ToString("dd.MM.yyyy HH:mm")
		};
	}

	private static string ResolveOfficerName(int officerUuid)
	{
		if (officerUuid <= 0)
		{
			return "Система";
		}
		if (Main.PlayerNames.TryGetValue(officerUuid, out string value) && !string.IsNullOrWhiteSpace(value))
		{
			return value.Replace('_', ' ');
		}
		return $"#{officerUuid}";
	}
}
