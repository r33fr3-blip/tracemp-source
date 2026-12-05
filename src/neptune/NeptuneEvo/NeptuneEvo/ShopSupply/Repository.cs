using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.ShopSupply;

public static class Repository
{
	public const string ShopTypeVehicle = "vehicle";

	public const string ShopTypeClothes = "clothes";

	public const int UnlimitedStock = -1;

	private static readonly nLog Log = new nLog("ShopSupply.Repository");

	private static readonly ConcurrentDictionary<string, int> StockCache = new ConcurrentDictionary<string, int>();

	private static readonly ConcurrentDictionary<string, uint> SupplyConfig = new ConcurrentDictionary<string, uint>();

	private static readonly ConcurrentDictionary<int, ExtPlayer> PremiumClothesViewers = new ConcurrentDictionary<int, ExtPlayer>();

	private static readonly ConcurrentDictionary<int, ExtPlayer> PremiumAutoshopViewers = new ConcurrentDictionary<int, ExtPlayer>();

	private static long _currentPeriodId;

	private static bool _initialized;

	public static bool IsFeatureEnabled()
	{
		return FunctionsAccess.IsWorking("shopsupply");
	}

	public static string VehicleItemKey(string vehId)
	{
		return "veh:" + vehId.ToLower();
	}

	public static string ClothesItemKey(bool gender, ClothesComponent component, int id)
	{
		return $"cloth:{(gender ? 1 : 0)}:{component}:{id}";
	}

