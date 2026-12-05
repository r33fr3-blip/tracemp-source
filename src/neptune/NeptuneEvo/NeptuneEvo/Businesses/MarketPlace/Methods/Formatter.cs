using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.DTOs;
using NeptuneEvo.Businesses.MarketPlace.DTOs.Params;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Formatter
{
	private static HashSet<string> _loggedEmptyItemData = new HashSet<string>();

	public static LotType GetLotType(string type)
	{
		return type switch
		{
			"vehicle" => LotType.Vehicle, 
			"house" => LotType.House, 
			"business" => LotType.Business, 
			"service" => LotType.Service, 
			"item" => LotType.Item, 
			"clothes" => LotType.Clothes, 
			"atm" => LotType.Atm, 
			_ => LotType.None, 
		};
	}

	public static long DateTimeToMilliseconds(DateTime dateTime)
	{
		if (dateTime.Kind == DateTimeKind.Utc)
		{
			return new DateTimeOffset(dateTime).ToUnixTimeMilliseconds();
		}
		return new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.FromHours(3.0)).ToUnixTimeMilliseconds();
	}

	public static List<StorageItemDTO>? FormatStorage(ExtPlayer player, Dictionary<LotType, List<string>> storageData, Dictionary<LotType, List<string>> estate)
	{
		List<StorageItemDTO> allDtos = new List<StorageItemDTO>();
		HashSet<(LotType LotType, int Id)> seenAssets = new HashSet<(LotType, int)>();
		HashSet<(LotType, string)> listedProperty = new HashSet<(LotType, string)>();
		long nowMs = DateTimeToMilliseconds(ServerTime.NowMsk);
		foreach (MarketItem value in Manager.MarketItems.Values)
		{
			if (value.Type == LotType.House || value.Type == LotType.Business || value.Type == LotType.Vehicle || value.Type == LotType.Atm)
			{
				listedProperty.Add((value.Type, value.Data ?? ""));
			}
		}
		ProcessData(estate, isEstate: true);
		ProcessData(storageData, isEstate: false);
		List<StorageItemDTO> list = new List<StorageItemDTO>();
		List<StorageItemDTO> source = allDtos.Where((StorageItemDTO dto) => dto.LotType == LotType.Item || dto.LotType == LotType.Clothes).ToList();
		List<StorageItemDTO> collection = allDtos.Where((StorageItemDTO dto) => dto.LotType != LotType.Item && dto.LotType != LotType.Clothes).ToList();
		if (source.Any())
		{
			foreach (StorageItemDTO item in from dto in (from g in source.GroupBy((StorageItemDTO dto) =>
					{
						if (dto.Params is ItemParams itemParams)
						{
							return new
							{
								Type = dto.LotType,
								ItemId = itemParams.ItemId,
								Data = itemParams.ItemData
							};
						}
						return (dto.Params is ClothesParams clothesParams) ? new
						{
							Type = dto.LotType,
							ItemId = clothesParams.ItemId,
							Data = clothesParams.ItemData
						} : null;
					})
					where g.Key != null
					select g).Select(@group =>
				{
					StorageItemDTO storageItemDTO = @group.First();
					long num = ((IEnumerable<StorageItemDTO>)@group).Sum((Func<StorageItemDTO, long>)((StorageItemDTO dto) =>
					{
						if (dto.Params is ItemParams itemParams2)
						{
							return itemParams2.Count;
						}
						return (dto.Params is ClothesParams clothesParams2) ? clothesParams2.Count : 0;
					}));
					long num2 = (from dto in @group
						where dto.EndDate > nowMs
						select dto.EndDate).DefaultIfEmpty(0L).Max();
					if (num2 <= nowMs)
					{
						return (StorageItemDTO)null;
					}
					StorageItemDTO storageItemDTO2 = new StorageItemDTO(0, storageItemDTO.LotType)
					{
						Id = storageItemDTO.Id,
						OnEstate = storageItemDTO.OnEstate,
						EndDate = num2
					};
					int num3 = (int)((num > int.MaxValue) ? int.MaxValue : num);
					if (storageItemDTO.Params is ItemParams itemParams)
					{
						string data = $"{(int)itemParams.ItemId}@@{num3}@@{itemParams.ItemData}";
						storageItemDTO2.Params = new ItemParams(data);
					}
					else if (storageItemDTO.Params is ClothesParams clothesParams)
					{
						string text = $"{(int)clothesParams.ItemId}@@{num3}@@{clothesParams.ItemData}";
						try
						{
							storageItemDTO2.Params = new ClothesParams(text);
						}
						catch (ArgumentException ex)
						{
							Console.WriteLine("[MarketPlace] Error creating ClothesParams in FormatStorage: " + ex.Message + ". Data: '" + text + "', ItemData: '" + clothesParams.ItemData + "'");
							return (StorageItemDTO)null;
						}
					}
					return storageItemDTO2;
				})
				where dto != null
				select dto)
			{
				if (item != null)
				{
					list.Add(item);
				}
			}
		}
		list.AddRange(collection);
		return list;
		void ProcessData(Dictionary<LotType, List<string>> data, bool isEstate)
		{
			foreach (KeyValuePair<LotType, List<string>> datum in data)
			{
				LotType key = datum.Key;
				foreach (string item2 in datum.Value)
				{
					StorageItemDTO storageItemDTO = CreateStorageDto(player, key, item2, isEstate);
					if (storageItemDTO != null && (isEstate || (storageItemDTO.LotType != LotType.Item && storageItemDTO.LotType != LotType.Clothes) || storageItemDTO.EndDate > nowMs))
					{
						if (storageItemDTO.LotType == LotType.House || storageItemDTO.LotType == LotType.Business || storageItemDTO.LotType == LotType.Vehicle || storageItemDTO.LotType == LotType.Atm)
						{
							if (listedProperty.Contains((storageItemDTO.LotType, item2)))
							{
								continue;
							}
							ParamsBase paramsBase = storageItemDTO.Params;
							int? num;
							if (paramsBase is HouseParams houseParams)
							{
								num = houseParams.Id;
							}
							else if (paramsBase is BusinessParams businessParams)
							{
								num = businessParams.Id;
							}
							else if (paramsBase is AtmParams atmParams)
							{
								num = atmParams.Id;
							}
							else
							{
								num = ((!(paramsBase is VehicleParams vehicleParams)) ? ((int?)null) : new int?(vehicleParams.Id));
							}
							int? num2 = num;
							if (num2.HasValue && !seenAssets.Add((storageItemDTO.LotType, num2.Value)))
							{
								continue;
							}
						}
						allDtos.Add(storageItemDTO);
					}
				}
			}
		}
	}

	public static StorageItemDTO? CreateStorageDto(ExtPlayer player, LotType type, string id, bool isEastate)
	{
		int result = 0;
		string data = id;
		long result2 = 0L;
		if (!isEastate && id.Contains("__"))
		{
			string[] array = id.Split("__");
			if (array.Length >= 3)
			{
				int.TryParse(array[0], out result);
				data = array[1];
				long.TryParse(array[2], out result2);
			}
		}
		StorageItemDTO storageItemDTO = new StorageItemDTO(0, type)
		{
			Id = result,
			OnEstate = isEastate,
			EndDate = result2
		};
		switch (type)
		{
		case LotType.Vehicle:
		{
			VehicleParams vehicleParams = new VehicleParams(data);
			if (vehicleParams == null)
			{
				return null;
			}
			storageItemDTO.Params = vehicleParams;
			break;
		}
		case LotType.Item:
		case LotType.Clothes:
		{
			if (!int.TryParse(Convert.ToString(data), out var result3))
			{
				return null;
			}
			InventoryItemData itemDataBySqlId = NeptuneEvo.Chars.Repository.GetItemDataBySqlId($"marketStorage_{player.GetUUID()}", "marketStorage", result3);
			if (itemDataBySqlId == null)
			{
				return null;
			}
			if (itemDataBySqlId.ItemId == ItemId.Debug || !Enum.IsDefined(typeof(ItemId), itemDataBySqlId.ItemId))
			{
				return null;
			}
			if (result2 == 0L && Manager.TryGetUserProfile(player.GetUUID(), out UserProfile profile) && profile.Storage != null)
			{
				DateTime now = ServerTime.NowMsk;
				StorageItem storageItem = (from x in profile.Storage
					where (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == data && x.EndDate > now
					orderby x.EndDate descending, x.Type == type descending
					select x).FirstOrDefault();
				if (storageItem == null)
				{
					return null;
				}
				result2 = DateTimeToMilliseconds(storageItem.EndDate);
				storageItemDTO.EndDate = result2;
				storageItemDTO.Id = storageItem.Id;
			}
			if (storageItemDTO.EndDate <= DateTimeToMilliseconds(ServerTime.NowMsk))
			{
				return null;
			}
			string text = $"{(int)itemDataBySqlId.ItemId}@@{itemDataBySqlId.Count}@@{itemDataBySqlId.Data}";
			ParamsBase paramsBase = null;
			if (type == LotType.Clothes)
			{
				if (!string.IsNullOrEmpty(itemDataBySqlId.Data) && itemDataBySqlId.Data.Contains("_") && itemDataBySqlId.Data.Split("_").Length >= 3)
				{
					try
					{
						paramsBase = new ClothesParams(text);
					}
					catch (ArgumentException ex)
					{
						string item = $"{player.GetUUID()}_{data}";
						if (!_loggedEmptyItemData.Contains(item))
						{
							_loggedEmptyItemData.Add(item);
							Console.WriteLine("[MarketPlace] Error creating ClothesParams in CreateStorageDto: " + ex.Message + ". Data: '" + text + "', ItemData: '" + itemDataBySqlId.Data + "', SqlId: " + data);
						}
						paramsBase = new ItemParams(text);
					}
				}
				else
				{
					paramsBase = new ItemParams(text);
				}
			}
			if (type == LotType.Item)
			{
				paramsBase = new ItemParams(text);
			}
			if (paramsBase == null)
			{
				return null;
			}
			storageItemDTO.Params = paramsBase;
			break;
		}
		case LotType.House:
		{
			HouseParams houseParams = new HouseParams(data);
			if (houseParams == null)
			{
				return null;
			}
			storageItemDTO.Params = houseParams;
			break;
		}
		case LotType.Business:
		{
			BusinessParams businessParams = new BusinessParams(data);
			if (businessParams == null)
			{
				return null;
			}
			storageItemDTO.Params = businessParams;
			break;
		}
		case LotType.Atm:
		{
			AtmParams atmParams = new AtmParams(data);
			if (atmParams == null)
			{
				return null;
			}
			storageItemDTO.Params = atmParams;
			break;
		}
		}
		return storageItemDTO;
	}

	public static MarketLotDTO? CreateMarketLotDTO(MarketItem marketItem)
	{
		if (marketItem == null)
		{
			return null;
		}
		try
		{
			return new MarketLotDTO(marketItem.Id, marketItem.Type);
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[MarketPlace] Error creating DTO for Lot ID {marketItem.Id}: {arg}");
			return null;
		}
	}

	public static List<MarketLotDTO> CreateMarketDTO(List<MarketItem> marketItems)
	{
		List<MarketLotDTO> list = new List<MarketLotDTO>();
		List<MarketItem> list2 = new List<MarketItem>();
		foreach (MarketItem marketItem in marketItems)
		{
			try
			{
				MarketLotDTO item = new MarketLotDTO(marketItem.Id, marketItem.Type);
				list.Add(item);
			}
			catch (InvalidOperationException ex) when (ex.Message.Contains("does not exist"))
			{
				Console.WriteLine($"[MarketPlace] Lot ID {marketItem.Id} not found during DTO creation. Marking for removal. Reason: {ex.Message}");
				list2.Add(marketItem);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] Error creating DTO for Lot ID {marketItem.Id}: {arg}. Skipping (not removing).");
			}
		}
		if (list2.Count > 0)
		{
			Console.WriteLine($"[MarketPlace] Found {list2.Count} orphaned lots. Initiating removal...");
			foreach (MarketItem item2 in list2)
			{
				try
				{
					Manager.DeleteMarketLot(item2, LotDeleteMode.RemoveOnly);
				}
				catch (Exception ex2)
				{
					Console.WriteLine($"[MarketPlace] Orphan lot #{item2.Id} Delete: {ex2.Message}");
					Manager.DeleteLot(item2);
				}
			}
			foreach (string item3 in list2.Select((MarketItem i) => i.Type.ToString().ToLower()).Distinct())
			{
				Manager.UpdatePage(item3);
			}
			Console.WriteLine($"[MarketPlace] Removal of {list2.Count} orphaned lots completed.");
		}
		return list;
	}

	public static List<MarketItemGroupDTO>? CreateMarketGroupDTO(List<MarketItem> marketItems)
	{
		IEnumerable<MarketItemGroupDTO> enumerable = from dto in marketItems.GroupBy((MarketItem g) =>
			{
				string[] array = g.Data?.Split("@@") ?? Array.Empty<string>();
				string text = ((array.Length != 0) ? array[0] : "0");
				string text2 = ((g.Type == LotType.Item) ? "-" : ((array.Length > 2) ? array[2] : "-"));
				return text + "@@" + text2 + "@@" + g.Type.ToString().ToLower();
			}).Select((IGrouping<string, MarketItem> groupItem) =>
			{
				string[] array = groupItem.Key.Split("@@");
				MarketItemGroupDTO marketItemGroupDTO = new MarketItemGroupDTO
				{
					Id = groupItem.First().Id,
					Type = ((array.Length > 2) ? array[2] : "item"),
					MinPrice = groupItem.Min((MarketItem x) => x.Cost),
					Count = groupItem.Sum((MarketItem x) =>
					{
						string[] array2 = x.Data?.Split("@@");
						long result;
						return (array2 != null && array2.Length > 1 && long.TryParse(array2[1], out result)) ? result : 0;
					})
				};
				if (array.Length > 2 && array[2] == "clothes")
				{
					try
					{
						marketItemGroupDTO.Params = new ClothesParams(array[0] + "@@1@@" + array[1]);
					}
					catch (ArgumentException ex)
					{
						Console.WriteLine("[MarketPlace] Error creating ClothesParams in CreateMarketGroupDTO: " + ex.Message + ". Data: '" + array[0] + "@@1@@" + array[1] + "', ItemData: '" + array[1] + "'");
						return (MarketItemGroupDTO)null;
					}
				}
				if (array[2] == "item")
				{
					marketItemGroupDTO.Params = new ItemParams(array[0] + "@@1@@" + array[1]);
				}
				return marketItemGroupDTO;
			})
			where dto != null
			select dto;
		List<MarketItemGroupDTO> list = new List<MarketItemGroupDTO>();
		foreach (MarketItemGroupDTO item in enumerable)
		{
			if (item != null)
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static List<object> CreateInventoryItemMarketDTO(List<MarketItem> marketItems)
	{
		List<object> list = new List<object>();
		foreach (MarketItem marketItem in marketItems)
		{
			try
			{
				string[] array = marketItem.Data?.Split("@@") ?? new string[0];
				if (array.Length < 3)
				{
					Console.WriteLine($"[MarketPlace] Invalid MarketItem.Data format: '{marketItem.Data}' for lot ID {marketItem.Id}. Skipping.");
					continue;
				}
				if (!int.TryParse(array[0], out var result))
				{
					Console.WriteLine($"[MarketPlace] Invalid itemId format: '{array[0]}' for lot ID {marketItem.Id}. Skipping.");
					continue;
				}
				if (!int.TryParse(array[1], out var result2))
				{
					Console.WriteLine($"[MarketPlace] Invalid count format: '{array[1]}' for lot ID {marketItem.Id}. Skipping.");
					continue;
				}
				int phoneNumber = ((Main.TryGetSimByUuid(marketItem.Owner, out var sim) && sim != -1) ? sim : (-1));
				var item = new
				{
					id = marketItem.Id,
					author = new
					{
						name = (Main.TryGetPlayerName(marketItem.Owner, out string name) ? name : "Unknown"),
						id = marketItem.Owner,
						phoneNumber = phoneNumber
					},
					cost = marketItem.Cost,
					count = result2,
					itemId = result,
					itemData = array[2],
					endTime = DateTimeToMilliseconds(marketItem.EndDate)
				};
				list.Add(item);
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace] Error processing MarketItem ID {marketItem?.Id}: {arg}");
			}
		}
		return list;
	}
}
