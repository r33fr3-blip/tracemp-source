using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.History;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class ATM : Script
{
	public static List<Vector3> ATMs = new List<Vector3>
	{
		new Vector3(-30.28312, -723.7054, 43.10828),
		new Vector3(-846.4784, -340.7381, 37.56028),
		new Vector3(-30.28312, -723.7054, 43.10828),
		new Vector3(-57.79301, -92.57375, 56.65908),
		new Vector3(-203.8796, -861.4044, 29.14762),
		new Vector3(-301.6998, -830.0975, 31.29726),
		new Vector3(-1315.741, -834.8119, 15.84172),
		new Vector3(-526.7958, -1222.796, 17.33497),
		new Vector3(-165.068, 232.6937, 93.80193),
		new Vector3(147.585, -1035.683, 28.22313),
		new Vector3(-2072.433, -317.1329, 12.19597),
		new Vector3(112.6747, -819.3305, 30.21771),
		new Vector3(111.1934, -775.319, 30.31857),
		new Vector3(-254.3221, -692.4096, 32.49045),
		new Vector3(-256.154, -716.0692, 32.39723),
		new Vector3(-258.849, -723.3128, 32.36183),
		new Vector3(-537.8723, -854.4181, 28.16625),
		new Vector3(-594.6927, -1161.374, 21.20427),
		new Vector3(1167.063, -456.2611, 65.6659),
		new Vector3(1138.276, -469.0832, 65.60734),
		new Vector3(-821.5346, -1081.945, 10.01243),
		new Vector3(527.2645, -161.3371, 55.95051),
		new Vector3(158.4433, 234.1823, 105.5114),
		new Vector3(-56.88515, -1752.214, 28.30102),
		new Vector3(33.25563, -1348.147, 28.37702),
		new Vector3(89.62029, 2.412876, 67.18955),
		new Vector3(-1410.304, -98.57402, 51.31698),
		new Vector3(288.7548, -1282.287, 28.52028),
		new Vector3(-1205.556, -325.066, 36.73424),
		new Vector3(-611.844, -704.7563, 30.11593),
		new Vector3(-867.6541, -186.0634, 36.72196),
		new Vector3(289.0122, -1256.787, 28.32075),
		new Vector3(-1305.292, -706.3788, 24.20243),
		new Vector3(-1570.267, -546.7006, 33.83642),
		new Vector3(-1430.069, -211.1082, 45.37187),
		new Vector3(-1416.06, -212.0282, 45.38037),
		new Vector3(-1109.778, -1690.661, 3.255033),
		new Vector3(1153.742, -326.8381, 69.08506),
		new Vector3(296.4094, -894.2438, 28.4),
		new Vector3(74.07938, -218.9531, 53.6),
		new Vector3(285.4006, 143.6701, 103.1),
		new Vector3(380.7721, 323.4297, 102.6),
		new Vector3(-721.1078, -415.4442, 34.0),
		new Vector3(1077.621, -776.4483, 57.2),
		new Vector3(-1827.272, 784.8806, 137.2),
		new Vector3(-273.0953, -2024.532, 29.1),
		new Vector3(305.6448, -595.90045, 43.28413),
		new Vector3(314.1899, -592.4295, 43.284126),
		new Vector3(-1649.4552, -815.45593, 10.197399),
		new Vector3(910.80695, 52.427673, 80.894554),
		new Vector3(751.941, -913.6929, 24.16644),
		new Vector3(437.95602, -978.39636, 30.70944),
		new Vector3(-1285.7714, -572.65314, 30.0),
		new Vector3(-433.14172, 265.18628, 83.0),
		new Vector3(-717.572, -915.6549, 19.0),
		new Vector3(1172.5947, 2702.482, 38.0),
		new Vector3(1967.9767, 3743.8103, 32.0),
		new Vector3(1702.9458, 4933.521, 42.0),
		new Vector3(-386.80524, 6046.0522, 31.0),
		new Vector3(155.87808, 6642.779, 31.0),
		new Vector3(1735.219, 6410.5884, 35.0),
		new Vector3(1151.8932, -1533.3641, 35.38102),
		new Vector3(1152.2917, -1549.8435, 35.03302)
	};

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.MoneySystem.ATM.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			Bank.Log.Write("ATM bank module ready", nLog.Type.Success);
		}
	}

	[Interaction(ColShapeEnums.Atm, false, false)]
	public static void OnInteraction(ExtPlayer player, int id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1)
			{
				return;
			}
			if (characterData.WantedLVL != null && characterData.WantedLVL.Level > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WantedNOATM), 3000);
				return;
			}
			if (characterData.Bank == 0 || Bank.Get(characterData.Bank) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBanks), 3000);
				return;
			}
			int num = 0;
			long num2 = 0L;
			long num3 = 0L;
			long num4 = 0L;
			long num5 = 0L;
			long num6 = 0L;
			long num7 = 0L;
			CardType? cardType = null;
			if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType = BankSystem.PlayerCardTypes[characterData.UUID];
				num = (int)cardType.Value;
				if (BankSystem.CardTypes.ContainsKey(cardType.Value))
				{
					CardData cardData = BankSystem.CardTypes[cardType.Value];
					num2 = cardData.AtmInLimit;
					num3 = cardData.AtmOutLimit;
					num4 = cardData.TransferDailyLimit;
				}
			}
			if (cardType.HasValue)
			{
				num5 = BankSystem.GetUsedAmount(characterData.UUID, "AtmIn", cardType);
				num6 = BankSystem.GetUsedAmount(characterData.UUID, "AtmOut", cardType);
				num7 = BankSystem.GetUsedAmount(characterData.UUID, "Transfer", cardType);
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.ATMData.AtmIndex = id;
			}
			AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(id);
			long num8 = byIndex?.GetDisplaySellPrice() ?? AtmManager.GetDefaultSellPrice(id);
			ClientatmOpenA0Payload value = new ClientatmOpenA0Payload
			{
				id = id,
				cardType = num,
				atmInLimit = num2,
				atmOutLimit = num3,
				transferDailyLimit = num4,
				usedAtmInAmount = num5,
				usedAtmOutAmount = num6,
				usedTransferAmount = num7,
				sellPrice = num8,
				isOwned = (byIndex?.IsOwner() ?? false),
				isOwner = (byIndex?.IsOwner(characterData.UUID) ?? false),
				checksLeft = (byIndex?.ChecksLeft ?? 0),
				markupPercent = (byIndex?.OwnerMarkup ?? 0),
				ownerName = (byIndex?.Owner ?? "Государство"),
				bizId = (((int?)byIndex?.Id) ?? (-1)),
				checksPackCost = 250000000L,
				checksPackSize = 3000,
				checksMax = 3000,
				markupMax = 50
			};
			ClientEvents.client_atm_open(player, EventJson.Of(value));
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 39);
		}
		catch (Exception ex)
		{
			Bank.Log.Write("OnInteraction:" + ex.ToString());
		}
	}

	public static int GetMaxDays(ExtPlayer player)
	{
		return NeptuneEvo.Premium.Repository.GetTaxPrepayDays(player);
	}

	private static int GetSessionAtmIndex(ExtPlayer? player)
	{
		return player.GetSessionData()?.ATMData?.AtmIndex ?? (-1);
	}

	public static bool TryValidateAtmChecks(ExtPlayer player, int atmIndex)
	{
		AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
		if (byIndex == null || !byIndex.IsOwner())
		{
			return true;
		}
		if (byIndex.ChecksLeft > 0)
		{
			return true;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmNoChecks), 3000);
		return false;
	}

	public static void ProcessAtmOwnerEconomy(AtmData? atm, int customerUuid, long commission)
	{
		if (atm == null || !atm.IsOwner() || atm.ChecksLeft <= 0)
		{
			return;
		}
		atm.ChecksLeft--;
		if (atm.ChecksLeft <= 0)
		{
			ChecksRepossessService.SyncChecksEmptyTracking(atm);
		}
		if (commission > 0 && atm.OwnerUuid > 0 && atm.CashBankId > 0)
		{
			long ownerProfit = atm.GetOwnerCommissionShare(commission);
			if (ownerProfit > 0)
			{
				int cashBankId = atm.CashBankId;
				uint atmId = atm.Id;
				DurableWorkRegistry.Enqueue($"atm:profit:{atmId}:{customerUuid}:{atm.ChecksLeft}:{ownerProfit}", async (CancellationToken ct) =>
				{
					if (!(await BankTransferStore.TryCreditAsync(cashBankId, ownerProfit).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return false;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						AtmData byId = NeptuneEvo.Atms.Repository.GetById(atmId);
						if (byId != null)
						{
							GameLog.Money($"atm({atmId})", $"bank({cashBankId})", ownerProfit, "atmBizProfit");
							long price = commission;
							long num = ownerProfit;
							NeptuneEvo.Atms.History.Repository.AddHistory(customerUuid, atmId, "Комиссия АТМ", price, 1, 0L, 0L, num);
							byId.Pribil += num;
							byId.IsSave = true;
						}
					}, "ProcessAtmOwnerEconomy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1048).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				});
			}
		}
		atm.IsSave = true;
	}

	private static void SendAtmBizMeta(ExtPlayer player, int atmIndex)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
			long sellPrice = byIndex?.GetDisplaySellPrice() ?? AtmManager.GetDefaultSellPrice(atmIndex);
			ClientEvents.client_atm_manage_update(player, EventJson.Of(new ClientatmManageUpdateA0Payload
			{
				sellPrice = sellPrice,
				isOwned = (byIndex?.IsOwner() ?? false),
				isOwner = (byIndex?.IsOwner(characterData.UUID) ?? false),
				checksLeft = (byIndex?.ChecksLeft ?? 0),
				markupPercent = (byIndex?.OwnerMarkup ?? 0),
				ownerName = (byIndex?.Owner ?? "Государство"),
				bizId = (((int?)byIndex?.Id) ?? (-1))
			}));
		}
	}

	private static AtmData? GetSessionAtm(ExtPlayer player)
	{
		int sessionAtmIndex = GetSessionAtmIndex(player);
		if (sessionAtmIndex < 0)
		{
			return null;
		}
		return NeptuneEvo.Atms.Repository.GetByIndex(sessionAtmIndex);
	}

	private static bool ValidateAtmSession(ExtPlayer? player, out int atmIndex)
	{
		atmIndex = GetSessionAtmIndex(player);
		if (atmIndex < 0 || player == null)
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
			}
			return false;
		}
		if (atmIndex >= ATMs.Count)
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.ATMData.AtmIndex = -1;
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
			return false;
		}
		if (player.Position.DistanceTo(ATMs[atmIndex]) > 5f)
		{
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.ATMData.AtmIndex = -1;
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
			return false;
		}
		return true;
	}

	private static void SendHouseAtmTransaction(ExtPlayer player, string pageType, House house, int cardType, long atmInLimit, long atmOutLimit, long transferDailyLimit, long usedAtmInAmount, long usedAtmOutAmount, long usedTransferAmount)
	{
		long balance = Bank.GetBalance(house.BankID);
		long houseTaxMaxBalance = GetHouseTaxMaxBalance(house, GetMaxDays(player));
		ClientEvents.client_atm_set_transaction(player, pageType, EventJson.Of(new ClientatmSetTransactionA1Payload
		{
			MaxBalance = houseTaxMaxBalance,
			Balance = balance,
			PropertyId = house.ID,
			PropertyName = $"Дом #{house.ID} — {HouseManager.HouseTypeList[house.Type].Name}",
			BankAccount = house.BankID,
			cardType = cardType,
			atmInLimit = atmInLimit,
			atmOutLimit = atmOutLimit,
			transferDailyLimit = transferDailyLimit,
			usedAtmInAmount = usedAtmInAmount,
			usedAtmOutAmount = usedAtmOutAmount,
			usedTransferAmount = usedTransferAmount
		}));
	}

	private static void SendBusinessAtmTransaction(ExtPlayer player, string pageType, Business business, int cardType, long atmInLimit, long atmOutLimit, long transferDailyLimit, long usedAtmInAmount, long usedAtmOutAmount, long usedTransferAmount)
	{
		long balance = Bank.GetBalance(business.BankID);
		long businessTaxMaxBalance = GetBusinessTaxMaxBalance(business, GetMaxDays(player));
		ClientEvents.client_atm_set_transaction(player, pageType, EventJson.Of(new ClientatmSetTransactionA1Payload
		{
			MaxBalance = businessTaxMaxBalance,
			Balance = balance,
			PropertyId = business.ID,
			PropertyName = $"{BusinessManager.BusinessTypeNames[business.Type]} #{business.ID}",
			BankAccount = business.BankID,
			cardType = cardType,
			atmInLimit = atmInLimit,
			atmOutLimit = atmOutLimit,
			transferDailyLimit = transferDailyLimit,
			usedAtmInAmount = usedAtmInAmount,
			usedAtmOutAmount = usedAtmOutAmount,
			usedTransferAmount = usedTransferAmount
		}));
	}

	private static int ToAtmPropertyPickId(uint atmId)
	{
		return (int)(0 - atmId);
	}

	private static bool TryParseAtmPropertyPickId(int propertyId, out uint atmId)
	{
		if (propertyId >= 0)
		{
			atmId = 0u;
			return false;
		}
		atmId = (uint)(-propertyId);
		return atmId != 0;
	}

	private static string GetOwnedAtmDisplayName(AtmData atm)
	{
		return $"Банкомат #{atm.AtmIndex + 1}";
	}

	private static long GetHouseTaxMaxBalance(House house, int taxDays)
	{
		return (long)((double)house.Price / 100.0 * 0.05 * 24.0 * (double)taxDays);
	}

	public static long GetHouseTaxMaxBalancePublic(House house, int taxDays)
	{
		return GetHouseTaxMaxBalance(house, taxDays);
	}

	private static long GetBusinessTaxMaxBalance(Business business, int taxDays)
	{
		return (long)((double)business.SellPrice / 100.0 * business.Tax * 24.0 * (double)taxDays);
	}

	private static long GetOwnedAtmTaxMaxBalance(AtmData atm, int taxDays)
	{
		return atm.GetHourlyTax() * 24 * taxDays;
	}

	private static long GetOwnedAtmTaxMaxBalance(AtmData atm, ExtPlayer player)
	{
		return GetOwnedAtmTaxMaxBalance(atm, GetMaxDays(player));
	}

	private static List<object> BuildBusinessTaxPickItems(ExtPlayer player, int taxDays)
	{
		List<object> list = new List<object>();
		foreach (Business item in from b in BusinessManager.GetOwnedBusinesses(player)
			orderby b.ID
			select b)
		{
			list.Add(new
			{
				id = item.ID,
				name = $"{BusinessManager.BusinessTypeNames[item.Type]} #{item.ID}",
				balance = Bank.GetBalance(item.BankID),
				maxBalance = GetBusinessTaxMaxBalance(item, taxDays),
				bankAccount = item.BankID
			});
		}
		foreach (AtmData item2 in from a in NeptuneEvo.Atms.Repository.GetOwned(player)
			orderby a.AtmIndex
			select a)
		{
			list.Add(new
			{
				id = ToAtmPropertyPickId(item2.Id),
				name = GetOwnedAtmDisplayName(item2),
				balance = Bank.GetBalance(item2.BankId),
				maxBalance = GetOwnedAtmTaxMaxBalance(item2, taxDays),
				bankAccount = item2.BankId
			});
		}
		return list;
	}

	private static void SelectBusinessForTax(SelectData selectData, int bizId)
	{
		selectData.SelectedBiz = bizId;
		selectData.SelectedAtm = -1;
	}

	private static void SelectAtmForTax(SelectData selectData, AtmData atm)
	{
		selectData.SelectedAtm = (int)atm.Id;
		selectData.SelectedBiz = -1;
	}

	private static AtmData? ResolveOwnedAtmForTax(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.SelectData.SelectedAtm > 0)
		{
			AtmData byIdForOwner = NeptuneEvo.Atms.Repository.GetByIdForOwner((uint)sessionData.SelectData.SelectedAtm, characterData.UUID);
			if (byIdForOwner != null)
			{
				return byIdForOwner;
			}
		}
		return NeptuneEvo.Atms.Repository.GetOwned(player).FirstOrDefault();
	}

	private static void SendOwnedAtmTaxTransaction(ExtPlayer player, string pageType, AtmData atm, int cardType, long atmInLimit, long atmOutLimit, long transferDailyLimit, long usedAtmInAmount, long usedAtmOutAmount, long usedTransferAmount)
	{
		long balance = Bank.GetBalance(atm.BankId);
		long ownedAtmTaxMaxBalance = GetOwnedAtmTaxMaxBalance(atm, player);
		ClientEvents.client_atm_set_transaction(player, pageType, EventJson.Of(new ClientatmSetTransactionA1Payload
		{
			MaxBalance = ownedAtmTaxMaxBalance,
			Balance = balance,
			PropertyId = ToAtmPropertyPickId(atm.Id),
			PropertyName = GetOwnedAtmDisplayName(atm),
			BankAccount = atm.BankId,
			cardType = cardType,
			atmInLimit = atmInLimit,
			atmOutLimit = atmOutLimit,
			transferDailyLimit = transferDailyLimit,
			usedAtmInAmount = usedAtmInAmount,
			usedAtmOutAmount = usedAtmOutAmount,
			usedTransferAmount = usedTransferAmount
		}));
	}

	private static bool TryDepositOwnedAtmTax(ExtPlayer player, AtmData atm, long amount, AtmData? sessionAtm)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || atm == null)
		{
			return false;
		}
		long balance = Bank.GetBalance(atm.BankId);
		long maxBalance = GetOwnedAtmTaxMaxBalance(atm, player);
		if (balance + amount > maxBalance)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
			return false;
		}
		int uuid = characterData.UUID;
		int atmPlayerId = player.Value;
		if (!BankSystem.TryBeginCashBankExchange(uuid))
		{
			return false;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				bool ok = await PropertyOwnershipStore.PayPropertyTaxAsync(OwnershipAssetKind.atm, checked((int)atm.Id), uuid, atm.BankId, 0, () => CashBankExchangeStore.TryCashToBankAsync(uuid, atm.BankId, amount, amount, player, 0, 0L)).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.PlayerIdToEntity.TryGetValue(atmPlayerId, out ExtPlayer value) && !(value == null))
					{
						if (!ok)
						{
							Notify.Send(value, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}
						else
						{
							GameLog.Money($"player({uuid})", $"bank({atm.BankId})", amount, "atmTaxDeposit");
							NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(value, 4386, LangFunc.GetText(LangType.Ru, DataName.SucTransactB, amount, balance + amount, maxBalance), ServerTime.NowMsk);
							Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за {GetOwnedAtmDisplayName(atm)} (счёт {atm.BankId}) в размере {Wallet.Format(amount)}$", 3000);
							ProcessAtmOwnerEconomy(sessionAtm, uuid, 0L);
							BankSystem.PushAtmLimitsData(value);
							ClientEvents.client_atm_set_page(value, "main");
						}
					}
				}, "TryDepositOwnedAtmTax", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1317).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				BankSystem.EndCashBankExchange(uuid);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryDepositOwnedAtmTax", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1310) != TaskQueueAdmitResult.Accepted)
		{
			BankSystem.EndCashBankExchange(uuid);
			return false;
		}
		return true;
	}

	private static void SendAtmPropertyPick(ExtPlayer player, string pageType, string header, int cardType, long atmInLimit, long atmOutLimit, long transferDailyLimit, long usedAtmInAmount, long usedAtmOutAmount, long usedTransferAmount, List<object> items)
	{
		ClientEvents.client_atm_set_property_pick(player, pageType, EventJson.Of(new ClientatmSetPropertyPickA1Payload
		{
			header = header,
			items = items,
			cardType = cardType,
			atmInLimit = atmInLimit,
			atmOutLimit = atmOutLimit,
			transferDailyLimit = transferDailyLimit,
			usedAtmInAmount = usedAtmInAmount,
			usedAtmOutAmount = usedAtmOutAmount,
			usedTransferAmount = usedTransferAmount
		}));
	}

	[CustomEvent("server.atm.select_property")]
	public static void On_SelectProperty(ExtPlayer player, string pageType, int propertyId)
	{
		if (!InboundArgs.server_atm_select_propertyArgs.TryParse(new object[2] { pageType, propertyId }, out var dto, out var _))
		{
			return;
		}
		pageType = dto.A0;
		propertyId = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int cardType = 0;
			long atmInLimit = 0L;
			long atmOutLimit = 0L;
			long transferDailyLimit = 0L;
			long usedAtmInAmount = 0L;
			long usedAtmOutAmount = 0L;
			long usedTransferAmount = 0L;
			CardType? cardType2 = null;
			if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType2 = BankSystem.PlayerCardTypes[characterData.UUID];
				cardType = (int)cardType2.Value;
				if (BankSystem.CardTypes.ContainsKey(cardType2.Value))
				{
					CardData cardData = BankSystem.CardTypes[cardType2.Value];
					atmInLimit = cardData.AtmInLimit;
					atmOutLimit = cardData.AtmOutLimit;
					transferDailyLimit = cardData.TransferDailyLimit;
				}
			}
			if (cardType2.HasValue)
			{
				usedAtmInAmount = BankSystem.GetUsedAmount(characterData.UUID, "AtmIn", cardType2);
				usedAtmOutAmount = BankSystem.GetUsedAmount(characterData.UUID, "AtmOut", cardType2);
				usedTransferAmount = BankSystem.GetUsedAmount(characterData.UUID, "Transfer", cardType2);
			}
			if (!(pageType == "house"))
			{
				if (!(pageType == "business"))
				{
					return;
				}
				if (TryParseAtmPropertyPickId(propertyId, out var atmId))
				{
					AtmData byIdForOwner = NeptuneEvo.Atms.Repository.GetByIdForOwner(atmId, characterData.UUID);
					if (byIdForOwner == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банкомата", 3000);
						return;
					}
					SelectAtmForTax(sessionData.SelectData, byIdForOwner);
					SendOwnedAtmTaxTransaction(player, pageType, byIdForOwner, cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
				}
				else
				{
					Business businessByIdForOwner = BusinessManager.GetBusinessByIdForOwner(propertyId, characterData.UUID);
					if (businessByIdForOwner == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет бизнеса", 3000);
						return;
					}
					SelectBusinessForTax(sessionData.SelectData, businessByIdForOwner.ID);
					SendBusinessAtmTransaction(player, pageType, businessByIdForOwner, cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
				}
			}
			else
			{
				House houseByIdForOwner = HouseManager.GetHouseByIdForOwner(propertyId, characterData.UUID);
				if (houseByIdForOwner == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет дома", 3000);
					return;
				}
				sessionData.SelectData.SelectedHouse = houseByIdForOwner.ID;
				SendHouseAtmTransaction(player, pageType, houseByIdForOwner, cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_SelectProperty: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.change_page")]
	public static void On_ChangePage(ExtPlayer player, string type)
	{
		if (!InboundArgs.server_atm_change_pageArgs.TryParse(new object[1] { type }, out var dto, out var _))
		{
			return;
		}
		type = dto.A0;
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int cardType = 0;
			long atmInLimit = 0L;
			long atmOutLimit = 0L;
			long transferDailyLimit = 0L;
			long usedAtmInAmount = 0L;
			long usedAtmOutAmount = 0L;
			long usedTransferAmount = 0L;
			CardType? cardType2 = null;
			if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType2 = BankSystem.PlayerCardTypes[characterData.UUID];
				cardType = (int)cardType2.Value;
				if (BankSystem.CardTypes.ContainsKey(cardType2.Value))
				{
					CardData cardData = BankSystem.CardTypes[cardType2.Value];
					atmInLimit = cardData.AtmInLimit;
					atmOutLimit = cardData.AtmOutLimit;
					transferDailyLimit = cardData.TransferDailyLimit;
				}
			}
			if (cardType2.HasValue)
			{
				usedAtmInAmount = BankSystem.GetUsedAmount(characterData.UUID, "AtmIn", cardType2);
				usedAtmOutAmount = BankSystem.GetUsedAmount(characterData.UUID, "AtmOut", cardType2);
				usedTransferAmount = BankSystem.GetUsedAmount(characterData.UUID, "Transfer", cardType2);
			}
			if ((type == "house" || type == "business") && (!ValidateAtmSession(player, out var atmIndex) || !TryValidateAtmChecks(player, atmIndex)))
			{
				return;
			}
			if (!(type == "house"))
			{
				if (type == "business")
				{
					List<Business> ownedBusinesses = BusinessManager.GetOwnedBusinesses(player);
					List<AtmData> owned = NeptuneEvo.Atms.Repository.GetOwned(player);
					int num = ownedBusinesses.Count + owned.Count;
					if (num == 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет бизнеса", 3000);
					}
					else if (num > 1)
					{
						int maxDays = GetMaxDays(player);
						List<object> items = BuildBusinessTaxPickItems(player, maxDays);
						SendAtmPropertyPick(player, type, "Выберите бизнес", cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount, items);
					}
					else if (ownedBusinesses.Count == 1)
					{
						SelectBusinessForTax(sessionData.SelectData, ownedBusinesses[0].ID);
						SendBusinessAtmTransaction(player, type, ownedBusinesses[0], cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
					}
					else
					{
						SelectAtmForTax(sessionData.SelectData, owned[0]);
						SendOwnedAtmTaxTransaction(player, type, owned[0], cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
					}
				}
				return;
			}
			List<House> ownedHouses = HouseManager.GetOwnedHouses(player);
			if (ownedHouses.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет дома", 3000);
			}
			else if (ownedHouses.Count > 1)
			{
				int taxDays = GetMaxDays(player);
				List<object> items2 = ((IEnumerable<House>)ownedHouses).Select((Func<House, object>)((House h) => new
				{
					id = h.ID,
					name = $"Дом #{h.ID} — {HouseManager.HouseTypeList[h.Type].Name}",
					balance = Bank.GetBalance(h.BankID),
					maxBalance = GetHouseTaxMaxBalance(h, taxDays),
					bankAccount = h.BankID
				})).ToList();
				SendAtmPropertyPick(player, type, "Выберите дом", cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount, items2);
			}
			else
			{
				sessionData.SelectData.SelectedHouse = ownedHouses[0].ID;
				SendHouseAtmTransaction(player, type, ownedHouses[0], cardType, atmInLimit, atmOutLimit, transferDailyLimit, usedAtmInAmount, usedAtmOutAmount, usedTransferAmount);
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_ChangePage: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.action")]
	public static void On_AtmAction(ExtPlayer player, string type, string a1, string? a2 = null)
	{
		if (!InboundArgs.server_atm_actionArgs.TryParse((a2 != null) ? new object[3] { type, a1, a2 } : new object[2] { type, a1 }, out var dto, out var _))
		{
			return;
		}
		type = dto.A0;
		a1 = dto.A1;
		a2 = dto.A2;
		try
		{
			if (player == null || !EconomyActionCooldown.TryAcquire(player.Value, 400))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			player.GetAccountData();
			SessionData sessionData = player.GetSessionData();
			if (string.IsNullOrEmpty(type))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестная операция в банкомате", 3000);
				return;
			}
			string text = ((type == "transfer" || type == "mobile") ? a2 : a1);
			long amount;
			if (string.IsNullOrEmpty(text))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не указана сумма", 3000);
			}
			else if (!long.TryParse(text, out amount))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный формат суммы", 3000);
			}
			else if (amount < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
			}
			else
			{
				if (!ValidateAtmSession(player, out var atmIndex) || !TryValidateAtmChecks(player, atmIndex))
				{
					return;
				}
				AtmData atm = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
				CardType? cardType = null;
				if (BankSystem.PlayerCardTypes.ContainsKey(characterData.UUID))
				{
					cardType = BankSystem.PlayerCardTypes[characterData.UUID];
				}
				long balance;
				long maxBalance;
				switch (type)
				{
				case "replenishment":
				{
					long commissionIn = Bank.CalculateAtmCommission(amount, "AtmIn", cardType, characterData.UUID, atm);
					long totalAmountIn = amount + commissionIn;
					int uuid2 = characterData.UUID;
					int bankId2 = characterData.Bank;
					int adminLevel2 = characterData.AdminLVL;
					int atmPlayerId2 = player.Value;
					if (BankSystem.TryBeginCashBankExchange(uuid2) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							bool ok = await CashBankExchangeStore.TryCashToBankAsync(uuid2, bankId2, totalAmountIn, amount, player, 0, 0L).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Main.PlayerIdToEntity.TryGetValue(atmPlayerId2, out ExtPlayer value) && !(value == null))
								{
									if (!ok)
									{
										Notify.Send(value, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
									}
									else
									{
										CharacterData characterData2 = value.GetCharacterData();
										if (characterData2 != null)
										{
											ClientEvents.client_charStore_BankMoney(a0: characterData2.BankMoney = Bank.GetBalance(bankId2), player: value);
											ClientEvents.client_charStore_Money(value, characterData2.Money);
										}
										BankSystem.RunWithDailyLimitLock(uuid2, () =>
										{
											BankSystem.UpdateUsedAmountInternal(uuid2, amount, "AtmIn", cardType);
										});
										value.Eval("mp.game.audio.playSoundFrontend(-1, \"Bus_Schedule_Pickup\", \"DLC_PRISON_BREAK_HEIST_SOUNDS\", true);");
										if (adminLevel2 <= 7)
										{
											GameLog.Money($"player({uuid2})", $"bank({bankId2})", amount, "atmIn");
										}
										if (commissionIn > 0)
										{
											Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пополнили банковский счёт на " + Wallet.Format(amount) + "$. Комиссия: " + Wallet.Format(commissionIn) + "$. Итого списано: " + Wallet.Format(totalAmountIn) + "$", 3000);
										}
										else
										{
											Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пополнили банковский счёт на " + Wallet.Format(amount) + "$", 3000);
										}
										ProcessAtmOwnerEconomy(atm, uuid2, commissionIn);
										BankSystem.PushAtmLimitsData(value);
										ClientEvents.client_atm_set_page(value, "main");
									}
								}
							}, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1691).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							BankSystem.EndCashBankExchange(uuid2);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1684) != TaskQueueAdmitResult.Accepted)
					{
						BankSystem.EndCashBankExchange(uuid2);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				case "withdraw":
				{
					long commissionOut = Bank.CalculateAtmCommission(amount, "AtmOut", cardType, characterData.UUID, atm);
					long totalAmountOut = amount + commissionOut;
					int uuid = characterData.UUID;
					int bankId = characterData.Bank;
					int adminLevel = characterData.AdminLVL;
					int atmPlayerId = player.Value;
					if (BankSystem.TryBeginCashBankExchange(uuid) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							bool ok = await CashBankExchangeStore.TryBankToCashAsync(uuid, bankId, totalAmountOut, amount, player, 0, 0L).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Main.PlayerIdToEntity.TryGetValue(atmPlayerId, out ExtPlayer value) && !(value == null))
								{
									if (!ok)
									{
										Notify.Send(value, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счёте", 3000);
									}
									else
									{
										CharacterData characterData2 = value.GetCharacterData();
										if (characterData2 != null)
										{
											ClientEvents.client_charStore_BankMoney(a0: characterData2.BankMoney = Bank.GetBalance(bankId), player: value);
											ClientEvents.client_charStore_Money(value, characterData2.Money);
										}
										value.Eval("mp.game.audio.playSoundFrontend(-1, \"Bus_Schedule_Pickup\", \"DLC_PRISON_BREAK_HEIST_SOUNDS\", true);");
										BankSystem.RunWithDailyLimitLock(uuid, () =>
										{
											BankSystem.UpdateUsedAmountInternal(uuid, amount, "AtmOut", cardType);
										});
										if (adminLevel <= 7)
										{
											GameLog.Money($"bank({bankId})", $"player({uuid})", amount, "atmOut");
										}
										if (commissionOut > 0)
										{
											Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(amount) + "$ со своего банковского счёта. Комиссия: " + Wallet.Format(commissionOut) + "$. Итого списано со счёта: " + Wallet.Format(totalAmountOut) + "$", 3000);
										}
										else
										{
											Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(amount) + "$ со своего банковского счёта", 3000);
										}
										ProcessAtmOwnerEconomy(atm, uuid, commissionOut);
										BankSystem.PushAtmLimitsData(value);
										ClientEvents.client_atm_set_page(value, "main");
									}
								}
							}, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1753).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							BankSystem.EndCashBankExchange(uuid);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1746) != TaskQueueAdmitResult.Accepted)
					{
						BankSystem.EndCashBankExchange(uuid);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				case "transfer":
				{
					if (!ValidateAtmSession(player, out var atmIndex2) || !TryValidateAtmChecks(player, atmIndex2))
					{
						return;
					}
					AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex2);
					if (string.IsNullOrEmpty(a1))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не указан номер счёта", 3000);
						return;
					}
					BankTransferService.TryPrepare(player, amount, BankTransferRecipientKind.AccountId, a1, BankTransferChannel.Atm, byIndex);
					break;
				}
				case "mobile":
				{
					if (!ValidateAtmSession(player, out var atmIndex3) || !TryValidateAtmChecks(player, atmIndex3))
					{
						return;
					}
					AtmData byIndex2 = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex3);
					if (string.IsNullOrEmpty(a1))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не указан номер телефона", 3000);
						return;
					}
					BankTransferService.TryPrepare(player, amount, BankTransferRecipientKind.PhoneNumber, a1, BankTransferChannel.Atm, byIndex2);
					break;
				}
				case "house":
				{
					House house = HouseManager.ResolveOwnedHouse(player);
					if (house == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет дома", 3000);
						return;
					}
					balance = Bank.GetBalance(house.BankID);
					maxBalance = GetHouseTaxMaxBalance(house, GetMaxDays(player));
					if (balance + amount > maxBalance)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
						return;
					}
					int houseUuid = characterData.UUID;
					if (BankSystem.TryBeginCashBankExchange(houseUuid) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							bool ok = await PropertyOwnershipStore.PayPropertyTaxAsync(OwnershipAssetKind.house, house.ID, houseUuid, house.BankID, 0, () => CashBankExchangeStore.TryCashToBankAsync(houseUuid, house.BankID, amount, amount, player, 0, 0L)).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								}
								else
								{
									GameLog.Money($"player({houseUuid})", $"bank({house.BankID})", amount, "atmHouse");
									Zdobich.TryComplete(player, zdobich_quests.HouseTax);
									NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.SucTransactH, amount, balance + amount, maxBalance), ServerTime.NowMsk);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за дом #{house.ID} (счёт {house.BankID}) в размере {Wallet.Format(amount)}$", 3000);
									ProcessAtmOwnerEconomy(atm, houseUuid, 0L);
									BankSystem.PushAtmLimitsData(player);
									ClientEvents.client_atm_set_page(player, "main");
								}
							}, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1864).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							BankSystem.EndCashBankExchange(houseUuid);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1857) != TaskQueueAdmitResult.Accepted)
					{
						BankSystem.EndCashBankExchange(houseUuid);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				case "business":
				{
					if (sessionData != null && sessionData.SelectData.SelectedAtm > 0)
					{
						AtmData atmData = ResolveOwnedAtmForTax(player);
						if (atmData != null)
						{
							TryDepositOwnedAtmTax(player, atmData, amount, atm);
							return;
						}
					}
					Business business = BusinessManager.ResolveOwnedBusiness(player);
					if (business == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет бизнеса", 3000);
						return;
					}
					balance = Bank.GetBalance(business.BankID);
					maxBalance = GetBusinessTaxMaxBalance(business, GetMaxDays(player));
					if (balance + amount > maxBalance)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
						return;
					}
					int businessUuid = characterData.UUID;
					if (BankSystem.TryBeginCashBankExchange(businessUuid) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							bool ok = await PropertyOwnershipStore.PayPropertyTaxAsync(OwnershipAssetKind.business, business.ID, businessUuid, business.BankID, 0, () => CashBankExchangeStore.TryCashToBankAsync(businessUuid, business.BankID, amount, amount, player, 0, 0L)).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								}
								else
								{
									GameLog.Money($"player({businessUuid})", $"bank({business.BankID})", amount, "atmBiz");
									NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.SucTransactB, amount, balance + amount, maxBalance), ServerTime.NowMsk);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за {BusinessManager.BusinessTypeNames[business.Type]} #{business.ID} (счёт {business.BankID}) в размере {Wallet.Format(amount)}$", 3000);
									ProcessAtmOwnerEconomy(atm, businessUuid, 0L);
									BankSystem.PushAtmLimitsData(player);
									ClientEvents.client_atm_set_page(player, "main");
								}
							}, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1934).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							BankSystem.EndCashBankExchange(businessUuid);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 1926) != TaskQueueAdmitResult.Accepted)
					{
						BankSystem.EndCashBankExchange(businessUuid);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				}
				if (type != "transfer" && type != "mobile")
				{
					BankSystem.PushAtmLimitsData(player);
					ClientEvents.client_atm_set_page(player, "main");
				}
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_AtmAction: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.close")]
	public static void On_AtmClose(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.ATMData.AtmIndex = -1;
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_AtmClose: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.buy")]
	public static void On_AtmBuy(ExtPlayer player)
	{
		try
		{
			if (!InboundArgs.server_atm_buyArgs.TryParse(Array.Empty<object>(), out var _, out var _) || player == null || !EconomyActionCooldown.TryAcquire(player.Value, 1500))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle || characterData.DemorganTime >= 1 || !ValidateAtmSession(player, out var atmIndex))
			{
				return;
			}
			AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
			if (byIndex == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				return;
			}
			long num = ((byIndex.SellPrice > 0) ? byIndex.SellPrice : AtmManager.GetDefaultSellPrice(atmIndex));
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				return;
			}
			if (byIndex.SellPrice <= 0)
			{
				byIndex.SellPrice = num;
				byIndex.IsSave = true;
			}
			if (byIndex.IsOwner(characterData.UUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizYours), 3000);
			}
			else if (byIndex.IsOwner())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizOtherPlayer), 3000);
			}
			else
			{
				if (!byIndex.CanBuyProperty(player))
				{
					return;
				}
				int maxBusinessSlots = NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player);
				if (BusinessManager.GetOwnedBusinessCount(player) >= maxBusinessSlots)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGetMoreThanBiz, maxBusinessSlots), 3000);
				}
				else
				{
					if (UpdateData.CanIChange(player, num, errortext: true) != byte.MaxValue)
					{
						return;
					}
					if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 6)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminTransferRestricted), 3000);
						return;
					}
					long price = num;
					int buyerUuid = characterData.UUID;
					int atmId = (int)byIndex.Id;
					string opKey = $"atm:buy:{atmId}:{buyerUuid}";
					int buyAtmIndex = atmIndex;
					int buyerPlayerId = player.Value;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						bool ok = await PropertyOwnershipStore.TryCommitAsync(opKey, OwnershipAssetKind.atm, atmId, 0, buyerUuid, "gov_buy", null, null, new PropertyEconomyDebitSpec(opKey, "character", buyerUuid, price)).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Main.PlayerIdToEntity.TryGetValue(buyerPlayerId, out ExtPlayer value) && !(value == null))
							{
								if (!ok)
								{
									Notify.Send(value, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								}
								else
								{
									AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)atmId);
									if (byId != null && (!byId.IsOwner() || byId.OwnerUuid == buyerUuid))
									{
										GameLog.Money($"player({buyerUuid})", "server", price, $"buyAtm({atmId})");
										MarketplaceOwnership.ProjectSet(OwnershipAssetKind.atm, atmId, buyerUuid, 0, value);
										if (byId.OwnerMarkupMax <= 0)
										{
											byId.OwnerMarkupMax = 50;
										}
										byId.OwnerMarkup = Math.Min(25, byId.OwnerMarkupMax);
										byId.IsSave = true;
										long hourlyTax = byId.GetHourlyTax();
										if (Bank.Get(byId.BankId) != null)
										{
											Bank.SetBalance(byId.BankId, hourlyTax * 2);
										}
										NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(value, 4386, LangFunc.GetText(LangType.Ru, DataName.AtmBuySuccess, buyAtmIndex, Wallet.Format(price)), ServerTime.NowMsk);
										SendAtmBizMeta(value, buyAtmIndex);
										NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(value);
										NeptuneEvo.Chars.Repository.PlayerStats(value);
										Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmBuySuccess, buyAtmIndex, Wallet.Format(price)), 5000);
									}
								}
							}
						}, "On_AtmBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 2090).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 2075) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_AtmBuy: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.manage.buyChecks")]
	public static void On_AtmBuyChecks(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !ValidateAtmSession(player, out var atmIndex))
			{
				return;
			}
			AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
			if (byIndex == null || !byIndex.IsOwner(characterData.UUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
				return;
			}
			if (byIndex.ChecksLeft > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmChecksAlreadyFull), 3000);
				return;
			}
			int bankId = characterData.Bank;
			uint atmId = byIndex.Id;
			int checksPlayerId = player.Value;
			int ownerUuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryDebitAsync(bankId, 250000000L, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.PlayerIdToEntity.TryGetValue(checksPlayerId, out ExtPlayer value) && !(value == null))
					{
						if (!ok)
						{
							Notify.Send(value, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 3000);
						}
						else
						{
							AtmData byIndex2 = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
							if (byIndex2 != null && byIndex2.IsOwner(ownerUuid))
							{
								byIndex2.ChecksLeft = 3000;
								ChecksRepossessService.SyncChecksEmptyTracking(byIndex2);
								byIndex2.Zatratq += 250000000L;
								byIndex2.IsSave = true;
								GameLog.Money($"bank({bankId})", $"atm({atmId})", 250000000L, "atmBuyChecks");
								SendAtmBizMeta(value, atmIndex);
								Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmChecksBought, 3000), 3000);
							}
						}
					}
				}, "On_AtmBuyChecks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 2168).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On_AtmBuyChecks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Bank.cs", 2164) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_AtmBuyChecks: " + ex.ToString());
		}
	}

	[CustomEvent("server.atm.manage.setMarkup")]
	public static void On_AtmSetMarkup(ExtPlayer player, int markup)
	{
		if (!InboundArgs.server_atm_manage_setMarkupArgs.TryParse(new object[1] { markup }, out var dto, out var _))
		{
			return;
		}
		markup = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && ValidateAtmSession(player, out var atmIndex))
			{
				AtmData byIndex = NeptuneEvo.Atms.Repository.GetByIndex(atmIndex);
				if (byIndex == null || !byIndex.IsOwner(characterData.UUID))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
					return;
				}
				if (markup < 0 || markup > byIndex.OwnerMarkupMax)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSetThisPrice), 3000);
					return;
				}
				byIndex.OwnerMarkup = markup;
				byIndex.IsSave = true;
				SendAtmBizMeta(player, atmIndex);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmMarkupSet, markup), 3000);
			}
		}
		catch (Exception ex)
		{
			Bank.Log.Write("On_AtmSetMarkup: " + ex.ToString());
		}
	}

	public static void AcceptTransfer(ExtPlayer player)
	{
		try
		{
			BankTransferService.TryConfirm(player);
		}
		catch (Exception ex)
		{
			Bank.Log.Write("AcceptTransfer Exception: " + ex.ToString());
			BankTransferService.ClearPending(player);
		}
	}
}
