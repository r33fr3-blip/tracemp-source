using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Atms.History;

public class Repository
{
	private sealed class HistoryRow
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

	private static readonly nLog Log = new nLog("Atms.History.Repository");

	private static readonly ReliableWriteBuffer<AtmHistories> InsertHistoryList = new ReliableWriteBuffer<AtmHistories>();

	private static long LastOverflowWarning;

	private static readonly int MaxHistoryTime = 30;

	public static string PersistenceMetrics => $"atmHistoryPending={InsertHistoryList.Count} atmHistoryRejected={InsertHistoryList.RejectedCount}";

	public static void AddHistory(int uuid, uint atmId, string itemName, long price, int count = 1, long cost = 0L, long tax = 0L, long profit = 0L)
	{
		if (count < 1)
		{
			count = 1;
		}
		if (!InsertHistoryList.TryAdd(new AtmHistories
		{
			Uuid = uuid,
			AtmId = atmId,
			Item = itemName,
			Price = price,
			Count = count,
			Cost = cost,
			Tax = tax,
			Profit = profit,
			Date = ServerTime.NowMsk
		}))
		{
			long tickCount = Environment.TickCount64;
			long num = Interlocked.Read(in LastOverflowWarning);
			if (tickCount - num >= 10000 && Interlocked.CompareExchange(ref LastOverflowWarning, tickCount, num) == num)
			{
				Log.Write($"ATM history buffer full pending={InsertHistoryList.Count} rejected={InsertHistoryList.RejectedCount}", nLog.Type.Error);
			}
		}
	}

	public static bool IsCountInsertHistory()
	{
		return InsertHistoryList.Count > 0;
	}

	public static async Task InsertHistory(ServerBD db)
	{
		try
		{
			await InsertHistoryList.FlushAsync(async (AtmHistories message) =>
			{
				await db.InsertAsync(message, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}, Admin.IsServerStoping ? int.MaxValue : 256, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception arg)
		{
			Log.Write($"InsertHistory Exception: {arg}");
		}
	}

	private static List<HistoryRow> TakePendingRows(uint atmId, DateTime since)
	{
		return (from h in InsertHistoryList.Snapshot()
			where h.AtmId == atmId && h.Date >= since
			select new HistoryRow
			{
				Item = h.Item,
				Uuid = h.Uuid,
				Date = h.Date,
				Price = h.Price,
				Count = h.Count,
				Cost = h.Cost,
				Tax = h.Tax,
				Profit = h.Profit
			}).ToList();
	}

	private static async Task<List<HistoryRow>> LoadHistoryRows(uint atmId)
	{
		DateTime since = ServerTime.NowMsk.Subtract(new TimeSpan(MaxHistoryTime, 0, 0, 0));
		List<HistoryRow> result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			List<HistoryRow> list = await LinqToDBAsyncCompatibility.ToListAsync(from h in db.AtmHistory
				where h.AtmId == atmId && h.Date >= since
				orderby h.Autoid descending
				select new HistoryRow
				{
					Item = h.Item,
					Uuid = h.Uuid,
					Date = h.Date,
					Price = h.Price,
					Count = h.Count,
					Cost = h.Cost,
					Tax = h.Tax,
					Profit = h.Profit
				}, SqlExecutionScope.CurrentToken);
			List<HistoryRow> list2 = TakePendingRows(atmId, since);
			result = ((list2.Count != 0) ? (from h in list.Concat(list2)
				orderby h.Date descending
				select h).ToList() : list);
		}
		return result;
	}

	private static long RowMetric(HistoryRow row)
	{
		if (row.Profit == 0L)
		{
			return row.Price;
		}
		return row.Profit;
	}

	private static List<PhoneBizChartPoint> BuildChart(List<HistoryRow> historyList, DateTime now)
	{
		List<PhoneBizChartPoint> list = new List<PhoneBizChartPoint>();
		DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0);
		for (int i = 0; i < MaxHistoryTime; i++)
		{
			DateTime time = dateTime.Subtract(new TimeSpan(i, 0, 0, 0));
			List<HistoryRow> source = historyList.Where((HistoryRow h) => h.Date.Day == time.Day && h.Date.Month == time.Month && h.Date.Year == time.Year).ToList();
			list.Add(new PhoneBizChartPoint
			{
				label = time.ToString("dd.MM.yyyy"),
				sum = source.Aggregate(0L, (long sum, HistoryRow h) => sum + RowMetric(h)),
				count = source.Sum((HistoryRow v) => (v.Count < 1) ? 1 : v.Count)
			});
		}
		return list;
	}