	public static long GetCurrentDeliveryPeriodId()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime dateTime = nowMsk.Date;
		while (dateTime.DayOfWeek != DayOfWeek.Friday)
		{
			dateTime = dateTime.AddDays(-1.0);
		}
		dateTime = dateTime.AddHours(18.0);
		if (nowMsk < dateTime)
		{
			dateTime = dateTime.AddDays(-7.0);
		}
		return ToUnixMsk(dateTime);
	}

	public static long GetNextDeliveryUnixMsk()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime dateTime = nowMsk.Date;
		while (dateTime.DayOfWeek != DayOfWeek.Friday)
		{
			dateTime = dateTime.AddDays(1.0);
		}
		dateTime = dateTime.AddHours(18.0);
		if (nowMsk >= dateTime)
		{
			dateTime = dateTime.AddDays(7.0);
		}
		return ToUnixMsk(dateTime);
	}

	private static long ToUnixMsk(DateTime mskLocalWall)
	{
		return new DateTimeOffset(DateTime.SpecifyKind(mskLocalWall, DateTimeKind.Unspecified), TimeSpan.FromHours(3.0)).ToUnixTimeSeconds();
	}

	public static void EnsureCurrentPeriod()
	{
		if (!IsFeatureEnabled())
		{
			return;
		}
		try
		{
			ReloadSupplyConfig();
			long periodId = GetCurrentDeliveryPeriodId();
			if (_initialized && _currentPeriodId == periodId && StockCache.Count > 0)
			{
				SyncMissingSupplyItems(periodId);
				return;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			List<ShopSupplyStocks> list = serverBD.ShopSupplyStock.Where((ShopSupplyStocks r) => r.DeliveryPeriodId == periodId).ToList();
			if (list.Count > 0)
			{
				StockCache.Clear();
				foreach (ShopSupplyStocks item in list)
				{
					string key = CacheKey(item.ShopType, item.ItemKey);
					StockCache[key] = (int)item.Remaining;
				}
				_currentPeriodId = periodId;
				_initialized = true;
				Log.Write($"Shop supply loaded from DB: period={periodId}, items={list.Count}");
				SyncMissingSupplyItems(periodId);
			}
			else
			{
				RestockAll(notifyChat: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureCurrentPeriod Exception: {arg}");
		}
	}

	private static void SyncMissingSupplyItems(long periodId)
	{
		if (SupplyConfig.Count == 0)
		{
			return;
		}
		try
		{
			DateTime now = DateTime.Now;
			List<ShopSupplyStocks> list = new List<ShopSupplyStocks>();
			foreach (KeyValuePair<string, uint> item in SupplyConfig)
			{
				string shopType = (item.Key.StartsWith("veh:") ? "vehicle" : "clothes");
				string key = CacheKey(shopType, item.Key);
				if (!StockCache.ContainsKey(key))
				{
					list.Add(new ShopSupplyStocks
					{
						ShopType = shopType,
						ItemKey = item.Key,
						Remaining = item.Value,
						DeliveryPeriodId = periodId,
						UpdatedAt = now
					});
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			List<ShopSupplyStocks> list2 = serverBD.ShopSupplyStock.Where((ShopSupplyStocks r) => r.DeliveryPeriodId == periodId).ToList();
			HashSet<string> existingKeys = new HashSet<string>(list2.Select((ShopSupplyStocks r) => CacheKey(r.ShopType, r.ItemKey)));
			foreach (ShopSupplyStocks item2 in list2)
			{
				string key2 = CacheKey(item2.ShopType, item2.ItemKey);
				if (!StockCache.ContainsKey(key2))
				{
					StockCache[key2] = (int)item2.Remaining;
				}
			}
			List<ShopSupplyStocks> list3 = list.Where((ShopSupplyStocks row) => !existingKeys.Contains(CacheKey(row.ShopType, row.ItemKey))).ToList();
			if (list3.Count <= 0)
			{
				return;
			}
			serverBD.BulkCopy(list3);
			foreach (ShopSupplyStocks item3 in list3)
			{
				StockCache[CacheKey(item3.ShopType, item3.ItemKey)] = (int)item3.Remaining;
			}
			Log.Write($"Shop supply synced missing items: period={periodId}, added={list3.Count}");
		}
		catch (Exception arg)
		{
			Log.Write($"SyncMissingSupplyItems Exception: {arg}");
		}
	}

	public static void ReloadSupplyConfig()
	{
		SupplyConfig.Clear();
		foreach (KeyValuePair<string, BusinessManager.VehInfoData> vehInfosDatum in BusinessManager.VehInfosData)
		{
			BusinessManager.VehInfoData value = vehInfosDatum.Value;
			if (value.salon == BusinessManager.AutoSaloType.MotorsDonate && value.price > 0 && value.Supply.HasValue)
			{
				SupplyConfig[VehicleItemKey(vehInfosDatum.Key)] = value.Supply.Value;
			}
		}
		foreach (KeyValuePair<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentDatum in ClothesComponents.ClothesComponentData)
		{
			bool key = clothesComponentDatum.Key;
			foreach (KeyValuePair<ClothesComponent, ConcurrentDictionary<int, ClothesData>> item in clothesComponentDatum.Value)
			{
				foreach (KeyValuePair<int, ClothesData> item2 in item.Value)
				{
					ClothesData value2 = item2.Value;
					if (value2.IsLeopold && value2.Supply.HasValue)
					{
						string key2 = ClothesItemKey(key, item.Key, item2.Key);
						SupplyConfig[key2] = value2.Supply.Value;
					}
				}
			}
		}
	}

	public static void TryRunScheduledRestock()
	{
		if (!IsFeatureEnabled())
		{
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if (nowMsk.DayOfWeek == DayOfWeek.Friday)
		{
			DateTime planned = nowMsk.Date.AddHours(18.0);
			if (Schedule.Due("shopsupply.restock", planned, nowMsk))
			{
				RestockAll(notifyChat: true, notifyPlayers: true);
			}
		}
	}

	public static void RestockAll(bool notifyChat, bool notifyPlayers = false)
	{
		if (!IsFeatureEnabled())
		{
			return;
		}
		try
		{
			ReloadSupplyConfig();
			long currentDeliveryPeriodId = GetCurrentDeliveryPeriodId();
			DateTime now = DateTime.Now;
			Dictionary<string, uint> dictionary = new Dictionary<string, uint>();
			if (_initialized && StockCache.Count > 0)
			{
				foreach (KeyValuePair<string, uint> item in SupplyConfig)
				{
					string key = CacheKey(item.Key.StartsWith("veh:") ? "vehicle" : "clothes", item.Key);
					if (StockCache.TryGetValue(key, out var value) && value > item.Value)
					{
						dictionary[item.Key] = (uint)(value - item.Value);
					}
				}
			}
			else
			{
				try
				{
					using ServerBD serverBD = ServerDb.OpenMain();
					foreach (ShopSupplyStocks item2 in serverBD.ShopSupplyStock.ToList())
					{
						if (SupplyConfig.TryGetValue(item2.ItemKey, out var value2) && item2.Remaining > value2)
						{
							dictionary[item2.ItemKey] = item2.Remaining - value2;
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"RestockAll read excess Exception: {arg}");
				}
			}
			List<ShopSupplyStocks> list = new List<ShopSupplyStocks>();
			foreach (KeyValuePair<string, uint> item3 in SupplyConfig)
			{
				string shopType = (item3.Key.StartsWith("veh:") ? "vehicle" : "clothes");
				uint num = item3.Value;
				if (dictionary.TryGetValue(item3.Key, out var value3))
				{
					num += value3;
				}
				list.Add(new ShopSupplyStocks
				{
					ShopType = shopType,
					ItemKey = item3.Key,
					Remaining = num,
					DeliveryPeriodId = currentDeliveryPeriodId,
					UpdatedAt = now
				});
			}
			using (ServerBD serverBD2 = ServerDb.OpenMain())
			{
				serverBD2.ShopSupplyStock.Delete();
				if (list.Count > 0)
				{
					serverBD2.BulkCopy(list);
				}
			}
			StockCache.Clear();
			foreach (ShopSupplyStocks item4 in list)
			{
				StockCache[CacheKey(item4.ShopType, item4.ItemKey)] = (int)item4.Remaining;
			}
			_currentPeriodId = currentDeliveryPeriodId;
			_initialized = true;
			Log.Write($"Shop supply restock: period={currentDeliveryPeriodId}, items={list.Count}");
			BroadcastRestockToViewers();
			if (!(notifyChat | notifyPlayers))
			{
				return;
			}
			Trigger.SetMainTask(() =>
			{
				if (notifyChat)
				{
					NAPI.Chat.SendChatMessageToAll("!{#ffcc00}Новый завоз в премиум-магазинах! Проверьте автосалон и магазин одежды.");
				}
				if (notifyPlayers)
				{
					NotifyAllPlayersRestock();
				}
			}, "RestockAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ShopSupply\\Repository.cs", 331);
		}
		catch (Exception arg2)
		{
			Log.Write($"RestockAll Exception: {arg2}");
		}
	}

	private static void NotifyAllPlayersRestock()
	{
		try
		{
			string text = LangFunc.GetText(LangType.Ru, DataName.ShopSupplyRestockNotify);
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!(player == null) && player.IsCharacterData())
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, text, ServerTime.NowMsk);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyAllPlayersRestock Exception: {arg}");
		}
	}

	private static string CacheKey(string shopType, string itemKey)
	{
		return shopType + ":" + itemKey;
	}

	public static bool IsLimited(string shopType, string itemKey)
	{
		return SupplyConfig.ContainsKey(itemKey);
	}

	public static int GetRemaining(string shopType, string itemKey)
	{
		if (!IsLimited(shopType, itemKey))
		{
			return -1;
		}
		string key = CacheKey(shopType, itemKey);
		if (!StockCache.TryGetValue(key, out var value))
		{
			return 0;
		}
		return value;
	}

	public static int GetVehicleRemaining(string vehId)
	{
		return GetRemaining("vehicle", VehicleItemKey(vehId));
	}

	public static int GetClothesRemaining(bool gender, ClothesComponent component, int id)
	{
		return GetRemaining("clothes", ClothesItemKey(gender, component, id));
	}

	public static bool TryDecrement(string shopType, string itemKey)
	{
		if (!IsFeatureEnabled())
		{
			return true;
		}
		if (!IsLimited(shopType, itemKey))
		{
			return true;
		}
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			if (serverBD.ShopSupplyStock.Where((ShopSupplyStocks r) => r.ShopType == shopType && r.ItemKey == itemKey && r.Remaining > 0u).Set((ShopSupplyStocks r) => r.Remaining, (ShopSupplyStocks r) => r.Remaining - 1u).Set((ShopSupplyStocks r) => r.UpdatedAt, DateTime.Now)
				.Update() <= 0)
			{
				return false;
			}
			SyncCacheFromDb(shopType, itemKey);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryDecrement Exception: {arg}");
			return false;
		}
	}

	public static bool TryIncrement(string shopType, string itemKey)
	{
		if (!IsFeatureEnabled() || !IsLimited(shopType, itemKey))
		{
			return true;
		}
		try
		{
			if (!SupplyConfig.TryGetValue(itemKey, out var value))
			{
				return false;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			ShopSupplyStocks shopSupplyStocks = serverBD.ShopSupplyStock.FirstOrDefault((ShopSupplyStocks r) => r.ShopType == shopType && r.ItemKey == itemKey);
			if (shopSupplyStocks == null)
			{
				return false;
			}
			if (shopSupplyStocks.Remaining >= value)
			{
				return true;
			}
			serverBD.ShopSupplyStock.Where((ShopSupplyStocks r) => r.ShopType == shopType && r.ItemKey == itemKey).Set((ShopSupplyStocks r) => r.Remaining, (ShopSupplyStocks r) => r.Remaining + 1u).Set((ShopSupplyStocks r) => r.UpdatedAt, DateTime.Now)
				.Update();
			SyncCacheFromDb(shopType, itemKey);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryIncrement Exception: {arg}");
			return false;
		}
	}

	private static void SyncCacheFromDb(string shopType, string itemKey)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			ShopSupplyStocks shopSupplyStocks = serverBD.ShopSupplyStock.FirstOrDefault((ShopSupplyStocks r) => r.ShopType == shopType && r.ItemKey == itemKey);
			if (shopSupplyStocks != null)
			{
				StockCache[CacheKey(shopType, itemKey)] = (int)shopSupplyStocks.Remaining;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncCacheFromDb Exception: {arg}");
		}
	}

	public static bool TryDecrementVehicle(string vehId)
	{
		return TryDecrement("vehicle", VehicleItemKey(vehId));
	}

	public static bool TryIncrementVehicle(string vehId)
	{
		return TryIncrement("vehicle", VehicleItemKey(vehId));
	}

	public static bool TryDecrementClothes(bool gender, ClothesComponent component, int id)
	{
		return TryDecrement("clothes", ClothesItemKey(gender, component, id));
	}

	public static bool TryIncrementClothes(bool gender, ClothesComponent component, int id)
	{
		return TryIncrement("clothes", ClothesItemKey(gender, component, id));
	}

	public static void RestoreVehicleStock(string vehId)
	{
		if (IsFeatureEnabled() && TryIncrementVehicle(vehId))
		{
			BroadcastVehicleStockUpdate(vehId, GetVehicleRemaining(vehId));
		}
	}

	public static void RestoreClothesStock(bool gender, ClothesComponent component, int id, string category)
	{
		if (IsFeatureEnabled() && TryIncrementClothes(gender, component, id))
		{
			BroadcastClothesStockUpdate(category, id, GetClothesRemaining(gender, component, id));
		}
	}

	public static bool AddBonusVehicleStock(string vehId)
	{
		if (!IsFeatureEnabled())
		{
			return false;
		}
		string itemKey = VehicleItemKey(vehId);
		if (!SupplyConfig.ContainsKey(itemKey))
		{
			return false;
		}
		try
		{
			EnsureCurrentPeriod();
			long currentPeriodId = _currentPeriodId;
			DateTime now = DateTime.Now;
			using ServerBD serverBD = ServerDb.OpenMain();
			if (serverBD.ShopSupplyStock.FirstOrDefault((ShopSupplyStocks r) => r.ShopType == "vehicle" && r.ItemKey == itemKey) == null)
			{
				serverBD.Insert(new ShopSupplyStocks
				{
					ShopType = "vehicle",
					ItemKey = itemKey,
					Remaining = 1u,
					DeliveryPeriodId = currentPeriodId,
					UpdatedAt = now
				});
			}
			else
			{
				serverBD.ShopSupplyStock.Where((ShopSupplyStocks r) => r.ShopType == "vehicle" && r.ItemKey == itemKey).Set((ShopSupplyStocks r) => r.Remaining, (ShopSupplyStocks r) => r.Remaining + 1u).Set((ShopSupplyStocks r) => r.UpdatedAt, now)
					.Update();
			}
			SyncCacheFromDb("vehicle", itemKey);
			BroadcastVehicleStockUpdate(vehId, GetVehicleRemaining(vehId));
			Log.Write($"AddBonusVehicleStock: {vehId} -> {GetVehicleRemaining(vehId)}");
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"AddBonusVehicleStock Exception: {arg}");
			return false;
		}
	}

	public static List<string> FilterVehicleCatalog(IEnumerable<string> vehIds)
	{
		EnsureCurrentPeriod();
		return vehIds.ToList();
	}

	public static Dictionary<string, List<ClientshopOpenA3Item>> BuildPremiumClothesPriceList(bool gender, IEnumerable<string> categories)
	{
		EnsureCurrentPeriod();
		Dictionary<string, List<ClientshopOpenA3Item>> dictionary = new Dictionary<string, List<ClientshopOpenA3Item>>();
		Dictionary<string, List<ClothesShopPriceRow>> clothesComponentShopData = ClothesComponents.GetClothesComponentShopData(gender, isLeopold: true);
		if (clothesComponentShopData == null || clothesComponentShopData.Count == 0)
		{
			return dictionary;
		}
		foreach (string category in categories)
		{
			if (!clothesComponentShopData.TryGetValue(category, out var value) || value.Count == 0 || !Enum.TryParse(typeof(ClothesComponent), category, ignoreCase: true, out object result) || !(result is ClothesComponent component))
			{
				continue;
			}
			List<ClientshopOpenA3Item> list = new List<ClientshopOpenA3Item>();
			foreach (ClothesShopPriceRow item in value)
			{
				if (item != null)
				{
					int clothesRemaining = GetClothesRemaining(gender, component, item.Id);
					list.Add(new ClientshopOpenA3Item
					{
						id = item.Id,
						price = item.Price,
						stock = clothesRemaining,
						currencyType = ClothesComponents.CurrencyTypeName(item.CurrencyType)
					});
				}
			}
			if (list.Count > 0)
			{
				dictionary[category] = list;
			}
		}
		return dictionary;
	}

	public static void RegisterPremiumClothesViewer(ExtPlayer player)
	{
		if (!(player == null))
		{
			PremiumClothesViewers[player.Value] = player;
		}
	}

	public static bool IsPremiumClothesViewer(ExtPlayer player)
	{
		if (player != null)
		{
			return PremiumClothesViewers.ContainsKey(player.Value);
		}
		return false;
	}

	public static void UnregisterPremiumClothesViewer(ExtPlayer player)
	{
		if (!(player == null))
		{
			PremiumClothesViewers.TryRemove(player.Value, out ExtPlayer _);
		}
	}

	public static void BroadcastClothesStockUpdate(string category, int id, int remaining)
	{
		KeyValuePair<int, ExtPlayer>[] array = PremiumClothesViewers.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, ExtPlayer> keyValuePair = array[i];
			ExtPlayer value = keyValuePair.Value;
			if (value == null || !value.IsCharacterData())
			{
				PremiumClothesViewers.TryRemove(keyValuePair.Key, out ExtPlayer _);
			}
			else
			{
				ClientEvents.client_shop_supplyStock(value, category, id, remaining);
			}
		}
	}

	public static void RegisterPremiumAutoshopViewer(ExtPlayer player)
	{
		if (!(player == null))
		{
			PremiumAutoshopViewers[player.Value] = player;
		}
	}

	public static void UnregisterPremiumAutoshopViewer(ExtPlayer player)
	{
		if (!(player == null))
		{
			PremiumAutoshopViewers.TryRemove(player.Value, out ExtPlayer _);
		}
	}

	public static void BroadcastVehicleStockUpdate(string vehId, int remaining)
	{
		KeyValuePair<int, ExtPlayer>[] array = PremiumAutoshopViewers.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, ExtPlayer> keyValuePair = array[i];
			ExtPlayer value = keyValuePair.Value;
			if (value == null || !value.IsCharacterData())
			{
				PremiumAutoshopViewers.TryRemove(keyValuePair.Key, out ExtPlayer _);
			}
			else
			{
				ClientEvents.client_shop_vehicleSupplyStock(value, vehId, remaining);
			}
		}
	}

	public static void UnregisterViewer(ExtPlayer player)
	{
		UnregisterPremiumClothesViewer(player);
		UnregisterPremiumAutoshopViewer(player);
	}

	private static void BroadcastRestockToViewers()
	{
		try
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			foreach (KeyValuePair<string, uint> item in SupplyConfig.Where((KeyValuePair<string, uint> p) => p.Key.StartsWith("veh:")))
			{
				string key = item.Key.Substring(4);
				dictionary[key] = GetRemaining("vehicle", item.Key);
			}
			ExtPlayer value2;
			KeyValuePair<int, ExtPlayer>[] array;
			if (dictionary.Count > 0)
			{
				string a = JsonConvert.SerializeObject(dictionary);
				long nextDeliveryUnixMsk = GetNextDeliveryUnixMsk();
				array = PremiumAutoshopViewers.ToArray();
				for (int num = 0; num < array.Length; num++)
				{
					KeyValuePair<int, ExtPlayer> keyValuePair = array[num];
					ExtPlayer value = keyValuePair.Value;
					if (value == null || !value.IsCharacterData())
					{
						PremiumAutoshopViewers.TryRemove(keyValuePair.Key, out value2);
					}
					else
					{
						ClientEvents.client_shop_vehicleSupplyRestock(value, a, nextDeliveryUnixMsk.ToString());
					}
				}
			}
			long nextDeliveryUnixMsk2 = GetNextDeliveryUnixMsk();
			array = PremiumClothesViewers.ToArray();
			for (int num = 0; num < array.Length; num++)
			{
				KeyValuePair<int, ExtPlayer> keyValuePair2 = array[num];
				ExtPlayer value3 = keyValuePair2.Value;
				if (value3 == null || !value3.IsCharacterData())
				{
					PremiumClothesViewers.TryRemove(keyValuePair2.Key, out value2);
					continue;
				}
				CharacterData characterData = value3.GetCharacterData();
				if (characterData == null)
				{
					continue;
				}
				int gender = (characterData.Gender ? 1 : 0);
				string prefix = $"cloth:{gender}:";
				List<ClientshopClothesSupplyRestockA0Item> list = new List<ClientshopClothesSupplyRestockA0Item>();
				foreach (KeyValuePair<string, uint> item2 in SupplyConfig.Where((KeyValuePair<string, uint> p) => p.Key.StartsWith(prefix)))
				{
					string[] array2 = item2.Key.Split(':');
					if (array2.Length == 4 && int.TryParse(array2[3], out var result))
					{
						list.Add(new ClientshopClothesSupplyRestockA0Item
						{
							category = array2[2],
							itemId = result,
							remaining = GetRemaining("clothes", item2.Key)
						});
					}
				}
				if (list.Count > 0)
				{
					ClientEvents.client_shop_clothesSupplyRestock(value3, EventJson.Of(list), nextDeliveryUnixMsk2.ToString());
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BroadcastRestockToViewers Exception: {arg}");
		}
	}
}
