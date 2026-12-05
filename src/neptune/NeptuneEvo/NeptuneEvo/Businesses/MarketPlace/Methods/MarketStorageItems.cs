using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketStorageItems
{
	private static readonly nLog Log = new nLog("MarketStorageItems");

	public const int StorageDays = 4;

	private const int OverCapacitySlotCeiling = 512;

	public static LotType ResolveItemClothesLotType(ItemId itemId)
	{
		if (NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId) && NeptuneEvo.Chars.Repository.ItemsInfo[itemId].functionType == newItemType.Clothes && !BodyArmorCatalog.IsBodyArmor(itemId))
		{
			return LotType.Clothes;
		}
		return LotType.Item;
	}

	public static async Task<bool> TryPlaceItemClothesAsync(int uuid, LotType lotType, ItemId itemId, int count, string itemData, string? deliveryKey = null, bool allowOverCapacity = false)
	{
		if (uuid <= 0 || count <= 0)
		{
			return false;
		}
		if (MaterialSupplyRules.IsCargo(itemId))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(deliveryKey) && Manager.TryGetUserProfile(uuid, out UserProfile profile) && profile.Storage.Any((StorageItem x) => x.DeliveryKey == deliveryKey))
		{
			return true;
		}
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			lotType = ResolveItemClothesLotType(itemId);
		}
		string locationName = $"marketStorage_{uuid}";
		TaskCompletionSource<bool> loadTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			loadTcs.TrySetResult(NeptuneEvo.Chars.Repository.TryEnsureLoaded(locationName));
		}, null, default, 120000, TaskQueueWorkPolicy.SingleFlightJoin, "TryPlaceItemClothesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 57) != TaskQueueAdmitResult.Accepted)
		{
			loadTcs.TrySetResult(NeptuneEvo.Chars.Repository.TryEnsureLoaded(locationName));
		}
		if (!(await loadTcs.Task.ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		int num = Manager.Config.MaxSlotsInStorage;
		if (num < 1)
		{
			num = 300;
		}
		(int, int) tuple = await PlaceWithOptionalOverCapacityAsync(locationName, "marketStorage", itemId, count, itemData, num, allowOverCapacity).ConfigureAwait(continueOnCapturedContext: false);
		var (num2, _) = tuple;
		if (num2 == -1)
		{
			Console.WriteLine($"[MarketPlace] TryPlaceItemClothes failed AddNewItem {itemId} → {locationName} remaining={tuple.Item2}");
			return false;
		}
		if (!NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(locationName) || !NeptuneEvo.Chars.Repository.ItemsData[locationName].ContainsKey("marketStorage") || !NeptuneEvo.Chars.Repository.ItemsData[locationName]["marketStorage"].TryGetValue(num2, out InventoryItemData value) || value == null)
		{
			Console.WriteLine($"[MarketPlace] TryPlaceItemClothes slot missing after AddNewItem {itemId} slot={num2} → {locationName}");
			return false;
		}
		if (value.SqlId > 0)
		{
			EnsureStorageMeta(uuid, lotType, value.SqlId, updateUi: false, persist: true, deliveryKey);
		}
		return true;
	}

	public static async Task<bool> TryPlaceWarehouseAsync(int uuid, ItemId itemId, int count, string itemData, bool allowOverCapacity = false)
	{
		if (uuid <= 0 || count <= 0)
		{
			return false;
		}
		string locationName = $"warehouse_{uuid}";
		if (!NeptuneEvo.Chars.Repository.TryEnsureLoaded(locationName))
		{
			return false;
		}
		int configuredMax = ((NeptuneEvo.Chars.Repository.InventoryMaxSlots.TryGetValue("warehouse", out var value) && value > 0) ? value : 200);
		return (await PlaceWithOptionalOverCapacityAsync(locationName, "warehouse", itemId, count, itemData, configuredMax, allowOverCapacity).ConfigureAwait(continueOnCapturedContext: false)).Item1 != -1;
	}

	private static Task<(int Placed, int Remaining)> PlaceWithOptionalOverCapacityAsync(string locationName, string location, ItemId itemId, int count, string? itemData, int configuredMax, bool allowOverCapacity)
	{
		int maxSlots = (allowOverCapacity ? Math.Max(configuredMax, 512) : configuredMax);
		return NeptuneEvo.Chars.Repository.AddNewItemAsync(null, locationName, location, itemId, count, itemData ?? string.Empty, stack: true, maxSlots);
	}

	private static int SlotsNeeded(ItemId itemId, int count)
	{
		int num = 1;
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) && value.Stack > 1)
		{
			num = Math.Max(1, value.Stack);
		}
		if (num > 1)
		{
			return Math.Max(1, (count + num - 1) / num);
		}
		return Math.Max(1, count);
	}

	public static int ResolveOverCapacityMaxSlots(int configuredMax, int occupiedCount, int highestSlotId, ItemId itemId, int count)
	{
		if (configuredMax < 1)
		{
			configuredMax = 1;
		}
		if (occupiedCount < 0)
		{
			occupiedCount = 0;
		}
		if (highestSlotId < -1)
		{
			highestSlotId = -1;
		}
		int num = SlotsNeeded(itemId, count);
		int num2 = Math.Max(highestSlotId + 1, occupiedCount);
		return Math.Max(configuredMax, num2 + num);
	}

	public static Task HydrateCommittedEstateDeliveryAsync(int uuid, MarketplaceAtomicDelivery.EstateDeliveryPayload payload)
	{
		if (uuid <= 0 || payload == null || payload.ProfileVersion <= 0)
		{
			return Task.CompletedTask;
		}
		return Manager.RefreshCommittedStorageAsync(uuid, payload);
	}

	public static Task HydrateCommittedDeliveryAsync(int uuid, MarketplaceAtomicDelivery.DeliveryPayload payload)
	{
		if (uuid <= 0 || payload == null || payload.ProfileVersion <= 0 || InventoryItemRetirement.IsRemoved((ItemId)payload.ItemId) || MaterialSupplyRules.IsCargo((ItemId)payload.ItemId))
		{
			return Task.CompletedTask;
		}
		string locationName = $"marketStorage_{uuid}";
		MarketplaceAtomicDelivery.DeliveryPayload captured = payload;
		TaskCompletionSource<bool> hydrateTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			try
			{
				if (!NeptuneEvo.Chars.Repository.TryEnsureLoaded(locationName))
				{
					ScheduleDeliveryHydrateCompensation(uuid, captured);
					hydrateTcs.TrySetResult(result: true);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ApplyCommittedDeliveryOnMain(uuid, locationName, captured);
					}, "HydrateCommittedDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 191).ConfigureAwait(continueOnCapturedContext: false);
					hydrateTcs.TrySetResult(result: true);
				}
			}
			catch (Exception exception)
			{
				hydrateTcs.TrySetException(exception);
			}
		}, null, default, 120000, TaskQueueWorkPolicy.SingleFlightJoin, "HydrateCommittedDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 181) != TaskQueueAdmitResult.Accepted)
		{
			hydrateTcs.TrySetException(new InvalidOperationException("HydrateCommittedDelivery admit rejected"));
		}
		return hydrateTcs.Task;
	}

	private static void ScheduleDeliveryHydrateCompensation(int uuid, MarketplaceAtomicDelivery.DeliveryPayload payload)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await Task.Delay(300, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (NeptuneEvo.Chars.Repository.TryEnsureLoaded($"marketStorage_{uuid}"))
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					ApplyCommittedDeliveryOnMain(uuid, $"marketStorage_{uuid}", payload);
				}, "ScheduleDeliveryHydrateCompensation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 213).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ScheduleDeliveryHydrateCompensation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 208) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("MarketStorageItems admit rejected");
		}
	}

	private static void ApplyCommittedDeliveryOnMain(int uuid, string locationName, MarketplaceAtomicDelivery.DeliveryPayload payload)
	{
		try
		{
			using (PlayerSyncLocks.AcquireCharacterLock(uuid))
			{
				if (!Manager.TryGetUserProfile(uuid, out UserProfile profile) || profile == null || profile.StorageVersion > payload.ProfileVersion)
				{
					return;
				}
				if (NeptuneEvo.Chars.Repository.IsLocationReady(locationName))
				{
					NeptuneEvo.Chars.Repository.AddInventoryArray(locationName, "marketStorage");
				}
				ItemId itemId = InventoryItemRetirement.Resolve((ItemId)payload.ItemId);
				LotType type = ResolveItemClothesLotType(itemId);
				DateTime endDate = ServerTime.NowMsk.AddDays(4.0);
				ConcurrentDictionary<int, InventoryItemData> value = null;
				if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2))
				{
					value2?.TryGetValue("marketStorage", out value);
				}
				if (value != null)
				{
					foreach (MarketplaceAtomicDelivery.DeliveryStep step in payload.Steps)
					{
						if (step.SqlId <= 0)
						{
							continue;
						}
						InventoryItemData inventoryItemData = null;
						foreach (KeyValuePair<int, InventoryItemData> item in value)
						{
							if (item.Value != null && item.Value.SqlId == step.SqlId)
							{
								inventoryItemData = item.Value;
								break;
							}
						}
						if (inventoryItemData == null && step.Slot >= 0 && (!value.TryGetValue(step.Slot, out var value3) || value3 == null || value3.SqlId <= 0 || value3.SqlId == step.SqlId))
						{
							value[step.Slot] = new InventoryItemData(step.SqlId, itemId, step.NewCount, step.ItemData ?? payload.ItemData, step.Slot);
						}
					}
				}
				if (!string.IsNullOrEmpty(payload.DeliveryKey) && profile.Storage.Any((StorageItem x) => x.DeliveryKey == payload.DeliveryKey))
				{
					if (payload.ProfileVersion > profile.StorageVersion)
					{
						profile.StorageVersion = payload.ProfileVersion;
					}
				}
				else
				{
					foreach (MarketplaceAtomicDelivery.DeliveryStep step2 in payload.Steps)
					{
						if (step2.SqlId <= 0)
						{
							continue;
						}
						string sqlIdStr = step2.SqlId.ToString();
						StorageItem storageItem = profile.Storage.FirstOrDefault((StorageItem x) => (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == sqlIdStr);
						if (storageItem != null)
						{
							if (string.IsNullOrEmpty(storageItem.DeliveryKey) && !string.IsNullOrEmpty(payload.DeliveryKey) && !profile.Storage.Any((StorageItem x) => x.DeliveryKey == payload.DeliveryKey))
							{
								storageItem.DeliveryKey = payload.DeliveryKey;
							}
							continue;
						}
						StorageItem storageItem2 = new StorageItem
						{
							Type = type,
							Data = sqlIdStr,
							EndDate = endDate,
							DeliveryKey = ((!profile.Storage.Any((StorageItem x) => x.DeliveryKey == payload.DeliveryKey)) ? payload.DeliveryKey : null)
						};
						storageItem2.Id = ((profile.Storage.Count == 0) ? 1 : (profile.Storage.Max((StorageItem x) => x.Id) + 1));
						profile.Storage.Add(storageItem2);
					}
					if (payload.ProfileVersion > profile.StorageVersion)
					{
						profile.StorageVersion = payload.ProfileVersion;
					}
				}
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				Manager.UpdateStorage(playerByUUID);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] HydrateCommittedDelivery uuid={uuid}: {arg}");
		}
	}

	public static bool EnsureStorageMeta(int uuid, LotType lotType, int sqlId, bool updateUi = true, bool persist = true, string? deliveryKey = null)
	{
		if (uuid <= 0 || sqlId <= 0)
		{
			return false;
		}
		if (lotType != LotType.Item && lotType != LotType.Clothes)
		{
			lotType = LotType.Item;
		}
		string sqlIdStr = sqlId.ToString();
		DateTime newEndDate = ServerTime.NowMsk.AddDays(4.0);
		DateTime now = ServerTime.NowMsk;
		if (Manager.TryGetUserProfile(uuid, out UserProfile profile) && profile.Storage != null && profile.Storage.FirstOrDefault((StorageItem x) => (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == sqlIdStr && x.EndDate > now) != null)
		{
			return true;
		}
		LotType metaLotType = lotType;
		bool metaUpdateUi = updateUi;
		Manager.MutateProfileWarm(uuid, (UserProfile p) =>
		{
			if (p.Storage?.FirstOrDefault((StorageItem x) => (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == sqlIdStr && x.EndDate > now) == null)
			{
				p.AddItem(new StorageItem
				{
					Type = metaLotType,
					Data = sqlIdStr,
					EndDate = newEndDate,
					DeliveryKey = deliveryKey
				}, metaUpdateUi, persist: false);
			}
		}, "EnsureStorageMeta sqlId=" + sqlIdStr);
		return true;
	}

	public static bool EnsureStorageMetaFromItem(int uuid, InventoryItemData itemData, bool updateUi = true, bool persist = true)
	{
		if (itemData == null || itemData.SqlId <= 0 || itemData.ItemId == ItemId.Debug)
		{
			return false;
		}
		if (Manager.Config.BlockedItemsForSale != null && Manager.Config.BlockedItemsForSale.Contains(itemData.ItemId))
		{
			return false;
		}
		LotType lotType = ResolveItemClothesLotType(itemData.ItemId);
		return EnsureStorageMeta(uuid, lotType, itemData.SqlId, updateUi, persist);
	}

	public static async Task<int> RestoreOrphanVehicleStorageAsync()
	{
		List<(MarketplacePurchaseStore.PurchaseRow, DateTime)> list = await MarketplacePurchaseStore.ListRecentCompletedPurchasesAsync(14, 8000).ConfigureAwait(continueOnCapturedContext: false);
		if (list.Count == 0)
		{
			return 0;
		}
		int restored = 0;
		HashSet<int> seenVehicles = new HashSet<int>();
		foreach (var item3 in list)
		{
			MarketplacePurchaseStore.PurchaseRow item = item3.Item1;
			DateTime item2 = item3.Item2;
			if (item.LotType != 1 || string.IsNullOrEmpty(item.LotData) || !int.TryParse(item.LotData, out var autoId) || autoId <= 0 || item.BuyerUuid <= 0 || !seenVehicles.Add(autoId) || !VehicleManager.TryGetVehicleOwnerUuidBySqlId(autoId, out var ownerUuid) || ownerUuid > 0 || Manager.HasLiveMarketPropertyInMemory(LotType.Vehicle, item.LotData) || AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, item.LotData) || Manager.TryGetPropertyStorageHolder(LotType.Vehicle, item.LotData, out var uuid))
			{
				continue;
			}
			DateTime endDate = item2.AddDays(4.0);
			if (endDate <= ServerTime.NowMsk)
			{
				endDate = ServerTime.NowMsk.AddDays(1.0);
			}
			int buyerUuid = item.BuyerUuid;
			string propertyData = item.LotData;
			string deliveryKey = (string.IsNullOrEmpty(item.PurchaseKey) ? $"orphan-restore:{autoId}:{item.Id}" : item.PurchaseKey);
			await Manager.GetOrCreateUserProfileAsync(buyerUuid).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Manager.OnPropertyOwnerChanged(LotType.Vehicle, propertyData, buyerUuid, removeAuctionAndMarketLots: false);
				Manager.MutateProfileWarm(buyerUuid, (UserProfile profile) =>
				{
					if (!profile.Storage.Any((StorageItem x) => x.Type == LotType.Vehicle && x.Data == propertyData) && !profile.Storage.Any((StorageItem x) => !string.IsNullOrEmpty(x.DeliveryKey) && x.DeliveryKey == deliveryKey))
					{
						profile.AddItem(new StorageItem
						{
							Type = LotType.Vehicle,
							Data = propertyData,
							EndDate = endDate,
							DeliveryKey = deliveryKey
						}, updateUi: false, persist: false);
					}
				}, $"RestoreOrphanVehicle autoId={autoId}");
			}, "RestoreOrphanVehicleStorageAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarketStorageItems.cs", 439).ConfigureAwait(continueOnCapturedContext: false);
			if (Manager.TryGetPropertyStorageHolder(LotType.Vehicle, propertyData, out var uuid2) && uuid2 == buyerUuid)
			{
				uuid = restored++;
			}
		}
		return restored;
	}

	public static async Task<int> ReclaimOrphanZeroOwnerVehiclesAsync(int limit = 8000)
	{
		if (limit <= 0)
		{
			return 0;
		}
		List<int> autoIds = new List<int>();
		using (MySqlCommand command = new MySqlCommand("SELECT v.`auto_id` FROM `vehicles` v WHERE v.`owner_uuid`=0 AND NOT EXISTS (SELECT 1 FROM `e-dev_marketplace-items` l WHERE l.`type`=@type AND l.`data`=CAST(v.`auto_id` AS CHAR)) AND NOT EXISTS (SELECT 1 FROM `e-dev_marketplace-auction` a WHERE a.`type`=@type AND a.`data`=CAST(v.`auto_id` AS CHAR) AND a.`settlement_status` IN ('active','settling')) ORDER BY v.`auto_id` LIMIT @limit"))
		{
			command.Parameters.AddWithValue("@type", 1);
			command.Parameters.AddWithValue("@limit", Math.Min(limit, 8000));
			using DataTable dataTable = await MySQL.ReadAsync(command).ConfigureAwait(continueOnCapturedContext: false);
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				autoIds.Add(Convert.ToInt32(item[0]));
			}
		}
		if (autoIds.Count == 0)
		{
			return 0;
		}
		Dictionary<int, int> sellers = await FindLastVehicleCreateSellersAsync(autoIds).ConfigureAwait(continueOnCapturedContext: false);
		int reclaimed = 0;
		foreach (int item2 in autoIds)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			if (item2 > 0)
			{
				string text = item2.ToString();
				if (!Manager.HasLiveMarketPropertyInMemory(LotType.Vehicle, text) && !AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, text) && !Manager.TryGetPropertyStorageHolder(LotType.Vehicle, text, out var uuid) && (!VehicleManager.TryGetVehicleOwnerUuidBySqlId(item2, out var ownerUuid) || ownerUuid <= 0) && sellers.TryGetValue(item2, out var value) && value > 0 && await Manager.ReturnVehicleOwnershipAsync(value, item2, text, "orphan_reclaim").ConfigureAwait(continueOnCapturedContext: false))
				{
					uuid = reclaimed++;
				}
			}
		}
		return reclaimed;
	}

	private static async Task<Dictionary<int, int>> FindLastVehicleCreateSellersAsync(List<int> autoIds)
	{
		Dictionary<int, int> sellers = new Dictionary<int, int>();
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		Dictionary<int, int> result2;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase + "logs")))
		{
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			for (int offset = 0; offset < autoIds.Count; offset += 256)
			{
				int[] array = autoIds.Skip(offset).Take(256).ToArray();
				string[] array2 = (from index in Enumerable.Range(0, array.Length)
					select "@v" + index).ToArray();
				await using MySqlCommand command = new MySqlCommand("SELECT `data`,`player_uuid` FROM `marketplace_logs` WHERE `action`='CREATE' AND `lot_type`='Vehicle' AND `data` IN (" + string.Join(",", array2) + ") ORDER BY `created_at` DESC,`id` DESC", connection);
				for (int num = 0; num < array.Length; num++)
				{
					command.Parameters.AddWithValue(array2[num], array[num].ToString(CultureInfo.InvariantCulture));
				}
				await using MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (int.TryParse(reader.GetString(0), out var result) && !sellers.ContainsKey(result))
					{
						sellers.Add(result, reader.GetInt32(1));
					}
				}
			}
			result2 = sellers;
		}
		return result2;
	}
}
