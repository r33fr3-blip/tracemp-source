using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class CreateLot : Script
{
	private const int MaxHours = 720;

	private const int MaxItemCount = 1000;

	private const long MaxPrice = 1000000000000L;

	private const int MaxCommentLength = 200;

	private const int MaxTitleLength = 100;

	[CustomEvent("server.marketPlace.create_lot")]
	public static void On(ExtPlayer player, string type, string key, string comment, string title, long price, int hours, int count, string paymentType, string photosJson = "[]")
	{
		try
		{
			if (!InboundArgs.server_marketPlace_create_lotArgs.TryParse(new object[9] { type, key, comment, title, price, hours, count, paymentType, photosJson }, out var dto, out var _))
			{
				return;
			}
			type = dto.A0;
			key = dto.A1;
			comment = dto.A2;
			title = dto.A3;
			price = dto.A4;
			hours = dto.A5;
			count = dto.A6;
			paymentType = dto.A7;
			photosJson = dto.A8 ?? "[]";
			if (player == null)
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				if (Main.SafeEntityExists(player))
				{
					string hopType = type;
					string hopKey = key;
					string hopComment = comment;
					string hopTitle = title;
					long hopPrice = price;
					int hopHours = hours;
					int hopCount = count;
					string hopPayment = paymentType;
					string hopPhotos = photosJson;
					if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
					{
						On(live, hopType, hopKey, hopComment, hopTitle, hopPrice, hopHours, hopCount, hopPayment, hopPhotos);
						return Task.CompletedTask;
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 70) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
			else
			{
				if (Admin.IsServerStoping)
				{
					return;
				}
				if (!EconomyActionCooldown.TryAcquire(player.Value, 1000))
				{
					NotifyAlive(player, NotifyType.Warning, "Подождите перед созданием нового лота", 3000);
					return;
				}
				if (type == null)
				{
					NotifyAlive(player, NotifyType.Error, "Некорректный тип лота", 3000);
					return;
				}
				if (key == null)
				{
					NotifyAlive(player, NotifyType.Error, "Некорректный ключ лота", 3000);
					return;
				}
				if (comment == null)
				{
					NotifyAlive(player, NotifyType.Error, "Некорректный комментарий", 3000);
					return;
				}
				if (title == null)
				{
					NotifyAlive(player, NotifyType.Error, "Некорректный заголовок", 3000);
					return;
				}
				if (paymentType == null)
				{
					NotifyAlive(player, NotifyType.Error, "Некорректный способ оплаты", 3000);
					return;
				}
				if (photosJson == null)
				{
					photosJson = "[]";
				}
				comment = TruncateField(comment, 200);
				title = TruncateField(title, 100);
				string warmComment = comment;
				string warmTitle = title;
				string warmPhotos = photosJson;
				Manager.WithUserProfile(player, () =>
				{
					OnInternal(player, type, key, warmComment, warmTitle, price, hours, count, paymentType, warmPhotos);
				}, () =>
				{
					NotifyAlive(player, NotifyType.Error, "Ошибка профиля", 3000);
				});
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("MarketPlace.CreateLot: " + ex);
			NotifyAlive(player, NotifyType.Error, "Системная ошибка", 3000);
		}
	}

	private static void NotifyAlive(ExtPlayer? player, NotifyType type, string text, int ms)
	{
		int playerId;
		int generation;
		if (!(player == null))
		{
			playerId = player.Value;
			generation = player.SessionData?.SessionGeneration ?? 0;
			if (Trigger.IsOnMainThread)
			{
				send();
			}
			else
			{
				Trigger.QueueMainTask(send, "NotifyAlive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 157);
			}
		}
		void send()
		{
			if (Trigger.IsPlayerGenerationAlive(playerId, generation) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null) && Main.SafeEntityExists(value))
			{
				Notify.Send(value, type, NotifyPosition.BottomCenter, text, ms);
			}
		}
	}

	private static void OnInternal(ExtPlayer player, string type, string key, string comment, string title, long price, int hours, int count, string paymentType, string photosJson = "[]")
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				if (!Main.SafeEntityExists(player))
				{
					return;
				}
			}
			else if (!Trigger.IsPlayerGenerationAlive(player.Value, player.SessionData?.SessionGeneration ?? 0))
			{
				return;
			}
			if (!Enum.TryParse<LotType>(type, ignoreCase: true, out var lotType) || lotType == LotType.None)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недопустимый тип лота", 3000);
				return;
			}
			if (paymentType != "Card")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Оплата наличными недоступна! Используйте карту.", 3000);
				return;
			}
			if (price < 0 || price > 1000000000000L)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Цена должна быть от 0 до " + Wallet.Format(1000000000000L) + "$", 3000);
				return;
			}
			if (hours < 1 || hours > 720)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Срок должен быть от 1 до {720} часов", 3000);
				return;
			}
			if (count < 1 || count > 1000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Количество должно быть от 1 до {1000}", 3000);
				return;
			}
			if (!player.GetMarketPlaceProfile(out UserProfile userProfile))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля", 3000);
				return;
			}
			FormatKey(lotType, key, out int id, out string data);
			if (((lotType == LotType.Item || lotType == LotType.Clothes) && Enum.IsDefined(typeof(ItemId), id) && ListingPriceCaps.RejectIfOverCap(player, (ItemId)id, price)) || !Check(player, lotType, id, data, count, userProfile, out StorageItem storageItem))
			{
				return;
			}
			long num = Commission.Get(lotType, price, hours, count);
			if (num < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчета комиссии", 3000);
				return;
			}
			bool flag = storageItem != null;
			DateTime now = DateTime.Now;
			MarketplaceListingStore.LotPayload lotPayload = new MarketplaceListingStore.LotPayload
			{
				Type = (int)lotType,
				Data = CreateData(lotType, id, title, data, count),
				Cost = price,
				CreateDate = now.ToString("s"),
				EndDate = now.AddHours(hours).ToString("s"),
				Comment = ((comment != null) ? comment.Trim() : ""),
				Photos = ParsePhotos(photosJson),
				Owner = player.GetUUID(),
				Views = new List<int>(),
				Favourites = new List<int>()
			};
			int bankId = player.GetCharacterData()?.Bank ?? 0;
			long fee = num;
			int sellerUuid = player.GetUUID();
			if (fee > 0)
			{
				if (bankId <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для выставления лота нужна банковская карта", 3000);
					return;
				}
				long balance = Bank.GetBalance(bankId);
				if (balance < fee)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на карте. Комиссия: " + Wallet.Format(fee) + "$, на карте: " + Wallet.Format(balance) + "$", 4000);
					return;
				}
			}
			OwnershipAssetKind kind;
			if (lotType == LotType.Service)
			{
				string text = (title ?? string.Empty).Trim();
				if (text.Length < 6 || text.Length > 100)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Длина заголовка должна быть от 6 до {100} символов", 3000);
					return;
				}
				lotPayload.Data = text;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.EstateCreateResult result = await MarketplaceListingStore.TryCommitCreateServiceAsync(sellerUuid, bankId, fee, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result.Ok)
							{
								NotifyCreateFail(player, result, fee);
							}
							else
							{
								AnnounceLotCreated(player, lotType, result.LotId, price, fee, count, paymentType, lotPayload.Data);
							}
						}, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 288).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 281) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else if (!flag && lotType != LotType.Vehicle && MarketplaceOwnership.TryResolveKind(lotType, out kind))
			{
				if (!MarketplaceOwnership.TryReadLive(kind, id, out var ownerUuid) || ownerUuid != sellerUuid)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подготовить имущество к продаже", 3000);
					return;
				}
				int uuid = ownerUuid;
				OwnershipAssetKind kind2 = kind;
				int propId = id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.EstateCreateResult result = await MarketplaceListingStore.TryCommitCreateEstateAsync(kind2, propId, uuid, bankId, fee, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result.Ok)
							{
								NotifyCreateFail(player, result, fee);
							}
							else
							{
								AnnounceLotCreated(player, lotType, result.LotId, price, fee, count, paymentType, lotPayload.Data);
							}
						}, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 325).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 318) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else if (lotType == LotType.Item || lotType == LotType.Clothes)
			{
				string itemDataValue = data ?? string.Empty;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.EstateCreateResult result = await MarketplaceListingStore.TryCommitCreateItemAsync(lotType, sellerUuid, id, itemDataValue, count, bankId, fee, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result.Ok)
							{
								NotifyCreateFail(player, result, fee);
							}
							else
							{
								AnnounceLotCreated(player, lotType, result.LotId, price, fee, count, paymentType, lotPayload.Data);
							}
						}, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 352).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 345) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else if (lotType == LotType.Vehicle && !flag)
			{
				int vehicleId = id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.EstateCreateResult result = await MarketplaceListingStore.TryCommitCreateVehicleAsync(vehicleId, sellerUuid, bankId, fee, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result.Ok)
							{
								NotifyCreateFail(player, result, fee);
							}
							else
							{
								AnnounceLotCreated(player, lotType, result.LotId, price, fee, count, paymentType, lotPayload.Data);
							}
						}, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 379).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 372) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else if (!flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подготовить имущество к продаже", 3000);
			}
			else
			{
				string storageData = id.ToString();
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.EstateCreateResult result = await MarketplaceListingStore.TryCommitCreateFromStorageAsync(lotType, storageData, sellerUuid, bankId, fee, lotPayload).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result.Ok)
							{
								NotifyCreateFail(player, result, fee);
							}
							else
							{
								AnnounceLotCreated(player, lotType, result.LotId, price, fee, count, paymentType, lotPayload.Data);
							}
						}, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 410).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\CreateLot.cs", 403) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("MarketPlace.CreateLot: " + ex);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Системная ошибка", 3000);
		}
	}

	private static void NotifyCreateFail(ExtPlayer? player, MarketplaceListingStore.EstateCreateResult result, long fee)
	{
		if (Main.SafeEntityExists(player))
		{
			string msg;
			if (result.BlockedByAuction)
			{
				msg = "Имущество сейчас на аукционе";
			}
			else
			{
				long value = ((result.FeeAmount > 0) ? result.FeeAmount : fee);
				msg = result.FailKind switch
				{
					MarketplaceListingStore.ListingFailKind.NoBank => "Для выставления лота нужна банковская карта", 
					MarketplaceListingStore.ListingFailKind.InsufficientFunds => (result.BankBalance > 0) ? ("Недостаточно средств на карте. Комиссия: " + Wallet.Format(value) + "$, на карте: " + Wallet.Format(result.BankBalance) + "$") : ("Недостаточно средств на карте. Комиссия: " + Wallet.Format(value) + "$"), 
					MarketplaceListingStore.ListingFailKind.AlreadyListed => "Имущество уже на продаже", 
					MarketplaceListingStore.ListingFailKind.OwnerMismatch => "Не удалось подготовить имущество к продаже", 
					MarketplaceListingStore.ListingFailKind.Unavailable => "Имущество недоступно", 
					_ => "Не удалось создать лот, попробуйте ещё раз", 
				};
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
			Manager.UpdateStorage(player);
		}
	}

	private static void AnnounceLotCreated(ExtPlayer? player, LotType lotType, int lotId, long price, long commission, int count, string paymentType, string? data)
	{
		if (Main.SafeEntityExists(player))
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Лот создан за " + Wallet.Format(price) + "$", 3000);
			MarketPlaceLogging.LogCreate(player, lotId, lotType.ToString(), price, commission, count, paymentType, data ?? "");
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 177);
			Manager.UpdateStorage(player);
		}
		Manager.UpdatePage(lotType.ToString().ToLower());
	}

	private static List<string> ParsePhotos(string? photosJson)
	{
		try
		{
			if (!string.IsNullOrEmpty(photosJson) && photosJson != "[]" && JsonText.LooksLikeJson(photosJson))
			{
				return JsonConvert.DeserializeObject<List<string>>(photosJson) ?? new List<string>();
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[MarketPlace.CreateLot] Error parsing photos: " + ex.Message);
		}
		return new List<string>();
	}

	private static void FormatKey(LotType type, string key, out int id, out string data)
	{
		if (type == LotType.Clothes || type == LotType.Item)
		{
			string[] array = key.Split("^");
			if (array.Length == 2 && int.TryParse(array[0], out id))
			{
				data = array[1];
				return;
			}
		}
		if (!int.TryParse(key, out id))
		{
			id = 0;
		}
		data = string.Empty;
	}

	private static bool PreparePropertyMarketLotForRelist(ExtPlayer player, LotType type, string data)
	{
		MarketItem marketItem = (Manager.TryGetLotByTypeData(type, data, out MarketItem lot) ? lot : null);
		if (marketItem == null)
		{
			return true;
		}
		if (marketItem.Owner != player.GetUUID())
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Имущество уже на продаже", 3000);
			return false;
		}
		if (marketItem.ActivePurchaseId.HasValue || !marketItem.Delete())
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
			return false;
		}
		return true;
	}

	private static bool RejectInvalidPropertyStorage(ExtPlayer player, UserProfile profile, StorageItem storageItem, Business business)
	{
		if (storageItem == null || business == null)
		{
			return false;
		}
		if (business.IsOwner() && business.OwnerUuid != player.GetUUID())
		{
			DropStorageItem(profile, storageItem);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Запись на складе устарела и была удалена", 3000);
			return true;
		}
		if (business.IsOwner() && business.IsPlayerOwner(player))
		{
			DropStorageItem(profile, storageItem);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Конфликт: бизнес уже оформлен на вас", 3000);
			return true;
		}
		return false;
	}

	private static bool RejectInvalidPropertyStorage(ExtPlayer player, UserProfile profile, StorageItem storageItem, AtmData atm)
	{
		if (storageItem == null || atm == null)
		{
			return false;
		}
		if (atm.IsOwner() && atm.OwnerUuid != player.GetUUID())
		{
			DropStorageItem(profile, storageItem);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Запись на складе устарела и была удалена", 3000);
			return true;
		}
		if (atm.IsOwner() && atm.IsOwner(player.GetUUID()))
		{
			DropStorageItem(profile, storageItem);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Конфликт: банкомат уже оформлен на вас", 3000);
			return true;
		}
		return false;
	}

	private static bool RejectInvalidPropertyStorage(ExtPlayer player, UserProfile profile, StorageItem storageItem, House house)
	{
		if (storageItem == null || house == null)
		{
			return false;
		}
		if (house.IsOwned)
		{
			DropStorageItem(profile, storageItem);
			bool flag = house.IsOwner(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, flag ? "Конфликт: дом уже оформлен на вас" : "Запись на складе устарела и была удалена", 3000);
			return true;
		}
		return false;
	}

	private static bool RejectInvalidPropertyStorage(ExtPlayer player, UserProfile profile, StorageItem storageItem, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (storageItem == null || vehicleData == null)
		{
			return false;
		}
		if (vehicleData.OwnerUuid > 0)
		{
			DropStorageItem(profile, storageItem);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (vehicleData.OwnerUuid == (player.GetCharacterData()?.UUID ?? 0)) ? "Конфликт: транспорт уже оформлен на вас" : "Запись на складе устарела и была удалена", 3000);
			return true;
		}
		return false;
	}

	private static bool Check(ExtPlayer player, LotType type, int id, string extraData, int count, UserProfile profile, out StorageItem? storageItem)
	{
		storageItem = null;
		switch (type)
		{
		case LotType.Item:
		case LotType.Clothes:
		{
			if (!Enum.IsDefined(typeof(ItemId), id) || Manager.Config.BlockedItemsForSale.Contains((ItemId)id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет нельзя продавать", 3000);
				return false;
			}
			ItemId itemId = (ItemId)id;
			ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[itemId];
			string text = extraData ?? string.Empty;
			if (BodyArmorCatalog.IsBodyArmor(itemId))
			{
				string text2 = text;
				int num2 = text.IndexOf('|');
				if (num2 > 0)
				{
					text2 = text.Substring(0, num2);
				}
				int num3 = text2.IndexOf('_');
				string value = ((num3 > 0) ? text2.Substring(0, num3) : text2);
				if (NeptuneEvo.Fractions.Manager.GovTags.Values.Contains(value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет нельзя продавать", 3000);
					return false;
				}
			}
			else if (itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons)
			{
				string serialPart = text;
				int num4 = serialPart.IndexOf('_');
				if (num4 > 0)
				{
					serialPart = serialPart.Substring(0, num4);
				}
				bool flag = NeptuneEvo.Fractions.Manager.GovTags.Values.Any((string tag) => serialPart.StartsWith(tag) && serialPart.Length > tag.Length && serialPart.Substring(tag.Length).All(char.IsDigit));
				bool flag2 = false;
				if (!flag && long.TryParse(serialPart, out var result) && result >= 100000000 && result < 200000000)
				{
					int item = (int)((result - 100000000) / 100000);
					if (NeptuneEvo.Fractions.Manager.GovIds.Contains(item))
					{
						flag2 = true;
					}
				}
				if (flag | flag2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет нельзя продавать", 3000);
					return false;
				}
			}
			string locationName = $"marketStorage_{player.GetUUID()}";
			NeptuneEvo.Chars.Repository.TryEnsureLoaded(locationName);
			if (!NeptuneEvo.Chars.Repository.IsLocationReady(locationName))
			{
				Manager.UpdateStorage(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад маркета загружается. Подождите…", 3000);
				return false;
			}
			int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, "marketStorage", (ItemId)id, extraData);
			if (countToLacationItem < count)
			{
				Manager.UpdateStorage(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Недостаточно предметов (доступно: {countToLacationItem})", 3000);
				return false;
			}
			break;
		}
		case LotType.Business:
		{
			Business business = BusinessManager.GetOwnedBusinesses(player).FirstOrDefault((Business x) => x.ID == id);
			if (business == null)
			{
				storageItem = profile.Storage.FirstOrDefault((StorageItem x) => x.Type == LotType.Business && int.TryParse(x.Data, out var result2) && result2 == id);
				if (storageItem != null)
				{
					business = BusinessManager.BizList.Values.FirstOrDefault((Business x) => x.ID == id);
				}
			}
			if (business == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Бизнес не найден", 3000);
				return false;
			}
			if (storageItem != null)
			{
				if (RejectInvalidPropertyStorage(player, profile, storageItem, business))
				{
					return false;
				}
				if (!PreparePropertyMarketLotForRelist(player, LotType.Business, id.ToString()))
				{
					return false;
				}
				AuctionManager.CancelAuctionsForProperty(LotType.Business, id.ToString());
				if (Manager.IsPropertyHeldInAnotherPlayersStorage(LotType.Business, id.ToString(), player.GetUUID()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это имущество на складе маркетплейса у другого игрока", 3000);
					return false;
				}
				if (business.IsOnMarketplace(player))
				{
					return false;
				}
			}
			else
			{
				if (!business.CanBuyProperty(player))
				{
					return false;
				}
				if (business.IsOnMarketplace(player))
				{
					return false;
				}
			}
			break;
		}
		case LotType.Atm:
		{
			AtmData atmData = NeptuneEvo.Atms.Repository.GetOwned(player).FirstOrDefault((AtmData x) => x.Id == id);
			if (atmData == null)
			{
				storageItem = profile.Storage.FirstOrDefault((StorageItem x) => x.Type == LotType.Atm && int.TryParse(x.Data, out var result2) && result2 == id);
				if (storageItem != null)
				{
					atmData = NeptuneEvo.Atms.Repository.GetById((uint)id);
				}
			}
			if (atmData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Банкомат не найден", 3000);
				return false;
			}
			if (storageItem != null)
			{
				if (RejectInvalidPropertyStorage(player, profile, storageItem, atmData))
				{
					return false;
				}
				if (!PreparePropertyMarketLotForRelist(player, LotType.Atm, id.ToString()))
				{
					return false;
				}
				AuctionManager.CancelAuctionsForProperty(LotType.Atm, id.ToString());
				if (Manager.IsPropertyHeldInAnotherPlayersStorage(LotType.Atm, id.ToString(), player.GetUUID()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это имущество на складе маркетплейса у другого игрока", 3000);
					return false;
				}
				if (atmData.IsOnMarketplace(player))
				{
					return false;
				}
			}
			else
			{
				if (!atmData.CanBuyProperty(player))
				{
					return false;
				}
				if (atmData.IsOnMarketplace(player))
				{
					return false;
				}
			}
			break;
		}
		case LotType.House:
		{
			House house = HouseManager.GetHouseByIdForOwner(id, player.GetUUID());
			if (house == null)
			{
				storageItem = profile.Storage.FirstOrDefault((StorageItem x) => x.Type == LotType.House && int.TryParse(x.Data, out var result2) && result2 == id);
				if (storageItem != null)
				{
					house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == id);
				}
			}
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дом не найден", 3000);
				return false;
			}
			if (storageItem != null)
			{
				if (RejectInvalidPropertyStorage(player, profile, storageItem, house))
				{
					return false;
				}
				if (!PreparePropertyMarketLotForRelist(player, LotType.House, id.ToString()))
				{
					return false;
				}
				AuctionManager.CancelAuctionsForProperty(LotType.House, id.ToString());
				if (Manager.IsPropertyHeldInAnotherPlayersStorage(LotType.House, id.ToString(), player.GetUUID()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это имущество на складе маркетплейса у другого игрока", 3000);
					return false;
				}
				if (house.IsOnMarketplace(player))
				{
					return false;
				}
			}
			else
			{
				if (!house.CanBuyProperty(player))
				{
					return false;
				}
				if (house.IsOnMarketplace(player))
				{
					return false;
				}
			}
			break;
		}
		case LotType.Vehicle:
		{
			int num = player.GetCharacterData()?.UUID ?? 0;
			if (!VehicleManager.TryGetVehicleOwnerUuidBySqlId(id, out var ownerUuid))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "ТС не найдено", 3000);
				return false;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(id);
			storageItem = profile.Storage.FirstOrDefault((StorageItem x) => x.Type == LotType.Vehicle && int.TryParse(x.Data, out var result2) && result2 == id);
			if (storageItem != null)
			{
				if (ownerUuid > 0)
				{
					DropStorageItem(profile, storageItem);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (ownerUuid == num) ? "Конфликт: транспорт уже оформлен на вас" : "Запись на складе устарела и была удалена", 3000);
					return false;
				}
				if (!PreparePropertyMarketLotForRelist(player, LotType.Vehicle, id.ToString()))
				{
					return false;
				}
				AuctionManager.CancelAuctionsForProperty(LotType.Vehicle, id.ToString());
				if (Manager.IsPropertyHeldInAnotherPlayersStorage(LotType.Vehicle, id.ToString(), num))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это имущество на складе маркетплейса у другого игрока", 3000);
					return false;
				}
				if (Manager.HasLiveMarketPropertyInMemory(LotType.Vehicle, id.ToString()) || AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, id.ToString()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт выставлен на маркетплейсе, взаимодействие с ним невозможно", 3000);
					return false;
				}
				break;
			}
			if (ownerUuid != num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "ТС не найдено", 3000);
				return false;
			}
			if (vehicleToAutoId != null)
			{
				if (!vehicleToAutoId.CanBuyProperty(player))
				{
					return false;
				}
				if (vehicleToAutoId.IsOnMarketplace(player))
				{
					return false;
				}
			}
			else
			{
				if (Manager.TryGetPropertyStorageHolder(LotType.Vehicle, id.ToString(), out var uuid) && uuid != num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Этот транспорт хранится на складе маркетплейса у игрока #{uuid}", 3000);
					return false;
				}
				if (Manager.HasLiveMarketPropertyInMemory(LotType.Vehicle, id.ToString()) || AuctionManager.HasLiveAuctionPropertyInMemory(LotType.Vehicle, id.ToString()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт выставлен на маркетплейсе, взаимодействие с ним невозможно", 3000);
					return false;
				}
			}
			if (VehicleLombardRepository.IsAutoInLombard(id))
			{
				return false;
			}
			break;
		}
		}
		if ((type == LotType.House || type == LotType.Business || type == LotType.Vehicle || type == LotType.Atm) && Manager.TryGetLotByTypeData(type, id.ToString(), out MarketItem _))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Имущество уже на продаже", 3000);
			return false;
		}
		return true;
	}

	private static void DropStorageItem(UserProfile profile, StorageItem storageItem)
	{
		Manager.MutateProfile(profile, (UserProfile p) =>
		{
			p.RemoveItem(storageItem, updateStorage: true, persist: false);
		});
	}

	private static string CreateData(LotType lotType, int id, string title, string extraData, int count)
	{
		switch (lotType)
		{
		case LotType.Service:
			if (title == null)
			{
				return "";
			}
			return title.Trim();
		case LotType.Item:
		case LotType.Clothes:
			return $"{id}@@{count}@@{extraData}";
		default:
			return id.ToString();
		}
	}

	private static string TruncateField(string input, int maxLength)
	{
		if (string.IsNullOrEmpty(input))
		{
			return string.Empty;
		}
		input = input.Trim();
		if (input.Length <= maxLength)
		{
			return input;
		}
		return input.Substring(0, maxLength);
	}
}
