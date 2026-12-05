using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.History;

public class Repository
{
	public class BusinessStatsDTO
	{
		[JsonProperty("income")]
		public long Income { get; set; }

		[JsonProperty("netProfit")]
		public long NetProfit { get; set; }

		[JsonProperty("averageCheck")]
		public long AverageCheck { get; set; }

		[JsonProperty("governmentPrice")]
		public long GovernmentPrice { get; set; }

		[JsonProperty("salesCount")]
		public int SalesCount { get; set; }

		[JsonProperty("profitability")]
		public int Profitability { get; set; }
	}

	public class HistoryDayRow
	{
		public string? Item { get; set; }

		public int Uuid { get; set; }

		public DateTime Date { get; set; }

		public long Price { get; set; }

		public int Count { get; set; }

		public long Cost { get; set; }

		public long Tax { get; set; }

		public long Profit { get; set; }
	}

	public class HistoryTxRow
	{
		public int Index { get; set; }

		public string? Item { get; set; }

		public int Count { get; set; }

		public string? Date { get; set; }

		public long Price { get; set; }

		public long Cost { get; set; }

		public long Tax { get; set; }

		public long Profit { get; set; }

		public int Uuid { get; set; }
	}

	public class HistoryBundle
	{
		public List<PhoneBizChartPoint> Chart { get; set; } = new List<PhoneBizChartPoint>();

		public List<List<PhoneBizAggRow>> ProductsByPeriod { get; set; } = new List<List<PhoneBizAggRow>>();

		public List<List<PhoneBizAggRow>> UsersByPeriod { get; set; } = new List<List<PhoneBizAggRow>>();

		public List<HistoryTxRow> Transactions { get; set; } = new List<HistoryTxRow>();
	}

	public class HistoryPageResult
	{
		public string Period { get; set; } = "today";

		public int Offset { get; set; }

		public int Total { get; set; }

		public bool HasMore { get; set; }

		public List<HistoryTxRow> Rows { get; set; } = new List<HistoryTxRow>();
	}

	private static readonly ConcurrentDictionary<int, Dictionary<string, BusinessStatsDTO>> BusinessStatsCache = new ConcurrentDictionary<int, Dictionary<string, BusinessStatsDTO>>();

	private static readonly ReliableWriteBuffer<Businesshistories> InsertHistoryList = new ReliableWriteBuffer<Businesshistories>();

	private static readonly nLog Log = new nLog("Businesses.History.Repository");

	private sealed class BusinessHistoryProjection { public string Item { get; set; } public int Uuid { get; set; } public DateTime Date { get; set; } public int Price { get; set; } public int Profit { get; set; } }

	public const int MaxHistoryDays = 30;

	public const int HistoryTopN = 30;

	public const int HistoryPageSize = 50;

	public static string PersistenceMetrics => $"bizHistoryPending={InsertHistoryList.Count} bizHistoryRejected={InsertHistoryList.RejectedCount}";

