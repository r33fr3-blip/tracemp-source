using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Property.Atms;

public class Repository
{
	public static void GetData(ExtPlayer player, int atmId)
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
		AtmData byIdForOwner = NeptuneEvo.Atms.Repository.GetByIdForOwner((uint)atmId, characterData.UUID);
		if (byIdForOwner == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			ClientEvents.client_phone_business_loadFailed(player);
			return;
		}
		sessionData.SelectData.SelectedAtm = (int)byIdForOwner.Id;
		sessionData.SelectData.SelectedBiz = -1;
		if (Trigger.IsOnMainThread && ((byIdForOwner.CashBankId > 0 && !Bank.Accounts.ContainsKey(byIdForOwner.CashBankId)) || (byIdForOwner.BankId > 0 && !Bank.Accounts.ContainsKey(byIdForOwner.BankId))))
		{
			int cashId = byIdForOwner.CashBankId;
			int taxId = byIdForOwner.BankId;
			int hopAtmId = atmId;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				Bank.EnsureAccountLoaded(cashId);
				Bank.EnsureAccountLoaded(taxId);
				Trigger.SetMainTask(() =>
				{
					GetData(player, hopAtmId);
				}, "GetData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 59);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 55) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
		}
		long displaySellPrice = byIdForOwner.GetDisplaySellPrice();
		ClientphoneBusinessInitA0Payload value = new ClientphoneBusinessInitA0Payload
		{
			type = 16,
			tax = (int)Math.Min(2147483647L, byIdForOwner.GetHourlyTax()),
			cash = Bank.GetBalance(byIdForOwner.CashBankId),
			taxCash = Bank.GetBalance(byIdForOwner.BankId),
			pribil = byIdForOwner.Pribil,
			zatratq = byIdForOwner.Zatratq,
			whCount = byIdForOwner.ChecksLeft,
			whMaxCount = byIdForOwner.ChecksMax,
			whPriceMaxCount = 0,
			sellPrice = Wallet.GetPriceToVip(player, displaySellPrice),
			atmIndex = byIdForOwner.AtmIndex,
			bizPaid = byIdForOwner.GetTaxPaidHours()
		};
		List<PhoneBizStockRow> value2 = new List<PhoneBizStockRow>
		{
			new PhoneBizStockRow
			{
				name = "Чеки",
				count = byIdForOwner.ChecksLeft,
				maxCount = byIdForOwner.ChecksMax,
				price = 0,
				otherPrice = 0,
				defaultPrice = 0,
				minPrice = 0,
				maxPrice = byIdForOwner.OwnerMarkupMax,
				itemId = 0,
				productType = -1,
				markup = byIdForOwner.OwnerMarkup
			}
		};
		ClientEvents.client_phone_business_init(player, EventJson.Of(value), EventJson.Of(value2), EventJson.Of(new List<PhoneBizOrderRow>()));
	}

	public static void OnExtraCharge(ExtPlayer player, string name, int value)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && !(name != "Чеки"))
		{
			AtmData atmData = ResolveSelectedAtm(player, characterData.UUID);
			if (atmData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
				return;
			}
			if (value < 0 || value > atmData.OwnerMarkupMax)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSetThisPrice), 3000);
				return;
			}
			atmData.OwnerMarkup = value;
			atmData.IsSave = true;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmMarkupSet, value), 3000);
			ClientEvents.client_phone_business_cExtraCharge(player, name, value);
		}
	}

	public static void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		AtmData atmData = ResolveSelectedAtm(player, characterData.UUID);
		if (atmData == null || atmData.BankId <= 0 || atmData.CashBankId <= 0 || characterData.Bank <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		if (Trigger.IsOnMainThread && (!Bank.Accounts.ContainsKey(atmData.CashBankId) || !Bank.Accounts.ContainsKey(atmData.BankId) || !Bank.Accounts.ContainsKey(characterData.Bank)))
		{
			int cashId = atmData.CashBankId;
			int taxId = atmData.BankId;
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
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 164);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 159) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
		}
		type = (type ?? string.Empty).Trim().ToLowerInvariant();
		if (type == "withdraw")
		{
			if (amount < 1 || Bank.GetBalance(atmData.CashBankId) < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			int cashBankId = atmData.CashBankId;
			int playerBank2 = characterData.Bank;
			uint atmId = atmData.Id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryTransferAsync(cashBankId, playerBank2, amount, 0L, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (ok)
					{
						GameLog.Money($"bank({cashBankId})", $"bank({playerBank2})", amount, $"atmWithdraw({atmId})");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(amount) + "$ с кассы банкомата", 3000);
						GetData(player, (int)atmId);
					}
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 187).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 183) != TaskQueueAdmitResult.Accepted)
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
			long hourlyTax = atmData.GetHourlyTax();
			if (hourlyTax <= 0)
			{
				return;
			}
			long payAmount = hourlyTax * 24 * days;
			long balance = Bank.GetBalance(atmData.BankId);
			long num = hourlyTax * 24 * maxDays;
			if (balance + payAmount > num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
				return;
			}
			int fromBank = characterData.Bank;
			int toBank = atmData.BankId;
			uint atmIdTax = atmData.Id;
			int atmIndex = atmData.AtmIndex;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryTransferAsync(fromBank, toBank, payAmount, 0L, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ok)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}
					else
					{
						GameLog.Money($"bank({fromBank})", $"bank({toBank})", payAmount, $"atmTaxPay({atmIdTax})");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за банкомат #{atmIndex} на {days} д. ({Wallet.Format(payAmount)}$)", 3000);
						GetData(player, (int)atmIdTax);
					}
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 235).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 231) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void OnSell(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		AtmData atmData = ResolveSelectedAtm(player, characterData.UUID);
		if (atmData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			return;
		}
		long price = Wallet.GetPriceToVip(player, atmData.GetDisplaySellPrice());
		uint atmId = atmData.Id;
		int uuid = characterData.UUID;
		string opKey = $"atm:sell:{atmId}:{uuid}";
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = await PropertyOwnershipStore.TryCommitAsync(opKey, OwnershipAssetKind.atm, (int)atmId, uuid, 0, "gov_sell", null, new PropertyEconomyCreditSpec(opKey, "character", uuid, price, $"atmSell({atmId})")).ConfigureAwait(continueOnCapturedContext: false);
			if (ok)
			{
				await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!ok)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось продать банкомат. Попробуйте позже.", 3000);
				}
				else if (NeptuneEvo.Atms.Repository.GetByIdForOwner(atmId, uuid) != null)
				{
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.atm, (int)atmId, uuid);
					GameLog.Money("server", $"player({uuid})", price, $"sellAtm({atmId})");
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.SellBizGos, Wallet.Format(price)), ServerTime.NowMsk);
					NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
					NeptuneEvo.Chars.Repository.PlayerStats(player);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellBizGos, Wallet.Format(price)), 3000);
				}
			}, "OnSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 286).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Atms\\Repository.cs", 271) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static AtmData ResolveSelectedAtm(ExtPlayer player, int uuid)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.SelectData.SelectedAtm > 0)
		{
			AtmData byIdForOwner = NeptuneEvo.Atms.Repository.GetByIdForOwner((uint)sessionData.SelectData.SelectedAtm, uuid);
			if (byIdForOwner != null)
			{
				return byIdForOwner;
			}
		}
		return NeptuneEvo.Atms.Repository.GetOwned(uuid).FirstOrDefault();
	}
}
