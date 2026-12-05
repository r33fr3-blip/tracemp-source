using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Auction.DTOs;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Requests : Script
{
	private class PriceHistoryItem
	{
		[JsonProperty("date")]
		public string? Date { get; set; }

		[JsonProperty("medianPrice")]
		public long MedianPrice { get; set; }

		[JsonProperty("soldCount")]
		public int SoldCount { get; set; }
	}

	private class TransactionsResponse
	{
		[JsonProperty("transactions")]
		public List<TransactionItem>? Transactions { get; set; }

		[JsonProperty("hasMore")]
		public bool HasMore { get; set; }
	}

	private class TransactionItem
	{
		[JsonProperty("id")]
		public int Id { get; set; }

		[JsonProperty("action")]
		public string? Action { get; set; }

		[JsonProperty("lot_id")]
		public int LotId { get; set; }

		[JsonProperty("lot_type")]
		public string? LotType { get; set; }

		[JsonProperty("price")]
		public long Price { get; set; }

		[JsonProperty("commission")]
		public long Commission { get; set; }

		[JsonProperty("count")]
		public int Count { get; set; }

		[JsonProperty("payment_type")]
		public string? PaymentType { get; set; }

		[JsonProperty("additional_info")]
		public string? AdditionalInfo { get; set; }

		[JsonProperty("created_at")]
		public DateTime CreatedAt { get; set; }

		[JsonProperty("item_id")]
		public int? ItemId { get; set; }

		[JsonProperty("item_data")]
		public string? ItemData { get; set; }

		[JsonProperty("player_uuid")]
		public int PlayerUuid { get; set; }

		[JsonProperty("seller_uuid")]
		public int? SellerUuid { get; set; }

		[JsonProperty("player_name")]
		public string? PlayerName { get; set; }

		[JsonProperty("data")]
		public string? Data { get; set; }
	}

	private static readonly BoundedTtlCache<string, List<PriceHistoryItem>> PriceHistoryCache = new BoundedTtlCache<string, List<PriceHistoryItem>>(256, StringComparer.Ordinal);

	private static readonly AsyncSingleFlight<string, List<PriceHistoryItem>> PriceHistoryFlights = new AsyncSingleFlight<string, List<PriceHistoryItem>>();

	private static readonly SemaphoreSlim PriceHistorySqlGate = new SemaphoreSlim(4, 4);

	[CustomEvent("server.marketPlace.request")]
	public static void On(ExtPlayer player, string type, string data)
	{
		SessionData expectedSession;
		CharacterData expectedCharacter;
		if (InboundArgs.server_marketPlace_requestArgs.TryParse(new object[2] { type, data }, out var dto, out var _) && !(player == null) && Main.SafeEntityExists(player) && player.IsCharacterData())
		{
			expectedSession = player.GetSessionData();
			expectedCharacter = player.GetCharacterData();
			if (expectedCharacter != null && Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
				using (SqlExecutionScope.Enter(budget.Token))
				{
					string requestType = dto.A0;
					string a = dto.A1;
					try
					{
						JsonSerializerSettings settings = JsonDefaults.Apply(new JsonSerializerSettings
						{
							NullValueHandling = NullValueHandling.Ignore,
							Formatting = Formatting.None
						});
						string payload = null;
						bool reportLot = false;
						switch (requestType)
						{
						case "items":
						{
							bool flag = a.Contains("^");
							string[] array2 = a.Split('^');
							if (!int.TryParse(array2[0], out var result4) || (flag && array2.Length < 2))
							{
								return;
							}
							string clothesVariant = (flag ? array2[1] : null);
							string key = Manager.BuildInventoryListingRequestKey(flag, result4, clothesVariant);
							MarketItem[] collection = await Trigger.RunOnMainThreadAsync(() => (!IsCurrent()) ? Array.Empty<MarketItem>() : Manager.GetInventoryListingSnapshot(key), "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 93).ConfigureAwait(continueOnCapturedContext: false);
							payload = JsonConvert.SerializeObject(Formatter.CreateInventoryItemMarketDTO(new List<MarketItem>(collection)), settings);
							break;
						}
						case "auction":
						{
							if (!int.TryParse(a, out var auctionId))
							{
								return;
							}
							string text = await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!IsCurrent())
								{
									return (string)null;
								}
								AuctionItem auctionItem = AuctionManager.GetAuctionItem(auctionId);
								return (auctionItem != null) ? JsonConvert.SerializeObject(auctionItem.Bets.Select((BetData x) => new BetDTO(x)), settings) : null;
							}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 99).ConfigureAwait(continueOnCapturedContext: false);
							payload = text;
							break;
						}
						case "businessStats":
						{
							if (!int.TryParse(a, out var result3))
							{
								return;
							}
							Dictionary<string, NeptuneEvo.Businesses.History.Repository.BusinessStatsDTO> dictionary = await NeptuneEvo.Businesses.History.Repository.GetBusinessStats(result3);
							payload = ((dictionary == null) ? "{}" : JsonConvert.SerializeObject(dictionary, settings));
							break;
						}
						case "main":
						{
							if (!int.TryParse(a, out var lotId))
							{
								return;
							}
							reportLot = true;
							string text = await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!IsCurrent())
								{
									return (string)null;
								}
								MarketItem marketItem = Manager.GetMarketItem(lotId);
								return (marketItem != null) ? JsonConvert.SerializeObject(Formatter.CreateMarketLotDTO(marketItem), settings) : null;
							}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 114).ConfigureAwait(continueOnCapturedContext: false);
							payload = text;
							break;
						}
						case "priceHistory":
						{
							List<PriceHistoryItem> value2 = await GetPriceHistory(a);
							payload = JsonConvert.SerializeObject(value2, settings);
							break;
						}
						case "transactions":
						{
							int offset = 0;
							int limit = 50;
							string[] array = a.Split(':');
							if (array.Length >= 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
							{
								offset = result;
								limit = result2;
							}
							TransactionsResponse value = await GetTransactions(expectedCharacter.UUID, offset, limit);
							payload = JsonConvert.SerializeObject(value, settings);
							break;
						}
						}
						budget.Token.ThrowIfCancellationRequested();
						if (payload == null)
						{
							return;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (IsCurrent())
							{
								if (reportLot)
								{
									ClientEvents.client_marketPlace_resolveReportLot(live, payload);
								}
								else
								{
									ClientEvents.client_marketPlace_resolve(live, requestType, payload);
								}
							}
						}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 135).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex)
					{
						Console.WriteLine("Market request failure route=" + requestType + " type=" + ex.GetType().Name);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (IsCurrent())
							{
								ClientEvents.client_marketPlace_error(live, requestType, "Server error");
							}
						}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 145).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Requests.cs", 71) != TaskQueueAdmitResult.Accepted)
			{
				ClientEvents.client_marketPlace_error(player, dto.A0, "Server busy");
			}
		}
		bool IsCurrent()
		{
			if (Main.SafeEntityExists(player) && player.GetSessionData() == expectedSession)
			{
				return player.GetCharacterData() == expectedCharacter;
			}
			return false;
		}
	}

	private static Task<List<PriceHistoryItem>> GetPriceHistory(string data)
	{
		if (data.Length > 256)
		{
			throw new ArgumentException("Invalid history request");
		}
		return PriceHistoryFlights.RunAsync(data, async () =>
		{
			using (SqlExecutionScope.Enter(CancellationToken.None))
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
				using (SqlExecutionScope.Enter(budget.Token))
				{
					await PriceHistorySqlGate.WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						return await GetPriceHistoryCore(data).ConfigureAwait(continueOnCapturedContext: false);
					}
					finally
					{
						PriceHistorySqlGate.Release();
					}
				}
			}
		});
	}

	private static async Task<List<PriceHistoryItem>> GetPriceHistoryCore(string data)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		_ = 5;
		try
		{
			string[] array = data.Split('^');
			if (array.Length < 2)
			{
				return new List<PriceHistoryItem>();
			}
			if (PriceHistoryCache.TryGet(data, out List<PriceHistoryItem> value))
			{
				return value.Select((PriceHistoryItem x) => new PriceHistoryItem
				{
					Date = x.Date,
					MedianPrice = x.MedianPrice,
					SoldCount = x.SoldCount
				}).ToList();
			}
			int itemId = 0;
			string itemData = null;
			string text = array[^1];
			bool isClothes = array.Length >= 3;
			if (isClothes)
			{
				if (!int.TryParse(array[0], out itemId))
				{
					return new List<PriceHistoryItem>();
				}
				itemData = array[1];
			}
			else if (!int.TryParse(array[0], out itemId))
			{
				return new List<PriceHistoryItem>();
			}
			DateTime todayStart = ServerTime.NowMsk.Date;
			DateTime date = todayStart.AddDays(-1.0).Date;
			int days = text.ToLower() switch
			{
				"week" => 7, 
				"month" => 30, 
				"year" => 365, 
				_ => 7, 
			};
			DateTime startDate = date.AddDays(-days + 1).Date;
			List<PriceHistoryItem> result = new List<PriceHistoryItem>();
			Dictionary<DateTime, List<long>> pricesByDate = new Dictionary<DateTime, List<long>>();
			Dictionary<DateTime, int> soldCountByDate = new Dictionary<DateTime, int>();
			for (int num = 0; num < days; num++)
			{
				DateTime date2 = startDate.AddDays(num).Date;
				pricesByDate[date2] = new List<long>();
				soldCountByDate[date2] = 0;
			}
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			List<PriceHistoryItem> result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase + "logs")))
			{
				await connection.OpenAsync(budget.Token);
				string text2 = "\r\n\r\n                    SELECT price, created_at, count\r\n\r\n                    FROM marketplace_logs \r\n\r\n                    WHERE action = 'BUY' \r\n\r\n                    AND item_id = @itemId\r\n\r\n                    AND created_at >= @startDate\r\n\r\n                    AND created_at < @endExclusive";
				if (isClothes && !string.IsNullOrEmpty(itemData))
				{
					text2 += " AND item_data = @itemData";
				}
				text2 += " LIMIT 50001";
				List<PriceHistoryItem> list4;
				await using (MySqlCommand command = new MySqlCommand(text2, connection))
				{
					command.Parameters.AddWithValue("@itemId", itemId);
					command.Parameters.AddWithValue("@startDate", startDate);
					command.Parameters.AddWithValue("@endExclusive", todayStart);
					if (isClothes && !string.IsNullOrEmpty(itemData))
					{
						command.Parameters.AddWithValue("@itemData", itemData);
					}
					List<PriceHistoryItem> list3;
					await using (MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token))
					{
						int countOrdinal = reader.GetOrdinal("count");
						int priceOrdinal = reader.GetOrdinal("price");
						int createdAtOrdinal = reader.GetOrdinal("created_at");
						int historyRows = 0;
						while (await reader.ReadAsync(budget.Token))
						{
							int num2 = historyRows + 1;
							historyRows = num2;
							if (num2 > 50000)
							{
								throw new InvalidOperationException("Price history exceeds limit; choose a shorter period");
							}
							long @int = reader.GetInt64(priceOrdinal);
							DateTime dateTime = reader.GetDateTime(createdAtOrdinal);
							int num3 = (reader.IsDBNull(countOrdinal) ? 1 : reader.GetInt32(countOrdinal));
							long item = ((num3 > 0) ? (@int / num3) : @int);
							DateTime date3 = dateTime.Date;
							if (pricesByDate.ContainsKey(date3))
							{
								pricesByDate[date3].Add(item);
								soldCountByDate[date3] += num3;
							}
						}
						for (int num4 = 0; num4 < days; num4++)
						{
							DateTime date4 = startDate.AddDays(num4).Date;
							List<long> list = pricesByDate[date4];
							int soldCount = soldCountByDate[date4];
							long medianPrice = 0L;
							if (list.Count > 0)
							{
								List<long> list2 = list.OrderBy((long x) => x).ToList();
								int num5 = list2.Count / 2;
								medianPrice = ((list2.Count % 2 == 0) ? ((list2[num5 - 1] + list2[num5]) / 2) : list2[num5]);
							}
							result.Add(new PriceHistoryItem
							{
								Date = date4.ToString("yyyy-MM-dd"),
								MedianPrice = medianPrice,
								SoldCount = soldCount
							});
						}
						PriceHistoryCache.Put(data, result, TimeSpan.FromMinutes(5.0));
						list3 = result;
					}
					list4 = list3;
				}
				result2 = list4;
			}
			return result2;
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[PriceHistory Error] {arg}");
			throw;
		}
	}

	private static async Task<TransactionsResponse> GetTransactions(int playerUuid, int offset = 0, int limit = 50)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		_ = 4;
		try
		{
			if (playerUuid <= 0)
			{
				throw new ArgumentOutOfRangeException("playerUuid");
			}
			if (offset < 0)
			{
				offset = 0;
			}
			if (limit <= 0)
			{
				limit = 50;
			}
			limit = Math.Min(limit, 100);
			if (offset > 10000)
			{
				throw new ArgumentOutOfRangeException("offset");
			}
			int fetchLimit = checked(offset + limit + 1);
			List<TransactionItem> byPlayer = new List<TransactionItem>();
			List<TransactionItem> bySeller = new List<TransactionItem>();
			try
			{
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase + "logs"));
				await connection.OpenAsync(budget.Token);
				byPlayer = await ReadTransactionRowsAsync(connection, "\r\n                    SELECT id, action, lot_id, lot_type, price, commission, count, payment_type,\r\n                           additional_info, created_at, item_id, item_data, player_uuid, seller_uuid, player_name, data\r\n                    FROM marketplace_logs WHERE player_uuid = @playerUuid ORDER BY created_at DESC LIMIT @k", playerUuid, fetchLimit);
				bySeller = await ReadTransactionRowsAsync(connection, "\r\n                    SELECT id, action, lot_id, lot_type, price, commission, count, payment_type,\r\n                           additional_info, created_at, item_id, item_data, player_uuid, seller_uuid, player_name, data\r\n                    FROM marketplace_logs WHERE seller_uuid = @playerUuid ORDER BY created_at DESC LIMIT @k", playerUuid, fetchLimit);
			}
			catch (Exception ex)
			{
				Console.WriteLine("[GetTransactions logs] " + ex.GetType().Name);
				throw;
			}
			List<TransactionItem> fromPurchases = new List<TransactionItem>();
			try
			{
				foreach (var item in await MarketplacePurchaseStore.ListDeliveredForHistoryAsync(playerUuid, fetchLimit))
				{
					fromPurchases.Add(FromCompletedPurchase(item.Item1, item.Item2));
				}
			}
			catch (Exception ex2)
			{
				Console.WriteLine("[GetTransactions purchases] " + ex2.GetType().Name);
				throw;
			}
			var (transactions, hasMore) = MergeTransactionPage(byPlayer, bySeller, fromPurchases, offset, limit);
			return new TransactionsResponse
			{
				Transactions = transactions,
				HasMore = hasMore
			};
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[GetTransactions Error] {arg}");
			throw;
		}
	}

	private static async Task<List<TransactionItem>> ReadTransactionRowsAsync(MySqlConnection connection, string query, int playerUuid, int fetchLimit)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		List<TransactionItem> result2;
		await using (MySqlCommand command = new MySqlCommand(query, connection))
		{
			command.Parameters.AddWithValue("@playerUuid", playerUuid);
			command.Parameters.AddWithValue("@k", fetchLimit);
			List<TransactionItem> list;
			await using (MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token))
			{
				List<TransactionItem> result = new List<TransactionItem>();
				int idOrdinal = reader.GetOrdinal("id");
				int actionOrdinal = reader.GetOrdinal("action");
				int lotIdOrdinal = reader.GetOrdinal("lot_id");
				int lotTypeOrdinal = reader.GetOrdinal("lot_type");
				int priceOrdinal = reader.GetOrdinal("price");
				int commissionOrdinal = reader.GetOrdinal("commission");
				int countOrdinal = reader.GetOrdinal("count");
				int paymentTypeOrdinal = reader.GetOrdinal("payment_type");
				int additionalInfoOrdinal = reader.GetOrdinal("additional_info");
				int createdAtOrdinal = reader.GetOrdinal("created_at");
				int itemIdOrdinal = reader.GetOrdinal("item_id");
				int itemDataOrdinal = reader.GetOrdinal("item_data");
				int playerUuidOrdinal = reader.GetOrdinal("player_uuid");
				int sellerUuidOrdinal = reader.GetOrdinal("seller_uuid");
				int playerNameOrdinal = reader.GetOrdinal("player_name");
				int dataOrdinal = reader.GetOrdinal("data");
				while (await reader.ReadAsync(budget.Token))
				{
					result.Add(new TransactionItem
					{
						Id = ((!reader.IsDBNull(idOrdinal)) ? reader.GetInt32(idOrdinal) : 0),
						Action = (reader.IsDBNull(actionOrdinal) ? "" : reader.GetString(actionOrdinal)),
						LotId = ((!reader.IsDBNull(lotIdOrdinal)) ? reader.GetInt32(lotIdOrdinal) : 0),
						LotType = (reader.IsDBNull(lotTypeOrdinal) ? "" : reader.GetString(lotTypeOrdinal)),
						Price = (reader.IsDBNull(priceOrdinal) ? 0 : reader.GetInt64(priceOrdinal)),
						Commission = (reader.IsDBNull(commissionOrdinal) ? 0 : reader.GetInt64(commissionOrdinal)),
						Count = ((!reader.IsDBNull(countOrdinal)) ? reader.GetInt32(countOrdinal) : 0),
						PaymentType = (reader.IsDBNull(paymentTypeOrdinal) ? null : reader.GetString(paymentTypeOrdinal)),
						AdditionalInfo = (reader.IsDBNull(additionalInfoOrdinal) ? null : reader.GetString(additionalInfoOrdinal)),
						CreatedAt = (reader.IsDBNull(createdAtOrdinal) ? DateTime.Now : reader.GetDateTime(createdAtOrdinal)),
						ItemId = (reader.IsDBNull(itemIdOrdinal) ? ((int?)null) : new int?(reader.GetInt32(itemIdOrdinal))),
						ItemData = (reader.IsDBNull(itemDataOrdinal) ? null : reader.GetString(itemDataOrdinal)),
						PlayerUuid = ((!reader.IsDBNull(playerUuidOrdinal)) ? reader.GetInt32(playerUuidOrdinal) : 0),
						SellerUuid = (reader.IsDBNull(sellerUuidOrdinal) ? ((int?)null) : new int?(reader.GetInt32(sellerUuidOrdinal))),
						PlayerName = (reader.IsDBNull(playerNameOrdinal) ? null : reader.GetString(playerNameOrdinal)),
						Data = (reader.IsDBNull(dataOrdinal) ? null : reader.GetString(dataOrdinal))
					});
				}
				list = result;
			}
			result2 = list;
		}
		return result2;
	}

	private static TransactionItem FromCompletedPurchase(MarketplacePurchaseStore.PurchaseRow purchase, DateTime at)
	{
		int? itemId = null;
		string itemData = null;
		if ((purchase.LotType == 4 || purchase.LotType == 6) && !string.IsNullOrEmpty(purchase.LotData))
		{
			string[] array = purchase.LotData.Split("@@");
			if (array.Length != 0 && int.TryParse(array[0], out var result))
			{
				itemId = result;
			}
			if (array.Length >= 3)
			{
				itemData = array[2];
			}
		}
		Main.TryGetPlayerName(purchase.BuyerUuid, out string name);
		Main.TryGetPlayerName(purchase.SellerUuid, out string name2);
		TransactionItem transactionItem = new TransactionItem
		{
			Id = purchase.LotId,
			Action = "BUY",
			LotId = purchase.LotId
		};
		LotType lotType = (LotType)purchase.LotType;
		transactionItem.LotType = lotType.ToString();
		transactionItem.Price = purchase.Amount;
		transactionItem.Count = ((purchase.Count < 1) ? 1 : purchase.Count);
		transactionItem.PaymentType = "Wallet";
		transactionItem.AdditionalInfo = string.Format("Seller: {0} (UUID: {1})", name2 ?? "", purchase.SellerUuid);
		transactionItem.CreatedAt = at;
		transactionItem.ItemId = itemId;
		transactionItem.ItemData = itemData;
		transactionItem.PlayerUuid = purchase.BuyerUuid;
		transactionItem.SellerUuid = purchase.SellerUuid;
		transactionItem.PlayerName = name;
		transactionItem.Data = purchase.LotData;
		return transactionItem;
	}

	private static (List<TransactionItem> Page, bool HasMore) MergeTransactionPage(List<TransactionItem> byPlayer, List<TransactionItem> bySeller, List<TransactionItem> fromPurchases, int offset, int limit)
	{
		List<TransactionItem> list = (from x in byPlayer.Concat(bySeller)
			group x by x.Id into g
			select g.First()).ToList();
		foreach (TransactionItem row in fromPurchases)
		{
			if (!list.Any((TransactionItem x) => x.Action == "BUY" && x.LotId == row.LotId && x.PlayerUuid == row.PlayerUuid && x.SellerUuid.GetValueOrDefault() == row.SellerUuid.GetValueOrDefault() && x.Price == row.Price))
			{
				list.Add(row);
			}
		}
		list = (from x in list
			orderby x.CreatedAt descending, x.Id descending
			select x).Skip(offset).Take(limit + 1).ToList();
		bool flag = list.Count > limit;
		if (flag)
		{
			list = list.Take(limit).ToList();
		}
		return (Page: list, HasMore: flag);
	}
}