	private static List<PhoneBizAggRow> BuildTodayTop(List<HistoryRow> historyList, DateTime today, Func<HistoryRow, object> keyOf)
	{
		return (from h in historyList.Where((HistoryRow h) => h.Date >= today).GroupBy(keyOf)
			select new PhoneBizAggRow
			{
				key = h.Key,
				sum = h.Aggregate(0L, (long sum, HistoryRow v) => sum + RowMetric(v)),
				count = h.Sum((HistoryRow v) => (v.Count < 1) ? 1 : v.Count)
			} into h
			orderby h.sum descending
			select h).Take(30).ToList();
	}

	public static async Task<NeptuneEvo.Businesses.History.Repository.HistoryPageResult> LoadHistoryPage(uint atmId, string period, int offset, int limit)
	{
		return NeptuneEvo.Businesses.History.Repository.BuildHistoryPage((await LoadHistoryRows(atmId)).Select((HistoryRow h) => new NeptuneEvo.Businesses.History.Repository.HistoryDayRow
		{
			Item = h.Item,
			Uuid = h.Uuid,
			Date = h.Date,
			Price = h.Price,
			Count = h.Count,
			Cost = h.Cost,
			Tax = h.Tax,
			Profit = h.Profit
		}).ToList(), period, offset, limit, ServerTime.NowMsk);
	}

	public static async Task GetHistory(ExtPlayer player, uint atmId)
	{
		try
		{
			List<HistoryRow> historyList = await LoadHistoryRows(atmId);
			DateTime nowMsk = ServerTime.NowMsk;
			DateTime today = new DateTime(nowMsk.Year, nowMsk.Month, nowMsk.Day, 0, 0, 0);
			List<PhoneBizChartPoint> chart = BuildChart(historyList, nowMsk);
			List<List<PhoneBizAggRow>> value = new List<List<PhoneBizAggRow>> { BuildTodayTop(historyList, today, (HistoryRow h) => h.Item ?? string.Empty) };
			List<List<PhoneBizAggRow>> value2 = new List<List<PhoneBizAggRow>> { BuildTodayTop(historyList, today, (HistoryRow h) => h.Uuid) };
			ClientEvents.client_phone_business_initStats(player, EventJson.Of(new
			{
				chart = chart,
				transactions = Array.Empty<object>()
			}), EventJson.Of(value), EventJson.Of(value2));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task GetHistoryPage(ExtPlayer player, string period, int offset, int limit)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				NeptuneEvo.Businesses.History.Repository.SendEmptyHistoryPage(player, period, offset);
				return;
			}
			int selectedAtm = sessionData.SelectData.SelectedAtm;
			CharacterData characterData = player.GetCharacterData();
			if (selectedAtm <= 0 || characterData == null || NeptuneEvo.Atms.Repository.GetByIdForOwner((uint)selectedAtm, characterData.UUID) == null)
			{
				NeptuneEvo.Businesses.History.Repository.SendEmptyHistoryPage(player, period, offset);
				return;
			}
			NeptuneEvo.Businesses.History.Repository.HistoryPageResult historyPageResult = await LoadHistoryPage((uint)selectedAtm, period, offset, limit);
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
			NeptuneEvo.Businesses.History.Repository.SendEmptyHistoryPage(player, period, offset);
		}
	}
}
