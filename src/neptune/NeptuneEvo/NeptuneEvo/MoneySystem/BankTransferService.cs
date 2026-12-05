using System;
using System.Threading;
using Localization;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

public static class BankTransferService
{
	private static readonly nLog Log = new nLog("MoneySystem.BankTransferService");

	public static bool TryResolveAccountId(int bankId, int senderBankId, out int targetBankId, out string? holder)
	{
		targetBankId = 0;
		holder = null;
		if (bankId <= 0)
		{
			return false;
		}
		Bank.Data data = Bank.Get(bankId);
		if (data == null || data.Type != 1)
		{
			return false;
		}
		if (bankId == senderBankId)
		{
			return false;
		}
		targetBankId = bankId;
		holder = data.Holder ?? string.Empty;
		return true;
	}

	public static bool TryResolvePhone(string phoneRaw, int senderBankId, out int targetBankId, out string? holder)
	{
		targetBankId = 0;
		holder = null;
		if (string.IsNullOrWhiteSpace(phoneRaw))
		{
			return false;
		}
		string text = new string(Array.FindAll(phoneRaw.ToCharArray(), char.IsDigit));
		if (string.IsNullOrEmpty(text) || !int.TryParse(text, out var result))
		{
			return false;
		}
		if (!Main.SimCards.TryGetValue(result, out var value))
		{
			return false;
		}
		if (!Main.PlayerBankAccs.TryGetValue(value, out var value2) || value2 <= 0)
		{
			return false;
		}
		return TryResolveAccountId(value2, senderBankId, out targetBankId, out holder);
	}

