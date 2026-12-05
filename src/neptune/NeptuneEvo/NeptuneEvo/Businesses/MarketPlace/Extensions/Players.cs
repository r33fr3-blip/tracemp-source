using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.DTOs;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Extensions;

public static class Players
{
	public static bool GetMarketPlaceSession(this ExtPlayer player, [NotNullWhen(true)] out AppSession? appSession)
	{
		return Manager.GetPlayerAppSession(player, out appSession);
	}

	public static bool GetMarketPlaceProfile(this ExtPlayer player, [NotNullWhen(true)] out UserProfile? userProfile)
	{
		userProfile = null;
		if (player == null || !Main.SafeEntityExists(player))
		{
			return false;
		}
		return Manager.TryGetUserProfile(player.GetUUID(), out userProfile);
	}

	public static Dictionary<LotType, List<string>> GetMarketPlaceStorage(this ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player) || !player.GetMarketPlaceProfile(out UserProfile userProfile) || userProfile.Storage == null)
		{
			return new Dictionary<LotType, List<string>>();
		}
		Dictionary<LotType, List<string>> dictionary = new Dictionary<LotType, List<string>>();
		DateTime nowMsk = ServerTime.NowMsk;
		Dictionary<string, StorageItem> dictionary2 = new Dictionary<string, StorageItem>(StringComparer.Ordinal);
		foreach (StorageItem item in userProfile.Storage)
		{
			if (!(item.EndDate <= nowMsk) && (item.Type == LotType.Item || item.Type == LotType.Clothes) && !string.IsNullOrEmpty(item.Data) && (!dictionary2.TryGetValue(item.Data, out var value) || item.EndDate > value.EndDate))
			{
				dictionary2[item.Data] = item;
			}
		}
		string key = $"marketStorage_{player.GetUUID()}";
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(key) && NeptuneEvo.Chars.Repository.ItemsData[key].TryGetValue("marketStorage", out ConcurrentDictionary<int, InventoryItemData> value2))
		{
			foreach (InventoryItemData value5 in value2.Values)
			{
				if (Manager.Config.BlockedItemsForSale.Contains(value5.ItemId))
				{
					continue;
				}
				string text = value5.SqlId.ToString();
				if (dictionary2.TryGetValue(text, out var value3))
				{
					LotType key2 = ((NeptuneEvo.Chars.Repository.ItemsInfo[value5.ItemId].functionType == newItemType.Clothes && !BodyArmorCatalog.IsBodyArmor(value5.ItemId)) ? LotType.Clothes : LotType.Item);
					if (!dictionary.ContainsKey(key2))
					{
						dictionary.TryAdd(key2, new List<string>());
					}
					dictionary[key2].Add($"{value3.Id}__{text}__{Formatter.DateTimeToMilliseconds(value3.EndDate)}");
					hashSet.Add(text);
				}
			}
		}
		foreach (StorageItem item2 in userProfile.Storage)
		{
			if (!(item2.EndDate <= nowMsk) && ((item2.Type != LotType.Item && item2.Type != LotType.Clothes) || (!string.IsNullOrEmpty(item2.Data) && !hashSet.Contains(item2.Data) && (!dictionary2.TryGetValue(item2.Data, out var value4) || value4.Id == item2.Id))))
			{
				if (!dictionary.ContainsKey(item2.Type))
				{
					dictionary.TryAdd(item2.Type, new List<string>());
				}
				dictionary[item2.Type].Add($"{item2.Id}__{item2.Data}__{Formatter.DateTimeToMilliseconds(item2.EndDate)}");
			}
		}
		return dictionary;
	}

	public static Dictionary<LotType, List<string>> GetPropertyOnEstate(this ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return new Dictionary<LotType, List<string>>();
		}
		Dictionary<LotType, List<string>> dictionary = new Dictionary<LotType, List<string>>();
		List<string> vehiclesCarNumberToPlayer = VehicleManager.GetVehiclesCarNumberToPlayer(player.GetUUID());
		if (vehiclesCarNumberToPlayer != null && vehiclesCarNumberToPlayer.Count > 0)
		{
			dictionary.Add(LotType.Vehicle, new List<string>());
			foreach (string item in vehiclesCarNumberToPlayer)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item);
				if (vehicleToNumber != null)
				{
					dictionary[LotType.Vehicle].Add(vehicleToNumber.SqlId.ToString());
				}
			}
		}
		foreach (House ownedHouse in HouseManager.GetOwnedHouses(player))
		{
			if (!dictionary.ContainsKey(LotType.House))
			{
				dictionary.Add(LotType.House, new List<string>());
			}
			dictionary[LotType.House].Add(ownedHouse.ID.ToString());
		}
		foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(player))
		{
			if (!dictionary.ContainsKey(LotType.Business))
			{
				dictionary.Add(LotType.Business, new List<string>());
			}
			dictionary[LotType.Business].Add(ownedBusiness.ID.ToString());
		}
		foreach (AtmData item2 in NeptuneEvo.Atms.Repository.GetOwned(player))
		{
			if (!dictionary.ContainsKey(LotType.Atm))
			{
				dictionary.Add(LotType.Atm, new List<string>());
			}
			dictionary[LotType.Atm].Add(item2.Id.ToString());
		}
		return dictionary;
	}

	public static List<FavouriteDataDTO> GetMarketplaceFavouriteItems(this ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return new List<FavouriteDataDTO>();
		}
		List<FavouriteDataDTO> list = new List<FavouriteDataDTO>();
		foreach (MarketItem item2 in (from x in Manager.MarketItems.Values.ToList()
			where x.Favourites.Contains(player.GetUUID())
			select x).ToList())
		{
			bool flag = item2.Type == LotType.Clothes || item2.Type == LotType.Item;
			string subData = "";
			int result;
			if (flag)
			{
				string[] array = item2.Data?.Split("@@");
				if (array == null || array.Length < 3 || !int.TryParse(array[0], out result))
				{
					continue;
				}
				subData = array[2];
			}
			else
			{
				result = item2.Id;
			}
			FavouriteDataDTO favouriteItem = new FavouriteDataDTO
			{
				Id = result,
				SubData = subData,
				Type = (flag ? item2.Type.ToString().ToLower() : "market")
			};
			if (!flag || list.Find((FavouriteDataDTO x) => x.SubData == favouriteItem.SubData && x.Type == favouriteItem.Type) == null)
			{
				list.Add(favouriteItem);
			}
		}
		foreach (AuctionItem item3 in (from x in AuctionManager.AuctionItems.Values.ToList()
			where x.Favourites.Contains(player.GetUUID())
			select x).ToList())
		{
			FavouriteDataDTO item = new FavouriteDataDTO
			{
				Id = item3.Id,
				SubData = "",
				Type = "auction"
			};
			list.Add(item);
		}
		return list;
	}

	public static void UpdateMarketplaceFavourites(this ExtPlayer player, int openGen = 0)
	{
		if (!(player == null) && Main.SafeEntityExists(player))
		{
			List<FavouriteDataDTO> marketplaceFavouriteItems = player.GetMarketplaceFavouriteItems();
			int listPage = 1;
			if (player.GetMarketPlaceSession(out AppSession appSession) && appSession.Page == "favourites" && appSession.ListPage > 0)
			{
				listPage = appSession.ListPage;
			}
			Manager.SendItemsInChunks(player, "favourites", marketplaceFavouriteItems, openGen, listPage);
		}
	}
}
