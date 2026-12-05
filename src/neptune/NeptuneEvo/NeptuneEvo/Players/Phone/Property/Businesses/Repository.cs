using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Property.Businesses;

public class Repository
{
	private static readonly nLog Log = new nLog("Repository");

	public static void GetData(ExtPlayer player, int bizId)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			ClientEvents.client_phone_business_loadFailed(player);
			return;
		}
		if (player.GetCharacterData() == null)
		{
			ClientEvents.client_phone_business_loadFailed(player);
			return;
		}
		if (!BusinessManager.IsBizOwner(player, bizId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			ClientEvents.client_phone_business_loadFailed(player);
			return;
		}
		sessionData.SelectData.SelectedBiz = bizId;
		if (!BusinessManager.BizList.TryGetValue(bizId, out Business value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			ClientEvents.client_phone_business_loadFailed(player);
			return;
		}
		if (Trigger.IsOnMainThread && ((value.CashBankId > 0 && !Bank.Accounts.ContainsKey(value.CashBankId)) || (value.BankID > 0 && !Bank.Accounts.ContainsKey(value.BankID))))
		{
			int cashId = value.CashBankId;
			int taxId = value.BankID;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				Bank.EnsureAccountLoaded(cashId);
				Bank.EnsureAccountLoaded(taxId);
				Trigger.SetMainTask(() =>
				{
					GetData(player, bizId);
				}, "GetData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 73);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 69) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		ClientphoneBusinessInitA0Payload clientphoneBusinessInitA0Payload = new ClientphoneBusinessInitA0Payload
		{
			type = value.Type,
			tax = PriceMath.SafeDoubleToInt64((double)value.SellPrice / 100.0 * value.Tax),
			cash = Bank.GetBalance(value.CashBankId),
			taxCash = Bank.GetBalance(value.BankID),
			pribil = value.Pribil,
			zatratq = value.Zatratq
		};
		List<PhoneBizStockRow> list = new List<PhoneBizStockRow>();
		foreach (Product product in value.Products)
		{
			if (!BusinessManager.BusProductsData.ContainsKey(product.Name))
			{
				continue;
			}
			BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[product.Name];
			int num4 = ((busProductData.OtherPrice > 0) ? busProductData.OtherPrice : busProductData.Price);
			long finalPrice = BusinessManager.GetFinalPrice(product);
			list.Add(new PhoneBizStockRow
			{
				name = product.Name,
				count = product.Lefts,
				maxCount = busProductData.MaxCount,
				price = finalPrice,
				otherPrice = busProductData.OtherPrice,
				defaultPrice = busProductData.Price,
				minPrice = GetPriceMin(product.Name, value.Type, busProductData.Price),
				maxPrice = GetPriceMax(product.Name, value.Type, busProductData.Price),
				itemId = busProductData.ItemId,
				productType = busProductData.Type,
				markup = product.Price
			});
			num += product.Lefts;
			num2 += busProductData.MaxCount;
			if (product.Ordered)
			{
				continue;
			}
			int num5 = 0;
			if (value.Type >= 2 && value.Type <= 5)
			{
				num5 = 3;
			}
			else
			{
				if (product.Lefts >= busProductData.MaxCount)
				{
					continue;
				}
				num5 = busProductData.MaxCount - product.Lefts;
			}
			num3 += num5 * num4;
		}
		clientphoneBusinessInitA0Payload.whCount = num;
		clientphoneBusinessInitA0Payload.whMaxCount = num2;
		clientphoneBusinessInitA0Payload.whPriceMaxCount = num3;
		clientphoneBusinessInitA0Payload.sellPrice = Wallet.GetPriceToVip(player, value.SellPrice);
		clientphoneBusinessInitA0Payload.atmIndex = -1;
		long num6 = ((value.SellPrice == 0L) ? 0 : PriceMath.SafeDoubleToInt64((double)value.SellPrice / 100.0 * value.Tax));
		long balance = Bank.GetBalance(value.BankID);
		clientphoneBusinessInitA0Payload.bizPaid = (int)((balance != 0L && num6 != 0L) ? Math.Min(2147483647L, balance / num6) : 0);
		List<PhoneBizOrderRow> list2 = new List<PhoneBizOrderRow>();
		foreach (Order order in value.Orders)
		{
			list2.Add(new PhoneBizOrderRow
			{
				uid = order.UID,
				name = order.Name,
				count = order.Amount,
				taked = order.Taked
			});
		}
		ClientEvents.client_phone_business_init(player, EventJson.Of(clientphoneBusinessInitA0Payload), EventJson.Of(list), EventJson.Of(list2));
	}

	private static int GetPriceMin(string productName, int bizType, int price)
	{
		return 0;
	}

	private static int GetPriceMax(string productName, int bizType, int price)
	{
		if (!BusinessManager.BusProductsData.ContainsKey(productName))
		{
			return 100;
		}
		return BusinessManager.BusProductsData[productName].Percent;
	}

	private static int CountMinOrder(int bizType)
	{
		switch (bizType)
		{
		default:
			return 10;
		case 2:
		case 3:
		case 4:
		case 5:
		case 14:
			return 1;
		}
	}

	public static void AddOrder(ExtPlayer player, string name, int value)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int bizId = sessionData.SelectData.SelectedBiz;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, bizId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		Business business = BusinessManager.BizList[bizId];
		Product product = business.Products.FirstOrDefault((Product p) => p.Name == name);
		if (product == null)
		{
			return;
		}
		if (product.Ordered)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyOrderedThis), 3000);
			return;
		}
		BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[product.Name];
		if (value < CountMinOrder(business.Type))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Enter10To, busProductData.MaxCount - product.Lefts), 5000);
			return;
		}
		if (product.Lefts + value > busProductData.MaxCount)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxCol, busProductData.MaxCount - product.Lefts), 5000);
			return;
		}
		int price = ((busProductData.OtherPrice > 0) ? busProductData.OtherPrice : busProductData.Price);
		price = value * price;
		int bankId = characterData.Bank;
		string productName = product.Name;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = await BankTransferStore.TryDebitAsync(bankId, price, player).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Business value2;
				if (!ok)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
				}
				else if (BusinessManager.BizList.TryGetValue(bizId, out value2))
				{
					Product product2 = value2.Products.FirstOrDefault((Product p) => p.Name == productName);
					if (product2 != null && !product2.Ordered)
					{
						value2.Zatratq += price;
						GameLog.Money($"bank({bankId})", "server", price, "bizOrder");
						Order order = new Order(product2.Name, value);
						do
						{
							order.UID = ThreadSafeRandom.Next(0, 999999);
						}
						while (BusinessManager.Orders.ContainsKey(order.UID));
						product2.Ordered = true;
						value2.Orders.Add(order);
						BusinessManager.Orders.TryAdd(order.UID, value2.ID);
						ClientEvents.client_phone_business_cAddOrder(player, order.UID, order.Name, order.Amount);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OrderedAmount, product2.Name, value, order.UID), 3000);
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.ZakazNumber, order.UID));
					}
				}
			}, "AddOrder", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 241).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AddOrder", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 238) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void MaxProducts(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int selectedBiz = sessionData.SelectData.SelectedBiz;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, selectedBiz))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		Business business = BusinessManager.BizList[selectedBiz];
		string text = "Вы действительно хотите купить:<br/>";
		List<Product> list = business.Products.Where((Product p) => !p.Ordered).ToList();
		int num = 0;
		int num2 = 0;
		bool flag = false;
		foreach (Product item in list)
		{
			if (!BusinessManager.BusProductsData.ContainsKey(item.Name))
			{
				continue;
			}
			BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[item.Name];
			int num3 = ((busProductData.OtherPrice > 0) ? busProductData.OtherPrice : busProductData.Price);
			int num4 = 0;
			if (business.Type >= 2 && business.Type <= 5)
			{
				num4 = 3;
			}
			else
			{
				if (item.Lefts >= busProductData.MaxCount)
				{
					continue;
				}
				num4 = busProductData.MaxCount - item.Lefts;
			}
			if (num4 > 0)
			{
				num += num4;
				num2 += num4 * num3;
				text += LangFunc.GetText(LangType.Ru, DataName.AmountCosts, item.Name, num4, num4 * num3);
				flag = true;
			}
		}
		if (!flag)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoTovarZakaz), 3000);
		}
		else if (Bank.GetBalance(characterData.Bank) - num2 < 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
		}
		else
		{
			Trigger.OpenConfirmDialog(player, "BIZ_CONFIRM_BUY_ORDERS", $"Вы желаете заказать товаров в количестве <font style='color: red'>{num}</font> на сумму <font style='color: green'>{num2}$</font>.<br/><br/>{text}");
		}
	}

	public static void MaxProductsConfirm(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int bizId = sessionData.SelectData.SelectedBiz;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, bizId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		Business business = BusinessManager.BizList[bizId];
		int bankId = characterData.Bank;
		List<(string Name, int Count, int Cost)> pending = new List<(string, int, int)>();
		foreach (Product product2 in business.Products)
		{
			if (product2.Ordered)
			{
				continue;
			}
			BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[product2.Name];
			int num = ((busProductData.OtherPrice > 0) ? busProductData.OtherPrice : busProductData.Price);
			int num2 = 0;
			if (business.Type >= 2 && business.Type <= 5)
			{
				num2 = 3;
			}
			else
			{
				if (product2.Lefts >= busProductData.MaxCount)
				{
					continue;
				}
				num2 = busProductData.MaxCount - product2.Lefts;
			}
			if (num2 > 0)
			{
				pending.Add((product2.Name, num2, num2 * num));
			}
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			foreach (var item in pending)
			{
				if (!(await BankTransferStore.TryDebitAsync(bankId, item.Cost, player).ConfigureAwait(continueOnCapturedContext: false)))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
					}, "MaxProductsConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 396).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (BusinessManager.BizList.TryGetValue(bizId, out Business value))
					{
						Product product = value.Products.FirstOrDefault((Product p) => p.Name == item.Name);
						if (product != null && !product.Ordered)
						{
							value.Zatratq += item.Cost;
							GameLog.Money($"bank({bankId})", "server", item.Cost, "bizOrder");
							Order order = new Order(product.Name, item.Count);
							do
							{
								order.UID = ThreadSafeRandom.Next(0, 999999);
							}
							while (BusinessManager.Orders.ContainsKey(order.UID));
							product.Ordered = true;
							value.Orders.Add(order);
							BusinessManager.Orders.TryAdd(order.UID, value.ID);
						}
					}
				}, "MaxProductsConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 403).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AllTovarSucOrder), 3000);
				GetData(player, bizId);
			}, "MaxProductsConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 423).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MaxProductsConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 389) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void CancelOrder(ExtPlayer player, int uid)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int bizId = sessionData.SelectData.SelectedBiz;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, bizId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		Business business = BusinessManager.BizList[bizId];
		Order order = business.Orders.FirstOrDefault((Order o) => o.UID == uid);
		if (order == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не заказывали этот товар", 3000);
			return;
		}
		Product product = business.Products.FirstOrDefault((Product p) => p.Name == order.Name);
		if (product == null)
		{
			return;
		}
		BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[order.Name];
		if (order.Taked)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете отменить заказ, пока его доставляют", 3000);
			return;
		}
		business.Orders.Remove(order);
		product.Ordered = business.Orders.Any((Order x) => x.Name == product.Name);
		if (BusinessManager.Orders.ContainsKey(order.UID))
		{
			BusinessManager.Orders.TryRemove(order.UID, out var _);
		}
		ClientEvents.client_phone_business_successCancel(player, order.UID);
		int price = ((busProductData.OtherPrice > 0) ? busProductData.OtherPrice : busProductData.Price);
		price = order.Amount * price;
		int bankId = characterData.Bank;
		int uuid = characterData.UUID;
		string orderName = order.Name;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = await BankTransferStore.TryCreditAsync(bankId, price, player).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (ok)
				{
					GameLog.Money("server", $"player({uuid})", price, "orderCancel");
					if (BusinessManager.BizList.TryGetValue(bizId, out Business value2))
					{
						value2.Zatratq -= price;
					}
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы отменили заказ на " + orderName, 3000);
			}, "CancelOrder", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 488).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelOrder", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 485) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void ExtraCharge(ExtPlayer player, string name, int value)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int selectedBiz = sessionData.SelectData.SelectedBiz;
		if (player.GetCharacterData() == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, selectedBiz))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		if (name == "Лотерейный билет" || name == "Расходники")
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantLotteryPriceChange), 3000);
			return;
		}
		Business business = BusinessManager.BizList[selectedBiz];
		Product product = business.Products.FirstOrDefault((Product p) => p.Name == name);
		if (product == null)
		{
			return;
		}
		BusinessManager.BusProductData busProductData = BusinessManager.BusProductsData[product.Name];
		int priceMin = GetPriceMin(product.Name, business.Type, busProductData.Price);
		int priceMax = GetPriceMax(product.Name, business.Type, busProductData.Price);
		if (value < priceMin || value > priceMax)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSetThisPrice), 3000);
			return;
		}
		product.Price = value;
		business.IsSave = true;
		long finalPrice = BusinessManager.GetFinalPrice(product);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ThenThisCosts, product.Name, finalPrice, "$"), 3000);
		if (business.Type == 1)
		{
			business.UpdateLabel();
		}
		ClientEvents.client_phone_business_cExtraCharge(player, product.Name, value);
	}

	public static void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int bizId = sessionData.SelectData.SelectedBiz;
		if (!BusinessManager.IsBizOwner(player, bizId) || !BusinessManager.BizList.TryGetValue(bizId, out Business value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		if (characterData.Bank <= 0 || value.BankID <= 0 || value.CashBankId <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			return;
		}
		if (Trigger.IsOnMainThread && (!Bank.Accounts.ContainsKey(characterData.Bank) || !Bank.Accounts.ContainsKey(value.BankID) || !Bank.Accounts.ContainsKey(value.CashBankId)))
		{
			int cashId = value.CashBankId;
			int taxId = value.BankID;
			int playerBank = characterData.Bank;
			string hopType = type;
			long hopAmount = amount;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				Bank.EnsureAccountLoaded(cashId);
				Bank.EnsureAccountLoaded(taxId);
				Bank.EnsureAccountLoaded(playerBank);
				Trigger.SetMainTask(() =>
				{
					MoneyOperation(player, hopType, hopAmount);
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 597);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 592) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
		}
		type = (type ?? string.Empty).Trim().ToLowerInvariant();
		if (type == "withdraw")
		{
			if (amount < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			if (Bank.GetBalance(value.CashBankId) < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			int cashBankId = value.CashBankId;
			int playerBank2 = characterData.Bank;
			int withdrawBizId = value.ID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryTransferAsync(cashBankId, playerBank2, amount, 0L, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (ok)
					{
						GameLog.Money($"bank({cashBankId})", $"bank({playerBank2})", amount, $"bizWithdraw({withdrawBizId})");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(amount) + "$ с кассы бизнеса", 3000);
						GetData(player, bizId);
					}
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 626).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 622) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!(type == "tax"))
			{
				return;
			}
			int days = (int)amount;
			if (days < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			int maxDays = ATM.GetMaxDays(player);
			if (days > maxDays)
			{
				days = maxDays;
			}
			long num = ((value.SellPrice == 0L) ? 0 : Convert.ToInt64((double)value.SellPrice / 100.0 * value.Tax));
			if (num <= 0)
			{
				return;
			}
			long payAmount = num * 24 * days;
			long balance = Bank.GetBalance(value.BankID);
			long num2 = num * 24 * maxDays;
			if (balance + payAmount > num2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
				return;
			}
			int fromBank = characterData.Bank;
			int toBank = value.BankID;
			int taxBizId = value.ID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await PropertyOwnershipStore.PayPropertyTaxAsync(OwnershipAssetKind.business, taxBizId, characterData.UUID, toBank, fromBank, () => BankTransferStore.TryTransferAsync(fromBank, toBank, payAmount, 0L, player)).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ok)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}
					else
					{
						GameLog.Money($"bank({fromBank})", $"bank({toBank})", payAmount, $"bizTaxPay({taxBizId})");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за бизнес #{taxBizId} на {days} д. ({Wallet.Format(payAmount)}$)", 3000);
						GetData(player, bizId);
					}
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 674).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 669) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void OnSell(ExtPlayer player)
	{
		PropertyPickerHelper.BeginBusinessPick(player, "Выберите бизнес для продажи государству", (ExtPlayer _, int bizId) =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.SelectData.SelectedBiz = bizId;
				if (player.GetCharacterData() != null)
				{
					if (!BusinessManager.IsBizOwner(player, bizId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
					}
					else
					{
						Business business = BusinessManager.BizList[bizId];
						long priceToVip = Wallet.GetPriceToVip(player, business.SellPrice);
						Trigger.OpenConfirmDialog(player, "BIZ_SELL_TOGOV", "Вы действительно хотите продать недвижимость за $" + Wallet.Format(priceToVip) + "?");
					}
				}
			}
		});
	}

	public static void OnSellConfirm(ExtPlayer player)
	{
		if (player.GetAccountData() == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int selectedBiz = sessionData.SelectData.SelectedBiz;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!BusinessManager.IsBizOwner(player, selectedBiz))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		Business business = BusinessManager.BizList[selectedBiz];
		if (business.CanBuyProperty(player))
		{
			long price = Wallet.GetPriceToVip(player, business.SellPrice);
			int bizIdSold = business.ID;
			int uuid = characterData.UUID;
			string opKey = $"biz:sell:{bizIdSold}:{uuid}";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await PropertyOwnershipStore.TryCommitAsync(opKey, OwnershipAssetKind.business, bizIdSold, uuid, 0, "gov_sell", null, new PropertyEconomyCreditSpec(opKey, "character", uuid, price, $"sellBiz({bizIdSold})")).ConfigureAwait(continueOnCapturedContext: false);
				if (ok)
				{
					await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Business value;
					if (!ok)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось продать бизнес. Попробуйте позже.", 3000);
					}
					else if (BusinessManager.BizList.TryGetValue(bizIdSold, out value) && value.OwnerUuid == uuid)
					{
						MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, bizIdSold, uuid);
						Manager.OnBusinessOwnerChanged(value);
						NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<NeptuneEvo.Houses.House>(), new List<Business> { value });
						GameLog.Money("server", $"player({uuid})", price, $"sellBiz({bizIdSold})");
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.SellBizGos, Wallet.Format(price)), ServerTime.NowMsk);
						NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
						NeptuneEvo.Chars.Repository.PlayerStats(player);
					}
				}, "OnSellConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 763).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnSellConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Businesses\\Repository.cs", 748) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
