using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Auction.DTOs;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Auction;

public class AuctionManager
{
	private sealed class ExpireIndexComparer : IComparer<(long EndTicks, int Id)>
	{
		public static readonly ExpireIndexComparer Instance = new ExpireIndexComparer();

		public int Compare((long EndTicks, int Id) x, (long EndTicks, int Id) y)
		{
			int num = x.EndTicks.CompareTo(y.EndTicks);
			if (num == 0)
			{
				return x.Id.CompareTo(y.Id);
			}
			return num;
		}
	}

	public static ConcurrentDictionary<int, AuctionItem> AuctionItems = new ConcurrentDictionary<int, AuctionItem>();

	private static readonly ConcurrentDictionary<string, int> LiveAuctionPropertyIndex = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<int, byte> DirtyAuctionIds = new ConcurrentDictionary<int, byte>();

	private static readonly SemaphoreSlim AuctionSaveGate = new SemaphoreSlim(1, 1);

	private static readonly object ExpireIndexLock = new object();

	private static readonly SortedSet<(long EndTicks, int Id)> ExpireIndex = new SortedSet<(long, int)>(ExpireIndexComparer.Instance);

	private static readonly ConcurrentDictionary<int, long> ExpireIndexTicksByAuction = new ConcurrentDictionary<int, long>();

	private const int AuctionExpireBatchSize = 20;

	private const int AuctionSaveBatchSize = 32;

	private static int _lastId;

	private static int _finishCursor;

	public static bool IsInitialized { get; private set; }

	private static string LiveAuctionPropertyKey(LotType type, string data)
	{
		int num = (int)type;
		return num + ":" + data;
	}

	public static void MarkAuctionDirty(AuctionItem? auctionItem)
	{
		if (auctionItem != null && auctionItem.Id > 0)
		{
			auctionItem.IsSave = true;
			DirtyAuctionIds[auctionItem.Id] = 1;
			NoteAuctionSchedule(auctionItem);
		}
	}

	public static void NoteAuctionSchedule(AuctionItem? auctionItem)
	{
		if (auctionItem == null || auctionItem.Id <= 0)
		{
			return;
		}
		long ticks = auctionItem.EndDate.Ticks;
		lock (ExpireIndexLock)
		{
			if (ExpireIndexTicksByAuction.TryGetValue(auctionItem.Id, out var value))
			{
				ExpireIndex.Remove((value, auctionItem.Id));
			}
			ExpireIndex.Add((ticks, auctionItem.Id));
			ExpireIndexTicksByAuction[auctionItem.Id] = ticks;
		}
	}

	public static void ClearAuctionSchedule(int auctionId)
	{
		if (auctionId <= 0)
		{
			return;
		}
		lock (ExpireIndexLock)
		{
			if (!ExpireIndexTicksByAuction.TryRemove(auctionId, out var value))
			{
				return;
			}
			ExpireIndex.Remove((value, auctionId));
		}
		DirtyAuctionIds.TryRemove(auctionId, out var _);
	}

	public static bool TryGetAuctionByTypeData(LotType type, string? data, out AuctionItem? auction)
	{
		auction = null;
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		if (!LiveAuctionPropertyIndex.TryGetValue(LiveAuctionPropertyKey(type, data), out var value))
		{
			return false;
		}
		if (!AuctionItems.TryGetValue(value, out auction) || auction == null)
		{
			return false;
		}
		if (auction.Type != type || !string.Equals(auction.Data, data, StringComparison.Ordinal))
		{
			return false;
		}
		return true;
	}

	public static void NoteLiveAuctionProperty(LotType type, string? data, int auctionId)
	{
		if (!string.IsNullOrEmpty(data) && auctionId > 0)
		{
			LiveAuctionPropertyIndex[LiveAuctionPropertyKey(type, data)] = auctionId;
			if (AuctionItems.TryGetValue(auctionId, out AuctionItem value) && value != null)
			{
				NoteAuctionSchedule(value);
			}
		}
	}

	public static void ClearLiveAuctionProperty(LotType type, string? data, int auctionId)
	{
		if (!string.IsNullOrEmpty(data) && auctionId > 0)
		{
			string key = LiveAuctionPropertyKey(type, data);
			((ICollection<KeyValuePair<string, int>>)LiveAuctionPropertyIndex).Remove(new KeyValuePair<string, int>(key, auctionId));
			ClearAuctionSchedule(auctionId);
		}
	}

