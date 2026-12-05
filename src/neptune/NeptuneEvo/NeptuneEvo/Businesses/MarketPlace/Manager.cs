using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Auction.DTOs;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Configs;
using NeptuneEvo.Businesses.MarketPlace.DTOs;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace;

public class Manager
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

	private const int PropertyStorageReconcileDelayMs = 25000;

	private const int PropertyStorageReconcilePeriodSec = 300;

	private const int OpenAppCooldownMs = 1500;

	private const int PageThrottleMs = 1000;

	public const int ListPageSize = 120;

	private const int SelectThrottleMs = 350;

	public static readonly DateTime StorageExpiryFarFuture = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

	private const int DueStorageReaperBatch = 64;

	private static int _dueStorageReaperRunning;

	private const int SubscribeSlowLogMs = 500;

	private static int _propertyReconcileElapsedSec;

	private static int _propertyReconcileBusy;

	private static int _propertyReconcilePending;

	private static int _onEverySecondBusy;

	private const int PropertyReconcileApplyBatchSize = 8;

	private const int MarketExpireBatchSize = 20;

	private const int RestoreRetryBackoffMinutes = 15;

	private static List<(int Uuid, List<StorageItem> Conflicts)>? _propertyReconcilePendingApply;

	private static int _propertyReconcileApplyCursor;

	private static readonly nLog Log = new nLog("MarketPlace.Manager");

	public static MarketPlaceConfig Config = new MarketPlaceConfig();

	private static ConcurrentDictionary<int, AppSession> _subscribers = new ConcurrentDictionary<int, AppSession>();

	public static ConcurrentDictionary<int, MarketItem> MarketItems = new ConcurrentDictionary<int, MarketItem>();

	public static ConcurrentDictionary<int, UserProfile> UserProfiles = new ConcurrentDictionary<int, UserProfile>();

	public static ConcurrentDictionary<int, DateTime> ReportCooldowns = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<string, MarketItem[]> InventoryListingIndex = new ConcurrentDictionary<string, MarketItem[]>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, int> LiveMarketPropertyIndex = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<(LotType Type, string Data), int> PropertyStorageIndex = new ConcurrentDictionary<(LotType, string), int>();

	private static readonly ConcurrentDictionary<int, byte> DirtyLotIds = new ConcurrentDictionary<int, byte>();

	private static readonly SemaphoreSlim LotSaveGate = new SemaphoreSlim(1, 1);

	private static readonly object ExpireIndexLock = new object();

	private static readonly SortedSet<(long EndTicks, int Id)> ExpireIndex = new SortedSet<(long, int)>(ExpireIndexComparer.Instance);

	private static readonly ConcurrentDictionary<int, long> ExpireIndexTicksByLot = new ConcurrentDictionary<int, long>();

	private const int LotLockStripeCount = 256;

	private static readonly object[] _lotLockStripes = CreateLockStripes(256);

	private static readonly object[] _auctionLotLockStripes = CreateLockStripes(256);

	private static readonly object[] _propertyOpLockStripes = CreateLockStripes(256);

	private static readonly ConcurrentDictionary<int, byte> _reconcilingUuids = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> _reconcileRequested = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> RestoreWarmGuards = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, DateTime> _lastOpenAppAtUtc = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, int> _openGeneration = new ConcurrentDictionary<int, int>();

	private static int _lastId;

	private static int _initializeBootDone;

	private static int _propertyReconcileScanCursor;

	private const int PropertyReconcileScanBudget = 48;

	private const int MaxDbCommentLength = 200;

	public static void BootBlocking()
	{
		if (Interlocked.Exchange(ref _initializeBootDone, 1) != 0)
		{
			return;
		}
		try
		{
			Initialize();
		}
		catch (Exception arg)
		{
			Interlocked.Exchange(ref _initializeBootDone, 0);
			Console.WriteLine($"[MarketPlace] BootBlocking Exception: {arg}");
			throw;
		}
	}

	private static object[] CreateLockStripes(int count)
	{
		object[] array = new object[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = new object();
		}
		return array;
	}

	private static object GetStripeLock(object[] stripes, int lotId)
	{
		int num = lotId % stripes.Length;
		if (num < 0)
		{
			num += stripes.Length;
		}
		return stripes[num];
	}

	private static string LiveMarketPropertyKey(LotType type, string data)
	{
		int num = (int)type;
		return num + ":" + data;
	}

	public static void MarkLotDirty(MarketItem? marketItem)
	{
		if (marketItem != null && marketItem.Id > 0)
		{
			marketItem.IsSave = true;
			DirtyLotIds[marketItem.Id] = 1;
			NoteLotSchedule(marketItem);
		}
	}

	public static void NoteLotSchedule(MarketItem? marketItem)
	{
		if (marketItem == null || marketItem.Id <= 0)
		{
			return;
		}
		long ticks = marketItem.EndDate.Ticks;
		lock (ExpireIndexLock)
		{
			if (ExpireIndexTicksByLot.TryGetValue(marketItem.Id, out var value))
			{
				ExpireIndex.Remove((value, marketItem.Id));
			}
			ExpireIndex.Add((ticks, marketItem.Id));
			ExpireIndexTicksByLot[marketItem.Id] = ticks;
		}
	}

	public static void ClearLotSchedule(int lotId)
	{
		if (lotId <= 0)
		{
			return;
		}
		lock (ExpireIndexLock)
		{
			if (!ExpireIndexTicksByLot.TryRemove(lotId, out var value))
			{
				return;
			}
			ExpireIndex.Remove((value, lotId));
		}
		DirtyLotIds.TryRemove(lotId, out var _);
	}

	public static bool TryGetLotByTypeData(LotType type, string? data, out MarketItem? lot)
	{
		lot = null;
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		if (!LiveMarketPropertyIndex.TryGetValue(LiveMarketPropertyKey(type, data), out var value))
		{
			return false;
		}
		if (!MarketItems.TryGetValue(value, out lot) || lot == null)
		{
			return false;
		}
		if (lot.Type != type || !string.Equals(lot.Data, data, StringComparison.Ordinal))
		{
			return false;
		}
		return true;
	}

	public static bool TryInventoryListingKey(LotType type, string? data, out string key)
	{
		key = string.Empty;
		if (type != LotType.Item && type != LotType.Clothes)
		{
			return false;
		}
		string[] array = data?.Split("@@");
		if (array == null || array.Length < 3 || !int.TryParse(array[0], out var result))
		{
			return false;
		}
		key = ((type == LotType.Clothes) ? $"clothes:{result}^{array[2]}" : $"item:{result}");
		return true;
	}

	public static string BuildInventoryListingRequestKey(bool isClothes, int itemId, string? clothesVariant)
	{
		if (!isClothes)
		{
			return $"item:{itemId}";
		}
		return string.Format("clothes:{0}^{1}", itemId, clothesVariant ?? "");
	}

	public static MarketItem[] GetInventoryListingSnapshot(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return Array.Empty<MarketItem>();
		}
		if (!InventoryListingIndex.TryGetValue(key, out MarketItem[] value) || value == null)
		{
			return Array.Empty<MarketItem>();
		}
		return value;
	}

	public static void NoteInventoryListing(MarketItem? marketItem)
	{
		if (marketItem == null || marketItem.Id <= 0 || !TryInventoryListingKey(marketItem.Type, marketItem.Data, out string key))
		{
			return;
		}
		InventoryListingIndex.AddOrUpdate(key, (string _) => new MarketItem[1] { marketItem }, (string _, MarketItem[] old) =>
		{
			for (int i = 0; i < old.Length; i++)
			{
				if (old[i] != null && old[i].Id == marketItem.Id)
				{
					if (old[i] == marketItem)
					{
						return old;
					}
					MarketItem[] array = new MarketItem[old.Length];
					Array.Copy(old, array, old.Length);
					array[i] = marketItem;
					return array;
				}
			}
			MarketItem[] array2 = new MarketItem[old.Length + 1];
			Array.Copy(old, array2, old.Length);
			array2[old.Length] = marketItem;
			return array2;
		});
	}

	public static void ClearInventoryListing(MarketItem? marketItem)
	{
		if (marketItem != null && marketItem.Id > 0 && TryInventoryListingKey(marketItem.Type, marketItem.Data, out string key))
		{
			ClearInventoryListingById(key, marketItem.Id);
		}
	}

	public static void RetargetInventoryListing(MarketItem? marketItem, string? previousData)
	{
		if (marketItem != null && marketItem.Id > 0)
		{
			if (!string.Equals(previousData, marketItem.Data, StringComparison.Ordinal) && TryInventoryListingKey(marketItem.Type, previousData, out string key))
			{
				ClearInventoryListingById(key, marketItem.Id);
			}
			NoteInventoryListing(marketItem);
		}
	}

	private static void ClearInventoryListingById(string key, int lotId)
	{
		InventoryListingIndex.AddOrUpdate(key, (string _) => Array.Empty<MarketItem>(), (string _, MarketItem[] old) =>
		{
			int num = 0;
			for (int i = 0; i < old.Length; i++)
			{
				if (old[i] != null && old[i].Id != lotId)
				{
					num++;
				}
			}
			if (num == old.Length)
			{
				return old;
			}
			if (num == 0)
			{
				return Array.Empty<MarketItem>();
			}
			MarketItem[] array = new MarketItem[num];
			int num2 = 0;
			for (int j = 0; j < old.Length; j++)
			{
				if (old[j] != null && old[j].Id != lotId)
				{
					array[num2++] = old[j];
				}
			}
			return array;
		});
		if (InventoryListingIndex.TryGetValue(key, out MarketItem[] value) && (value == null || value.Length == 0))
		{
			InventoryListingIndex.TryRemove(key, out MarketItem[] _);
		}
	}

	public static void NoteLiveMarketProperty(LotType type, string? data, int lotId)
	{
		if (!string.IsNullOrEmpty(data) && lotId > 0)
		{
			LiveMarketPropertyIndex[LiveMarketPropertyKey(type, data)] = lotId;
			if (MarketItems.TryGetValue(lotId, out MarketItem value) && value != null)
			{
				NoteLotSchedule(value);
			}
		}
	}

	public static void ClearLiveMarketProperty(LotType type, string? data, int lotId)
	{
		if (!string.IsNullOrEmpty(data) && lotId > 0)
		{
			string key = LiveMarketPropertyKey(type, data);
			((ICollection<KeyValuePair<string, int>>)LiveMarketPropertyIndex).Remove(new KeyValuePair<string, int>(key, lotId));
		}
	}

	public static void RetargetLiveMarketProperty(LotType type, string? oldData, string? newData, int lotId)
	{
		if (lotId > 0 && !string.Equals(oldData, newData, StringComparison.Ordinal))
		{
			ClearLiveMarketProperty(type, oldData, lotId);
			NoteLiveMarketProperty(type, newData, lotId);
		}
	}

	public static bool HasLiveMarketPropertyInMemory(LotType type, string? data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		return LiveMarketPropertyIndex.ContainsKey(LiveMarketPropertyKey(type, data));
	}

	public static int GetOpenGeneration(int uuid)
	{
		if (uuid <= 0 || !_openGeneration.TryGetValue(uuid, out var value))
		{
			return 0;
		}
		return value;
	}

	public static bool IsOpenGenerationCurrent(int uuid, int openGen)
	{
		if (uuid <= 0 || openGen <= 0)
		{
			return true;
		}
		if (_openGeneration.TryGetValue(uuid, out var value))
		{
			return value == openGen;
		}
		return false;
	}

	public static void ClearUuidCaches(int uuid)
	{
		if (uuid > 0)
		{
			_subscribers.TryRemove(uuid, out AppSession _);
			ReportCooldowns.TryRemove(uuid, out var value2);
			_lastOpenAppAtUtc.TryRemove(uuid, out value2);
			_openGeneration.TryRemove(uuid, out var _);
			if (UserProfiles.TryGetValue(uuid, out UserProfile value4) && (value4 == null || value4.Storage == null || value4.Storage.Count == 0))
			{
				UserProfiles.TryRemove(uuid, out UserProfile _);
			}
		}
	}

	public static object GetLotLock(int lotId)
	{
		return GetStripeLock(_lotLockStripes, lotId);
	}

	public static object GetAuctionLotLock(int lotId)
	{
		return GetStripeLock(_auctionLotLockStripes, lotId);
	}

	public static object GetPropertyOpLock(LotType type, string? data)
	{
		int lotId = ((int)type * 397) ^ ((data != null) ? StringComparer.Ordinal.GetHashCode(data) : 0);
		return GetStripeLock(_propertyOpLockStripes, lotId);
	}

	public static bool IsEstateStorageType(LotType type)
	{
		if (type != LotType.House && type != LotType.Business && type != LotType.Vehicle)
		{
			return type == LotType.Atm;
		}
		return true;
	}

	public static void IndexPropertyStorage(LotType type, string? data, int uuid)
	{
		if (IsEstateStorageType(type) && !string.IsNullOrEmpty(data) && uuid > 0)
		{
			PropertyStorageIndex[(type, data)] = uuid;
		}
	}

	public static void UnindexPropertyStorage(LotType type, string? data, int uuid = 0)
	{
		if (IsEstateStorageType(type) && !string.IsNullOrEmpty(data) && PropertyStorageIndex.TryGetValue((type, data), out var value) && (uuid <= 0 || value == uuid))
		{
			PropertyStorageIndex.TryRemove((type, data), out var _);
		}
	}

	public static bool TryGetPropertyStorageHolder(LotType type, string? data, out int uuid)
	{
		uuid = 0;
		if (!string.IsNullOrEmpty(data))
		{
			return PropertyStorageIndex.TryGetValue((type, data), out uuid);
		}
		return false;
	}

	private static List<int> SnapshotPropertyStorageHolderUuids()
	{
		HashSet<int> hashSet = new HashSet<int>();
		List<int> list = new List<int>();
		foreach (int value in PropertyStorageIndex.Values)
		{
			if (value > 0 && hashSet.Add(value))
			{
				list.Add(value);
			}
		}
		return list;
	}

	public static void SyncProfilePropertyStorageIndex(UserProfile profile)
	{
		if (profile?.Storage == null)
		{
			return;
		}
		foreach (StorageItem item in profile.Storage)
		{
			if (IsEstateStorageType(item.Type))
			{
				IndexPropertyStorage(item.Type, item.Data, profile.UUID);
			}
		}
	}

	public static void ClearPropertyStorageIndexForUuid(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		KeyValuePair<(LotType, string), int>[] array = PropertyStorageIndex.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<(LotType, string), int> keyValuePair = array[i];
			if (keyValuePair.Value == uuid)
			{
				PropertyStorageIndex.TryRemove(keyValuePair.Key, out var _);
			}
		}
	}

	public static void RebuildPropertyStorageIndex()
	{
		PropertyStorageIndex.Clear();
		try
		{
			DataTable dataTable = MySQL.QueryRead("SELECT `uuid`, `storage` FROM `e-dev_marketplace-profiles`");
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
				{
					int uuid = Convert.ToInt32(item["uuid"]);
					foreach (StorageItem item2 in DeserializeProfileStorage(item["storage"]?.ToString() ?? "[]"))
					{
						if (IsEstateStorageType(item2.Type))
						{
							IndexPropertyStorage(item2.Type, item2.Data, uuid);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[MarketPlace] RebuildPropertyStorageIndex: " + ex.Message);
		}
		foreach (UserProfile item3 in UserProfiles.Values.ToList())
		{
			SyncProfilePropertyStorageIndex(item3);
		}
	}

	public static bool IsPropertyHeldInAnotherPlayersStorage(LotType type, string? data, int excludeUuid)
	{
		if (TryGetPropertyStorageHolder(type, data, out var uuid) && uuid != excludeUuid)
		{
			return true;
		}
		return false;
	}

	public static async Task PurgeProfileCompletelyAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		MarketProfilePersistenceQueue.BeginPurge(uuid);
		try
		{
			await MarketProfilePersistenceQueue.RequirePersistAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			await MarketProfilePersistenceQueue.RunExclusiveAsync(uuid, async () =>
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					using (PlayerSyncLocks.AcquireCharacterLock(uuid))
					{
						ClearPropertyStorageIndexForUuid(uuid);
						UserProfiles.TryRemove(uuid, out UserProfile _);
					}
				}, "PurgeProfileCompletelyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 494).ConfigureAwait(continueOnCapturedContext: false);
				using MySqlCommand cmd = new MySqlCommand
				{
					CommandText = "DELETE FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid"
				};
				cmd.Parameters.AddWithValue("@uuid", uuid);
				await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				using MySqlCommand check = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1");
				check.Parameters.AddWithValue("@uuid", uuid);
				using DataTable dataTable = await MySQL.QueryReadAsync(check).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable != null && dataTable.Rows.Count > 0)
				{
					throw new InvalidOperationException($"marketplace profile purge incomplete uuid={uuid}");
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			await MarketProfilePersistenceQueue.RequirePersistAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			MarketProfilePersistenceQueue.EndPurge(uuid);
		}
	}

	private static int PurgeProfileEntries(UserProfile p, LotType type, string? data)
	{
		List<StorageItem> list = p.Storage?.Where((StorageItem s) => s.Type == type && s.Data == data).ToList();
		if (list == null || list.Count == 0)
		{
			UnindexPropertyStorage(type, data, p.UUID);
			return 0;
		}
		foreach (StorageItem item in list)
		{
			p.RemoveItem(item, updateStorage: false, persist: false);
		}
		return list.Count;
	}

	public static int PurgeStaleStorageEntries(LotType type, string? data, int? exceptUuid)
	{
		if (string.IsNullOrEmpty(data))
		{
			return 0;
		}
		int num = 0;
		HashSet<int> hashSet = new HashSet<int>();
		if (TryGetPropertyStorageHolder(type, data, out var uuid))
		{
			hashSet.Add(uuid);
		}
		bool flag = false;
		foreach (int uuid2 in hashSet)
		{
			if (exceptUuid.HasValue && uuid2 == exceptUuid.Value)
			{
				continue;
			}
			if (!IsUserProfileCached(uuid2))
			{
				flag = true;
				LotType purgeType = type;
				string purgeData = data;
				MutateProfileWarm(uuid2, (UserProfile p) =>
				{
					PurgeProfileEntries(p, purgeType, purgeData);
					ExtPlayer online = Main.GetPlayerByUUID(uuid2);
					if (online != null)
					{
						Trigger.SetMainTask(() =>
						{
							if (Main.SafeEntityExists(online))
							{
								UpdateStorage(online);
							}
						}, "PurgeStaleStorageEntries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 566);
					}
				}, "PurgeStaleStorageEntries", deleteWhenEmpty: true);
				continue;
			}
			int num2 = 0;
			using (PlayerSyncLocks.AcquireCharacterLock(uuid2))
			{
				if (!TryGetUserProfile(uuid2, out UserProfile profile) || profile == null)
				{
					continue;
				}
				num2 = PurgeProfileEntries(profile, type, data);
				if (num2 > 0)
				{
					EnqueuePersist(profile, deleteWhenEmpty: true);
				}
				goto IL_0144;
			}
			IL_0144:
			num += num2;
			ExtPlayer pl = Main.GetPlayerByUUID(uuid2);
			if (!(pl != null))
			{
				continue;
			}
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(pl))
				{
					UpdateStorage(pl);
				}
			}, "PurgeStaleStorageEntries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 590);
		}
		if (!flag)
		{
			UnindexPropertyStorage(type, data);
		}
		if (exceptUuid.HasValue && TryGetUserProfile(exceptUuid.Value, out UserProfile profile2) && profile2?.Storage != null && profile2.Storage.Any((StorageItem s) => s.Type == type && s.Data == data))
		{
			IndexPropertyStorage(type, data, exceptUuid.Value);
		}
		if (num > 0)
		{
			Console.WriteLine($"[MarketPlace] PurgeStaleStorageEntries type={type} data={data} except={exceptUuid} removed={num}");
		}
		return num;
	}

	public static void OnPropertyOwnerChanged(LotType type, string? data, int? exceptUuid, bool removeAuctionAndMarketLots)
	{
		if (string.IsNullOrEmpty(data))
		{
			return;
		}
		PurgeStaleStorageEntries(type, data, exceptUuid);
		if (removeAuctionAndMarketLots)
		{
			AuctionManager.CancelAuctionsForProperty(type, data);
			if (TryGetLotByTypeData(type, data, out MarketItem lot) && lot != null)
			{
				DeleteMarketLot(lot, LotDeleteMode.RemoveOnly);
			}
		}
	}

	public static void OnHouseOwnerChanged(House house)
	{
		if (house != null)
		{
			OnPropertyOwnerChanged(LotType.House, house.ID.ToString(), null, removeAuctionAndMarketLots: true);
		}
	}

	public static void OnBusinessOwnerChanged(NeptuneEvo.Core.Business business)
	{
		if (business != null)
		{
			OnPropertyOwnerChanged(LotType.Business, business.ID.ToString(), null, removeAuctionAndMarketLots: true);
		}
	}

	public static void OnAtmOwnerChanged(AtmData atm)
	{
		if (atm != null)
		{
			OnPropertyOwnerChanged(LotType.Atm, atm.Id.ToString(), null, removeAuctionAndMarketLots: true);
		}
	}

	public static void OnVehicleOwnerChanged(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData != null)
		{
			OnPropertyOwnerChanged(LotType.Vehicle, vehicleData.SqlId.ToString(), null, removeAuctionAndMarketLots: true);
		}
	}

	public static void Initialize()
	{
		MemoryProbe.Checkpoint("MarketPlace.Initialize.begin");
		DataTable dataTable = MySQL.QueryRead("SELECT * FROM `e-dev_marketplace-items`");
		List<MarketItem> list = new List<MarketItem>();
		if (dataTable != null && dataTable.Rows.Count != 0)
		{
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				MarketItem marketItem = new MarketItem
				{
					Id = Convert.ToInt32(item["id"]),
					Owner = Convert.ToInt32(item["owner"]),
					Type = (LotType)Convert.ToInt32(item["type"]),
					Data = item["data"]?.ToString(),
					Cost = Convert.ToInt64(item["cost"]),
					CreateDate = (DateTime)item["createDate"],
					EndDate = (DateTime)item["endDate"],
					RowVersion = (item.Table.Columns.Contains("row_version") ? Convert.ToInt32(item["row_version"]) : 0),
					ActivePurchaseId = ((item.Table.Columns.Contains("active_purchase_id") && item["active_purchase_id"] != DBNull.Value) ? new ulong?(Convert.ToUInt64(item["active_purchase_id"])) : ((ulong?)null)),
					Views = (JsonConvert.DeserializeObject<List<int>>(item["views"]?.ToString() ?? "[]") ?? new List<int>()),
					Favourites = (JsonConvert.DeserializeObject<List<int>>(item["favourites"]?.ToString() ?? "[]") ?? new List<int>()),
					Comment = ((!item.Table.Columns.Contains("comment")) ? "" : (item["comment"]?.ToString() ?? "")),
					Photos = (JsonConvert.DeserializeObject<List<string>>(item["photos"]?.ToString() ?? "[]") ?? new List<string>())
				};
				if (marketItem.EndDate < DateTime.Now || InventoryItemRetirement.IsRemovedLotData((int)marketItem.Type, marketItem.Data))
				{
					list.Add(marketItem);
				}
				else if (MarketItems.TryAdd(marketItem.Id, marketItem))
				{
					NoteLiveMarketProperty(marketItem.Type, marketItem.Data, marketItem.Id);
					NoteInventoryListing(marketItem);
				}
				if (_lastId < marketItem.Id)
				{
					_lastId = marketItem.Id;
				}
			}
		}
		Console.WriteLine($"Loaded {MarketItems.Count} lots in marketPlace [MarketPlace]");
		try
		{
			int num = VehicleManager.RepairOwnerIndexConsistency();
			if (num > 0)
			{
				Console.WriteLine($"[MarketPlace] Vehicles owner index repaired entries={num}");
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] Vehicles owner index repair failed: {arg}");
		}
		try
		{
			MarketProfilePersistenceQueue.Start();
			StartDueStorageReaper();
			Timers.Start("marketDueStorageReaper", 30000, StartDueStorageReaper);
		}
		catch (Exception ex)
		{
			Console.WriteLine("[MarketPlace] due storage reaper start: " + ex.Message);
		}
		try
		{
			RebuildPropertyStorageIndex();
			Console.WriteLine($"[MarketPlace] PropertyStorageIndex size={PropertyStorageIndex.Count}");
		}
		catch (Exception ex2)
		{
			Console.WriteLine("[MarketPlace] RebuildPropertyStorageIndex failed: " + ex2.Message);
		}
		try
		{
			MySQL.Query("DELETE FROM `e-dev_marketplace-profiles` WHERE `storage` IS NULL OR `storage` = '' OR `storage` = '[]'");
		}
		catch (Exception ex3)
		{
			Console.WriteLine("[MarketPlace] profile empty cleanup: " + ex3.Message);
		}
		if (list.Count > 0)
		{
			foreach (MarketItem item2 in list)
			{
				if (MarketItems.TryAdd(item2.Id, item2))
				{
					NoteLiveMarketProperty(item2.Type, item2.Data, item2.Id);
					NoteInventoryListing(item2);
				}
				if (InventoryItemRetirement.IsRemovedLotData((int)item2.Type, item2.Data))
				{
					DeleteMarketLot(item2, LotDeleteMode.RemoveOnly);
				}
				else
				{
					item2.Delete();
				}
			}
			Console.WriteLine($"Processed {list.Count} expired or retired marketplace lots [MarketPlace]");
		}
		AuctionManager.OnStart();
		MarketplacePurchaseStore.StartRecovery();
		MarketplaceListingStore.Start();
		WorldBootGate.RunWhenReady(() =>
		{
			if (WorldBootGate.IsBlockingBoot)
			{
				applyWorld();
			}
			else
			{
				Trigger.QueueMainTask(applyWorld, "Initialize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 818);
			}
		});
		static void applyWorld()
		{
			try
			{
				InteriorPositionConfig[] interiorPositions = Config.InteriorPositions;
				for (int i = 0; i < interiorPositions.Length; i++)
				{
					interiorPositions[i].GTAElements();
				}
				AuctionPositionConfig[] auctionPositions = Config.AuctionPositions;
				for (int i = 0; i < auctionPositions.Length; i++)
				{
					auctionPositions[i].GTAElements();
				}
				foreach (var (storagePlaceConfig, i2) in Config.StoragePostions.Select((StoragePlaceConfig x, int num2) => (x: x, num2 + 1)))
				{
					storagePlaceConfig.GTAElements(i2);
				}
				Timers.Start(1000, () =>
				{
					OnEverySecond();
				}, isnapitask: true, "Initialize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 778);
				if (WorldBootGate.IsBlockingBoot)
				{
					try
					{
						ReconcileAllProfilesPropertyStorage();
					}
					catch (Exception arg2)
					{
						Console.WriteLine($"[MarketPlace] ReconcileAllProfilesPropertyStorage: {arg2}");
					}
					ScheduleOrphanVehicleBootRestore();
					MemoryProbe.Checkpoint("MarketPlace.Initialize.end");
				}
				else
				{
					Timers.StartOnce(25000, () =>
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								ReconcileAllProfilesPropertyStorage();
							}
							catch (Exception arg4)
							{
								Console.WriteLine($"[MarketPlace] ReconcileAllProfilesPropertyStorage: {arg4}");
							}
							ScheduleOrphanVehicleBootRestore();
						}, "Initialize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 795);
					}, isnapitask: true, "Initialize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 795);
					MemoryProbe.Checkpoint("MarketPlace.Initialize.end");
				}
			}
			catch (Exception arg3)
			{
				Console.WriteLine($"[MarketPlace] Initialize world Exception: {arg3}");
			}
		}
	}

	private static void ScheduleOrphanVehicleBootRestore()
	{
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				int num = await MarketStorageItems.RestoreOrphanVehicleStorageAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (num > 0)
				{
					Console.WriteLine($"[MarketPlace] Restored {num} orphan vehicle warehouse slots");
				}
				int num2 = await MarketStorageItems.ReclaimOrphanZeroOwnerVehiclesAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (num2 > 0)
				{
					Console.WriteLine($"[MarketPlace] Reclaimed {num2} orphan zero-owner vehicles");
				}
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				Log.Write("Orphan vehicle recovery cancelled", nLog.Type.Warn);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] RestoreOrphanVehicleStorage: {arg}");
			}
		}, "marketplace_orphan_vehicle_boot", default, 300000, TaskQueueWorkPolicy.SingleFlightJoin, "ScheduleOrphanVehicleBootRestore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 824) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Manager admit rejected");
		}
	}

	public static void OnEverySecond()
	{
		if (Interlocked.CompareExchange(ref _onEverySecondBusy, 1, 0) != 0)
		{
			return;
		}
		try
		{
			_propertyReconcileElapsedSec++;
			if (_propertyReconcileElapsedSec >= 300)
			{
				_propertyReconcileElapsedSec = 0;
				RequestPropertyStorageReconcile();
			}
			int num = 20;
			long ticks = DateTime.Now.Ticks;
			List<int> list = null;
			lock (ExpireIndexLock)
			{
				while (num > 0 && ExpireIndex.Count > 0)
				{
					(long, int) min = ExpireIndex.Min;
					if (min.Item1 <= ticks)
					{
						ExpireIndex.Remove(min);
						ExpireIndexTicksByLot.TryRemove(min.Item2, out var _);
						(list ?? (list = new List<int>(20))).Add(min.Item2);
						num--;
						continue;
					}
					break;
				}
			}
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					int key = list[i];
					if (MarketItems.TryGetValue(key, out MarketItem value2) && value2 != null)
					{
						if (value2.EndDate > DateTime.Now)
						{
							NoteLotSchedule(value2);
						}
						else if (!value2.Delete())
						{
							NoteLotSchedule(value2);
						}
					}
				}
			}
			AuctionManager.OnEverySecond();
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] OnEverySecond: {arg}");
		}
		finally
		{
			Interlocked.Exchange(ref _onEverySecondBusy, 0);
		}
	}

	private static void RequestPropertyStorageReconcile()
	{
		if (Interlocked.CompareExchange(ref _propertyReconcileBusy, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _propertyReconcilePending, 1);
			return;
		}
		Trigger.SetTask(() =>
		{
			try
			{
				List<(int Uuid, List<StorageItem> Conflicts)> diffs = BuildPropertyStorageReconcileDiff();
				if (diffs.Count == 0)
				{
					Interlocked.Exchange(ref _propertyReconcileBusy, 0);
					if (Interlocked.Exchange(ref _propertyReconcilePending, 0) == 1)
					{
						RequestPropertyStorageReconcile();
					}
				}
				else
				{
					Trigger.SetMainTask(() =>
					{
						_propertyReconcilePendingApply = diffs;
						_propertyReconcileApplyCursor = 0;
						DrainPropertyStorageReconcileApply();
					}, "RequestPropertyStorageReconcile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 931);
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] Periodic ReconcileAllProfilesPropertyStorage: {arg}");
				Interlocked.Exchange(ref _propertyReconcileBusy, 0);
			}
		}, "RequestPropertyStorageReconcile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 918);
	}

	private static List<(int Uuid, List<StorageItem> Conflicts)> BuildPropertyStorageReconcileDiff()
	{
		List<(int, List<StorageItem>)> list = new List<(int, List<StorageItem>)>();
		if (BusinessManager.BizList.Count == 0 && HouseManager.Houses.Count == 0 && VehicleManager.VehicleNumbers.Count == 0)
		{
			return list;
		}
		List<int> list2 = SnapshotPropertyStorageHolderUuids();
		if (list2.Count == 0)
		{
			return list;
		}
		if (_propertyReconcileScanCursor >= list2.Count)
		{
			_propertyReconcileScanCursor = 0;
		}
		int num = 0;
		int propertyReconcileScanCursor = _propertyReconcileScanCursor;
		for (int i = 0; i < list2.Count; i++)
		{
			if (num >= 48)
			{
				break;
			}
			int num2 = (propertyReconcileScanCursor + i) % list2.Count;
			int uuid = list2[num2];
			num++;
			_propertyReconcileScanCursor = (num2 + 1) % list2.Count;
			if (!TryGetUserProfile(uuid, out UserProfile profile) || profile == null || !IsLiveProfile(profile))
			{
				continue;
			}
			long generation = profile.Generation;
			if (MarketProfilePersistenceQueue.GetGeneration(profile.UUID) == generation)
			{
				List<StorageItem> list3 = CollectConflictingPropertyStorageItems(profile);
				if (list3.Count != 0 && IsLiveProfile(profile) && profile.Generation == generation)
				{
					list.Add((profile.UUID, list3));
				}
			}
		}
		return list;
	}

	private static void DrainPropertyStorageReconcileApply()
	{
		bool flag = false;
		try
		{
			List<(int, List<StorageItem>)> propertyReconcilePendingApply = _propertyReconcilePendingApply;
			if (propertyReconcilePendingApply == null)
			{
				return;
			}
			int num = 0;
			int num2 = 0;
			int num3 = Math.Min(_propertyReconcileApplyCursor + 8, propertyReconcilePendingApply.Count);
			while (_propertyReconcileApplyCursor < num3)
			{
				var (uuid, list) = propertyReconcilePendingApply[_propertyReconcileApplyCursor];
				if (TryGetUserProfile(uuid, out UserProfile profile) && profile != null && IsLiveProfile(profile))
				{
					long generation = profile.Generation;
					foreach (StorageItem item in list)
					{
						profile.RemoveItem(item, updateStorage: false, persist: false);
					}
					if (IsLiveProfile(profile) && profile.Generation == generation)
					{
						num2 += list.Count;
						num++;
						EnqueuePersist(profile, deleteWhenEmpty: true);
						MarketStorageSlots.TrimMarketStorageOverflow(profile.UUID, refreshUi: false);
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(profile.UUID);
						if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
						{
							UpdateStorage(playerByUUID);
						}
					}
				}
				_propertyReconcileApplyCursor++;
			}
			if (num > 0)
			{
				Console.WriteLine($"[MarketPlace] Storage reconcile apply: {num} profiles, {num2} stale slots");
			}
			if (_propertyReconcileApplyCursor < propertyReconcilePendingApply.Count)
			{
				flag = true;
				return;
			}
			_propertyReconcilePendingApply = null;
			_propertyReconcileApplyCursor = 0;
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] DrainPropertyStorageReconcileApply: {arg}");
			_propertyReconcilePendingApply = null;
			_propertyReconcileApplyCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				Trigger.SetMainTask(DrainPropertyStorageReconcileApply, "DrainPropertyStorageReconcileApply", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1050);
			}
			else
			{
				Interlocked.Exchange(ref _propertyReconcileBusy, 0);
				if (Interlocked.Exchange(ref _propertyReconcilePending, 0) == 1)
				{
					RequestPropertyStorageReconcile();
				}
			}
		}
	}

	public static DateTime? ComputeNextStorageExpiryAt(IList<StorageItem>? storage)
	{
		if (storage == null || storage.Count == 0)
		{
			return StorageExpiryFarFuture;
		}
		DateTime endDate = storage[0].EndDate;
		for (int i = 1; i < storage.Count; i++)
		{
			if (storage[i].EndDate < endDate)
			{
				endDate = storage[i].EndDate;
			}
		}
		return endDate;
	}

	public static void StartDueStorageReaper()
	{
		if (!WorldBootGate.ShouldPauseBackgroundWorkers && Interlocked.CompareExchange(ref _dueStorageReaperRunning, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await ReconcileDueMarketStorageAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] DueStorageReaper: {arg}");
			}
			finally
			{
				Interlocked.Exchange(ref _dueStorageReaperRunning, 0);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartDueStorageReaper", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1082) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Manager admit rejected");
		}
	}

	public static async Task<int> ReconcileDueMarketStorageAsync()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		using MySqlCommand cmd = new MySqlCommand("SELECT `uuid` FROM `e-dev_marketplace-profiles` WHERE `next_storage_expiry_at` IS NULL OR `next_storage_expiry_at` <= @now ORDER BY `next_storage_expiry_at` IS NULL ASC, `next_storage_expiry_at` ASC LIMIT @limit");
		cmd.Parameters.AddWithValue("@now", nowMsk);
		cmd.Parameters.AddWithValue("@limit", 64);
		DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return 0;
		}
		List<int> uuids = new List<int>(dataTable.Rows.Count);
		foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
		{
			int num = Convert.ToInt32(item["uuid"]);
			if (num > 0)
			{
				uuids.Add(num);
			}
		}
		if (uuids.Count == 0)
		{
			return 0;
		}
		await NeptuneEvo.Premium.Repository.WarmMaxSlotsCacheFromDb(uuids).ConfigureAwait(continueOnCapturedContext: false);
		int changed = 0;
		foreach (int uuid in uuids)
		{
			try
			{
				if (MarketProfilePersistenceQueue.IsPurging(uuid))
				{
					continue;
				}
				long generation = MarketProfilePersistenceQueue.GetGeneration(uuid);
				UserProfile profile = await TryLoadUserProfileFreshAsync(uuid, generation, createIfMissing: false, pullNewerStorage: true).ConfigureAwait(continueOnCapturedContext: false);
				if (profile != null)
				{
					MaxSlotsSnapshot limits = NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(uuid);
					await PurgeExpiredStorageItemsAsync(profile).ConfigureAwait(continueOnCapturedContext: false);
					if (await Trigger.RunOnMainThreadAsync(() =>
					{
						if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
						{
							return 0;
						}
						if (!UserProfiles.TryGetValue(uuid, out UserProfile value) || value == null)
						{
							return 0;
						}
						int num2 = ReconcileMarketStorage(uuid, limits, purgeExpired: false);
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
						if (playerByUUID != null && Main.SafeEntityExists(playerByUUID) && (num2 > 0 || profile.StorageVersion != value.StorageVersion) && _subscribers.ContainsKey(uuid))
						{
							UpdateStorage(playerByUUID, 0, reconcile: false);
						}
						return num2 + 1;
					}, "ReconcileDueMarketStorageAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1147).ConfigureAwait(continueOnCapturedContext: false) > 0)
					{
						changed++;
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] ReconcileDueMarketStorage uuid={uuid}: {ex.Message}");
			}
		}
		return changed;
	}

	public static int ReconcileAllMarketStorage()
	{
		DataTable dataTable = MySQL.QueryRead("SELECT `uuid` FROM `e-dev_marketplace-profiles`");
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return 0;
		}
		int num = 0;
		foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
		{
			try
			{
				int num2 = Convert.ToInt32(item["uuid"]);
				if (num2 <= 0 || !LoadUserProfileBlocking(num2, out UserProfile _))
				{
					continue;
				}
				int num3 = ReconcileMarketStorage(num2);
				if (num3 > 0)
				{
					num++;
				}
				ExtPlayer player = Main.GetPlayerByUUID(num2);
				if (!(player != null) || num3 <= 0 || !_subscribers.ContainsKey(num2))
				{
					continue;
				}
				Trigger.SetMainTask(() =>
				{
					if (Main.SafeEntityExists(player))
					{
						UpdateStorage(player, 0, reconcile: false);
					}
				}, "ReconcileAllMarketStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1205);
			}
			catch (Exception ex)
			{
				Console.WriteLine("[MarketPlace] ReconcileAllMarketStorage row: " + ex.Message);
			}
		}
		return num;
	}

	private static async Task<int> PurgeExpiredStorageItemsAsync(UserProfile profile, bool persist = true, bool refreshUi = false)
	{
		if (profile?.Storage == null || profile.Storage.Count == 0)
		{
			return 0;
		}
		DateTime now = ServerTime.NowMsk;
		List<StorageItem> expired = profile.Storage.Where((StorageItem s) => s.EndDate <= now).ToList();
		if (expired.Count == 0)
		{
			return 0;
		}
		string locationName = $"marketStorage_{profile.UUID}";
		try
		{
			NeptuneEvo.Chars.Repository.EnsureLoaded(locationName);
		}
		catch (Exception ex)
		{
			Console.WriteLine("[MarketPlace] EnsureLoaded " + locationName + ": " + ex.Message);
		}
		ExtPlayer player = Main.GetPlayerByUUID(profile.UUID);
		string playerName = (Main.TryGetPlayerName(profile.UUID, out string name) ? (name ?? "Unknown") : "Unknown");
		foreach (StorageItem storageItem in expired)
		{
			int? itemId = null;
			string itemDataStr = null;
			string deletionReason = "EXPIRED";
			if ((storageItem.Type == LotType.Item || storageItem.Type == LotType.Clothes) && int.TryParse(storageItem.Data, out var sqlId) && sqlId > 0)
			{
				InventoryItemData itemDataBySqlId = NeptuneEvo.Chars.Repository.GetItemDataBySqlId(locationName, "marketStorage", sqlId);
				if (itemDataBySqlId != null && itemDataBySqlId.ItemId != ItemId.Debug)
				{
					itemId = (int)itemDataBySqlId.ItemId;
					itemDataStr = itemDataBySqlId.Data;
				}
				if (!(await TryExpireMarketStorageItemAsync(profile.UUID, locationName, "marketStorage", sqlId, storageItem.EndDate, player).ConfigureAwait(continueOnCapturedContext: false)))
				{
					EconomyIntegrityDiagnostics.AlertOperational("market_expiry_item_op_failed", string.Format("uuid={0} sqlId={1} loc={2}/{3}", profile.UUID, sqlId, locationName, "marketStorage"));
					continue;
				}
			}
			else if (IsEstateStorageType(storageItem.Type))
			{
				EstateForfeitResult estateForfeitResult = await TryForfeitExpiredEstateAsync(storageItem, profile.UUID).ConfigureAwait(continueOnCapturedContext: false);
				string text;
				switch (estateForfeitResult)
				{
				case EstateForfeitResult.Failed:
					EconomyIntegrityDiagnostics.AlertOperational("market_expiry_estate_forfeit_failed", $"uuid={profile.UUID} type={storageItem.Type} data={storageItem.Data}");
					continue;
				case EstateForfeitResult.GhostOwnedDropped:
					text = "EXPIRED_GHOST_OWNED";
					break;
				case EstateForfeitResult.ReturnedToHolder:
					text = "EXPIRED_RETURNED";
					break;
				default:
					text = "EXPIRED_TO_GOV";
					break;
				}
				deletionReason = text;
				if (estateForfeitResult == EstateForfeitResult.SeizedToGov && player != null)
				{
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(player))
						{
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Срок хранения на складе маркетплейса истёк. Имущество конфисковано государством.", 5000);
						}
					}, "PurgeExpiredStorageItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1291);
				}
				else if (estateForfeitResult == EstateForfeitResult.ReturnedToHolder && player != null)
				{
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(player))
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Срок хранения на складе маркетплейса истёк. Транспорт возвращён вам.", 5000);
						}
					}, "PurgeExpiredStorageItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1301);
				}
				StorageItem estateLog = storageItem;
				string estateReason = deletionReason;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await MarketPlaceDeletedItemLog.LogAsync(profile.UUID, playerName, estateLog.Type.ToString(), null, estateLog.Data, estateLog.Id, estateReason, estateLog.EndDate);
				}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "PurgeExpiredStorageItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1312) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("estate deleted item log SetDefaultTask admit rejected");
				}
				profile.RemoveItem(storageItem, updateStorage: false, persist: false);
				continue;
			}
			StorageItem logItem = storageItem;
			string logReason = deletionReason;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await MarketPlaceDeletedItemLog.LogAsync(profile.UUID, playerName, logItem.Type.ToString(), itemId, itemDataStr, logItem.Id, logReason, logItem.EndDate);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "PurgeExpiredStorageItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1333) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("deleted item log SetDefaultTask admit rejected");
			}
			profile.RemoveItem(storageItem, updateStorage: false, persist: false);
		}
		if (persist)
		{
			EnqueuePersist(profile, deleteWhenEmpty: true);
		}
		if (refreshUi && player != null)
		{
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(player))
				{
					UpdateStorage(player);
				}
			}, "PurgeExpiredStorageItemsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1357);
		}
		return expired.Count;
	}

	private static async Task<bool> TryExpireMarketStorageItemAsync(int uuid, string locationName, string location, int sqlId, DateTime endDate, ExtPlayer? player)
	{
		if (uuid <= 0 || sqlId <= 0 || string.IsNullOrEmpty(locationName))
		{
			return false;
		}
		InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"market:storage_expire:{uuid}:{sqlId}:{endDate.Ticks}", "market_storage_expire", uuid, InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection c, MySqlTransaction tx) =>
		{
			ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(c, tx, locationName, location).ConfigureAwait(continueOnCapturedContext: false)).FirstOrDefault((ItemLedger.SlotSnap s) => s != null && s.AutoId == sqlId);
			return (slotSnap == null) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "{\"missing\":true}") : (Snaps: await ItemLedger.DeleteSlotAsync(c, tx, locationName, location, slotSnap.SlotId).ConfigureAwait(continueOnCapturedContext: false), ResultJson: null);
		}, JsonConvert.SerializeObject(new
		{
			uuid = uuid,
			sql_id = sqlId,
			end_date = endDate.ToString("O"),
			data_id = locationName,
			location = location
		})).ConfigureAwait(continueOnCapturedContext: false);
		if (!result.Ok)
		{
			return false;
		}
		if (result.Snaps != null && result.Snaps.Count > 0)
		{
			await ItemRamHydrator.HydrateCommittedAsync(locationName, location, result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			if (player != null)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Main.SafeEntityExists(player))
					{
						return;
					}
					foreach (ItemLedger.MutationSnap snap in result.Snaps)
					{
						if (snap != null && snap.Deleted)
						{
							NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, locationName, location, snap.SlotId, new InventoryItemData());
						}
					}
				}, "TryExpireMarketStorageItemAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1413).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		return true;
	}

	private static async Task<bool> TryExpireEstateListingsAsync(LotType type, string? data)
	{
		AuctionManager.CancelAuctionsForProperty(type, data);
		if (!TryGetLotByTypeData(type, data, out MarketItem lot) || lot == null)
		{
			return true;
		}
		MarketplaceListingStore.LotLifecycleResult result = await MarketplaceListingStore.TryCommitExpireLotAsync(lot.Id, lot.RowVersion).ConfigureAwait(continueOnCapturedContext: false);
		if (!result.Ok && result.Fail == MarketplaceListingStore.LotLifecycleFail.VersionConflict && result.CurrentRowVersion >= 0 && result.CurrentRowVersion != lot.RowVersion)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				lot.RowVersion = result.CurrentRowVersion;
			}, "TryExpireEstateListingsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1444).ConfigureAwait(continueOnCapturedContext: false);
			result = await MarketplaceListingStore.TryCommitExpireLotAsync(lot.Id, result.CurrentRowVersion).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (result.Ok)
		{
			return true;
		}
		if (result.Fail == MarketplaceListingStore.LotLifecycleFail.Busy)
		{
			return false;
		}
		EconomyIntegrityDiagnostics.AlertOperational("market_expiry_lot_expire_failed", $"type={type} data={data} lot={lot.Id} rv={lot.RowVersion} fail={result.Fail}");
		return false;
	}

	public static Task<bool> TryExpireEstateListingsForStorageTrimAsync(LotType type, string? data)
	{
		return TryExpireEstateListingsAsync(type, data);
	}

	private static async Task<EstateForfeitResult> TryForfeitExpiredEstateAsync(StorageItem storageItem, int holderUuid)
	{
		if (storageItem == null || !IsEstateStorageType(storageItem.Type))
		{
			return EstateForfeitResult.Failed;
		}
		try
		{
			if (storageItem.Type == LotType.Vehicle)
			{
				if (!int.TryParse(storageItem.Data, out var vehicleSqlId) || vehicleSqlId <= 0)
				{
					return EstateForfeitResult.Failed;
				}
				if (!(await TryExpireEstateListingsAsync(LotType.Vehicle, storageItem.Data).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return EstateForfeitResult.Failed;
				}
				if (!MarketplaceOwnership.TryReadLive(OwnershipAssetKind.vehicle, vehicleSqlId, out var ownerUuid))
				{
					return EstateForfeitResult.Failed;
				}
				if (ownerUuid > 0)
				{
					EconomyIntegrityDiagnostics.AlertOperational("market_forfeit_vehicle_ghost_owned", $"autoId={vehicleSqlId} owner={ownerUuid}");
					return EstateForfeitResult.GhostOwnedDropped;
				}
				bool flag = string.IsNullOrEmpty(storageItem.Data);
				if (!flag)
				{
					flag = await MarketplaceListingStore.HasActiveAuctionForPropertyAsync(LotType.Vehicle, storageItem.Data).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (flag)
				{
					return EstateForfeitResult.Failed;
				}
				if (holderUuid <= 0)
				{
					return EstateForfeitResult.Failed;
				}
				if (!(await ReturnVehicleOwnershipAsync(holderUuid, vehicleSqlId, storageItem.Data, "storage_expire").ConfigureAwait(continueOnCapturedContext: false)))
				{
					return EstateForfeitResult.Failed;
				}
				return EstateForfeitResult.ReturnedToHolder;
			}
			if (!MarketplaceOwnership.TryResolveKind(storageItem.Type, out var kind) || !int.TryParse(storageItem.Data, out var propertyId) || propertyId <= 0)
			{
				return EstateForfeitResult.Failed;
			}
			if (!(await TryExpireEstateListingsAsync(storageItem.Type, storageItem.Data).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return EstateForfeitResult.Failed;
			}
			if (!MarketplaceOwnership.TryReadLive(kind, propertyId, out var ownerUuid2))
			{
				return EstateForfeitResult.Failed;
			}
			if (ownerUuid2 <= 0)
			{
				if (kind == OwnershipAssetKind.business && BusinessManager.BizList.TryGetValue(propertyId, out NeptuneEvo.Core.Business value))
				{
					value.IsAuction = false;
				}
				if (kind == OwnershipAssetKind.atm)
				{
					AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)propertyId);
					if (byId != null)
					{
						byId.IsAuction = false;
					}
				}
				return EstateForfeitResult.GhostOwnedDropped;
			}
			if (!(await MarketplaceOwnership.TryClearAsync($"market:forfeit:{kind}:{propertyId}:{ownerUuid2}", "market_forfeit", kind, propertyId, ownerUuid2).ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyIntegrityDiagnostics.AlertOperational("market_forfeit_failed", $"kind={kind} id={propertyId} owner={ownerUuid2}");
				return EstateForfeitResult.Failed;
			}
			MarketplaceOwnership.ProjectClear(kind, propertyId, ownerUuid2);
			if (kind == OwnershipAssetKind.business && BusinessManager.BizList.TryGetValue(propertyId, out NeptuneEvo.Core.Business value2))
			{
				value2.IsAuction = false;
			}
			if (kind == OwnershipAssetKind.atm)
			{
				AtmData byId2 = NeptuneEvo.Atms.Repository.GetById((uint)propertyId);
				if (byId2 != null)
				{
					byId2.IsAuction = false;
				}
			}
			return EstateForfeitResult.SeizedToGov;
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] TryForfeitExpiredEstate: {arg}");
			return EstateForfeitResult.Failed;
		}
	}

	private static int GenerateId()
	{
		_lastId++;
		return _lastId;
	}

	public static void NoteAllocatedLotId(int id)
	{
		if (id > _lastId)
		{
			_lastId = id;
		}
	}

	public static bool TryProjectLot(MarketItem marketItem)
	{
		if (marketItem == null || marketItem.Id <= 0)
		{
			return false;
		}
		NoteAllocatedLotId(marketItem.Id);
		marketItem.Data = InventoryItemRetirement.ResolveLotData((int)marketItem.Type, marketItem.Data);
		if (InventoryItemRetirement.IsRemovedLotData((int)marketItem.Type, marketItem.Data))
		{
			MarketItem orAdd = MarketItems.GetOrAdd(marketItem.Id, marketItem);
			if (InventoryItemRetirement.IsRemovedLotData((int)orAdd.Type, orAdd.Data))
			{
				return DeleteMarketLot(orAdd, LotDeleteMode.RemoveOnly);
			}
			return true;
		}
		if (MarketItems.TryGetValue(marketItem.Id, out MarketItem value) && value != null)
		{
			NoteLiveMarketProperty(value.Type, value.Data, value.Id);
			NoteInventoryListing(value);
			return true;
		}
		if (!MarketItems.TryAdd(marketItem.Id, marketItem))
		{
			if (MarketItems.TryGetValue(marketItem.Id, out value) && value != null)
			{
				NoteLiveMarketProperty(value.Type, value.Data, value.Id);
				NoteInventoryListing(value);
				return true;
			}
			return false;
		}
		NoteLiveMarketProperty(marketItem.Type, marketItem.Data, marketItem.Id);
		NoteInventoryListing(marketItem);
		return true;
	}

	private static string TruncateComment(string? comment)
	{
		if (string.IsNullOrEmpty(comment))
		{
			return string.Empty;
		}
		comment = comment.Trim();
		if (comment.Length <= 200)
		{
			return comment;
		}
		return comment.Substring(0, 200);
	}

	public static async Task Save()
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		await LotSaveGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			List<Exception> failures = new List<Exception>();
			try
			{
				await AuctionManager.Save().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception item)
			{
				failures.Add(item);
			}
			int[] ids = DirtyLotIds.Keys.ToArray();
			for (int start = 0; start < ids.Length; start += 32)
			{
				cancellationToken.ThrowIfCancellationRequested();
				try
				{
					await FlushDirtyLotBatch(ids, start, 32, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception item2)
				{
					failures.Add(item2);
				}
			}
			cancellationToken.ThrowIfCancellationRequested();
			try
			{
				await MarketProfilePersistenceQueue.RequirePersistAsync(0).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception item3)
			{
				failures.Add(item3);
			}
			if (failures.Count > 0)
			{
				throw new AggregateException("Marketplace persistence failed", failures);
			}
		}
		finally
		{
			LotSaveGate.Release();
		}
	}

	private static void RestoreDirtyLots(List<MarketItem> lots)
	{
		foreach (MarketItem lot in lots)
		{
			lock (GetLotLock(lot.Id))
			{
				if (MarketItems.TryGetValue(lot.Id, out MarketItem value) && value == lot)
				{
					lot.IsSave = true;
					DirtyLotIds[lot.Id] = 1;
				}
			}
		}
	}

	private static (MySqlCommand Command, List<MarketItem> Items) CaptureDirtyLotBatch(int[] ids, int start, int count)
	{
		List<MarketItem> list = new List<MarketItem>(count);
		MySqlCommand mySqlCommand = new MySqlCommand();
		StringBuilder stringBuilder = new StringBuilder(count * 260);
		try
		{
			for (int i = start; i < Math.Min(ids.Length, start + count); i++)
			{
				int num = ids[i];
				lock (GetLotLock(num))
				{
					if (DirtyLotIds.ContainsKey(num))
					{
						byte value2;
						if (!MarketItems.TryGetValue(num, out MarketItem value) || value == null)
						{
							DirtyLotIds.TryRemove(num, out value2);
						}
						else if (!value.ActivePurchaseId.HasValue)
						{
							int count2 = list.Count;
							mySqlCommand.Parameters.AddWithValue("@views" + count2, JsonConvert.SerializeObject(value.Views));
							mySqlCommand.Parameters.AddWithValue("@favourites" + count2, JsonConvert.SerializeObject(value.Favourites));
							mySqlCommand.Parameters.AddWithValue("@id" + count2, value.Id);
							mySqlCommand.Parameters.AddWithValue("@owner" + count2, value.Owner);
							mySqlCommand.Parameters.AddWithValue("@version" + count2, value.RowVersion);
							stringBuilder.Append("UPDATE `e-dev_marketplace-items` SET `views`=@views").Append(count2).Append(",`favourites`=@favourites")
								.Append(count2)
								.Append(" WHERE `id`=@id")
								.Append(count2)
								.Append(" AND `owner`=@owner")
								.Append(count2)
								.Append(" AND `row_version`=@version")
								.Append(count2)
								.Append(" AND `active_purchase_id` IS NULL;");
							list.Add(value);
							value.IsSave = false;
							DirtyLotIds.TryRemove(num, out value2);
						}
					}
				}
			}
			mySqlCommand.CommandText = stringBuilder.ToString();
			return (Command: mySqlCommand, Items: list);
		}
		catch
		{
			RestoreDirtyLots(list);
			mySqlCommand.Dispose();
			throw;
		}
	}

	private static async Task FlushDirtyLotBatch(int[] ids, int start, int count, CancellationToken cancellationToken)
	{
		(MySqlCommand Command, List<MarketItem> Items) batch = await Trigger.RunOnMainThreadAsync(() => CaptureDirtyLotBatch(ids, start, count), cancellationToken, "FlushDirtyLotBatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1709).ConfigureAwait(continueOnCapturedContext: false);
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
				throw new InvalidOperationException($"Marketplace snapshot conflict expected={batch.Items.Count} matched={num}");
			}
		}
		catch
		{
			RestoreDirtyLots(batch.Items);
			throw;
		}
	}

	public static bool DeleteLot(MarketItem marketItem)
	{
		return DeleteMarketLot(marketItem, LotDeleteMode.RemoveOnly);
	}

	public static bool DeleteMarketLot(MarketItem marketItem, LotDeleteMode mode, bool allowAsyncWarm = true)
	{
		if (marketItem == null)
		{
			return false;
		}
		if (marketItem.ActivePurchaseId.HasValue)
		{
			return false;
		}
		if (InventoryItemRetirement.IsRemovedLotData((int)marketItem.Type, marketItem.Data))
		{
			mode = LotDeleteMode.RemoveOnly;
		}
		if (mode == LotDeleteMode.RestoreToStorage && (marketItem.Type == LotType.House || marketItem.Type == LotType.Business || marketItem.Type == LotType.Atm))
		{
			return RestoreEstateLotThenDelete(marketItem);
		}
		if (mode == LotDeleteMode.RestoreToStorage && marketItem.Owner > 0 && marketItem.Type != LotType.Vehicle && !IsUserProfileCached(marketItem.Owner))
		{
			if (!allowAsyncWarm)
			{
				Console.WriteLine($"[MarketPlace] DeleteMarketLot restore skipped: profile unavailable owner={marketItem.Owner} lot={marketItem.Id}");
				RestoreWarmGuards.TryRemove(marketItem.Id, out var _);
				return false;
			}
			if (!RestoreWarmGuards.TryAdd(marketItem.Id, 0))
			{
				return false;
			}
			int lotId = marketItem.Id;
			int owner = marketItem.Owner;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await GetOrCreateUserProfileAsync(owner).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						byte value4;
						if (!MarketItems.TryGetValue(lotId, out MarketItem value3) || value3 == null)
						{
							RestoreWarmGuards.TryRemove(lotId, out value4);
							return;
						}
						try
						{
							DeleteMarketLot(value3, LotDeleteMode.RestoreToStorage, allowAsyncWarm: false);
						}
						finally
						{
							RestoreWarmGuards.TryRemove(lotId, out value4);
						}
					}, "DeleteMarketLot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1767).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					RestoreWarmGuards.TryRemove(lotId, out var _);
					Console.WriteLine($"[MarketPlace] DeleteMarketLot warm lot={lotId} owner={owner}: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteMarketLot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1762) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Manager admit rejected");
			}
			return false;
		}
		if (IsEstateStorageType(marketItem.Type) && !string.IsNullOrEmpty(marketItem.Data))
		{
			lock (GetPropertyOpLock(marketItem.Type, marketItem.Data))
			{
				lock (GetLotLock(marketItem.Id))
				{
					if (!MarketItems.ContainsKey(marketItem.Id))
					{
						return false;
					}
					return DeleteMarketLotCore(marketItem, mode);
				}
			}
		}
		lock (GetLotLock(marketItem.Id))
		{
			if (!MarketItems.ContainsKey(marketItem.Id))
			{
				return false;
			}
			return DeleteMarketLotCore(marketItem, mode);
		}
	}

	private static bool DeleteMarketLotCore(MarketItem marketItem, LotDeleteMode mode)
	{
		if (!MarketItems.ContainsKey(marketItem.Id))
		{
			return false;
		}
		if (marketItem.Photos != null && marketItem.Photos.Count > 0 && mode != LotDeleteMode.RestoreToStorage)
		{
			foreach (string photo in marketItem.Photos)
			{
				if (!string.IsNullOrEmpty(photo) && photo.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
				{
					ImageDeleteHelper.DeleteImage(photo);
				}
			}
		}
		if (mode == LotDeleteMode.RestoreToStorage)
		{
			if (marketItem.Type == LotType.Item || marketItem.Type == LotType.Clothes)
			{
				return RestoreItemClothesLotThenDelete(marketItem);
			}
			if (marketItem.Type == LotType.Vehicle)
			{
				int owner = marketItem.Owner;
				string data = marketItem.Data;
				OnPropertyOwnerChanged(LotType.Vehicle, data, owner, removeAuctionAndMarketLots: false);
				DeleteLotPhotos(marketItem);
				if (!DeleteLotInternal(marketItem, removeLock: false))
				{
					return false;
				}
				ScheduleReturnVehicleOwnership(owner, data, "lot_restore");
				return true;
			}
		}
		return DeleteLotInternal(marketItem, removeLock: false);
	}

	private static bool RestoreEstateLotThenDelete(MarketItem marketItem)
	{
		int lotId = marketItem.Id;
		if (!RestoreWarmGuards.TryAdd(lotId, 0))
		{
			return false;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				await MarketProfilePersistenceQueue.AwaitDrainAsync(marketItem.Owner).ConfigureAwait(continueOnCapturedContext: false);
				MarketplaceListingStore.LotLifecycleResult result = await MarketplaceListingStore.TryCommitExpireLotAsync(lotId, marketItem.RowVersion, restoreToStorage: true).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (MarketItems.TryGetValue(lotId, out MarketItem value3))
					{
						if (result.CurrentRowVersion >= 0)
						{
							value3.RowVersion = result.CurrentRowVersion;
						}
						NoteLotSchedule(value3);
						if (!result.Ok && result.Fail != MarketplaceListingStore.LotLifecycleFail.Busy && result.Fail != MarketplaceListingStore.LotLifecycleFail.VersionConflict)
						{
							EconomyIntegrityDiagnostics.AlertOperational("market_estate_return_failed", $"lot={lotId} owner={value3.Owner} fail={result.Fail}");
						}
					}
				}, "RestoreEstateLotThenDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1870).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"RestoreEstateLotThenDelete lot={lotId}: {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (MarketItems.TryGetValue(lotId, out MarketItem value3))
					{
						NoteLotSchedule(value3);
					}
				}, "RestoreEstateLotThenDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1886).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				RestoreWarmGuards.TryRemove(lotId, out var _);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RestoreEstateLotThenDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1863) != TaskQueueAdmitResult.Accepted)
		{
			RestoreWarmGuards.TryRemove(lotId, out var _);
			return false;
		}
		return true;
	}

	private static bool RestoreItemClothesLotThenDelete(MarketItem marketItem)
	{
		int lotId = marketItem.Id;
		int owner;
		int rowVersion;
		LotType lotType;
		string rawData;
		DateTime previousEnd;
		string createDate;
		lock (GetLotLock(lotId))
		{
			if (!MarketItems.TryGetValue(lotId, out MarketItem value) || value != marketItem || marketItem.ActivePurchaseId.HasValue)
			{
				return false;
			}
			owner = marketItem.Owner;
			rowVersion = marketItem.RowVersion;
			lotType = marketItem.Type;
			rawData = marketItem.Data;
			previousEnd = marketItem.EndDate;
			createDate = marketItem.CreateDate.ToString("s");
		}
		if (!RestoreWarmGuards.TryAdd(lotId, 0))
		{
			return false;
		}
		MarketplaceListingStore.LotPayload expectedPayload = new MarketplaceListingStore.LotPayload
		{
			Owner = owner,
			Type = (int)lotType,
			Data = (rawData ?? ""),
			CreateDate = createDate,
			EndDate = previousEnd.ToString("s")
		};
		bool committed = false;
		bool quarantine = false;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				ct.ThrowIfCancellationRequested();
				MarketplaceListingStore.LotLifecycleResult lotLifecycleResult = await MarketplaceListingStore.TryCommitExpireLotAsync(lotId, rowVersion, restoreToStorage: true, expectedPayload).ConfigureAwait(continueOnCapturedContext: false);
				if (lotLifecycleResult.Ok)
				{
					committed = true;
					await Trigger.RunOnMainThreadAsync(() => ProjectCommittedItemReturn(lotId, expectedPayload, rowVersion, marketItem), ct, "RestoreItemClothesLotThenDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1947).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				if (lotLifecycleResult.Fail == MarketplaceListingStore.LotLifecycleFail.NotFound)
				{
					Log.Write($"item return missing SQL lot and matching receipt lot={lotId} payload={JsonConvert.SerializeObject(expectedPayload)}", nLog.Type.Error);
				}
				if (lotLifecycleResult.Fail != MarketplaceListingStore.LotLifecycleFail.Busy && lotLifecycleResult.Fail != MarketplaceListingStore.LotLifecycleFail.VersionConflict && !(await ScheduleLotRestoreRetryAsync(marketItem, owner, rowVersion, lotType, rawData, previousEnd, ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write($"RestoreItemClothesLotThenDelete retry snapshot conflict lot={lotId}", nLog.Type.Warn);
				}
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (InventoryPlanFailedException ex2) when (ex2.Reason == "invalid_item")
			{
				quarantine = true;
				Log.Write($"item return quarantined lot={lotId} payload={JsonConvert.SerializeObject(expectedPayload)}: {ex2.Message}", nLog.Type.Error);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] RestoreItemClothesLotThenDelete: {arg}");
				if (!committed)
				{
					try
					{
						await ScheduleLotRestoreRetryAsync(marketItem, owner, rowVersion, lotType, rawData, previousEnd, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (OperationCanceledException) when (ct.IsCancellationRequested)
					{
						throw;
					}
					catch (Exception arg2)
					{
						Log.Write($"RestoreItemClothesLotThenDelete retry lot={lotId}: {arg2}", nLog.Type.Error);
					}
				}
			}
			finally
			{
				if (!committed)
				{
					lock (GetLotLock(lotId))
					{
						if (MarketItems.TryGetValue(lotId, out MarketItem value3) && value3 == marketItem)
						{
							if (quarantine)
							{
								ClearLotSchedule(lotId);
							}
							else
							{
								NoteLotSchedule(value3);
							}
						}
					}
				}
				RestoreWarmGuards.TryRemove(lotId, out var _);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RestoreItemClothesLotThenDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 1937) != TaskQueueAdmitResult.Accepted)
		{
			RestoreWarmGuards.TryRemove(lotId, out var _);
			Log.Write("Manager admit rejected");
			return false;
		}
		return true;
	}

	internal static bool ProjectCommittedItemReturn(int lotId, MarketplaceListingStore.LotPayload payload, int rowVersion, MarketItem? expectedItem = null)
	{
		lock (GetLotLock(lotId))
		{
			if (!MarketItems.TryGetValue(lotId, out MarketItem value))
			{
				return true;
			}
			if ((expectedItem != null && value != expectedItem) || value.Owner != payload.Owner || value.Type != (LotType)payload.Type || InventoryItemRetirement.ResolveLotData((int)value.Type, value.Data) != InventoryItemRetirement.ResolveLotData(payload.Type, payload.Data) || value.CreateDate.ToString("s") != payload.CreateDate || value.RowVersion != rowVersion)
			{
				return true;
			}
			if (!((ICollection<KeyValuePair<int, MarketItem>>)MarketItems).Remove(new KeyValuePair<int, MarketItem>(lotId, value)))
			{
				return false;
			}
			ClearLotSchedule(lotId);
			ClearInventoryListing(value);
			ClearLiveMarketProperty(value.Type, value.Data, lotId);
			DeleteLotPhotos(value);
			UpdatePage(value.Type.ToString().ToLower());
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.Owner);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				UpdateStorage(playerByUUID);
			}
			return true;
		}
	}

	private static void DeleteLotPhotos(MarketItem marketItem)
	{
		if (marketItem?.Photos == null || marketItem.Photos.Count == 0)
		{
			return;
		}
		foreach (string photo in marketItem.Photos)
		{
			if (!string.IsNullOrEmpty(photo) && photo.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
			{
				ImageDeleteHelper.DeleteImage(photo);
			}
		}
	}

	private static async Task<bool> ScheduleLotRestoreRetryAsync(MarketItem item, int owner, int rowVersion, LotType lotType, string? data, DateTime previousEnd, CancellationToken cancellationToken)
	{
		lock (GetLotLock(item.Id))
		{
			if (!MarketItems.TryGetValue(item.Id, out MarketItem value) || value != item || item.Owner != owner || item.RowVersion != rowVersion || item.Type != lotType || item.Data != data || item.EndDate != previousEnd || item.ActivePurchaseId.HasValue)
			{
				return false;
			}
		}
		DateTime retryEnd = DateTime.Now.AddMinutes(15.0);
		using MySqlCommand command = new MySqlCommand("UPDATE `e-dev_marketplace-items` SET `endDate`=@end WHERE `id`=@id AND `owner`=@owner AND `row_version`=@version AND `endDate`=@oldEnd AND `type`=@type AND `data`=@data AND `active_purchase_id` IS NULL");
		command.Parameters.AddWithValue("@end", retryEnd.ToString("s"));
		command.Parameters.AddWithValue("@id", item.Id);
		command.Parameters.AddWithValue("@owner", owner);
		command.Parameters.AddWithValue("@version", rowVersion);
		command.Parameters.AddWithValue("@oldEnd", previousEnd.ToString("s"));
		command.Parameters.AddWithValue("@type", (int)lotType);
		command.Parameters.AddWithValue("@data", data ?? "");
		if (await MySQL.ExecuteAsync(command, cancellationToken, 30000, false).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			return false;
		}
		lock (GetLotLock(item.Id))
		{
			if (!MarketItems.TryGetValue(item.Id, out MarketItem value2) || value2 != item || item.Owner != owner || item.RowVersion != rowVersion || item.Type != lotType || item.Data != data || item.EndDate != previousEnd || item.ActivePurchaseId.HasValue)
			{
				return false;
			}
			item.EndDate = retryEnd;
			NoteLotSchedule(item);
			return true;
		}
	}

	public static void ScheduleReturnVehicleOwnership(int ownerUuid, string? propertyData, string reason)
	{
		if (ownerUuid > 0 && !string.IsNullOrEmpty(propertyData) && int.TryParse(propertyData, out var vehicleSqlId) && vehicleSqlId > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await ReturnVehicleOwnershipAsync(ownerUuid, vehicleSqlId, propertyData, reason).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] ScheduleReturnVehicleOwnership autoId={vehicleSqlId} owner={ownerUuid} reason={reason}: {ex}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ScheduleReturnVehicleOwnership", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2096) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Manager admit rejected");
		}
	}

	public static async Task<bool> ReturnVehicleOwnershipAsync(int ownerUuid, int vehicleSqlId, string propertyData, string reason)
	{
		if (ownerUuid <= 0 || vehicleSqlId <= 0 || string.IsNullOrEmpty(propertyData))
		{
			return false;
		}
		if (VehicleManager.TryGetVehicleOwnerUuidBySqlId(vehicleSqlId, out var ownerUuid2) && ownerUuid2 > 0)
		{
			if (ownerUuid2 == ownerUuid)
			{
				return true;
			}
			EconomyIntegrityDiagnostics.AlertOperational("market_vehicle_return_wrong_owner", $"autoId={vehicleSqlId} want={ownerUuid} live={ownerUuid2} reason={reason}");
			return false;
		}
		if (HasLiveMarketPropertyInMemory(LotType.Vehicle, propertyData) || AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, propertyData))
		{
			return false;
		}
		bool flag = await MarketplaceListingStore.HasActiveLotForPropertyAsync(LotType.Vehicle, propertyData).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag)
		{
			flag = await MarketplaceListingStore.HasActiveAuctionForPropertyAsync(LotType.Vehicle, propertyData).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			return false;
		}
		string deliveryKey = $"{reason}:{vehicleSqlId}:{ownerUuid}";
		var (flag2, flag3) = await MarketplaceOwnership.TryClaimAsync(OwnershipAssetKind.vehicle, vehicleSqlId, ownerUuid, deliveryKey).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag2)
		{
			EconomyIntegrityDiagnostics.AlertOperational("market_vehicle_return_failed", $"autoId={vehicleSqlId} owner={ownerUuid} blocked={flag3} reason={reason}");
			return false;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			MarketplaceOwnership.ProjectSet(OwnershipAssetKind.vehicle, vehicleSqlId, ownerUuid, 0);
			PurgeStaleStorageEntries(LotType.Vehicle, propertyData, null);
		}, "ReturnVehicleOwnershipAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2153).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	internal static bool DeleteLotInternal(MarketItem marketItem, bool removeLock)
	{
		if (marketItem == null)
		{
			return false;
		}
		if (!MarketItems.ContainsKey(marketItem.Id))
		{
			return false;
		}
		using (MySqlCommand mySqlCommand = new MySqlCommand())
		{
			mySqlCommand.CommandText = "DELETE FROM `e-dev_marketplace-items` WHERE `id` = @id AND `active_purchase_id` IS NULL";
			mySqlCommand.Parameters.AddWithValue("@id", marketItem.Id);
			MySQL.Query(mySqlCommand);
		}
		using (MySqlCommand mySqlCommand2 = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-items` WHERE `id`=@id LIMIT 1"))
		{
			mySqlCommand2.Parameters.AddWithValue("@id", marketItem.Id);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand2);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				return false;
			}
		}
		if (!MarketItems.TryRemove(marketItem.Id, out MarketItem _))
		{
			return false;
		}
		ClearLotSchedule(marketItem.Id);
		ClearInventoryListing(marketItem);
		ClearLiveMarketProperty(marketItem.Type, marketItem.Data, marketItem.Id);
		UpdatePage(marketItem.Type.ToString().ToLower());
		ExtPlayer ownerPlayer = Main.GetPlayerByUUID(marketItem.Owner);
		if (ownerPlayer != null)
		{
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(ownerPlayer) && GetPlayerAppSession(ownerPlayer, out AppSession appSession) && appSession.Page == "advertisements")
				{
					SetPage(ownerPlayer, "advertisements", forceRefresh: true);
				}
			}, "DeleteLotInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2199);
		}
		return true;
	}

	public static MarketItem? GetMarketItem(int id)
	{
		MarketItems.TryGetValue(id, out MarketItem value);
		return value;
	}

	public static bool TryGetUserProfile(int uuid, [NotNullWhen(true)] out UserProfile? profile)
	{
		if (UserProfiles.TryGetValue(uuid, out profile))
		{
			return profile != null;
		}
		return false;
	}

	public static async Task<List<StorageItem>> TryPeekProfileStorageAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return new List<StorageItem>();
		}
		if (TryGetUserProfile(uuid, out UserProfile profile) && profile?.Storage != null)
		{
			return profile.Storage.ToList();
		}
		try
		{
			using MySqlCommand selectCmd = new MySqlCommand
			{
				CommandText = "SELECT `storage` FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid LIMIT 1"
			};
			selectCmd.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = await MySQL.QueryReadAsync(selectCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return new List<StorageItem>();
			}
			return DeserializeProfileStorage(dataTable.Rows[0]["storage"]?.ToString() ?? "[]");
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[MarketPlace] TryPeekProfileStorageAsync uuid={uuid}: {ex.Message}");
			return new List<StorageItem>();
		}
	}

	private static List<StorageItem> DeserializeProfileStorage(string? storageJson)
	{
		if (!JsonText.LooksLikeJson(storageJson ?? ""))
		{
			return new List<StorageItem>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<StorageItem>>(storageJson ?? "[]") ?? new List<StorageItem>();
		}
		catch
		{
			return new List<StorageItem>();
		}
	}

	public static bool IsUserProfileCached(int uuid)
	{
		if (uuid > 0)
		{
			return UserProfiles.ContainsKey(uuid);
		}
		return false;
	}

	public static void WithProfile(int uuid, Action continuation, Action? onFailure = null)
	{
		if (uuid > 0 && continuation != null)
		{
			if (UserProfiles.ContainsKey(uuid))
			{
				continuation();
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (await GetOrCreateUserProfileAsync(uuid).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						if (onFailure != null)
						{
							await Trigger.RunOnMainThreadAsync(onFailure, "WithProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2287).ConfigureAwait(continueOnCapturedContext: false);
						}
						return;
					}
					await Trigger.RunOnMainThreadAsync(continuation, "WithProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2291).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Console.WriteLine($"MarketPlace.WithProfile({uuid}): {arg}");
					if (onFailure == null)
					{
						return;
					}
					try
					{
						await Trigger.RunOnMainThreadAsync(onFailure, "WithProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2300).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg2)
					{
						Console.WriteLine($"MarketPlace.WithProfile.onFailure({uuid}): {arg2}");
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "WithProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2278) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Manager admit rejected");
			}
		}
	}

	public static void WithUserProfile(ExtPlayer player, Action continuation, Action? onFailure = null)
	{
		int playerId;
		int generation;
		if (!(player == null) && continuation != null)
		{
			int uUID = player.GetUUID();
			playerId = player.Value;
			generation = player.SessionData?.SessionGeneration ?? 0;
			WithProfile(uUID, () =>
			{
				InvokeAlive(continuation);
			}, (onFailure == null) ? null : ((Action)(() =>
			{
				InvokeAlive(onFailure);
			})));
		}
		void InvokeAlive(Action action)
		{
			if (Trigger.IsOnMainThread)
			{
				run();
			}
			else
			{
				Trigger.QueueMainTask(run, "WithUserProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2338);
			}
			void run()
			{
				if (Trigger.IsPlayerGenerationAlive(playerId, generation) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null) && Main.SafeEntityExists(value))
				{
					action();
				}
			}
		}
	}

	public static void MutateProfileWarm(int uuid, Action<UserProfile> action, string context, bool deleteWhenEmpty = false)
	{
		if (uuid <= 0 || action == null)
		{
			return;
		}
		if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			if (IsLiveUserProfile(value))
			{
				MutateProfile(value, action, deleteWhenEmpty);
			}
			else if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.IsResurrectBlocked(uuid) || CharacterWipeJobs.IsMutationBlocked(uuid))
			{
				Console.WriteLine($"[MarketPlace] MutateProfileWarm uuid={uuid} wipe-hold ({context})");
			}
			else
			{
				Console.WriteLine($"[MarketPlace] MutateProfileWarm uuid={uuid} non-live cache ({context})");
			}
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				UserProfile profile = await GetOrCreateUserProfileAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				if (profile == null)
				{
					Console.WriteLine($"[MarketPlace] MutateProfileWarm uuid={uuid} profile unavailable ({context})");
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (IsLiveUserProfile(profile))
						{
							MutateProfile(profile, action, deleteWhenEmpty);
						}
					}, "MutateProfileWarm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2382).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] MutateProfileWarm uuid={uuid} ({context}): {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MutateProfileWarm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2371) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Manager admit rejected");
		}
	}

	private static bool IsMainThread()
	{
		return MarketProfilePersistenceQueue.IsRageMainThread();
	}

	public static bool LoadUserProfileBlocking(int uuid, [NotNullWhen(true)] out UserProfile? profile)
	{
		if (uuid <= 0)
		{
			profile = null;
			return false;
		}
		if (UserProfiles.TryGetValue(uuid, out profile) && profile != null)
		{
			return true;
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid))
		{
			profile = null;
			return false;
		}
		if (MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			profile = null;
			return false;
		}
		if (IsMainThread())
		{
			throw new InvalidOperationException($"LoadUserProfileBlocking({uuid}) cannot run on the main thread; use GetOrCreateUserProfileAsync");
		}
		long generation = MarketProfilePersistenceQueue.GetGeneration(uuid);
		UserProfile loaded = null;
		MarketProfilePersistenceQueue.RunExclusive(uuid, () =>
		{
			if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation || (UserProfiles.TryGetValue(uuid, out loaded) && loaded != null))
			{
				return;
			}
			using (PlayerSyncLocks.AcquireCharacterLock(uuid))
			{
				if ((!UserProfiles.TryGetValue(uuid, out loaded) || loaded == null) && !MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation)
				{
					using (MySqlCommand mySqlCommand = new MySqlCommand())
					{
						mySqlCommand.CommandText = "SELECT `storage`, `storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid LIMIT 1";
						mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
						DataTable dataTable = MySQL.QueryRead(mySqlCommand);
						if (dataTable != null && dataTable.Rows.Count > 0)
						{
							string storageJson = dataTable.Rows[0]["storage"]?.ToString() ?? "[]";
							int storageVersion = Convert.ToInt32(dataTable.Rows[0]["storage_version"]);
							loaded = HydrateUserProfileFromStorage(uuid, storageJson, storageVersion, generation);
							return;
						}
					}
					if (!MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation && !MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
					{
						MarketProfilePersistenceQueue.AllowPersistCreate(uuid);
						using (MySqlCommand mySqlCommand2 = new MySqlCommand())
						{
							mySqlCommand2.CommandText = "INSERT IGNORE INTO `e-dev_marketplace-profiles` (`uuid`, `storage`, `next_storage_expiry_at`, `storage_version`) VALUES(@uuid, @storage, @nextExpiry, 0)";
							mySqlCommand2.Parameters.AddWithValue("@uuid", uuid);
							mySqlCommand2.Parameters.AddWithValue("@storage", "[]");
							mySqlCommand2.Parameters.AddWithValue("@nextExpiry", StorageExpiryFarFuture);
							MySQL.Query(mySqlCommand2);
						}
						if (!MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation)
						{
							using (MySqlCommand mySqlCommand3 = new MySqlCommand())
							{
								mySqlCommand3.CommandText = "SELECT `storage`, `storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid LIMIT 1";
								mySqlCommand3.Parameters.AddWithValue("@uuid", uuid);
								DataTable dataTable2 = MySQL.QueryRead(mySqlCommand3);
								if (dataTable2 != null && dataTable2.Rows.Count > 0)
								{
									string storageJson2 = dataTable2.Rows[0]["storage"]?.ToString() ?? "[]";
									int storageVersion2 = Convert.ToInt32(dataTable2.Rows[0]["storage_version"]);
									loaded = HydrateUserProfileFromStorage(uuid, storageJson2, storageVersion2, generation);
								}
								return;
							}
						}
					}
				}
			}
		});
		profile = loaded;
		return profile != null;
	}

	public static UserProfile HydrateUserProfileFromStorage(int uuid, string? storageJson, int storageVersion, long? generation = null)
	{
		if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			return value;
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid))
		{
			throw new InvalidOperationException($"HydrateUserProfileFromStorage({uuid}) during purge");
		}
		if (MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			throw new InvalidOperationException($"HydrateUserProfileFromStorage({uuid}) while resurrect blocked");
		}
		long num = generation ?? MarketProfilePersistenceQueue.GetGeneration(uuid);
		if (MarketProfilePersistenceQueue.GetGeneration(uuid) != num)
		{
			throw new InvalidOperationException($"HydrateUserProfileFromStorage({uuid}) stale generation");
		}
		UserProfile userProfile = new UserProfile
		{
			UUID = uuid,
			Storage = DeserializeProfileStorage(storageJson),
			StorageVersion = storageVersion,
			Revision = 0L,
			LastAckedRevision = 0L,
			Generation = num
		};
		if (!UserProfiles.TryAdd(uuid, userProfile) && UserProfiles.TryGetValue(uuid, out UserProfile value2) && value2 != null)
		{
			return value2;
		}
		if ((userProfile.Storage == null || userProfile.Storage.Count == 0) && !MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			MarketProfilePersistenceQueue.AllowPersistCreate(uuid);
		}
		SyncProfilePropertyStorageIndex(userProfile);
		return userProfile;
	}

	private static async Task<(bool Found, string StorageJson, int StorageVersion)?> TryFetchFreshProfileStorageAsync(int uuid, long generation)
	{
		if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
		{
			return null;
		}
		bool found = false;
		string storageJson = "[]";
		int storageVersion = 0;
		try
		{
			using MySqlCommand selectCmd = new MySqlCommand();
			selectCmd.CommandText = "SELECT `storage`, `storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid` = @uuid LIMIT 1";
			selectCmd.Parameters.AddWithValue("@uuid", uuid);
			DataTable dataTable = await MySQL.QueryReadAsync(selectCmd).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				found = true;
				storageJson = dataTable.Rows[0]["storage"]?.ToString() ?? "[]";
				storageVersion = Convert.ToInt32(dataTable.Rows[0]["storage_version"]);
			}
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Console.WriteLine($"[MarketPlace] TryFetchFreshProfileStorageAsync uuid={uuid}: {ex2.Message}");
			return null;
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
		{
			return null;
		}
		return (found, storageJson, storageVersion);
	}

	private static async Task InsertEmptyMarketProfileAsync(int uuid)
	{
		if (MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			return;
		}
		MarketProfilePersistenceQueue.AllowPersistCreate(uuid);
		using MySqlCommand cmd = new MySqlCommand();
		cmd.CommandText = "INSERT IGNORE INTO `e-dev_marketplace-profiles` (`uuid`, `storage`, `next_storage_expiry_at`, `storage_version`) VALUES(@uuid, @storage, @nextExpiry, 0)";
		cmd.Parameters.AddWithValue("@uuid", uuid);
		cmd.Parameters.AddWithValue("@storage", "[]");
		cmd.Parameters.AddWithValue("@nextExpiry", StorageExpiryFarFuture);
		await MySQL.QueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RefreshCommittedStorageAsync(int uuid, MarketplaceAtomicDelivery.DeliveryPayload payload)
	{
		string dataId = $"marketStorage_{uuid}";
		await EconomyWriteCoordinator.RunAsync(InventoryWriteChannel.OrderedBagKeys(dataId), async () =>
		{
			await NeptuneEvo.Chars.Repository.RefreshLedgerBagsAsync(new (string, string)[1] { (dataId, "marketStorage") }).ConfigureAwait(continueOnCapturedContext: false);
			await RefreshCommittedStorageAsync(uuid, new MarketplaceAtomicDelivery.EstateDeliveryPayload
			{
				BuyerUuid = payload.BuyerUuid,
				ProfileVersion = payload.ProfileVersion,
				DeliveryKey = payload.DeliveryKey
			}, (from step in payload.Steps
				select step.SqlId into id
				where id > 0
				select id).Distinct().ToArray()).ConfigureAwait(continueOnCapturedContext: false);
		}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RefreshCommittedStorageAsync(int uuid, MarketplaceAtomicDelivery.EstateDeliveryPayload payload, IReadOnlyList<int>? itemSqlIds = null)
	{
		long generation = MarketProfilePersistenceQueue.GetGeneration(uuid);
		await MarketProfilePersistenceQueue.RunExclusiveAsync(uuid, async () =>
		{
			if (!MarketProfilePersistenceQueue.IsPurging(uuid) && !MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
			{
				(bool, string, int)? tuple = await TryFetchFreshProfileStorageAsync(uuid, generation).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.HasValue)
				{
					throw new InvalidOperationException($"market storage refresh unavailable uuid={uuid}");
				}
				var (found, storageJson, storageVersion) = tuple.Value;
				if (found && storageVersion < payload.ProfileVersion)
				{
					throw new InvalidOperationException($"market storage refresh behind commit uuid={uuid}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					using (PlayerSyncLocks.AcquireCharacterLock(uuid))
					{
						if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
						{
							return;
						}
						if (((UserProfiles.TryGetValue(uuid, out UserProfile value) && value.Revision > value.LastAckedRevision) & found) && (value.StorageVersion < payload.ProfileVersion || itemSqlIds != null))
						{
							if (storageVersion < value.StorageVersion || (value.StorageVersion < payload.ProfileVersion && value.StorageVersion + 1 != payload.ProfileVersion))
							{
								throw new InvalidOperationException($"market storage projection version gap uuid={uuid}");
							}
							List<StorageItem> list = DeserializeProfileStorage(storageJson);
							if (itemSqlIds == null)
							{
								CommittedMarketStorage.MergeEntry(value.Storage, list, payload.DeliveryKey, (LotType)payload.LotType, payload.PropertyData);
							}
							else
							{
								HashSet<string> hashSet = new HashSet<string>(itemSqlIds.Select((int id) => id.ToString()));
								foreach (StorageItem item in list.Where((StorageItem entry) => entry.DeliveryKey == payload.DeliveryKey && (entry.Type == LotType.Item || entry.Type == LotType.Clothes)))
								{
									if (item.Data != null)
									{
										hashSet.Add(item.Data);
									}
								}
								foreach (string sqlId in hashSet)
								{
									StorageItem storageItem = list.FirstOrDefault((StorageItem entry) => entry.Data == sqlId && (entry.Type == LotType.Item || entry.Type == LotType.Clothes));
									if (storageItem == null)
									{
										value.Storage.RemoveAll((StorageItem entry) => entry.Data == sqlId && (entry.Type == LotType.Item || entry.Type == LotType.Clothes));
									}
									else
									{
										CommittedMarketStorage.MergeEntry(value.Storage, list, payload.DeliveryKey, storageItem.Type, sqlId);
									}
								}
							}
							value.StorageVersion = Math.Max(value.StorageVersion, payload.ProfileVersion);
							RequestPersist(value);
						}
						if (found)
						{
							if (value != null && value.Revision <= value.LastAckedRevision && value.StorageVersion <= storageVersion)
							{
								ClearPropertyStorageIndexForUuid(uuid);
								value.Storage = DeserializeProfileStorage(storageJson);
								value.StorageVersion = storageVersion;
							}
							UserProfile userProfile = ApplyFreshProfileStorageUnderLock(uuid, generation, found: true, storageJson, storageVersion);
							if (userProfile != null)
							{
								ClearPropertyStorageIndexForUuid(uuid);
								SyncProfilePropertyStorageIndex(userProfile);
							}
						}
						else if (value == null || value.Revision <= value.LastAckedRevision)
						{
							ClearPropertyStorageIndexForUuid(uuid);
							UserProfiles.TryRemove(uuid, out UserProfile _);
						}
					}
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
					if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
					{
						UpdateStorage(playerByUUID);
					}
				}, SqlExecutionScope.CurrentToken, "RefreshCommittedStorageAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2634).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static UserProfile? ApplyFreshProfileStorageUnderLock(int uuid, long generation, bool found, string storageJson, int storageVersion)
	{
		if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation || MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			return null;
		}
		if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			if (found && storageVersion > value.StorageVersion && value.Revision <= value.LastAckedRevision)
			{
				ClearPropertyStorageIndexForUuid(uuid);
				value.Storage = DeserializeProfileStorage(storageJson);
				value.StorageVersion = storageVersion;
				SyncProfilePropertyStorageIndex(value);
			}
			return value;
		}
		if (!found)
		{
			return null;
		}
		return HydrateUserProfileFromStorage(uuid, storageJson, storageVersion, generation);
	}

	private static async Task<UserProfile?> TryLoadUserProfileFreshAsync(int uuid, long generation, bool createIfMissing, bool pullNewerStorage = false)
	{
		if (uuid <= 0)
		{
			return null;
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
		{
			return null;
		}
		if (!pullNewerStorage && UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			return value;
		}
		(bool, string, int)? tuple = await TryFetchFreshProfileStorageAsync(uuid, generation).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.HasValue)
		{
			return null;
		}
		var (found, storageJson, storageVersion) = tuple.Value;
		if (!found & createIfMissing)
		{
			if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
			{
				return null;
			}
			try
			{
				await InsertEmptyMarketProfileAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] TryLoadUserProfileFreshAsync insert uuid={uuid}: {ex.Message}");
				return null;
			}
			tuple = await TryFetchFreshProfileStorageAsync(uuid, generation).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.HasValue)
			{
				return null;
			}
			(found, storageJson, storageVersion) = tuple.Value;
		}
		if (!found)
		{
			return null;
		}
		UserProfile result = null;
		await MarketProfilePersistenceQueue.RunExclusiveAsync(uuid, async () =>
		{
			if (!MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation)
			{
				if (!pullNewerStorage && UserProfiles.TryGetValue(uuid, out UserProfile value2) && value2 != null)
				{
					result = value2;
				}
				else
				{
					string json = storageJson;
					int version = storageVersion;
					bool rowFound = found;
					result = await Trigger.RunOnMainThreadAsync(() =>
					{
						using (PlayerSyncLocks.AcquireCharacterLock(uuid))
						{
							return ApplyFreshProfileStorageUnderLock(uuid, generation, rowFound, json, version);
						}
					}, "TryLoadUserProfileFreshAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2805).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		return result;
	}

	public static Task<UserProfile?> GetOrCreateUserProfileAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return Task.FromResult<UserProfile>(null);
		}
		if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			return Task.FromResult(value);
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid))
		{
			return Task.FromResult<UserProfile>(null);
		}
		if (MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			return Task.FromResult<UserProfile>(null);
		}
		if (IsMainThread())
		{
			return Task.Run(() => GetOrCreateUserProfileAsyncCore(uuid));
		}
		return GetOrCreateUserProfileAsyncCore(uuid);
	}

	private static async Task<UserProfile?> GetOrCreateUserProfileAsyncCore(int uuid)
	{
		if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null)
		{
			return value;
		}
		if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			return null;
		}
		long generation = MarketProfilePersistenceQueue.GetGeneration(uuid);
		return await TryLoadUserProfileFreshAsync(uuid, generation, createIfMissing: true).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void WarmUserProfile(int uuid)
	{
		if (uuid > 0 && (!UserProfiles.TryGetValue(uuid, out UserProfile value) || value == null) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await GetOrCreateUserProfileAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] WarmUserProfile uuid={uuid}: {ex.Message}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "WarmUserProfile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2858) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write($"WarmUserProfile admit rejected uuid={uuid}");
		}
	}

	public static bool IsLiveUserProfile(UserProfile? profile)
	{
		if (profile != null)
		{
			return IsLiveProfile(profile);
		}
		return false;
	}

	private static bool IsLiveProfile(UserProfile profile)
	{
		if (!MarketProfilePersistenceQueue.IsPurging(profile.UUID) && !MarketProfilePersistenceQueue.IsResurrectBlocked(profile.UUID) && UserProfiles.TryGetValue(profile.UUID, out UserProfile value) && value == profile)
		{
			return profile.Generation == MarketProfilePersistenceQueue.GetGeneration(profile.UUID);
		}
		return false;
	}

	public static void MutateProfile(UserProfile profile, Action<UserProfile> action, bool deleteWhenEmpty = false)
	{
		if (profile == null || action == null)
		{
			return;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(profile.UUID))
		{
			if (IsLiveProfile(profile))
			{
				action(profile);
				EnqueuePersist(profile, deleteWhenEmpty);
			}
		}
	}

	public static bool MutateProfile(int uuid, Action<UserProfile> action, bool deleteWhenEmpty = false)
	{
		if (uuid <= 0 || action == null)
		{
			return false;
		}
		if (!IsMainThread())
		{
			Console.WriteLine($"[MarketPlace] MutateProfile off-main uuid={uuid}");
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (!UserProfiles.TryGetValue(uuid, out UserProfile value) || value == null)
			{
				WarmUserProfile(uuid);
				return false;
			}
			if (!IsLiveProfile(value))
			{
				return false;
			}
			action(value);
			EnqueuePersist(value, deleteWhenEmpty);
			return true;
		}
	}

	public static void RequestPersist(UserProfile profile, bool deleteWhenEmpty = false)
	{
		if (IsLiveProfile(profile))
		{
			MarketProfilePersistenceQueue.Enqueue(profile.UUID, profile.Revision, profile.Generation, deleteWhenEmpty);
		}
	}

	public static void EnqueuePersist(UserProfile profile, bool deleteWhenEmpty = false)
	{
		if (IsLiveProfile(profile))
		{
			profile.Revision++;
			RequestPersist(profile, deleteWhenEmpty);
		}
	}

	public static void OnProfilePersistSucceeded(int uuid, int newVersion, long revision)
	{
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null && IsLiveProfile(value))
			{
				if (value.StorageVersion == newVersion - 1)
				{
					value.StorageVersion = newVersion;
				}
				if (revision > value.LastAckedRevision)
				{
					value.LastAckedRevision = revision;
				}
				if (value.Revision > revision)
				{
					bool deleteWhenEmpty = value.Storage == null || value.Storage.Count == 0;
					RequestPersist(value, deleteWhenEmpty);
				}
			}
		}
	}

	public static void OnProfilePersistDeleted(int uuid, long revision)
	{
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null && IsLiveProfile(value))
			{
				if (revision > value.LastAckedRevision)
				{
					value.LastAckedRevision = revision;
				}
				if (value.Revision > revision)
				{
					RequestPersist(value, deleteWhenEmpty: true);
				}
				else if (value.Revision == revision && (value.Storage == null || value.Storage.Count == 0))
				{
					UserProfiles.TryRemove(uuid, out UserProfile _);
				}
			}
		}
	}

	public static void FlagProfileForReloadReconcile(int uuid, long generation)
	{
		if (uuid > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (!MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation)
				{
					(bool, string, int)? tuple = await TryFetchFreshProfileStorageAsync(uuid, generation).ConfigureAwait(continueOnCapturedContext: false);
					if (tuple.HasValue)
					{
						var (found, storageJson, storageVersion) = tuple.Value;
						await MarketProfilePersistenceQueue.RunExclusiveAsync(uuid, async () =>
						{
							if (!MarketProfilePersistenceQueue.IsPurging(uuid) && MarketProfilePersistenceQueue.GetGeneration(uuid) == generation)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									try
									{
										using (PlayerSyncLocks.AcquireCharacterLock(uuid))
										{
											if (MarketProfilePersistenceQueue.IsPurging(uuid) || MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
											{
												return;
											}
											if (UserProfiles.TryGetValue(uuid, out UserProfile value) && value != null && value.Generation == generation && value.Revision > value.LastAckedRevision)
											{
												RequestPersist(value);
												return;
											}
											if (!found)
											{
												ClearPropertyStorageIndexForUuid(uuid);
												UserProfiles.TryRemove(uuid, out UserProfile _);
												return;
											}
											long revision = value?.Revision ?? 0;
											long lastAckedRevision = value?.LastAckedRevision ?? 0;
											ClearPropertyStorageIndexForUuid(uuid);
											UserProfile userProfile = new UserProfile
											{
												UUID = uuid,
												Storage = DeserializeProfileStorage(storageJson),
												StorageVersion = storageVersion,
												Revision = revision,
												LastAckedRevision = lastAckedRevision,
												Generation = generation
											};
											UserProfiles[uuid] = userProfile;
											SyncProfilePropertyStorageIndex(userProfile);
											Log.Write($"CAS miss reload uuid={uuid} version={storageVersion}");
										}
										ReconcileMarketStorage(uuid);
									}
									catch (Exception ex2)
									{
										Console.WriteLine($"[MarketPlace] FlagProfileForReloadReconcile main uuid={uuid}: {ex2.Message}");
									}
								}, "FlagProfileForReloadReconcile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3003).ConfigureAwait(continueOnCapturedContext: false);
							}
						}).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] FlagProfileForReloadReconcile uuid={uuid}: {ex.Message}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FlagProfileForReloadReconcile", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 2983) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Manager admit rejected");
		}
	}

	public static Task PersistUserProfileStorageAsync(UserProfile profile)
	{
		EnqueuePersist(profile);
		return Task.CompletedTask;
	}

	public static void Subscribe(ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return;
		}
		int uuid = player.GetUUID();
		if (uuid > 0)
		{
			DateTime nowMsk = ServerTime.NowMsk;
			if (_lastOpenAppAtUtc.TryGetValue(uuid, out var value) && (nowMsk - value).TotalMilliseconds < 1500.0)
			{
				return;
			}
			_lastOpenAppAtUtc[uuid] = nowMsk;
		}
		if (uuid > 0 && _subscribers.ContainsKey(uuid))
		{
			return;
		}
		if (uuid > 0)
		{
			_subscribers.GetOrAdd(uuid, (int _) => new AppSession());
		}
		int openGen = ((uuid <= 0) ? 1 : _openGeneration.AddOrUpdate(uuid, 1, (int _, int g) => g + 1));
		bool value2 = false;
		if (player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				value2 = CommandsAccess.RankAtLeast(characterData.AdminLVL, "marketplace_panel");
			}
		}
		ClientEvents.client_marketPlace_open(player);
		ClientEvents.client_marketPlace_setAdminStatus(player, value2 ? 1 : 0);
		SetPage(player, "auction", forceRefresh: true, openGen);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			Stopwatch sw = Stopwatch.StartNew();
			int storageCount = 0;
			try
			{
				if (uuid > 0)
				{
					UserProfile marketProfile = await GetOrCreateUserProfileAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (marketProfile != null)
						{
							if (marketProfile.DeduplicatePropertyStorageItems(updateUi: false, persist: false))
							{
								EnqueuePersist(marketProfile);
							}
							ReconcileMarketStorage(uuid, NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(uuid), purgeExpired: false);
							storageCount = marketProfile.Storage?.Count ?? 0;
						}
					}, "Subscribe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3117).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] Subscribe heavy prepare uuid={uuid}: {arg}");
			}
			long elapsedPrepare = sw.ElapsedMilliseconds;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				try
				{
					ExtPlayer extPlayer = ((uuid > 0) ? Main.GetPlayerByUUID(uuid) : player);
					if (!(extPlayer == null) && Main.SafeEntityExists(extPlayer) && uuid > 0 && _subscribers.ContainsKey(uuid))
					{
						int openGeneration = GetOpenGeneration(uuid);
						if (openGeneration > 0)
						{
							UpdateStorage(extPlayer, openGeneration, reconcile: false);
							extPlayer.UpdateMarketplaceFavourites(openGeneration);
							sw.Stop();
							if (sw.ElapsedMilliseconds >= 500)
							{
								Console.WriteLine($"[MarketPlace] Subscribe heavy uuid={uuid} ms={sw.ElapsedMilliseconds} prepareMs={elapsedPrepare} storage={storageCount}");
							}
						}
					}
				}
				catch (Exception arg2)
				{
					Console.WriteLine($"[MarketPlace] Subscribe heavy apply uuid={uuid}: {arg2}");
				}
			}, "Subscribe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3135).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 120000, TaskQueueWorkPolicy.ExecuteAll, "Subscribe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3108) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("MarketPlace subscribe heavy SetDefaultTask admit rejected");
		}
	}

	public static void UnSubscribe(ExtPlayer player)
	{
		int num = player?.GetUUID() ?? 0;
		if (num > 0 && _subscribers.TryRemove(num, out AppSession value) && value != null)
		{
			value.PendingPage = null;
			value.PageDeferScheduled = false;
			value.PageDeferToken++;
		}
		if (!(player != null) || !Main.SafeEntityExists(player))
		{
			return;
		}
		if (num > 0)
		{
			_openGeneration.AddOrUpdate(num, 1, (int _, int g) => g + 1);
		}
		ClientEvents.client_marketPlace_close(player);
	}

	public static int ReconcileMarketStorage(int uuid)
	{
		return ReconcileMarketStorage(uuid, NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(uuid));
	}

	public static int ReconcileMarketStorage(int uuid, MaxSlotsSnapshot limits)
	{
		return ReconcileMarketStorage(uuid, limits, purgeExpired: true);
	}

	public static int ReconcileMarketStorage(int uuid, MaxSlotsSnapshot limits, bool purgeExpired)
	{
		if (uuid <= 0)
		{
			return 0;
		}
		if (!_reconcilingUuids.TryAdd(uuid, 0))
		{
			_reconcileRequested[uuid] = 1;
			return 0;
		}
		int num = 0;
		byte value;
		try
		{
			do
			{
				_reconcileRequested.TryRemove(uuid, out value);
				if (!TryGetUserProfile(uuid, out UserProfile profile) || profile == null || !IsLiveProfile(profile))
				{
					return num;
				}
				long generation = profile.Generation;
				if (MarketProfilePersistenceQueue.GetGeneration(uuid) != generation)
				{
					return num;
				}
				if (purgeExpired)
				{
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await PurgeExpiredStorageItemsAsync(profile, persist: false).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (ReconcileMarketStorage(uuid, limits, purgeExpired: false) > 0 && _subscribers.ContainsKey(uuid))
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
								if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
								{
									UpdateStorage(playerByUUID, 0, reconcile: false);
								}
							}
						}, "ReconcileMarketStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3224).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReconcileMarketStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3220) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Manager admit rejected");
					}
					return num;
				}
				int num2 = 0;
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					return num;
				}
				num2 += AdoptOrphanMarketStorageItems(profile);
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					return num;
				}
				num2 += DeduplicateExpiredItemStorageEntries(profile);
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					return num;
				}
				List<StorageItem> list = CollectConflictingPropertyStorageItems(profile);
				if (list.Count > 0)
				{
					foreach (StorageItem item in list)
					{
						profile.RemoveItem(item, updateStorage: false, persist: false);
					}
					num2 += list.Count;
				}
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					return num;
				}
				num2 += MarketStorageSlots.TrimMarketStorageOverflow(uuid, limits, refreshUi: false);
				if (num2 > 0)
				{
					if (!IsLiveProfile(profile) || profile.Generation != generation)
					{
						return num;
					}
					EnqueuePersist(profile);
					num += num2;
				}
			}
			while (_reconcileRequested.TryRemove(uuid, out value));
			return num;
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] ReconcileMarketStorage uuid={uuid}: {arg}");
			return num;
		}
		finally
		{
			_reconcilingUuids.TryRemove(uuid, out value);
			if (_reconcileRequested.TryRemove(uuid, out value))
			{
				ReconcileMarketStorage(uuid, limits);
			}
		}
	}

	private static int DeduplicateExpiredItemStorageEntries(UserProfile profile)
	{
		if (profile?.Storage == null || profile.Storage.Count == 0)
		{
			return 0;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		int num = 0;
		Dictionary<string, StorageItem> dictionary = new Dictionary<string, StorageItem>(StringComparer.Ordinal);
		foreach (StorageItem item in profile.Storage.ToList())
		{
			if ((item.Type == LotType.Item || item.Type == LotType.Clothes) && !(item.EndDate <= nowMsk) && !string.IsNullOrEmpty(item.Data) && (!dictionary.TryGetValue(item.Data, out var value) || item.EndDate > value.EndDate))
			{
				dictionary[item.Data] = item;
			}
		}
		foreach (StorageItem item2 in profile.Storage.ToList())
		{
			if ((item2.Type == LotType.Item || item2.Type == LotType.Clothes) && !(item2.EndDate <= nowMsk) && !string.IsNullOrEmpty(item2.Data) && dictionary.TryGetValue(item2.Data, out var value2) && value2.Id != item2.Id)
			{
				profile.RemoveItem(item2, updateStorage: false, persist: false);
				num++;
			}
		}
		return num;
	}

	private static int AdoptOrphanMarketStorageItems(UserProfile profile)
	{
		if (profile == null || profile.Storage == null)
		{
			return 0;
		}
		string text = $"marketStorage_{profile.UUID}";
		try
		{
			NeptuneEvo.Chars.Repository.EnsureLoaded(text);
		}
		catch (Exception ex)
		{
			Console.WriteLine("[MarketPlace] EnsureLoaded " + text + ": " + ex.Message);
		}
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("marketStorage", out var value2) || value2 == null || value2.Count == 0)
		{
			return 0;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		HashSet<int> hashSet = new HashSet<int>();
		foreach (StorageItem item in profile.Storage)
		{
			if (!(item.EndDate <= nowMsk) && (item.Type == LotType.Item || item.Type == LotType.Clothes) && int.TryParse(item.Data, out var result) && result > 0)
			{
				hashSet.Add(result);
			}
		}
		int num = 0;
		DateTime endDate = ServerTime.NowMsk.AddDays(4.0);
		foreach (KeyValuePair<int, InventoryItemData> item2 in value2.ToList())
		{
			InventoryItemData value3 = item2.Value;
			if (value3 != null && value3.SqlId > 0 && value3.ItemId != ItemId.Debug && (Config.BlockedItemsForSale == null || !Config.BlockedItemsForSale.Contains(value3.ItemId)) && !hashSet.Contains(value3.SqlId) && Enum.IsDefined(typeof(ItemId), value3.ItemId))
			{
				LotType type = MarketStorageItems.ResolveItemClothesLotType(value3.ItemId);
				StorageItem storageItem = new StorageItem
				{
					Type = type,
					Data = value3.SqlId.ToString(),
					EndDate = endDate
				};
				storageItem.Id = ((profile.Storage.Count == 0) ? 1 : (profile.Storage.Max((StorageItem x) => x.Id) + 1));
				profile.Storage.Add(storageItem);
				hashSet.Add(value3.SqlId);
				num++;
			}
		}
		return num;
	}

	public static void OnMarketStorageItemPersisted(string locationName, string location, int index, InventoryItemData itemData)
	{
		if (!(location != "marketStorage") && itemData != null && itemData.SqlId > 0 && !string.IsNullOrEmpty(locationName) && locationName.StartsWith("marketStorage_", StringComparison.Ordinal) && int.TryParse(locationName.Substring("marketStorage_".Length), out var uuid) && uuid > 0)
		{
			if (IsMainThread())
			{
				Apply();
			}
			else
			{
				Trigger.SetMainTask(Apply, "OnMarketStorageItemPersisted", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3434);
			}
		}
		void Apply()
		{
			try
			{
				if (!MarketStorageItems.EnsureStorageMetaFromItem(uuid, itemData))
				{
					Console.WriteLine($"[MarketPlace] OnMarketStorageItemPersisted failed uuid={uuid} sqlId={itemData.SqlId} itemId={itemData.ItemId}");
				}
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] OnMarketStorageItemPersisted uuid={uuid}: {arg}");
			}
		}
	}

	public static void OnMarketStorageItemLeft(string locationName, int sqlId)
	{
		if (sqlId <= 0 || string.IsNullOrEmpty(locationName) || !locationName.StartsWith("marketStorage_", StringComparison.Ordinal) || !int.TryParse(locationName.Substring("marketStorage_".Length), out var uuid) || uuid <= 0)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			try
			{
				string sqlIdStr = sqlId.ToString();
				MutateProfileWarm(uuid, (UserProfile profile) =>
				{
					if (NeptuneEvo.Chars.Repository.GetItemDataBySqlId(locationName, "marketStorage", sqlId) == null)
					{
						List<StorageItem> list = profile.Storage?.Where((StorageItem x) => (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == sqlIdStr).ToList();
						if (list != null && list.Count != 0)
						{
							foreach (StorageItem item in list)
							{
								profile.RemoveItem(item, updateStorage: false, persist: false);
							}
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
							if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
							{
								UpdateStorage(playerByUUID);
							}
						}
					}
				}, "OnMarketStorageItemLeft sqlId=" + sqlIdStr);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] OnMarketStorageItemLeft uuid={uuid} sqlId={sqlId}: {arg}");
			}
		}, "OnMarketStorageItemLeft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3450);
	}

	private static List<StorageItem> CollectConflictingPropertyStorageItems(UserProfile profile)
	{
		List<StorageItem> list = new List<StorageItem>();
		HashSet<(LotType, string)> hashSet = new HashSet<(LotType, string)>();
		foreach (AuctionItem item in AuctionManager.AuctionItems.Values.ToList())
		{
			if (!string.IsNullOrEmpty(item.Data))
			{
				hashSet.Add((item.Type, item.Data));
			}
		}
		foreach (StorageItem item2 in profile.Storage.ToList())
		{
			int result;
			int result2;
			int hid;
			int result3;
			int ownerUuid;
			if (IsEstateStorageType(item2.Type) && !string.IsNullOrEmpty(item2.Data) && hashSet.Contains((item2.Type, item2.Data)))
			{
				list.Add(item2);
			}
			else if (item2.Type == LotType.Business && int.TryParse(item2.Data, out result))
			{
				if (!BusinessManager.BizList.TryGetValue(result, out NeptuneEvo.Core.Business value))
				{
					list.Add(item2);
				}
				else if (value.IsOwner())
				{
					list.Add(item2);
				}
			}
			else if (item2.Type == LotType.Atm && int.TryParse(item2.Data, out result2))
			{
				AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)result2);
				if (byId == null)
				{
					list.Add(item2);
				}
				else if (byId.IsOwner())
				{
					list.Add(item2);
				}
			}
			else if (item2.Type == LotType.House && int.TryParse(item2.Data, out hid))
			{
				House house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == hid);
				if (house == null)
				{
					list.Add(item2);
				}
				else if (house.IsOwned)
				{
					list.Add(item2);
				}
			}
			else if (item2.Type == LotType.Vehicle && int.TryParse(item2.Data, out result3) && VehicleManager.TryGetVehicleOwnerUuidBySqlId(result3, out ownerUuid) && ownerUuid > 0)
			{
				list.Add(item2);
			}
		}
		return list;
	}

	public static void PersistUserProfileStorage(UserProfile profile)
	{
		EnqueuePersist(profile);
	}

	public static (int profilesChanged, int itemsRemoved) ReconcileAllProfilesPropertyStorage()
	{
		if (BusinessManager.BizList.Count == 0 && HouseManager.Houses.Count == 0 && VehicleManager.VehicleNumbers.Count == 0)
		{
			Console.WriteLine("[MarketPlace] Storage reconcile skipped: property lists not loaded");
			return (profilesChanged: 0, itemsRemoved: 0);
		}
		int num = 0;
		int num2 = 0;
		foreach (int item in SnapshotPropertyStorageHolderUuids())
		{
			if (!TryGetUserProfile(item, out UserProfile profile) || profile == null || !IsLiveProfile(profile))
			{
				continue;
			}
			long generation = profile.Generation;
			if (MarketProfilePersistenceQueue.GetGeneration(profile.UUID) != generation)
			{
				continue;
			}
			List<StorageItem> list = CollectConflictingPropertyStorageItems(profile);
			if (list.Count == 0)
			{
				if (IsLiveProfile(profile) && profile.Generation == generation && MarketStorageSlots.TrimMarketStorageOverflow(profile.UUID) > 0)
				{
					num++;
				}
			}
			else
			{
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					continue;
				}
				foreach (StorageItem item2 in list)
				{
					profile.RemoveItem(item2, updateStorage: false, persist: false);
				}
				if (!IsLiveProfile(profile) || profile.Generation != generation)
				{
					continue;
				}
				num2 += list.Count;
				num++;
				EnqueuePersist(profile, deleteWhenEmpty: true);
				MarketStorageSlots.TrimMarketStorageOverflow(profile.UUID, refreshUi: false);
				ExtPlayer pl = Main.GetPlayerByUUID(profile.UUID);
				if (!(pl != null))
				{
					continue;
				}
				Trigger.SetMainTask(() =>
				{
					if (Main.SafeEntityExists(pl))
					{
						UpdateStorage(pl);
					}
				}, "ReconcileAllProfilesPropertyStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3598);
			}
		}
		if (num > 0)
		{
			Console.WriteLine($"[MarketPlace] Storage reconcile: {num} profiles, {num2} stale property slots removed");
		}
		return (profilesChanged: num, itemsRemoved: num2);
	}

	private static void CleanConflictingPropertyStorage(ExtPlayer player)
	{
		if (!TryGetUserProfile(player.GetUUID(), out UserProfile profile) || profile == null || !IsLiveProfile(profile))
		{
			return;
		}
		long generation = profile.Generation;
		List<StorageItem> list = CollectConflictingPropertyStorageItems(profile);
		foreach (StorageItem item in list)
		{
			profile.RemoveItem(item, updateStorage: false, persist: false);
		}
		if (list.Count > 0 && IsLiveProfile(profile) && profile.Generation == generation)
		{
			EnqueuePersist(profile, deleteWhenEmpty: true);
		}
	}

	private static void CleanInvalidStorageItems(ExtPlayer player)
	{
		if (!TryGetUserProfile(player.GetUUID(), out UserProfile profile))
		{
			return;
		}
		string text = $"marketStorage_{player.GetUUID()}";
		string text2 = "marketStorage";
		if (!NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text) || !NeptuneEvo.Chars.Repository.ItemsData[text].ContainsKey(text2) || NeptuneEvo.Chars.Repository.ItemsData[text][text2] == null)
		{
			return;
		}
		List<StorageItem> list = new List<StorageItem>();
		List<int> list2 = new List<int>();
		foreach (StorageItem item in profile.Storage)
		{
			if ((item.Type != LotType.Item && item.Type != LotType.Clothes) || !int.TryParse(item.Data, out var result) || result <= 0 || !NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text) || !NeptuneEvo.Chars.Repository.ItemsData[text].ContainsKey(text2))
			{
				continue;
			}
			InventoryItemData itemDataBySqlId = NeptuneEvo.Chars.Repository.GetItemDataBySqlId(text, text2, result);
			if (itemDataBySqlId != null && itemDataBySqlId.ItemId != ItemId.Debug && Enum.IsDefined(typeof(ItemId), itemDataBySqlId.ItemId))
			{
				continue;
			}
			list.Add(item);
			if (!NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text) || !NeptuneEvo.Chars.Repository.ItemsData[text].ContainsKey(text2))
			{
				continue;
			}
			foreach (KeyValuePair<int, InventoryItemData> item2 in NeptuneEvo.Chars.Repository.ItemsData[text][text2])
			{
				if (item2.Value.SqlId == result)
				{
					list2.Add(item2.Key);
					break;
				}
			}
		}
		foreach (StorageItem item3 in list)
		{
			profile.RemoveItem(item3, updateStorage: false, persist: false);
		}
		if (list.Count > 0)
		{
			PersistUserProfileStorage(profile);
		}
		foreach (int item4 in list2)
		{
			if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text) && NeptuneEvo.Chars.Repository.ItemsData[text].ContainsKey(text2) && NeptuneEvo.Chars.Repository.ItemsData[text][text2].TryGetValue(item4, out InventoryItemData value))
			{
				ItemId itemId = value.ItemId;
				InventoryItemData inventoryItemData = new InventoryItemData(value.SqlId, ItemId.Debug, value.Count, value.Data, item4);
				NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, text, text2, item4, new InventoryItemData());
				NeptuneEvo.Chars.Repository.ItemsData[text][text2].TryRemove(item4, out InventoryItemData _);
				string persistLoc = text;
				string persistLocation = text2;
				int persistSlot = item4;
				InventoryItemData persistTomb = inventoryItemData;
				ItemId persistOld = itemId;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await NeptuneEvo.Chars.Repository.UpdateSqlItemDataAsync(persistLoc, persistLocation, persistSlot, persistTomb, persistOld).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Console.WriteLine($"[MarketPlace] CleanInvalidStorageItems persist Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CleanInvalidStorageItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3709) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text) && NeptuneEvo.Chars.Repository.ItemsData[text].ContainsKey(text2) && NeptuneEvo.Chars.Repository.ItemsData[text][text2].Count < 1)
		{
			NeptuneEvo.Chars.Repository.ItemsData[text].TryRemove(text2, out ConcurrentDictionary<int, InventoryItemData> _);
		}
	}

	public static void UpdateStorage(ExtPlayer player, int openGen = 0, bool reconcile = true)
	{
		if (player == null)
		{
			return;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				UpdateStorage(player, openGen, reconcile);
			}, "UpdateStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3740);
		}
		else
		{
			if (!Main.SafeEntityExists(player))
			{
				return;
			}
			int uUID = player.GetUUID();
			int sendGen = ((openGen > 0) ? openGen : GetOpenGeneration(uUID));
			if ((uUID > 0 && sendGen <= 0) || (openGen > 0 && !IsOpenGenerationCurrent(uUID, openGen)) || (uUID > 0 && !IsOpenGenerationCurrent(uUID, sendGen)))
			{
				return;
			}
			List<string> vehiclesCarNumberToPlayer = VehicleManager.GetVehiclesCarNumberToPlayer(uUID);
			if (vehiclesCarNumberToPlayer != null && vehiclesCarNumberToPlayer.Count > 0 && vehiclesCarNumberToPlayer.Any((string n) => VehicleManager.NeedsVehicleLoadByNumber(n)))
			{
				int hopGen = sendGen;
				bool hopReconcile = reconcile;
				List<string> hopNumbers = vehiclesCarNumberToPlayer.ToList();
				Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					foreach (string item in hopNumbers)
					{
						await VehicleManager.EnsureVehicleLoadedAsync(item).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						UpdateStorage(live, hopGen, hopReconcile);
					}, "UpdateStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3766);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3762);
			}
			else if (uUID > 0 && !NeptuneEvo.Chars.Repository.IsLocationReady($"marketStorage_{uUID}"))
			{
				List<StorageItemDTO> items = Formatter.FormatStorage(player, new Dictionary<LotType, List<string>>(), player.GetPropertyOnEstate()) ?? new List<StorageItemDTO>();
				SendItemsInChunks(player, "storage", items, sendGen);
				string storageLocation = $"marketStorage_{uUID}";
				Trigger.SetBulkTask((CancellationToken _) =>
				{
					if (NeptuneEvo.Chars.Repository.TryEnsureLoaded(storageLocation))
					{
						UpdateStorage(player, sendGen, reconcile);
					}
					return Task.CompletedTask;
				}, null, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "UpdateStorage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3780);
			}
			else
			{
				if (reconcile && uUID > 0)
				{
					ReconcileMarketStorage(uUID, NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(uUID), purgeExpired: false);
				}
				CleanConflictingPropertyStorage(player);
				CleanInvalidStorageItems(player);
				List<StorageItemDTO> items2 = Formatter.FormatStorage(player, player.GetMarketPlaceStorage(), player.GetPropertyOnEstate()) ?? new List<StorageItemDTO>();
				SendItemsInChunks(player, "storage", items2, sendGen);
			}
		}
	}

	public static bool GetPlayerAppSession(ExtPlayer player, [NotNullWhen(true)] out AppSession? appSession)
	{
		appSession = null;
		if (player == null)
		{
			return false;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			throw new InvalidOperationException("GetPlayerAppSession requires Main");
		}
		if (!Main.SafeEntityExists(player))
		{
			return false;
		}
		int uUID = player.GetUUID();
		if (uUID > 0 && _subscribers.TryGetValue(uUID, out appSession))
		{
			return appSession != null;
		}
		return false;
	}

	public static List<ExtPlayer> GetPlayersInPage(string pageName)
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			throw new InvalidOperationException("GetPlayersInPage requires Main");
		}
		return (from x in _subscribers.ToList()
			where x.Value.Page == pageName
			select Main.GetPlayerByUUID(x.Key) into p
			where p != null && Main.SafeEntityExists(p)
			select p).ToList();
	}

	public static List<ExtPlayer> GetPlayersInLot(string pageName, int lotId)
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			throw new InvalidOperationException("GetPlayersInLot requires Main");
		}
		return (from x in _subscribers.ToList()
			where x.Value.Page == pageName && x.Value.SelectedLot == lotId
			select Main.GetPlayerByUUID(x.Key) into p
			where p != null && Main.SafeEntityExists(p)
			select p).ToList();
	}

	public static List<T> TakeListPage<T>(List<T> items, int listPage, out int totalCount)
	{
		if (items == null)
		{
			items = new List<T>();
		}
		totalCount = items.Count;
		if (totalCount == 0)
		{
			return items;
		}
		if (listPage < 1)
		{
			listPage = 1;
		}
		int num = (totalCount + 120 - 1) / 120;
		if (listPage > num)
		{
			listPage = num;
		}
		return items.Skip((listPage - 1) * 120).Take(120).ToList();
	}

	private static int ClampListPage(int listPage, int totalCount)
	{
		if (listPage < 1)
		{
			listPage = 1;
		}
		if (totalCount <= 0)
		{
			return 1;
		}
		int num = Math.Max(1, (totalCount + 120 - 1) / 120);
		if (listPage > num)
		{
			listPage = num;
		}
		return listPage;
	}

	private static int ResolveListPage(ExtPlayer player, int listPage)
	{
		if (listPage >= 1)
		{
			return listPage;
		}
		if (player != null && player.GetMarketPlaceSession(out AppSession appSession) && appSession.ListPage > 0)
		{
			return appSession.ListPage;
		}
		return 1;
	}

	public static void SendItemsInChunks<T>(ExtPlayer player, string targetType, List<T> items, int openGen = 0, int listPage = -1, int? totalCount = null)
	{
		if (player == null)
		{
			return;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				SendItemsInChunks(player, targetType, items, openGen, listPage, totalCount);
			}, "SendItemsInChunks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3880);
		}
		else
		{
			if (!Main.SafeEntityExists(player))
			{
				return;
			}
			int uUID = player.GetUUID();
			if (!IsOpenGenerationCurrent(uUID, openGen))
			{
				return;
			}
			if (items == null)
			{
				items = new List<T>();
			}
			listPage = ResolveListPage(player, listPage);
			List<T> source;
			int totalCount2;
			if (totalCount.HasValue)
			{
				source = items;
				totalCount2 = totalCount.Value;
				listPage = ClampListPage(listPage, totalCount2);
			}
			else
			{
				source = TakeListPage(items, listPage, out totalCount2);
				listPage = ClampListPage(listPage, totalCount2);
			}
			List<List<T>> list = (from x in source.Select((T item, int index) => new { item, index })
				group x by x.index / 55 into g
				select g.Select(x => x.item).ToList()).ToList();
			if (list.Count == 0)
			{
				list.Add(new List<T>());
			}
			JsonSerializerSettings settings = new JsonSerializerSettings
			{
				NullValueHandling = NullValueHandling.Ignore
			};
			int value = ((openGen > 0) ? openGen : GetOpenGeneration(uUID));
			for (int num = 0; num < list.Count; num++)
			{
				if (!IsOpenGenerationCurrent(uUID, (openGen > 0) ? openGen : 0) && openGen > 0)
				{
					break;
				}
				string a = JsonConvert.SerializeObject(new
				{
					i = list[num],
					p = listPage,
					s = 120,
					t = totalCount2
				}, settings);
				ClientEvents.client_marketPlace_setItemsChunk(player, targetType, a, num, list.Count, value);
			}
		}
	}

	private static bool TryFavouriteLookupId(MarketItem item, out int id)
	{
		id = item.Id;
		if (item.Type != LotType.Clothes && item.Type != LotType.Item)
		{
			return true;
		}
		string[] array = item.Data?.Split("@@");
		if (array == null || array.Length < 3 || !int.TryParse(array[0], out id))
		{
			return false;
		}
		return true;
	}

	public static void SetPage(ExtPlayer player, string pageName, bool forceRefresh = false, int openGen = 0, int listPage = -1)
	{
		if (player == null)
		{
			return;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				SetPage(player, pageName, forceRefresh, openGen, listPage);
			}, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3953);
		}
		else
		{
			if (!Main.SafeEntityExists(player) || !player.GetMarketPlaceSession(out AppSession appSession))
			{
				return;
			}
			if (listPage < 1)
			{
				listPage = ((appSession.ListPage <= 0) ? 1 : appSession.ListPage);
			}
			if (!forceRefresh)
			{
				DateTime nowMsk = ServerTime.NowMsk;
				double totalMilliseconds = (nowMsk - appSession.LastPageAtUtc).TotalMilliseconds;
				if (totalMilliseconds < 1000.0)
				{
					if (string.Equals(appSession.Page, pageName, StringComparison.Ordinal) && appSession.ListPage == listPage && string.IsNullOrEmpty(appSession.PendingPage))
					{
						if (string.Equals(pageName, "storage", StringComparison.Ordinal) || string.Equals(pageName, "create", StringComparison.Ordinal))
						{
							UpdateStorage(player, openGen, reconcile: false);
						}
						return;
					}
					appSession.PendingPage = pageName;
					appSession.PendingListPage = listPage;
					if (appSession.PageDeferScheduled)
					{
						return;
					}
					appSession.PageDeferScheduled = true;
					int token = ++appSession.PageDeferToken;
					int num = (int)Math.Ceiling(1000.0 - totalMilliseconds);
					if (num < 1)
					{
						num = 1;
					}
					int playerId = player.Value;
					int gen = player.SessionData?.SessionGeneration ?? 0;
					bool requireGen = player.SessionData != null;
					Timers.StartOnce(num, () =>
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
								{
									FulfillPendingPage(player2, token);
								}
							}
							catch (Exception arg)
							{
								Console.WriteLine($"[MarketPlace] FulfillPendingPage: {arg}");
							}
						}, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3993);
					}, isnapitask: true, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 3993);
					return;
				}
				if (string.Equals(appSession.Page, pageName, StringComparison.Ordinal) && appSession.ListPage == listPage)
				{
					if (string.Equals(pageName, "storage", StringComparison.Ordinal) || string.Equals(pageName, "create", StringComparison.Ordinal))
					{
						UpdateStorage(player, openGen, reconcile: false);
					}
					return;
				}
				appSession.LastPageAtUtc = nowMsk;
			}
			else
			{
				appSession.LastPageAtUtc = ServerTime.NowMsk;
			}
			appSession.PendingPage = null;
			appSession.PendingListPage = 1;
			appSession.PageDeferScheduled = false;
			appSession.PageDeferToken++;
			appSession.Page = pageName;
			appSession.ListPage = listPage;
			string text = pageName;
			if (text == null)
			{
				return;
			}
			LotType lotType;
			List<MarketItem> items;
			ExtPlayer livePlayer;
			int liveOpenGen;
			switch (text.Length)
			{
			case 7:
				switch (text[5])
				{
				case 'o':
					if (text == "auction")
					{
						AuctionManager.SetItems(player, openGen);
					}
					return;
				case 'l':
					break;
				case 'c':
					goto IL_037a;
				case 'g':
					goto IL_038c;
				case 'e':
				{
					if (!(text == "clothes"))
					{
						return;
					}
					List<MarketItem> list3 = new List<MarketItem>();
					foreach (MarketItem value in MarketItems.Values)
					{
						if (value != null && value.Type == LotType.Clothes)
						{
							list3.Add(value);
						}
					}
					SendItemsInChunks(player, "inventory", Formatter.CreateMarketGroupDTO(list3) ?? new List<MarketItemGroupDTO>(), openGen);
					return;
				}
				default:
					return;
				}
				if (!(text == "vehicle"))
				{
					break;
				}
				goto IL_0437;
			case 5:
				if (!(text == "house"))
				{
					break;
				}
				goto IL_0437;
			case 8:
				if (!(text == "business"))
				{
					break;
				}
				goto IL_0437;
			case 3:
				if (!(text == "atm"))
				{
					break;
				}
				goto IL_0437;
			case 14:
			{
				if (!(text == "advertisements"))
				{
					break;
				}
				int uUID = player.GetUUID();
				List<MarketItem> items2 = new List<MarketItem>();
				foreach (MarketItem value2 in MarketItems.Values)
				{
					if (value2 != null && value2.Owner == uUID)
					{
						items2.Add(value2);
					}
				}
				ExtPlayer livePlayer3 = player;
				int liveOpenGen3 = openGen;
				Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					List<MarketLotDTO> dto = Formatter.CreateMarketDTO(items2);
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(livePlayer3))
						{
							SendItemsInChunks(livePlayer3, "main", dto, liveOpenGen3);
						}
					}, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4078);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4075);
				break;
			}
			case 6:
				if (!(text == "create"))
				{
					break;
				}
				goto IL_05ab;
			case 10:
			{
				if (!(text == "favourites"))
				{
					break;
				}
				List<FavouriteDataDTO> list2 = TakeListPage(player.GetMarketplaceFavouriteItems(), listPage, out var totalCount);
				listPage = ClampListPage(listPage, totalCount);
				appSession.ListPage = listPage;
				HashSet<int> hashSet = new HashSet<int>();
				HashSet<int> hashSet2 = new HashSet<int>();
				HashSet<int> hashSet3 = new HashSet<int>();
				foreach (FavouriteDataDTO item in list2)
				{
					if (item != null && item.Type != null)
					{
						if (item.Type == "auction")
						{
							hashSet2.Add(item.Id);
						}
						else if (item.Type == "item" || item.Type == "clothes")
						{
							hashSet3.Add(item.Id);
						}
						else
						{
							hashSet.Add(item.Id);
						}
					}
				}
				List<MarketItem> marketItems = new List<MarketItem>();
				List<AuctionItem> auctionItems = new List<AuctionItem>();
				List<MarketItem> inventoryItems = new List<MarketItem>();
				foreach (MarketItem value3 in MarketItems.Values)
				{
					if (value3 != null)
					{
						if (hashSet.Contains(value3.Id))
						{
							marketItems.Add(value3);
						}
						if ((value3.Type == LotType.Item || value3.Type == LotType.Clothes) && TryFavouriteLookupId(value3, out var id) && hashSet3.Contains(id))
						{
							inventoryItems.Add(value3);
						}
					}
				}
				foreach (AuctionItem value4 in AuctionManager.AuctionItems.Values)
				{
					if (value4 != null && hashSet2.Contains(value4.Id))
					{
						auctionItems.Add(value4);
					}
				}
				ExtPlayer livePlayer2 = player;
				int liveOpenGen2 = openGen;
				int liveListPage = listPage;
				int liveTotalFav = totalCount;
				List<FavouriteDataDTO> favPageRefs = list2;
				Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					List<MarketLotDTO> marketDto = Formatter.CreateMarketDTO(marketItems);
					List<AuctionItemDTO> auctionDto = AuctionManager.GetAuctionItemDTOs(auctionItems);
					List<MarketItemGroupDTO> inventoryDto = Formatter.CreateMarketGroupDTO(inventoryItems) ?? new List<MarketItemGroupDTO>();
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(livePlayer2))
						{
							SendItemsInChunks(livePlayer2, "main", marketDto, liveOpenGen2, liveListPage, liveTotalFav);
							SendItemsInChunks(livePlayer2, "auction", auctionDto, liveOpenGen2, liveListPage, liveTotalFav);
							SendItemsInChunks(livePlayer2, "inventory", inventoryDto, liveOpenGen2, liveListPage, liveTotalFav);
							SendItemsInChunks(livePlayer2, "favourites", favPageRefs, liveOpenGen2, liveListPage, liveTotalFav);
						}
					}, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4143);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4138);
				break;
			}
			case 4:
			{
				if (!(text == "item"))
				{
					break;
				}
				List<MarketItem> list = new List<MarketItem>();
				foreach (MarketItem value5 in MarketItems.Values)
				{
					if (value5 != null && value5.Type == LotType.Item)
					{
						list.Add(value5);
					}
				}
				SendItemsInChunks(player, "inventory", Formatter.CreateMarketGroupDTO(list) ?? new List<MarketItemGroupDTO>(), openGen);
				break;
			}
			case 9:
			case 11:
			case 12:
			case 13:
				break;
				IL_037a:
				if (!(text == "service"))
				{
					break;
				}
				goto IL_0437;
				IL_0437:
				lotType = Formatter.GetLotType(pageName);
				items = new List<MarketItem>();
				foreach (MarketItem value6 in MarketItems.Values)
				{
					if (value6 != null && value6.Type == lotType)
					{
						items.Add(value6);
					}
				}
				livePlayer = player;
				liveOpenGen = openGen;
				Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					List<MarketLotDTO> dto = Formatter.CreateMarketDTO(items);
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(livePlayer))
						{
							SendItemsInChunks(livePlayer, "main", dto, liveOpenGen);
						}
					}, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4054);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4051);
				break;
				IL_038c:
				if (!(text == "storage"))
				{
					break;
				}
				goto IL_05ab;
				IL_05ab:
				UpdateStorage(player, openGen, reconcile: false);
				break;
			}
		}
	}

	private static void FulfillPendingPage(ExtPlayer player, int token)
	{
		if (!(player == null) && Main.SafeEntityExists(player) && player.GetMarketPlaceSession(out AppSession appSession) && appSession.PageDeferToken == token)
		{
			appSession.PageDeferScheduled = false;
			string pendingPage = appSession.PendingPage;
			int pendingListPage = appSession.PendingListPage;
			appSession.PendingPage = null;
			appSession.PendingListPage = 1;
			if (!string.IsNullOrEmpty(pendingPage))
			{
				SetPage(player, pendingPage, forceRefresh: true, 0, pendingListPage);
			}
		}
	}

	public static void UpdatePage(string page)
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				UpdatePage(page);
			}, "UpdatePage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4207);
			return;
		}
		List<ExtPlayer> playersInPage = GetPlayersInPage(page);
		if (playersInPage == null || !playersInPage.Any())
		{
			return;
		}
		playersInPage.ForEach((ExtPlayer player) =>
		{
			if (player != null && Main.SafeEntityExists(player))
			{
				SetPage(player, page, forceRefresh: true);
			}
		});
	}

	public static void UpdateItem(string type, LotType lotType, int id)
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				UpdateItem(type, lotType, id);
			}, "UpdateItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4225);
			return;
		}
		string liveType = type;
		LotType liveLotType = lotType;
		int liveId = id;
		Trigger.SetDefaultTask((CancellationToken ct) =>
		{
			object obj = null;
			try
			{
				string text = liveType;
				if (!(text == "auction"))
				{
					if (text == "main")
					{
						obj = new MarketLotDTO(liveId, liveLotType);
					}
				}
				else
				{
					obj = new AuctionItemDTO(liveId, liveLotType);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[MarketPlace] UpdateItem DTO failed type={liveType} id={liveId}: {ex.Message}");
				return Task.CompletedTask;
			}
			if (obj == null)
			{
				return Task.CompletedTask;
			}
			object payload = obj;
			Trigger.SetMainTask(() =>
			{
				((liveType == "auction") ? GetPlayersInPage("auction") : GetPlayersInPage(liveLotType.ToString().ToLower())).ForEach((ExtPlayer player) =>
				{
					if (player != null && Main.SafeEntityExists(player))
					{
						ClientEvents.client_marketPlace_updateItem(player, liveType, liveId, EventJson.Of(EventJson.From<ClientmarketPlaceUpdateItemA2Payload>(payload)));
					}
				});
			}, "UpdateItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4257);
			return Task.CompletedTask;
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Manager.cs", 4232);
	}
}
