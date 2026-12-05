using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class BuyLot : Script
{
	private static readonly nLog Log = new nLog("BuyLot");

	private static void UnlockBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && Main.SafeEntityExists(player))
			{
				ClientEvents.client_marketPlace_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.marketPlace.buy")]
	public static void On(ExtPlayer player, int id, int count, string paymentType)
	{
		if (!InboundArgs.server_marketPlace_buyArgs.TryParse(new object[3] { id, count, paymentType }, out var dto, out var _))
		{
			UnlockBuy(player);
			return;
		}
		id = dto.A0;
		count = dto.A1;
		paymentType = dto.A2;
		if (!(player == null) && Main.SafeEntityExists(player))
		{
			if (Admin.IsServerStoping)
			{
				UnlockBuy(player);
			}
			else if (count <= 0 || count > 10000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное количество товара!", 3000);
				UnlockBuy(player);
			}
			else if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => OnInternalAsync(live, id, count, paymentType), default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 140) != TaskQueueAdmitResult.Accepted)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static async Task OnInternalAsync(ExtPlayer player, int id, int count, string paymentType)
	{
		try
		{
			try
			{
				if (paymentType != "Card")
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Оплата наличными недоступна! Используйте карту.", 3000);
					}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 158).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_007d;
				}
				var (num, num2) = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Main.SafeEntityExists(player))
					{
						return (Uuid: 0, BankId: 0);
					}
					using (PlayerSyncLocks.AcquireCharacterLock(player.GetUUID()))
					{
						return (Uuid: player.GetUUID(), BankId: player.GetCharacterData()?.Bank ?? 0);
					}
				}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 164).ConfigureAwait(continueOnCapturedContext: false);
				if (num <= 0 || num2 <= 0)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счёта для оплаты", 3000);
					}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 178).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_007d;
				}
				if (Admin.IsServerStoping)
				{
					goto end_IL_007d;
				}
				MarketplacePurchaseStore.ReserveResult reserved = await MarketplacePurchaseStore.ReserveAsync(id, num, num2, count).ConfigureAwait(continueOnCapturedContext: false);
				if (reserved.Purchase == null)
				{
					string message;
					if (reserved.Error == "lot_busy")
					{
						message = "Лот уже покупает другой игрок";
					}
					else if (reserved.Error == "own_lot")
					{
						message = "Вы не можете купить свой лот!";
					}
					else if (reserved.Error == "count")
					{
						message = "Недостаточно товара в лоте!";
					}
					else if (reserved.Error == "storage_full")
					{
						message = "Недостаточно места в хранилище маркетплейса";
					}
					else if (reserved.Error == "undeliverable")
					{
						message = "Лот недоступен для покупки и был снят с продажи";
					}
					else if (reserved.Error == "integrity")
					{
						message = "Не удалось зарезервировать лот, попробуйте ещё раз";
					}
					else
					{
						message = ((reserved.Error == "invalid") ? "Некорректные данные покупки" : "Лот не найден или изменён");
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
					}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 206).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_007d;
				}
				if (Admin.IsServerStoping)
				{
					if (!(await MarketplacePurchaseStore.ClaimLeaseAsync(reserved.Purchase.Id).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return;
					}
					try
					{
						await Settlement.CancelReservationAsync(reserved.Purchase, "stopping").ConfigureAwait(continueOnCapturedContext: false);
					}
					finally
					{
						try
						{
							await MarketplacePurchaseStore.ReleaseLeaseAsync(reserved.Purchase.Id).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
					goto end_IL_007d;
				}
				await MarketplacePurchaseFlow.ResumeAsync(reserved.Purchase).ConfigureAwait(continueOnCapturedContext: false);
				goto end_IL_004b;
				end_IL_007d:;
			}
			catch (Exception arg)
			{
				Console.WriteLine($"[MarketPlace Buy Error] {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player != null && Main.SafeEntityExists(player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка при покупке!", 3000);
					}
				}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 239).ConfigureAwait(continueOnCapturedContext: false);
				goto end_IL_004b;
			}
			end_IL_004b:;
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!(player == null) && Main.SafeEntityExists(player))
				{
					UnlockBuy(player);
					Manager.UpdateStorage(player);
					if (player.GetMarketPlaceSession(out AppSession appSession))
					{
						Manager.SetPage(player, appSession.Page ?? "main", forceRefresh: true);
					}
				}
			}, "OnInternalAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 248).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static bool IsPossibleToGet(ExtPlayer player, LotType lotType)
	{
		switch (lotType)
		{
		case LotType.Vehicle:
			if (VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0) >= GarageManager.GetMaxOwnedVehicles(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас максимальное кол-во машин", 3000);
				return false;
			}
			break;
		case LotType.House:
		{
			int maxHouseSlots = NeptuneEvo.Premium.Repository.GetMaxHouseSlots(player);
			if (HouseManager.GetOwnedHouses(player).Count >= maxHouseSlots)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы не можете владеть больше {maxHouseSlots} недвижимости", 3000);
				return false;
			}
			break;
		}
		case LotType.Business:
		{
			int maxBusinessSlots2 = NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player);
			if (BusinessManager.GetOwnedBusinessCount(player) >= maxBusinessSlots2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGetMoreThanBiz, maxBusinessSlots2), 3000);
				return false;
			}
			break;
		}
		case LotType.Atm:
		{
			int maxBusinessSlots = NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player);
			if (BusinessManager.GetOwnedBusinessCount(player) >= maxBusinessSlots)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGetMoreThanBiz, maxBusinessSlots), 3000);
				return false;
			}
			break;
		}
		}
		return true;
	}

	public static bool CanAcceptEstate(LotType lotType, string? data)
	{
		switch (lotType)
		{
		case LotType.House:
		{
			if (!int.TryParse(data, out var houseId))
			{
				return false;
			}
			House house = HouseManager.Houses.Find((House x) => x.ID == houseId);
			if (house != null)
			{
				return !house.IsOwned;
			}
			return false;
		}
		case LotType.Business:
		{
			if (!int.TryParse(data, out var result2))
			{
				return false;
			}
			if (!BusinessManager.BizList.TryGetValue(result2, out Business value))
			{
				return false;
			}
			return !value.IsOwner();
		}
		case LotType.Atm:
		{
			if (!int.TryParse(data, out var result3))
			{
				return false;
			}
			AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)result3);
			if (byId != null)
			{
				return !byId.IsOwner();
			}
			return false;
		}
		case LotType.Vehicle:
		{
			if (!int.TryParse(data, out var result))
			{
				return false;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(result);
			if (vehicleToAutoId == null)
			{
				return false;
			}
			if (vehicleToAutoId.OwnerUuid > 0)
			{
				return false;
			}
			if (!VehicleManager.IsVehicleClearedForMarketplace(vehicleToAutoId))
			{
				return VehicleManager.ClearPersonalVehicleOwnerForMarket(vehicleToAutoId, deleteWorldEntity: false);
			}
			return true;
		}
		default:
			return true;
		}
	}

	[CustomEvent("server.marketPlace.unload")]
	public static void Unload(ExtPlayer player, int lotId)
	{
		if (!InboundArgs.server_marketPlace_unloadArgs.TryParse(new object[1] { lotId }, out var dto, out var _))
		{
			return;
		}
		lotId = dto.A0;
		if (player == null || !Main.SafeEntityExists(player) || Admin.IsServerStoping)
		{
			return;
		}
		Manager.WithUserProfile(player, () =>
		{
			UnloadInternal(player, lotId);
		}, () =>
		{
			if (Main.SafeEntityExists(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля маркетплейса", 3000);
			}
		});
	}

	private static bool IsWipeHoldingMarketplace(int uuid)
	{
		if (!MarketProfilePersistenceQueue.IsPurging(uuid) && !MarketProfilePersistenceQueue.IsResurrectBlocked(uuid))
		{
			return CharacterWipeJobs.IsMutationBlocked(uuid);
		}
		return true;
	}

	private static async Task RevertClaimUnderWipeHoldAsync(OwnershipAssetKind kind, int propertyId, int uuid)
	{
		if (!(await MarketplaceOwnership.TryClearAsync($"market:claim:wipe_hold_revert:{kind}:{propertyId}:{uuid}", "market_claim_wipe_hold_revert", kind, propertyId, uuid).ConfigureAwait(continueOnCapturedContext: false)) && MarketplaceOwnership.TryReadLive(kind, propertyId, out var ownerUuid) && ownerUuid != 0 && ownerUuid == uuid && !(await MarketplaceOwnership.TryClearAsync($"market:claim:wipe_hold_revert:{kind}:{propertyId}:{uuid}:retry1", "market_claim_wipe_hold_revert", kind, propertyId, uuid).ConfigureAwait(continueOnCapturedContext: false)) && MarketplaceOwnership.TryReadLive(kind, propertyId, out ownerUuid) && ownerUuid != 0 && ownerUuid == uuid)
		{
			EconomyIntegrityDiagnostics.AlertOperational("market_claim_wipe_hold_revert_stuck", $"kind={kind} property={propertyId} uuid={uuid}");
			Console.WriteLine($"[MarketPlace] wipe-hold claim revert stuck kind={kind} property={propertyId} uuid={uuid}");
		}
	}

	private static async Task UnloadInternal(ExtPlayer player, int lotId)
	{
		if (!player.GetMarketPlaceProfile(out UserProfile userProfile) || userProfile.Storage == null)
		{
			return;
		}
		StorageItem storageItem = userProfile.Storage.Find((StorageItem x) => x.Id == lotId);
		if (storageItem == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет не найден", 3000);
		}
		else
		{
			if (!IsPossibleToGet(player, storageItem.Type))
			{
				return;
			}
			if ((storageItem.Type == LotType.Item || storageItem.Type == LotType.Clothes) && int.TryParse(storageItem.Data, out var result) && result > 0)
			{
				InventoryItemData itemDataBySqlId = NeptuneEvo.Chars.Repository.GetItemDataBySqlId($"marketStorage_{player.GetUUID()}", "marketStorage", result);
				if (itemDataBySqlId != null && itemDataBySqlId.ItemId == ItemId.Bag && NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Bag) != 0)
				{
					return;
				}
			}
			List<StorageItem> sameSlots = userProfile.Storage.Where((StorageItem x) => x.Type == storageItem.Type && x.Data == storageItem.Data).ToList();
			if (MarketplaceOwnership.TryResolveKind(storageItem.Type, out var claimKind))
			{
				if (!int.TryParse(storageItem.Data, out var propertyId) || propertyId <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
					return;
				}
				if (!MarketplaceOwnership.TryReadLive(claimKind, propertyId, out var ownerUuid))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
					return;
				}
				int uuid = player.GetUUID();
				LotType lotType = storageItem.Type;
				string deliveryKey = storageItem.DeliveryKey;
				if (!Manager.IsLiveUserProfile(userProfile))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля маркетплейса", 3000);
				}
				else if (ownerUuid == uuid)
				{
					LotType ghostLotType = lotType;
					int ghostPropertyId = propertyId;
					int ghostUuid = uuid;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						if (!Admin.IsServerStoping)
						{
							if (await MarketplaceListingStore.HasBlockingMarketPresenceAsync(ghostLotType, ghostPropertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false))
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Main.SafeEntityExists(player))
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Имущество сейчас на продаже", 3000);
									}
								}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 598).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								var (flag, num) = await MarketplaceOwnership.TryReadDbAsync(claimKind, ghostPropertyId).ConfigureAwait(continueOnCapturedContext: false);
								if (!flag || num != ghostUuid)
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (Main.SafeEntityExists(player))
										{
											Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
										}
									}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 611).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (Main.SafeEntityExists(player))
										{
											int ownerUuid2;
											if (!player.GetMarketPlaceProfile(out UserProfile userProfile2) || userProfile2.Storage == null || !Manager.IsLiveUserProfile(userProfile2))
											{
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля маркетплейса", 3000);
											}
											else if (!MarketplaceOwnership.TryReadLive(claimKind, ghostPropertyId, out ownerUuid2) || ownerUuid2 != ghostUuid)
											{
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
											}
											else
											{
												List<StorageItem> ownedSlots = userProfile2.Storage.Where((StorageItem x) => x.Type == lotType && x.Data == propertyId.ToString()).ToList();
												Manager.MutateProfile(userProfile2, (UserProfile p) =>
												{
													foreach (StorageItem item in ownedSlots)
													{
														p.RemoveItem(item, updateStorage: false, persist: false);
													}
												});
												Manager.UpdateStorage(player);
												Zdobich.TryAutoComplete(player);
												Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно забрали предмет со склада!", 3000);
											}
										}
									}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 620).ConfigureAwait(continueOnCapturedContext: false);
								}
							}
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 591) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
				else if (ownerUuid != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						bool liveBeforeClaim = false;
						bool wipeHoldBeforeClaim = false;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							wipeHoldBeforeClaim = IsWipeHoldingMarketplace(uuid);
							liveBeforeClaim = !wipeHoldBeforeClaim && player.GetMarketPlaceProfile(out UserProfile userProfile2) && Manager.IsLiveUserProfile(userProfile2);
						}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 671).ConfigureAwait(continueOnCapturedContext: false);
						if (wipeHoldBeforeClaim || !liveBeforeClaim)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Main.SafeEntityExists(player))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля маркетплейса", 3000);
								}
							}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 680).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							var (flag, blockedByMarket) = await MarketplaceOwnership.TryClaimAsync(claimKind, propertyId, uuid, deliveryKey).ConfigureAwait(continueOnCapturedContext: false);
							if (!flag)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Main.SafeEntityExists(player))
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, blockedByMarket ? "Имущество сейчас на продаже" : "Не удалось забрать имущество", 3000);
									}
								}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 693).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								bool wipeHoldAfterClaim = false;
								await Trigger.RunOnMainThreadAsync(() =>
								{
									wipeHoldAfterClaim = IsWipeHoldingMarketplace(uuid);
								}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 707).ConfigureAwait(continueOnCapturedContext: false);
								if (wipeHoldAfterClaim)
								{
									await RevertClaimUnderWipeHoldAsync(claimKind, propertyId, uuid).ConfigureAwait(continueOnCapturedContext: false);
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (Main.SafeEntityExists(player))
										{
											Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка профиля маркетплейса", 3000);
										}
									}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 715).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (Main.SafeEntityExists(player))
										{
											MarketplaceOwnership.ProjectSet(claimKind, propertyId, uuid, 0, player);
											Action<UserProfile> action = (UserProfile p) =>
											{
												if (p.Storage == null)
												{
													return;
												}
												foreach (StorageItem item2 in p.Storage.Where((StorageItem x) => x.Type == lotType && x.Data == propertyId.ToString()).ToList())
												{
													p.RemoveItem(item2, updateStorage: false, persist: false);
												}
											};
											if (player.GetMarketPlaceProfile(out UserProfile userProfile2) && Manager.IsLiveUserProfile(userProfile2))
											{
												Manager.MutateProfile(userProfile2, action);
												Manager.UpdateStorage(player);
											}
											else
											{
												Manager.MutateProfileWarm(uuid, action, "UnloadClaim");
											}
											Zdobich.TryAutoComplete(player);
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно забрали предмет со склада!", 3000);
										}
									}, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 724).ConfigureAwait(continueOnCapturedContext: false);
								}
							}
						}
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UnloadInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\BuyLot.cs", 664) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			if (await SetToEstate(player.GetUUID(), storageItem.Type, storageItem.Data, 1, moveStorage: false, player).ConfigureAwait(continueOnCapturedContext: false) != SetToEstateResult.Success)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось забрать имущество", 3000);
				return;
			}
			Manager.MutateProfile(userProfile, (UserProfile p) =>
			{
				foreach (StorageItem item3 in sameSlots)
				{
					p.RemoveItem(item3, updateStorage: false, persist: false);
				}
			});
			Manager.UpdateStorage(player);
			Zdobich.TryAutoComplete(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно забрали предмет со склада!", 3000);
		}
	}

	public static async Task<SetToEstateResult> SetToEstate(int uuid, LotType lotType, string? data, int count, bool moveStorage = true, ExtPlayer? onlinePlayer = null, string? deliveryKey = null)
	{
		if (Manager.IsEstateStorageType(lotType) && !string.IsNullOrEmpty(data))
		{
			Task<SetToEstateResult> task;
			lock (Manager.GetPropertyOpLock(lotType, data))
			{
				task = SetToEstateCore(uuid, lotType, data, count, moveStorage, onlinePlayer, deliveryKey);
			}
			return await task.ConfigureAwait(continueOnCapturedContext: false);
		}
		return await SetToEstateCore(uuid, lotType, data, count, moveStorage, onlinePlayer, deliveryKey).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<SetToEstateResult> SetToEstateCore(int uuid, LotType lotType, string? data, int count, bool moveStorage, ExtPlayer? onlinePlayer, string? deliveryKey)
	{
		if (!Manager.TryGetUserProfile(uuid, out UserProfile userProfile))
		{
			return SetToEstateResult.RetryableFailure;
		}
		if (!string.IsNullOrEmpty(deliveryKey) && userProfile.Storage.Any((StorageItem x) => x.DeliveryKey == deliveryKey))
		{
			return SetToEstateResult.Success;
		}
		if (!Manager.IsLiveUserProfile(userProfile))
		{
			return SetToEstateResult.RetryableFailure;
		}
		if (moveStorage && (lotType == LotType.House || lotType == LotType.Business || lotType == LotType.Atm) && !MarketStorageSlots.CanAcceptEstateToStorage(uuid, lotType))
		{
			return SetToEstateResult.PermanentFailure;
		}
		if (!Main.TryGetPlayerName(uuid, out string name))
		{
			name = string.Empty;
		}
		switch (lotType)
		{
		case LotType.House:
		{
			if (!int.TryParse(data, out var houseId))
			{
				return SetToEstateResult.PermanentFailure;
			}
			House house = HouseManager.Houses.Find((House x) => x.ID == houseId);
			if (house == null)
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (moveStorage)
			{
				if (house.IsOwned)
				{
					Console.WriteLine($"[MarketPlace SetToEstate] House {houseId} moveStorage blocked: owner={house.Owner}");
					return SetToEstateResult.PermanentFailure;
				}
				break;
			}
			return SetToEstateResult.PermanentFailure;
		}
		case LotType.Business:
		{
			if (!int.TryParse(data, out var result2))
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (!BusinessManager.BizList.TryGetValue(result2, out Business value))
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (moveStorage && value.IsOwner())
			{
				Console.WriteLine($"[MarketPlace SetToEstate] Business {result2} moveStorage blocked: owner={value.Owner}");
				return SetToEstateResult.PermanentFailure;
			}
			if (!moveStorage)
			{
				return SetToEstateResult.PermanentFailure;
			}
			break;
		}
		case LotType.Atm:
		{
			if (!int.TryParse(data, out var result3))
			{
				return SetToEstateResult.PermanentFailure;
			}
			AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)result3);
			if (byId == null)
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (moveStorage && byId.IsOwner())
			{
				Console.WriteLine($"[MarketPlace SetToEstate] ATM {result3} moveStorage blocked: owner={byId.OwnerUuid}");
				return SetToEstateResult.PermanentFailure;
			}
			if (!moveStorage)
			{
				return SetToEstateResult.PermanentFailure;
			}
			break;
		}
		case LotType.Vehicle:
		{
			if (!int.TryParse(data, out var result4))
			{
				return SetToEstateResult.PermanentFailure;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(result4);
			if (vehicleToAutoId == null)
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (moveStorage)
			{
				if (!VehicleManager.IsVehicleClearedForMarketplace(vehicleToAutoId) && (vehicleToAutoId.OwnerUuid > 0 || !VehicleManager.ClearPersonalVehicleOwnerForMarket(vehicleToAutoId, deleteWorldEntity: false)))
				{
					Console.WriteLine($"[MarketPlace SetToEstate] Vehicle {result4} moveStorage blocked: ownerUuid={vehicleToAutoId.OwnerUuid}");
					return SetToEstateResult.PermanentFailure;
				}
				break;
			}
			if (string.IsNullOrEmpty(name))
			{
				return SetToEstateResult.PermanentFailure;
			}
			if (!VehicleManager.IsVehicleClearedForMarketplace(vehicleToAutoId) && vehicleToAutoId.OwnerUuid > 0)
			{
				Console.WriteLine($"[MarketPlace SetToEstate] Vehicle {result4} unload blocked: ownerUuid={vehicleToAutoId.OwnerUuid}");
				return SetToEstateResult.PermanentFailure;
			}
			if (!VehicleManager.IsVehicleClearedForMarketplace(vehicleToAutoId))
			{
				VehicleManager.ClearPersonalVehicleOwnerForMarket(vehicleToAutoId, deleteWorldEntity: false);
			}
			ExtPlayer extPlayer = onlinePlayer ?? Main.GetPlayerByUUID(uuid);
			if (extPlayer != null && extPlayer.IsCharacterData())
			{
				VehicleManager.AssignPersonalVehicleToOwner(extPlayer, vehicleToAutoId);
				Zdobich.TryComplete(extPlayer, zdobich_quests.BuyCar);
				Zdobich.TryAutoComplete(extPlayer);
			}
			else
			{
				VehicleManager.AssignPersonalVehicleToOwner(uuid, vehicleToAutoId);
			}
			break;
		}
		case LotType.Item:
		case LotType.Clothes:
		{
			if (string.IsNullOrEmpty(data))
			{
				return SetToEstateResult.PermanentFailure;
			}
			string[] array = data.Split("@@");
			if (array.Length < 3 || !int.TryParse(array[0], out var result))
			{
				return SetToEstateResult.PermanentFailure;
			}
			ItemId itemId = (ItemId)result;
			string itemDataStr = array[2];
			if (!(await MarketStorageItems.TryPlaceItemClothesAsync(uuid, lotType, itemId, count, itemDataStr, deliveryKey, allowOverCapacity: true).ConfigureAwait(continueOnCapturedContext: false)))
			{
				if (!(await MarketStorageItems.TryPlaceWarehouseAsync(uuid, itemId, count, itemDataStr, allowOverCapacity: true).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Console.WriteLine($"[MarketPlace SetToEstate] Failed to add item {itemId} to marketStorage_{uuid}/warehouse_{uuid}");
					return SetToEstateResult.PermanentFailure;
				}
				Console.WriteLine($"[MarketPlace SetToEstate] Delivered item {itemId} to warehouse_{uuid} (marketStorage full)");
			}
			break;
		}
		}
		if (moveStorage && lotType != LotType.Item && lotType != LotType.Clothes)
		{
			Manager.OnPropertyOwnerChanged(lotType, data, uuid, removeAuctionAndMarketLots: false);
			StorageItem storageItem = new StorageItem
			{
				Type = lotType,
				Data = data,
				EndDate = ServerTime.NowMsk.AddDays(4.0),
				DeliveryKey = deliveryKey
			};
			Manager.MutateProfile(userProfile, (UserProfile p) =>
			{
				p.AddItem(storageItem, updateUi: false, persist: false);
			});
		}
		else if (!moveStorage && (lotType == LotType.House || lotType == LotType.Business || lotType == LotType.Vehicle || lotType == LotType.Atm))
		{
			Manager.OnPropertyOwnerChanged(lotType, data, uuid, removeAuctionAndMarketLots: false);
		}
		return SetToEstateResult.Success;
	}
}