	public static bool HasLiveAuctionPropertyInMemory(LotType type, string? data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		return LiveAuctionPropertyIndex.ContainsKey(LiveAuctionPropertyKey(type, data));
	}

	public static void OnStart()
	{
		AuctionSettlement.RegisterOutboxHandlers();
		DataTable dataTable = MySQL.QueryRead("SELECT * FROM `e-dev_marketplace-auction`");
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				if (item == null)
				{
					continue;
				}
				AuctionItem auctionItem = new AuctionItem
				{
					Id = Convert.ToInt32(item["id"]),
					Data = item["data"]?.ToString(),
					EndDate = (DateTime)item["endDate"],
					Bets = (JsonConvert.DeserializeObject<List<BetData>>(item["bets"]?.ToString() ?? "[]") ?? new List<BetData>()),
					Favourites = (JsonConvert.DeserializeObject<List<int>>(item["favourites"]?.ToString() ?? "[]") ?? new List<int>()),
					Views = (JsonConvert.DeserializeObject<List<int>>(item["views"]?.ToString() ?? "[]") ?? new List<int>()),
					Type = (LotType)Convert.ToInt32(item["type"]),
					BetStep = Convert.ToInt64(item["betStep"]),
					Cost = Convert.ToInt64(item["cost"])
				};
				if (auctionItem.Id > _lastId)
				{
					_lastId = auctionItem.Id;
				}
				string text = "active";
				if (item.Table.Columns.Contains("settlement_status") && item["settlement_status"] != DBNull.Value)
				{
					text = item["settlement_status"]?.ToString() ?? "active";
				}
				switch (text)
				{
				case "settling":
				case "completed":
					if (text == "settling")
					{
						NoteLiveAuctionProperty(auctionItem.Type, auctionItem.Data, auctionItem.Id);
					}
					AuctionSettlement.KickSettlementRecovery(auctionItem.Id, text);
					continue;
				case "cancelled":
					continue;
				}
				bool flag = AuctionSettlement.MigrateBetsInPlace(auctionItem, out var currentBetUnresolved);
				int num = ((auctionItem.Bets.Count != 0) ? auctionItem.Bets.Max((BetData b) => b?.BetSeq ?? 0) : 0);
				if (item.Table.Columns.Contains("next_bet_seq") && item["next_bet_seq"] != DBNull.Value)
				{
					int num2 = Convert.ToInt32(item["next_bet_seq"]);
					if (num2 > num)
					{
						num = num2;
					}
				}
				if (currentBetUnresolved)
				{
					AuctionSettlement.DurableCancelLegacyUnresolved(auctionItem);
					continue;
				}
				if (flag || (item.Table.Columns.Contains("next_bet_seq") && Convert.ToInt32((item["next_bet_seq"] == DBNull.Value) ? ((object)0) : item["next_bet_seq"]) != num))
				{
					AuctionSettlement.PersistMigratedAuction(auctionItem, num);
				}
				AuctionItems.TryAdd(auctionItem.Id, auctionItem);
				NoteLiveAuctionProperty(auctionItem.Type, auctionItem.Data, auctionItem.Id);
			}
		}
		IsInitialized = dataTable != null;
		DedupeAuctionItemsOnLoad();
		AuctionSettlement.KickSettlementRecovery();
		Console.WriteLine($"Loaded {AuctionItems.Count} lots in auction [MarketPlace]");
	}

	private static void DedupeAuctionItemsOnLoad()
	{
		List<IGrouping<(int, string), AuctionItem>> list = (from x in AuctionItems.Values.ToList()
			group x by ((int)x.Type, Data: x.Data) into g
			where g.Count() > 1
			select g).ToList();
		if (list.Count == 0)
		{
			return;
		}
		bool flag = false;
		foreach (IGrouping<(int, string), AuctionItem> item in list)
		{
			foreach (AuctionItem item2 in item.OrderByDescending((AuctionItem x) => x.Id).Skip(1))
			{
				AuctionSettlement.EnqueueCancelActiveAuction(item2.Id, "dedupe", $"Возврат ставки аукциона #{item2.Id} (отмена)");
				flag = true;
			}
		}
		if (flag)
		{
			Manager.UpdatePage("auction");
		}
	}

	public static AuctionItem? GetAuctionItem(int id)
	{
		AuctionItems.TryGetValue(id, out AuctionItem value);
		return value;
	}

	public static List<AuctionItemDTO> GetAuctionItemDTOs(IEnumerable<AuctionItem>? auctionItems)
	{
		List<AuctionItemDTO> list = new List<AuctionItemDTO>();
		if (auctionItems == null)
		{
			return list;
		}
		foreach (AuctionItem auctionItem in auctionItems)
		{
			if (auctionItem != null)
			{
				try
				{
					list.Add(new AuctionItemDTO(auctionItem.Id, auctionItem.Type));
				}
				catch (Exception ex)
				{
					Console.WriteLine($"[MarketPlace] Error creating auction DTO for Lot ID {auctionItem.Id}: {ex.Message}. Skipping.");
				}
			}
		}
		return list;
	}

	internal static int GenerateId()
	{
		return Interlocked.Increment(ref _lastId);
	}

	public static List<AuctionItem> FindAuctionsByProperty(LotType type, string? data)
	{
		List<AuctionItem> list = new List<AuctionItem>(1);
		if (TryGetAuctionByTypeData(type, data, out AuctionItem auction) && auction != null)
		{
			list.Add(auction);
		}
		return list;
	}

	public static List<(int Id, string Status)> ListLiveAuctionsForProperty(LotType type, string? data)
	{
		List<(int, string)> list = new List<(int, string)>();
		if (string.IsNullOrEmpty(data))
		{
			return list;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `id`,`settlement_status` FROM `e-dev_marketplace-auction` WHERE `type`=@t AND `data`=@d AND `settlement_status` IN (@active,@settling)");
		mySqlCommand.Parameters.AddWithValue("@t", (int)type);
		mySqlCommand.Parameters.AddWithValue("@d", data);
		mySqlCommand.Parameters.AddWithValue("@active", "active");
		mySqlCommand.Parameters.AddWithValue("@settling", "settling");
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return list;
		}
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				int item = Convert.ToInt32(row["id"]);
				string item2 = ((row["settlement_status"] == DBNull.Value) ? "active" : (row["settlement_status"]?.ToString() ?? "active"));
				list.Add((item, item2));
			}
		}
		return list;
	}

	public static void CancelAuctionsForProperty(LotType type, string? data)
	{
		AuctionSettlement.EnqueueCancelAuctionsForProperty(type, data);
	}

	public static async Task<bool> SetPropertyToAuctionAsync(House house)
	{
		AuctionItem auctionItem = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			Manager.OnHouseOwnerChanged(house);
			auctionItem = new AuctionItem
			{
				Type = LotType.House,
				Data = house.ID.ToString(),
				EndDate = DateTime.Now.AddHours(Manager.Config.App.AuctionTime),
				Cost = house.Price,
				BetStep = Manager.Config.App.BetStep
			};
		}, "SetPropertyToAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 312).ConfigureAwait(continueOnCapturedContext: false);
		return await CreateAuctionAsync(auctionItem).ConfigureAwait(continueOnCapturedContext: false) != null;
	}

	public static async Task<bool> SetPropertyToAuctionAsync(Business business)
	{
		AuctionItem auctionItem = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			Manager.OnBusinessOwnerChanged(business);
			auctionItem = new AuctionItem
			{
				Type = LotType.Business,
				Data = business.ID.ToString(),
				EndDate = DateTime.Now.AddHours(Manager.Config.App.AuctionTime),
				Cost = business.SellPrice,
				BetStep = Manager.Config.App.BetStep
			};
		}, "SetPropertyToAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 331).ConfigureAwait(continueOnCapturedContext: false);
		AuctionItem created = await CreateAuctionAsync(auctionItem).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() => business.IsAuction = HasLiveAuctionPropertyInMemory(LotType.Business, business.ID.ToString()), "SetPropertyToAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 345).ConfigureAwait(continueOnCapturedContext: false);
		return created != null;
	}

	public static async Task<bool> SetPropertyToAuctionAsync(AtmData atm)
	{
		AuctionItem auctionItem = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			Manager.OnAtmOwnerChanged(atm);
			auctionItem = new AuctionItem
			{
				Type = LotType.Atm,
				Data = atm.Id.ToString(),
				EndDate = DateTime.Now.AddHours(Manager.Config.App.AuctionTime),
				Cost = atm.GetDisplaySellPrice(),
				BetStep = Manager.Config.App.BetStep
			};
		}, "SetPropertyToAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 354).ConfigureAwait(continueOnCapturedContext: false);
		AuctionItem created = await CreateAuctionAsync(auctionItem).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() => atm.IsAuction = HasLiveAuctionPropertyInMemory(LotType.Atm, atm.Id.ToString()), "SetPropertyToAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 368).ConfigureAwait(continueOnCapturedContext: false);
		return created != null;
	}

	public static async Task<bool> TryClearThenAuctionAsync(OwnershipAssetKind kind, int propertyId, int fromOwner, string operationType, string operationKey)
	{
		if (!(await MarketplaceOwnership.TryClearAsync(operationKey, operationType, kind, propertyId, fromOwner).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		House house = null;
		Business business = null;
		AtmData atm = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			MarketplaceOwnership.ProjectClear(kind, propertyId, fromOwner);
			switch (kind)
			{
			case OwnershipAssetKind.house:
				house = HouseManager.Houses.Find((House h) => h.ID == propertyId);
				break;
			case OwnershipAssetKind.business:
				BusinessManager.BizList.TryGetValue(propertyId, out business);
				break;
			case OwnershipAssetKind.atm:
				atm = Repository.GetById((uint)propertyId);
				break;
			}
		}, "TryClearThenAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 390).ConfigureAwait(continueOnCapturedContext: false);
		bool flag;
		if (house != null)
		{
			flag = await SetPropertyToAuctionAsync(house).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			bool flag2;
			if (business != null)
			{
				flag2 = await SetPropertyToAuctionAsync(business).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				bool flag3 = atm != null;
				if (flag3)
				{
					flag3 = await SetPropertyToAuctionAsync(atm).ConfigureAwait(continueOnCapturedContext: false);
				}
				flag2 = flag3;
			}
			flag = flag2;
		}
		bool flag4 = flag;
		if (!flag4)
		{
			EconomyIntegrityDiagnostics.AlertOperational("auction_create_refused_after_clear", $"kind={kind} id={propertyId} op={operationKey}");
		}
		return flag4;
	}

	public static async Task<AuctionItem?> CreateAuctionAsync(AuctionItem auctionItem)
	{
		if (auctionItem == null)
		{
			throw new ArgumentNullException("auctionItem");
		}
		if (!MarketplaceOwnership.TryResolveKind(auctionItem.Type, out var kind) || !int.TryParse(auctionItem.Data, out var propertyId) || propertyId <= 0)
		{
			throw new InvalidOperationException($"auction create requires estate property type={auctionItem.Type} data={auctionItem.Data}");
		}
		List<(int, string)> source = ListLiveAuctionsForProperty(auctionItem.Type, auctionItem.Data);
		if (source.Any(((int Id, string Status) tuple) => tuple.Status == "settling"))
		{
			return null;
		}
		foreach (var row in source.Where(((int Id, string Status) r) => r.Status == "active"))
		{
			if (await AuctionSettlement.CancelActiveAuctionAsync(row.Item1, "create_auction", $"Возврат ставки аукциона #{row.Item1} (отмена)", refundCurrentBet: true, AuctionCancelMode.ActiveOnly).ConfigureAwait(continueOnCapturedContext: false) == AuctionCancelResult.Error)
			{
				throw new InvalidOperationException($"auction cancel failed id={row.Item1} reason=create_auction");
			}
		}
		AuctionItem created = await EconomyWriteCoordinator.RunAsync(new string[1] { PropertyOwnershipStore.AssetGate(kind, propertyId) }, async () =>
		{
			if (ListLiveAuctionsForProperty(auctionItem.Type, auctionItem.Data).Count > 0)
			{
				return (AuctionItem)null;
			}
			auctionItem.Id = GenerateId();
			AuctionItems.TryAdd(auctionItem.Id, auctionItem);
			try
			{
				using (MySqlCommand cmd = new MySqlCommand())
				{
					cmd.CommandText = "INSERT INTO `e-dev_marketplace-auction` (`id`, `type`, `data`, `bets`, `endDate`, `views`, `favourites`, `cost`, `betStep`, `next_bet_seq`, `settlement_status`, `settlement_version`) VALUES(@id, @type, @data, @bets, @endDate, @views, @favourites, @cost, @betStep, @nextBetSeq, @settlementStatus, @settlementVersion)";
					cmd.Parameters.AddWithValue("@id", auctionItem.Id);
					cmd.Parameters.AddWithValue("@type", (int)auctionItem.Type);
					cmd.Parameters.AddWithValue("@data", auctionItem.Data);
					cmd.Parameters.AddWithValue("@bets", JsonConvert.SerializeObject(auctionItem.Bets));
					cmd.Parameters.AddWithValue("@endDate", auctionItem.EndDate.ToString("s"));
					cmd.Parameters.AddWithValue("@views", JsonConvert.SerializeObject(auctionItem.Views));
					cmd.Parameters.AddWithValue("@favourites", JsonConvert.SerializeObject(auctionItem.Favourites));
					cmd.Parameters.AddWithValue("@cost", auctionItem.Cost);
					cmd.Parameters.AddWithValue("@betStep", auctionItem.BetStep);
					cmd.Parameters.AddWithValue("@nextBetSeq", 0);
					cmd.Parameters.AddWithValue("@settlementStatus", "active");
					cmd.Parameters.AddWithValue("@settlementVersion", 0);
					await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				}
				NoteLiveAuctionProperty(auctionItem.Type, auctionItem.Data, auctionItem.Id);
				return auctionItem;
			}
			catch
			{
				AuctionItems.TryRemove(auctionItem.Id, out AuctionItem _);
				ClearLiveAuctionProperty(auctionItem.Type, auctionItem.Data, auctionItem.Id);
				ClearAuctionSchedule(auctionItem.Id);
				throw;
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (created != null)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Manager.UpdatePage("auction");
			}, "CreateAuctionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 500).ConfigureAwait(continueOnCapturedContext: false);
		}
		return created;
	}

	public static bool DeleteAuctionItem(AuctionItem auctionItem)
	{
		return DeleteAuctionItem(auctionItem, updatePage: true);
	}

	public static bool DeleteAuctionItem(AuctionItem auctionItem, bool updatePage)
	{
		AuctionSettlement.EnqueueCancelActiveAuction(auctionItem.Id, "admin_remove", $"Возврат ставки аукциона #{auctionItem.Id} (отмена)");
		if (updatePage)
		{
			Manager.UpdatePage("auction");
		}
		return true;
	}

	public static void DeleteAuctionItemSql(int auctionId)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand();
		mySqlCommand.CommandText = "DELETE FROM `e-dev_marketplace-auction` WHERE `id` = @id";
		mySqlCommand.Parameters.AddWithValue("@id", auctionId);
		MySQL.Query(mySqlCommand);
	}

	public static void SetItems(ExtPlayer player, int openGen = 0)
	{
		if (Trigger.IsOnMainThread)
		{
			List<int> list = (from x in AuctionItems.Values
				where x.Type == LotType.Vehicle && int.TryParse(x.Data, out var result) && VehicleManager.NeedsVehicleLoadBySqlId(result)
				select int.Parse(x.Data)).Distinct().ToList();
			if (list.Count > 0)
			{
				int hopGen = openGen;
				List<int> hopIds = list;
				Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					foreach (int id in hopIds)
					{
						await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(id).ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(id);
						if (vehicleToAutoId != null)
						{
							await VehicleManager.EnsureComponentsLoadedAsync(vehicleToAutoId).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					Trigger.SetMainTask(() =>
					{
						SetItems(live, hopGen);
					}, "SetItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 555);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 546);
				return;
			}
		}
		List<AuctionItemDTO> auctionItemDTOs = GetAuctionItemDTOs(AuctionItems.Values);
		Manager.SendItemsInChunks(player, "auction", auctionItemDTOs, openGen);
	}

	public static void OnEverySecond()
	{
		if (AuctionItems.IsEmpty)
		{
			return;
		}
		long ticks = DateTime.Now.Ticks;
		List<int> list = null;
		lock (ExpireIndexLock)
		{
			int num = 20;
			while (num > 0 && ExpireIndex.Count > 0)
			{
				(long, int) min = ExpireIndex.Min;
				if (min.Item1 > ticks)
				{
					break;
				}
				ExpireIndex.Remove(min);
				ExpireIndexTicksByAuction.TryRemove(min.Item2, out var _);
				(list ?? (list = new List<int>(20))).Add(min.Item2);
				num--;
			}
		}
		if (list != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (AuctionItems.TryGetValue(list[i], out AuctionItem value2) && value2 != null)
				{
					if (value2.EndDate > DateTime.Now)
					{
						NoteAuctionSchedule(value2);
					}
					else
					{
						value2.TryFinish();
					}
				}
			}
			return;
		}
		if (_finishCursor < 0)
		{
			_finishCursor = 0;
		}
		ICollection<AuctionItem> values = AuctionItems.Values;
		int count = AuctionItems.Count;
		if (count <= 0)
		{
			return;
		}
		if (_finishCursor >= count)
		{
			_finishCursor = 0;
		}
		int finishCursor = 0;
		foreach (AuctionItem item in values)
		{
			if (finishCursor++ >= _finishCursor && item != null)
			{
				if (item.EndDate <= DateTime.Now)
				{
					item.TryFinish();
				}
				_finishCursor = finishCursor;
				return;
			}
		}
		_finishCursor = 0;
	}

	public static async Task Save()
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		await AuctionSaveGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			List<Exception> failures = new List<Exception>();
			int[] ids = DirtyAuctionIds.Keys.ToArray();
			for (int start = 0; start < ids.Length; start += 32)
			{
				cancellationToken.ThrowIfCancellationRequested();
				try
				{
					await FlushDirtyAuctionBatch(ids, start, 32, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception item)
				{
					failures.Add(item);
				}
			}
			if (failures.Count > 0)
			{
				throw new AggregateException("Auction persistence failed", failures);
			}
		}
		finally
		{
			AuctionSaveGate.Release();
		}
	}

	private static void RestoreDirtyAuctions(List<AuctionItem> lots)
	{
		foreach (AuctionItem lot in lots)
		{
			lock (Manager.GetAuctionLotLock(lot.Id))
			{
				if (AuctionItems.TryGetValue(lot.Id, out AuctionItem value) && value == lot)
				{
					lot.IsSave = true;
					DirtyAuctionIds[lot.Id] = 1;
				}
			}
		}
	}

	private static (MySqlCommand Command, List<AuctionItem> Items) CaptureDirtyAuctionBatch(int[] ids, int start, int count)
	{
		List<AuctionItem> list = new List<AuctionItem>(count);
		MySqlCommand mySqlCommand = new MySqlCommand();
		StringBuilder stringBuilder = new StringBuilder(count * 220);
		try
		{
			for (int i = start; i < Math.Min(ids.Length, start + count); i++)
			{
				int num = ids[i];
				lock (Manager.GetAuctionLotLock(num))
				{
					if (DirtyAuctionIds.ContainsKey(num))
					{
						byte value2;
						if (!AuctionItems.TryGetValue(num, out AuctionItem value) || value == null)
						{
							DirtyAuctionIds.TryRemove(num, out value2);
							continue;
						}
						int count2 = list.Count;
						mySqlCommand.Parameters.AddWithValue("@views" + count2, JsonConvert.SerializeObject(value.Views));
						mySqlCommand.Parameters.AddWithValue("@favourites" + count2, JsonConvert.SerializeObject(value.Favourites));
						mySqlCommand.Parameters.AddWithValue("@id" + count2, value.Id);
						mySqlCommand.Parameters.AddWithValue("@st" + count2, "active");
						mySqlCommand.Parameters.AddWithValue("@type" + count2, (int)value.Type);
						mySqlCommand.Parameters.AddWithValue("@data" + count2, value.Data ?? "");
						stringBuilder.Append("UPDATE `e-dev_marketplace-auction` SET `views`=@views").Append(count2).Append(",`favourites`=@favourites")
							.Append(count2)
							.Append(" WHERE `id`=@id")
							.Append(count2)
							.Append(" AND `settlement_status`=@st")
							.Append(count2)
							.Append(" AND `type`=@type")
							.Append(count2)
							.Append(" AND `data`=@data")
							.Append(count2)
							.Append(';');
						list.Add(value);
						value.IsSave = false;
						DirtyAuctionIds.TryRemove(num, out value2);
					}
				}
			}
			mySqlCommand.CommandText = stringBuilder.ToString();
			return (Command: mySqlCommand, Items: list);
		}
		catch
		{
			RestoreDirtyAuctions(list);
			mySqlCommand.Dispose();
			throw;
		}
	}

	private static async Task FlushDirtyAuctionBatch(int[] ids, int start, int count, CancellationToken cancellationToken)
	{
		(MySqlCommand Command, List<AuctionItem> Items) batch = await Trigger.RunOnMainThreadAsync(() => CaptureDirtyAuctionBatch(ids, start, count), cancellationToken, "FlushDirtyAuctionBatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\AuctionManager.cs", 710).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand cmd = batch.Command;
		if (batch.Items.Count == 0)
		{
			return;
		}
		try
		{
			int num = await MySQL.ExecuteAsync(cmd, cancellationToken, 30000, false).ConfigureAwait(continueOnCapturedContext: false);
			if (num != batch.Items.Count)
			{
				throw new InvalidOperationException($"Auction snapshot conflict expected={batch.Items.Count} matched={num}");
			}
		}
		catch
		{
			RestoreDirtyAuctions(batch.Items);
			throw;
		}
	}
}