	public static bool TryPrepare(ExtPlayer player, long amount, BankTransferRecipientKind recipientKind, string recipientRaw, BankTransferChannel channel, AtmData? atm = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (!FunctionsAccess.IsWorking((channel == BankTransferChannel.BankApp) ? "banktransfer" : "atmtransfer"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return false;
			}
			if (characterData.LVL < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.flvltotransact), 3000);
				return false;
			}
			if (DateTime.Now < sessionData.TimingsData.NextBankTransfer)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextTransactionSoon), 3000);
				return false;
			}
			if (characterData.Bank <= 0 || !Bank.AccountExists(characterData.Bank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBanks), 3000);
				return false;
			}
			if (amount < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
				return false;
			}
			CardType? cardType = null;
			if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType = BankSystem.PlayerCardTypes[characterData.UUID];
			}
			CardType key = cardType ?? CardType.Bronze;
			long num = (BankSystem.CardTypes.TryGetValue(key, out CardData value) ? value.TransferLimit : BankSystem.CardTypes[CardType.Bronze].TransferLimit);
			if (amount > num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком большая сумма для перевода", 3000);
				return false;
			}
			int targetBankId;
			string holder;
			if (recipientKind == BankTransferRecipientKind.AccountId)
			{
				if (!int.TryParse(recipientRaw?.Trim(), out var result))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindBankAccount), 3000);
					return false;
				}
				if (!TryResolveAccountId(result, characterData.Bank, out targetBankId, out holder) || holder == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindBankAccount), 3000);
					return false;
				}
			}
			else if (!TryResolvePhone(recipientRaw, characterData.Bank, out targetBankId, out holder) || holder == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindBankAccount), 3000);
				return false;
			}
			long num2 = 0L;
			if (channel == BankTransferChannel.Atm)
			{
				num2 = Bank.CalculateAtmCommission(amount, "Transfer", cardType, characterData.UUID, atm);
			}
			long num3 = amount + num2;
			if (Bank.GetBalance(characterData.Bank) < num3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
				return false;
			}
			sessionData.CurrentBankTransferSumAccBankInfo = characterData.Bank;
			sessionData.CurrentBankTransferBankInfo = targetBankId;
			sessionData.CurrentBankTransferSum = amount;
			sessionData.PendingTransferCommission = num2;
			sessionData.PendingTransferChannel = (int)channel;
			sessionData.PendingTransferAtmIndex = ((channel != BankTransferChannel.Atm) ? (-1) : (sessionData.ATMData?.AtmIndex ?? (-1)));
			if (characterData.AdminLVL == 0)
			{
				sessionData.TimingsData.NextBankTransfer = DateTime.Now.AddSeconds(10.0);
			}
			string message = LangFunc.GetText(LangType.Ru, DataName.TransactionConfirm1, amount) + ((holder.Length > 3) ? LangFunc.GetText(LangType.Ru, DataName.TransactionConfirm2, holder) : " на неизвестный счёт?");
			Trigger.OpenConfirmDialog(player, "AcceptBankTransfer", message);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryPrepare Exception: {arg}", nLog.Type.Error);
			ClearPending(player);
			return false;
		}
	}

	public static bool TryConfirm(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.CurrentBankTransferSumAccBankInfo == 0 || sessionData.CurrentBankTransferBankInfo == 0 || sessionData.CurrentBankTransferSum <= 0)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				ClearPending(player);
				return false;
			}
			int fromBankId = sessionData.CurrentBankTransferSumAccBankInfo;
			int toBankId = sessionData.CurrentBankTransferBankInfo;
			long amount = sessionData.CurrentBankTransferSum;
			long commission = sessionData.PendingTransferCommission;
			BankTransferChannel channel = (BankTransferChannel)sessionData.PendingTransferChannel;
			int atmIndex = sessionData.PendingTransferAtmIndex;
			if (!Bank.AccountExists(toBankId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindBankAccount), 3000);
				ClearPending(player);
				return false;
			}
			CardType? cardType = null;
			if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType = BankSystem.PlayerCardTypes[characterData.UUID];
			}
			int uuid = characterData.UUID;
			int adminLvl = characterData.AdminLVL;
			int playerId = player.Value;
			int generation = sessionData.SessionGeneration;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				long finalCommission = commission;
				if (channel == BankTransferChannel.Atm)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						AtmData atm = ((atmIndex >= 0) ? NeptuneEvo.Atms.Repository.GetByIndex(atmIndex) : null);
						finalCommission = Bank.CalculateAtmCommission(amount, "Transfer", cardType, uuid, atm);
					}, "TryConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankTransferService.cs", 258).ConfigureAwait(continueOnCapturedContext: false);
				}
				bool success = await BankTransferStore.TryTransferAsync(fromBankId, toBankId, amount, finalCommission, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						if (!success)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
						}
						else if (channel == BankTransferChannel.Atm)
						{
							BankSystem.RunWithDailyLimitLock(uuid, () =>
							{
								BankSystem.UpdateUsedAmountInternal(uuid, amount, "Transfer", cardType);
							});
							if (finalCommission > 0 && adminLvl <= 7)
							{
								GameLog.Money($"bank({fromBankId})", $"bank({toBankId})", amount, "atmTransfer");
							}
							if (atmIndex >= 0)
							{
								ATM.ProcessAtmOwnerEconomy(NeptuneEvo.Atms.Repository.GetByIndex(atmIndex), uuid, finalCommission);
							}
							if (finalCommission > 0)
							{
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Перевод на сумму " + Wallet.Format(amount) + "$ выполнен. Комиссия: " + Wallet.Format(finalCommission) + "$. Итого списано со счёта: " + Wallet.Format(amount + finalCommission) + "$", 3000);
							}
							else
							{
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Перевод на сумму " + Wallet.Format(amount) + "$ выполнен", 3000);
							}
							ClientEvents.client_atm_set_page(player2, "main");
							BankSystem.PushAtmLimitsData(player2);
						}
						else
						{
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Перевод на сумму " + Wallet.Format(amount) + "$ выполнен", 3000);
							BankSystem.RefreshBankData(player2);
						}
					}
				}, "TryConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankTransferService.cs", 268).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankTransferService.cs", 253) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return false;
			}
			ClearPending(player);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryConfirm Exception: {arg}", nLog.Type.Error);
			ClearPending(player);
			return false;
		}
	}

	public static void ClearPending(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.CurrentBankTransferSumAccBankInfo = 0;
			sessionData.CurrentBankTransferBankInfo = 0;
			sessionData.CurrentBankTransferSum = 0L;
			sessionData.PendingTransferCommission = 0L;
			sessionData.PendingTransferChannel = 0;
			sessionData.PendingTransferAtmIndex = -1;
		}
	}
}
