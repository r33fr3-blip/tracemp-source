using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.GunShop.Configs;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GunShop.Methods;

public class Buy : Script
{
	private static readonly ConcurrentDictionary<int, DateTime> _lastBuyTime = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	private static readonly GunShopPurchaseStore Store = new GunShopPurchaseStore(MySQL.GetMainConnectionString);

	public static void ClearLastBuy(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				_lastBuyTime.TryRemove(characterData.UUID, out var _);
			}
		}
	}

	public static void ClearLastBuyForUuid(int uuid)
	{
		_lastBuyTime.TryRemove(uuid, out var _);
	}

	private static void UnlockGunShopBuy(ExtPlayer player, string? productName = null, int? lefts = null, bool success = false)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.e_dev_gun_shop_buyUnlock(player, productName, lefts, success);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void UnlockBuyUi(ExtPlayer player)
	{
		UnlockGunShopBuy(player);
	}

	private static Task<bool> PurchaseAsync(ExtPlayer player, NeptuneEvo.Core.Business business, Product product, int count, int price, bool card, List<InventoryDomainService.WarehouseGrantLine> lines)
	{
		CharacterData character = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (character == null || session == null || business.CashBankId <= 0)
		{
			return Task.FromResult(result: false);
		}
		GunShopPurchase request = new GunShopPurchase
		{
			Uuid = character.UUID,
			BusinessId = business.ID,
			BankId = character.Bank,
			CashBankId = business.CashBankId,
			ProductName = product.Name,
			Count = count,
			Price = price,
			Card = card,
			Lines = lines
		};
		int[] bankIds = new int[2]
		{
			request.CashBankId,
			card ? request.BankId : 0
		}.Where((int id) => id > 0).Distinct().ToArray();
		int[] array = bankIds;
		for (int num = 0; num < array.Length; num++)
		{
			NeptuneEvo.MoneySystem.Bank.EnsureAccountLoaded(array[num]);
		}
		IEnumerable<string> bagKeys = InventoryWriteChannel.OrderedBagKeys($"char_{request.Uuid}").Concat(bankIds.Select(EconomyWriteCoordinator.Bank)).Concat(new string[2]
		{
			EconomyWriteCoordinator.Character(request.Uuid),
			EconomyWriteCoordinator.Business(business.ID)
		});
		Func<CancellationToken, Task<bool>> work = async (CancellationToken ct) =>
		{
			if (EconomyWipeBarrier.IsWalletBlocked(request.Uuid))
			{
				return false;
			}
			if (!card)
			{
				if (!(await EconomyLedger.DrainCharacterAsync(request.Uuid).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
				if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
				{
					return false;
				}
			}
			int[] array2 = bankIds;
			bool result;
			foreach (int bankId in array2)
			{
				if (!(await EconomyLedger.DrainBankAsync(bankId).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				await using ServerBD db = ServerDb.OpenMain();
				NeptuneEvo.MoneySystem.Bank.BankFlushOutcome bankFlushOutcome = await NeptuneEvo.MoneySystem.Bank.SaveHeldAsync(db, bankId).ConfigureAwait(continueOnCapturedContext: false);
				if (bankFlushOutcome != NeptuneEvo.MoneySystem.Bank.BankFlushOutcome.Applied && bankFlushOutcome != NeptuneEvo.MoneySystem.Bank.BankFlushOutcome.StaleEpoch)
				{
					result = false;
					return result;
				}
			}
			await using (ServerBD db = ServerDb.OpenMain())
			{
				if (!(await business.SaveForPurchaseAsync(db).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = false;
					return result;
				}
			}
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.GetCharacterData() != character || player.GetSessionData() != session || !session.IsConnect || session.TempBizID != business.ID || !BusinessManager.BizList.TryGetValue(business.ID, out NeptuneEvo.Core.Business value) || value != business || business.Type != 6 || business.CashBankId != request.CashBankId || character.Bank != request.BankId || !business.Products.Contains(product) || product.Lefts < count || BusinessManager.GetFinalPrice(product) != (long)price / (long)count || (lines.Any((InventoryDomainService.WarehouseGrantLine line) => NeptuneEvo.Chars.Repository.ItemsInfo[line.ItemId].functionType == newItemType.Weapons) && (character.Licenses == null || character.Licenses.Count <= 6 || !character.Licenses[6])))
				{
					return false;
				}
				request.Slots = NeptuneEvo.Chars.Repository.GetMaxSlots(player, "inventory");
				checked
				{
					request.Cost = BusinessManager.GetHistoryUnitCost(product.Name) * count;
					request.Tax = (int)Math.Round((double)price * business.Tax);
				}
				product.Lefts -= count;
				business.IsSave = true;
				return true;
			}, ct, "PurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 89).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			bool committed = false;
			try
			{
				GunShopPurchaseResult result2 = await Store.PurchaseAsync(request, ct).ConfigureAwait(continueOnCapturedContext: false);
				committed = result2.Ok;
				if (!committed)
				{
					result = false;
				}
				else
				{
					while (true)
					{
						try
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (card)
								{
									NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(request.BankId, result2.BuyerBalance, NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(request.BankId));
								}
								else
								{
									EconomyRamProjection.SyncMoneyFromSqlHeld(request.Uuid, result2.BuyerBalance);
								}
								NeptuneEvo.MoneySystem.Bank.SyncBalanceFromSqlHeld(request.CashBankId, result2.BusinessBalance);
							}, "PurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 116).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception ex)
						{
							BusinessManager.Log.Write("Gun shop balance projection pending receipt=" + request.Key + ": " + ex.GetType().Name);
							await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
							continue;
						}
						break;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						business.Pribil += price;
						NeptuneEvo.Businesses.History.Repository.InvalidateStats(business.ID);
						NeptuneEvo.Core.GameLog.Money($"biz({business.ID})", $"bank({request.CashBankId})", price, "bizSaleProfit");
					}, "PurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 130).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result2.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex2)
					{
						BusinessManager.Log.Write("Gun shop projection receipt=" + request.Key + ": " + ex2.GetType().Name);
					}
					result = true;
				}
			}
			finally
			{
				if (!committed)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						product.Lefts += count;
						business.IsSave = true;
					}, "PurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 143).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			return result;
		};
		string key = request.Key;
		return InventoryWriteChannel.RunAsync(bagKeys, work, default, key);
	}

	[CustomEvent("e-dev.gun-shop.buy")]
	public static async Task On(ExtPlayer player, string productName, string paymentType, int count)
	{
		InboundArgs.e_dev_gun_shop_buyArgs dto;
		string error;
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => On(live, productName, paymentType, count), default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 157) != TaskQueueAdmitResult.Accepted)
			{
				UnlockGunShopBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else if (!InboundArgs.e_dev_gun_shop_buyArgs.TryParse(new object[3] { productName, paymentType, count }, out dto, out error))
		{
			UnlockGunShopBuy(player);
		}
		else
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				UnlockGunShopBuy(player);
				return;
			}
			if (!EconomyInputValidation.IsPositiveAmount(count, 5000))
			{
				UnlockGunShopBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное количество", 3000);
				return;
			}
			using (PlayerSyncLocks.AcquireCharacterLock(player.GetUUID()))
			{
				int uUID = characterData.UUID;
				if (Pending.ContainsKey(uUID))
				{
					return;
				}
				DateTime now = DateTime.Now;
				TimeSpan timeSpan = TimeSpan.FromMilliseconds(500.0);
				if (_lastBuyTime.TryGetValue(uUID, out var value) && now - value < timeSpan)
				{
					double totalSeconds = (timeSpan - (now - value)).TotalSeconds;
					UnlockGunShopBuy(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Слишком быстро! Подождите {totalSeconds:F1} сек.", 3000);
					return;
				}
				if (!Pending.TryAdd(uUID, 0))
				{
					return;
				}
				_lastBuyTime[uUID] = now;
			}
			bool success = false;
			Product purchasedProduct = null;
			int buyerUuid = characterData.UUID;
			int playerId = player.Value;
			int sessionGeneration = sessionData.SessionGeneration;
			int businessId = sessionData.TempBizID;
			try
			{
				try
				{
					if (!BusinessManager.BizList.TryGetValue(businessId, out NeptuneEvo.Core.Business business) || business.Type != 6)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Магазин недоступен", 3000);
						goto end_IL_0373;
					}
					Product product = business.Products.Find((Product x) => x.Name == productName);
					purchasedProduct = product;
					ProductDataConfig productDataConfig = Controller.Config.Products.FirstOrDefault((ProductDataConfig x) => x.IsValid(productName));
					if (product == null || productDataConfig == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет не найден!", 3000);
						goto end_IL_0373;
					}
					ItemId itemId = productDataConfig.ItemId;
					if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo itemInfo))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет не найден!", 3000);
						goto end_IL_0373;
					}
					long num = (long)Math.Max(1, productDataConfig.Count) * (long)count;
					if (num > int.MaxValue)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное количество", 3000);
						goto end_IL_0373;
					}
					int num2 = (int)num;
					if (product.Lefts < count)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
						goto end_IL_0373;
					}
					long finalPrice = BusinessManager.GetFinalPrice(product);
					if (finalPrice < 1 || finalPrice > int.MaxValue / count)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма покупки недопустима", 3000);
						goto end_IL_0373;
					}
					long totalPrice = finalPrice * count;
					if (NeptuneEvo.Chars.Repository.isFreeSlots(player, itemId, num2) != 0)
					{
						goto end_IL_0373;
					}
					if (paymentType != "Wallet" && paymentType != "Card")
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный способ оплаты!", 3000);
						goto end_IL_0373;
					}
					if ((paymentType == "Wallet" && characterData.Money < totalPrice) || (paymentType == "Card" && NeptuneEvo.MoneySystem.Bank.GetBalance(characterData.Bank) < totalPrice))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств!", 3000);
						goto end_IL_0373;
					}
					if (itemInfo.functionType == newItemType.Weapons && (characterData.Licenses == null || characterData.Licenses.Count <= 6 || !characterData.Licenses[6]))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет лицензии на оружие!", 3000);
						goto end_IL_0373;
					}
					int price = (int)totalPrice;
					List<InventoryDomainService.WarehouseGrantLine> list = new List<InventoryDomainService.WarehouseGrantLine>();
					if (itemInfo.functionType == newItemType.Weapons)
					{
						int num3 = (CustomDamage.WeaponsHP.TryGetValue(itemId, out var value2) ? value2 : 100);
						for (int num4 = 0; num4 < num2; num4++)
						{
							list.Add(new InventoryDomainService.WarehouseGrantLine
							{
								ItemId = itemId,
								Count = 1,
								Data = $"{WeaponRepository.GetSerial(isFraction: false, business.ID)}_{num3}"
							});
						}
					}
					else if (BodyArmorCatalog.IsBodyArmor(itemId))
					{
						int maxArmor = BodyArmorCatalog.GetMaxArmor(itemId);
						int value3 = maxArmor;
						if (!string.IsNullOrEmpty(productDataConfig.ItemData) && int.TryParse(productDataConfig.ItemData, out var result))
						{
							value3 = result;
						}
						value3 = Math.Clamp(value3, 1, maxArmor);
						for (int num5 = 0; num5 < num2; num5++)
						{
							list.Add(new InventoryDomainService.WarehouseGrantLine
							{
								ItemId = itemId,
								Count = 1,
								Data = BodyArmorSerial.BlackMarket(value3, maxArmor)
							});
						}
					}
					else
					{
						list.Add(new InventoryDomainService.WarehouseGrantLine
						{
							ItemId = itemId,
							Count = num2,
							Data = productDataConfig.ItemData
						});
					}
					if (!(await PurchaseAsync(player, business, product, count, price, paymentType == "Card", list)))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
						goto end_IL_0373;
					}
					success = true;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						NeptuneEvo.Core.GameLog.Money($"player({buyerUuid})", $"biz({business.ID})", totalPrice, "buyWShop(" + productName + ")");
						if (Trigger.TryResolvePlayer(playerId, sessionGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == buyerUuid)
						{
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							if (itemInfo.functionType == newItemType.Weapons || itemInfo.functionType == newItemType.MeleeWeapons)
							{
								NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 130);
							}
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили " + itemInfo.Name + " за " + Wallet.Format(totalPrice) + "$", 3000);
						}
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 337).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_035e;
					end_IL_0373:;
				}
				catch (Exception ex)
				{
					BusinessManager.Log.Write($"Gun shop purchase uuid={buyerUuid}: {ex.GetType().Name}");
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryResolvePlayer(playerId, sessionGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == buyerUuid)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить покупку. Проверьте инвентарь перед повтором.", 4000);
						}
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 350).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_035e;
				}
				end_IL_035e:;
			}
			finally
			{
				Pending.TryRemove(buyerUuid, out var _);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, sessionGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == buyerUuid)
					{
						ExtPlayer player3 = player2;
						string productName2 = productName;
						SessionData? sessionData2 = player2.GetSessionData();
						UnlockGunShopBuy(player3, productName2, (sessionData2 == null || sessionData2.TempBizID != businessId) ? ((int?)null) : purchasedProduct?.Lefts, success);
					}
				}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GunShop\\Methods\\Buy.cs", 359).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}
}