	public static async Task<Dictionary<string, BusinessStatsDTO>?> GetBusinessStats(int bizId)
	{
		if (!BusinessManager.BizList.TryGetValue(bizId, out Business business))
		{
			return null;
		}
		if (BusinessStatsCache.TryGetValue(bizId, out Dictionary<string, BusinessStatsDTO> value))
		{
			return CloneBusinessStats(value);
		}
		List<BusinessHistoryProjection> historyList;
		Dictionary<string, BusinessStatsDTO> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			historyList = await LinqToDBAsyncCompatibility.ToListAsync(from bh in db.Businesshistory
				where bh.Bizid == bizId
				orderby bh.Autoid descending
				select new BusinessHistoryProjection { Item = bh.Item, Uuid = bh.Uuid, Date = bh.Date, Price = bh.Price, Profit = bh.Profit });
			Dictionary<string, BusinessStatsDTO> dictionary = CloneBusinessStats(new Dictionary<string, BusinessStatsDTO>
			{
				["yesterday"] = GetData(1),
				["week"] = GetData(7),
				["month"] = GetData(30),
				["quarter"] = GetData(GetDaysPassedOfCurrentQuarter()),
				["year"] = GetData(365)
			});
			if (dictionary == null)
			{
				result = null;
			}
			else
			{
				BusinessStatsCache[bizId] = dictionary;
				result = CloneBusinessStats(dictionary);
			}
		}
		return result;
		BusinessStatsDTO GetData(int days)
		{
			var source = historyList.Where(x => x.Date >= ServerTime.NowMsk.Subtract(new TimeSpan(days, 0, 0, 0)));
			int num = source.Count();
			long num2 = source.Sum(x => (long)x.Price);
			long num3 = source.Sum(x => (long)x.Profit);
			if (num3 == 0L && num2 > 0)
			{
				long num4 = (long)Math.Round((double)num2 * business.Tax);
				num3 = Math.Max(num2 - num4, 0L);
			}
			int profitability = ((num2 > 0) ? Math.Max((int)Math.Round((double)num3 / (double)num2 * 100.0), 0) : 0);
			return new BusinessStatsDTO
			{
				Income = num2,
				NetProfit = num3,
				AverageCheck = ((num == 0) ? 0 : ((long)Math.Round((double)num2 / (double)num))),
				GovernmentPrice = business.SellPrice,
				SalesCount = num,
				Profitability = profitability
			};
		}
	}

	private static Dictionary<string, BusinessStatsDTO>? CloneBusinessStats(Dictionary<string, BusinessStatsDTO>? source)
	{
		if (source == null)
		{
			return null;
		}
		Dictionary<string, BusinessStatsDTO> dictionary = new Dictionary<string, BusinessStatsDTO>(source.Count);
		foreach (KeyValuePair<string, BusinessStatsDTO> item in source)
		{
			BusinessStatsDTO value = item.Value;
			dictionary[item.Key] = new BusinessStatsDTO
			{
				Income = value.Income,
				NetProfit = value.NetProfit,
				AverageCheck = value.AverageCheck,
				GovernmentPrice = value.GovernmentPrice,
				SalesCount = value.SalesCount,
				Profitability = value.Profitability
			};
		}
		return dictionary;
	}

	public static int GetDaysPassedOfCurrentQuarter()
	{
		DateTime date = ServerTime.NowMsk.Date;
		DateTime dateTime = new DateTime(date.Year, (date.Month - 1) / 3 * 3 + 1, 1);
		return (date - dateTime).Days + 1;
	}

	public static void InvalidateStats(int bizId)
	{
		BusinessStatsCache.TryRemove(bizId, out Dictionary<string, BusinessStatsDTO> _);
	}

	public static void AddHistory(int uuid, int bizId, string itemName, int price, int count = 1, int cost = 0, int tax = 0, int profit = 0)
	{
		if (count < 1)
		{
			count = 1;
		}
		if (!InsertHistoryList.TryAdd(new Businesshistories
		{
			Uuid = uuid,
			Bizid = bizId,
			Item = itemName,
			Price = price,
			Count = count,
			Cost = cost,
			Tax = tax,
			Profit = profit,
			Date = ServerTime.NowMsk
		}))
		{
			Log.Write($"Business history buffer full pending={InsertHistoryList.Count} rejected={InsertHistoryList.RejectedCount}", nLog.Type.Error);
		}
		BusinessStatsCache.TryRemove(bizId, out Dictionary<string, BusinessStatsDTO> _);
	}

	public static bool IsCountInsertHistory()
	{
		return InsertHistoryList.Count > 0;
	}

	public static async Task InsertHistory(ServerBD db)
	{
		try
		{
			await InsertHistoryList.FlushAsync(async (Businesshistories message) =>
			{
				await db.InsertAsync(message, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}, Admin.IsServerStoping ? int.MaxValue : 256, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("InsertMessages Exception: " + ex2.ToString());
		}
	}

	private static void ResolveHistoryAmounts(HistoryDayRow row, out long cost, out long tax, out long profit)
	{
		tax = Math.Max(row.Tax, 0L);
		cost = Math.Max(row.Cost, 0L);
		profit = row.Profit;
		if (row.Price <= 0)
		{
			profit = Math.Max(profit, 0L);
		}
		else if (profit != 0L)
		{
			profit = Math.Max(profit, 0L);
		}
		else if (cost >= row.Price)
		{
			cost = 0L;
			profit = Math.Max(row.Price - tax, 0L);
		}
		else
		{
			profit = Math.Max(row.Price - cost - tax, 0L);
		}
	}

	private static long RowMetric(HistoryDayRow row)
	{
		ResolveHistoryAmounts(row, out var _, out var _, out var profit);
		if (profit == 0L)
		{
			return row.Price;
		}
		return profit;
	}

	public static bool TryGetPeriodRange(string period, DateTime now, out DateTime start, out DateTime endExclusive)
	{
		DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0);
		endExclusive = dateTime.AddDays(1.0);
		switch ((period ?? "today").Trim().ToLowerInvariant())
		{
		case "yesterday":
			start = dateTime.AddDays(-1.0);
			endExclusive = dateTime;
			return true;
		case "week":
			start = dateTime.AddDays(-6.0);
			return true;
		case "month":
			start = new DateTime(dateTime.Year, dateTime.Month, 1);
			return true;
		case "year":
			start = new DateTime(dateTime.Year, 1, 1);
			return true;
		case "prevyear":
			start = new DateTime(dateTime.Year - 1, 1, 1);
			endExclusive = new DateTime(dateTime.Year, 1, 1);
			return true;
		default:
			start = dateTime;
			return true;
		}
	}

	private static List<PhoneBizAggRow> BuildTopAgg(IEnumerable<HistoryDayRow> rows, Func<HistoryDayRow, object> keyOf, int topN)
	{
		return (from g in rows.GroupBy(keyOf)
			select new PhoneBizAggRow
			{
				key = g.Key,
				sum = g.Aggregate(0L, (long sum, HistoryDayRow v) => sum + RowMetric(v)),
				count = g.Sum((HistoryDayRow v) => (v.Count < 1) ? 1 : v.Count)
			} into h
			orderby h.sum descending
			select h).Take(topN).ToList();
	}

	public static HistoryBundle BuildHistoryBundle(IReadOnlyList<HistoryDayRow> historyList, DateTime now)
	{
		HistoryBundle historyBundle = new HistoryBundle();
		DateTime today = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0);
		for (int i = 0; i < 30; i++)
		{
			DateTime time = today.Subtract(new TimeSpan(i, 0, 0, 0));
			string label = time.ToString("dd.MM.yyyy");
			List<HistoryDayRow> source = historyList.Where((HistoryDayRow hl) => hl.Date.Day == time.Day && hl.Date.Month == time.Month && hl.Date.Year == time.Year).ToList();
			historyBundle.Chart.Add(new PhoneBizChartPoint
			{
				label = label,
				sum = source.Aggregate(0L, (long sum, HistoryDayRow hl) => sum + RowMetric(hl)),
				count = source.Sum((HistoryDayRow v) => (v.Count < 1) ? 1 : v.Count)
			});
		}
		List<HistoryDayRow> rows = historyList.Where((HistoryDayRow hl) => hl.Date >= today).ToList();
		historyBundle.ProductsByPeriod.Add(BuildTopAgg(rows, (HistoryDayRow hl) => hl.Item ?? string.Empty, 30));
		historyBundle.UsersByPeriod.Add(BuildTopAgg(rows, (HistoryDayRow hl) => hl.Uuid, 30));
		return historyBundle;
	}

	public static HistoryPageResult BuildHistoryPage(IReadOnlyList<HistoryDayRow> historyList, string period, int offset, int limit, DateTime now)
	{
		if (offset < 0)
		{
			offset = 0;
		}
		if (limit < 1)
		{
			limit = 50;
		}
		if (limit > 100)
		{
			limit = 100;
		}
		if (!TryGetPeriodRange(period, now, out var start, out var endExclusive))
		{
			period = "today";
			TryGetPeriodRange(period, now, out start, out endExclusive);
		}
		List<HistoryDayRow> list = (from h in historyList
			where h.Date >= start && h.Date < endExclusive
			orderby h.Date descending
			select h).ToList();
		int count = list.Count;
		List<HistoryDayRow> list2 = list.Skip(offset).Take(limit).ToList();
		List<HistoryTxRow> list3 = new List<HistoryTxRow>(list2.Count);
		int num = offset + 1;
		foreach (HistoryDayRow item in list2)
		{
			ResolveHistoryAmounts(item, out var cost, out var tax, out var profit);
			list3.Add(new HistoryTxRow
			{
				Index = num++,
				Item = item.Item,
				Count = ((item.Count < 1) ? 1 : item.Count),
				Date = item.Date.ToString("HH:mm dd.MM.yyyy"),
				Price = item.Price,
				Cost = cost,
				Tax = tax,
				Profit = profit,
				Uuid = item.Uuid
			});
		}
		return new HistoryPageResult
		{
			Period = period,
			Offset = offset,
			Total = count,
			HasMore = (offset + list3.Count < count),
			Rows = list3
		};
	}

	public static HistoryTxRow ToHistoryTxRow(HistoryDayRow row, int index, string dateFormat = "HH:mm dd.MM.yyyy")
	{
		ResolveHistoryAmounts(row, out var cost, out var tax, out var profit);
		return new HistoryTxRow
		{
			Index = index,
			Item = row.Item,
			Count = ((row.Count < 1) ? 1 : row.Count),
			Date = row.Date.ToString(dateFormat),
			Price = row.Price,
			Cost = cost,
			Tax = tax,
			Profit = profit,
			Uuid = row.Uuid
		};
	}

	public static async Task<List<HistoryDayRow>> LoadHistoryRows(int bizId)
	{
		List<HistoryDayRow> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			result = await LinqToDBAsyncCompatibility.ToListAsync(from bh in db.Businesshistory
				where bh.Bizid == bizId && bh.Date >= ServerTime.NowMsk.Subtract(new TimeSpan(30, 0, 0, 0))
				orderby bh.Autoid descending
				select new HistoryDayRow
				{
					Item = bh.Item,
					Uuid = bh.Uuid,
					Date = bh.Date,
					Price = bh.Price,
					Count = bh.Count,
					Cost = bh.Cost,
					Tax = bh.Tax,
					Profit = bh.Profit
				});
		}
		return result;
	}

	public static async Task<HistoryBundle> LoadHistoryBundle(int bizId)
	{
		return BuildHistoryBundle(await LoadHistoryRows(bizId), ServerTime.NowMsk);
	}

	public static async Task<HistoryPageResult> LoadHistoryPage(int bizId, string period, int offset, int limit)
	{
		HistoryPageResult result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if (!TryGetPeriodRange(period, nowMsk, out var start, out var endExclusive))
			{
				period = "today";
				TryGetPeriodRange(period, nowMsk, out start, out endExclusive);
			}
			if (offset < 0)
			{
				offset = 0;
			}
			if (limit < 1)
			{
				limit = 50;
			}
			if (limit > 100)
			{
				limit = 100;
			}
			IQueryable<Businesshistories> query = db.Businesshistory.Where((Businesshistories bh) => bh.Bizid == bizId && bh.Date >= start && bh.Date < endExclusive);
			int total = await LinqToDBAsyncCompatibility.CountAsync(query);
			List<HistoryDayRow> list = await LinqToDBAsyncCompatibility.ToListAsync(from bh in (from bh in query
					orderby bh.Date descending, bh.Autoid descending
					select bh).Skip(offset).Take(limit)
				select new HistoryDayRow
				{
					Item = bh.Item,
					Uuid = bh.Uuid,
					Date = bh.Date,
					Price = bh.Price,
					Count = bh.Count,
					Cost = bh.Cost,
					Tax = bh.Tax,
					Profit = bh.Profit
				});
			List<HistoryTxRow> list2 = new List<HistoryTxRow>(list.Count);
			int num = offset + 1;
			foreach (HistoryDayRow item in list)
			{
				list2.Add(ToHistoryTxRow(item, num++));
			}
			result = new HistoryPageResult
			{
				Period = period,
				Offset = offset,
				Total = total,
				HasMore = (offset + list2.Count < total),
				Rows = list2
			};
		}
		return result;
	}

	public static async Task GetHistory(ExtPlayer player, int bizId)
	{
		try
		{
			HistoryBundle historyBundle = await LoadHistoryBundle(bizId);
			ClientEvents.client_phone_business_initStats(player, EventJson.Of(new
			{
				chart = historyBundle.Chart,
				transactions = Array.Empty<object>()
			}), EventJson.Of(historyBundle.ProductsByPeriod), EventJson.Of(historyBundle.UsersByPeriod));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SendEmptyHistoryPage(ExtPlayer player, string period, int offset)
	{
		ClientEvents.client_phone_business_historyPage(player, EventJson.Of(new
		{
			period = period,
			offset = offset,
			total = 0,
			hasMore = false,
			rows = Array.Empty<object>()
		}));
	}

	public static async Task GetHistoryPage(ExtPlayer player, string period, int offset, int limit)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				SendEmptyHistoryPage(player, period, offset);
				return;
			}
			int selectedBiz = sessionData.SelectData.SelectedBiz;
			if (selectedBiz <= 0 || !BusinessManager.IsBizOwner(player, selectedBiz))
			{
				SendEmptyHistoryPage(player, period, offset);
				return;
			}
			HistoryPageResult historyPageResult = await LoadHistoryPage(selectedBiz, period, offset, limit);
			ClientEvents.client_phone_business_historyPage(player, EventJson.Of(new
			{
				period = historyPageResult.Period,
				offset = historyPageResult.Offset,
				total = historyPageResult.Total,
				hasMore = historyPageResult.HasMore,
				rows = historyPageResult.Rows
			}));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			SendEmptyHistoryPage(player, period, offset);
		}
	}
}
