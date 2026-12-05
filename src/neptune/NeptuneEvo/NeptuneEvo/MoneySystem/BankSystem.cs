using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class BankSystem : Script
{
	public class DailyTransferData
	{
		public DateTime Date { get; set; }

		public long UsedAmount { get; set; }
	}

	public class DailyAtmInData
	{
		public DateTime Date { get; set; }

		public long UsedAmount { get; set; }
	}

	public class DailyAtmOutData
	{
		public DateTime Date { get; set; }

		public long UsedAmount { get; set; }
	}

	private static readonly nLog Log = new nLog("MoneySystem.BankSystem");

	public static ConcurrentDictionary<int, Deposit> Deposits = new ConcurrentDictionary<int, Deposit>();

	public static ConcurrentDictionary<int, CardType> PlayerCardTypes = new ConcurrentDictionary<int, CardType>();

	public static ConcurrentDictionary<int, DateTime> PlayerCardLastPayment = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, byte> OpeningBankCard = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> CashBankExchangeBusy = new ConcurrentDictionary<int, byte>();

	private static int NextDepositID = 1;

	public static ConcurrentDictionary<int, DailyTransferData> DailyTransfers = new ConcurrentDictionary<int, DailyTransferData>();

	public static ConcurrentDictionary<int, DailyAtmInData> DailyAtmIn = new ConcurrentDictionary<int, DailyAtmInData>();

	public static ConcurrentDictionary<int, DailyAtmOutData> DailyAtmOut = new ConcurrentDictionary<int, DailyAtmOutData>();

	public static readonly List<Vector3> BankPositions = new List<Vector3>
	{
		new Vector3(314.33267, -278.70374, 54.170776),
		new Vector3(150.01025, -1040.3282, 29.374018),
		new Vector3(-350.874, -49.616104, 49.04257),
		new Vector3(-1212.8563, -330.42075, 37.787025),
		new Vector3(-2962.9062, 482.8857, 15.7031),
		new Vector3(-113.19754, 6470.049, 31.626701),
		new Vector3(1175.1283, 2706.4436, 38.09403),
		new Vector3(248.17917, 222.54245, 106.2868)
	};

	public static Dictionary<CardType, CardData> CardTypes = new Dictionary<CardType, CardData>
	{
		{
			CardType.Bronze,
			new CardData
			{
				Type = CardType.Bronze,
				MonthlyFee = 0L,
				TransferLimit = 1000000000L,
				CommissionPercent = 0.0,
				CommissionMax = 0L,
				CashbackPercent = 0.0,
				CashbackPerOperationLimit = 0L,
				CashbackMonthlyLimit = 0L,
				AtmInLimit = 1000000000L,
				AtmOutLimit = 1000000000L,
				TransferDailyLimit = 1000000000L,
				ConnectionPrice = 25000000L,
				DailyPayment = 5000000L
			}
		},
		{
			CardType.Silver,
			new CardData
			{
				Type = CardType.Silver,
				MonthlyFee = 0L,
				TransferLimit = 5000000000L,
				CommissionPercent = 0.0,
				CommissionMax = 0L,
				CashbackPercent = 0.0,
				CashbackPerOperationLimit = 0L,
				CashbackMonthlyLimit = 0L,
				AtmInLimit = 5000000000L,
				AtmOutLimit = 5000000000L,
				TransferDailyLimit = 5000000000L,
				ConnectionPrice = 500000000L,
				DailyPayment = 25000000L
			}
		},
		{
			CardType.Gold,
			new CardData
			{
				Type = CardType.Gold,
				MonthlyFee = 0L,
				TransferLimit = 10000000000L,
				CommissionPercent = 0.0,
				CommissionMax = 0L,
				CashbackPercent = 0.0,
				CashbackPerOperationLimit = 0L,
				CashbackMonthlyLimit = 0L,
				AtmInLimit = 10000000000L,
				AtmOutLimit = 10000000000L,
				TransferDailyLimit = 10000000000L,
				ConnectionPrice = 1000000000L,
				DailyPayment = 50000000L
			}
		},
		{
			CardType.Platinum,
			new CardData
			{
				Type = CardType.Platinum,
				MonthlyFee = 0L,
				TransferLimit = 50000000000L,
				CommissionPercent = 0.0,
				CommissionMax = 0L,
				CashbackPercent = 0.0,
				CashbackPerOperationLimit = 0L,
				CashbackMonthlyLimit = 0L,
				AtmInLimit = 50000000000L,
				AtmOutLimit = 50000000000L,
				TransferDailyLimit = 50000000000L,
				ConnectionPrice = 25000000000L,
				DailyPayment = 1000000000L
			}
		}
	};

	public static Dictionary<DepositType, DepositData> DepositTypes = new Dictionary<DepositType, DepositData>
	{
		{
			DepositType.Сохраняй,
			new DepositData
			{
				Type = DepositType.Сохраняй,
				MinAmount = 50000L,
				MaxAmount = 5000000L,
				MinHours = 10,
				MaxHours = 100,
				InterestRate = 0.1,
				CanTopUp = true,
				CanEarlyClose = true
			}
		},
		{
			DepositType.Развивай,
			new DepositData
			{
				Type = DepositType.Развивай,
				MinAmount = 500000L,
				MaxAmount = 7000000L,
				MinHours = 50,
				MaxHours = 200,
				InterestRate = 0.12,
				CanTopUp = true,
				CanEarlyClose = false
			}
		},
		{
			DepositType.Управляй,
			new DepositData
			{
				Type = DepositType.Управляй,
				MinAmount = 1000000L,
				MaxAmount = 10000000L,
				MinHours = 100,
				MaxHours = 500,
				InterestRate = 0.15,
				CanTopUp = false,
				CanEarlyClose = false
			}
		}
	};

	private const float BankInteractionMaxDistance = 5f;

	internal static bool TryBeginCashBankExchange(int uuid)
	{
		if (uuid > 0)
		{
			return CashBankExchangeBusy.TryAdd(uuid, 0);
		}
		return false;
	}

	internal static void EndCashBankExchange(int uuid)
	{
		CashBankExchangeBusy.TryRemove(uuid, out var _);
	}

	public static void ClearDailyForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DailyTransfers.TryRemove(uuid, out DailyTransferData _);
			DailyAtmIn.TryRemove(uuid, out DailyAtmInData _);
			DailyAtmOut.TryRemove(uuid, out DailyAtmOutData _);
		}
	}

	public static bool IsWorkingHours()
	{
		int hour = ServerTime.NowMsk.Hour;
		if (hour >= 9 && hour < 13)
		{
			return true;
		}
		if (hour >= 14 && hour < 22)
		{
			return true;
		}
		return false;
	}

	public static bool CanPerformCashOperations()
	{
		return IsWorkingHours();
	}

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.MoneySystem.BankSystem.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			Log.Write("BankSystem loading...");
			for (int num = 0; num < BankPositions.Count; num++)
			{
				Vector3 vector = BankPositions[num];
				Main.CreateBlip(new Main.BlipData(500, "Банк", vector, 2, shortRange1: true, 0.9f));
				NAPI.Marker.CreateMarker(29, vector, new Vector3(), new Vector3(), 1f, new Color(0, 255, 0, 255));
				CustomColShape.CreateCylinderColShape(vector, 2.5f, 3f, 0u, ColShapeEnums.BankInteraction, num);
			}
			Log.Write("BankSystem loaded", nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	private static bool ValidateBankSession(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		int bankInteractionIndex = sessionData.BankInteractionIndex;
		if (bankInteractionIndex < 0 || bankInteractionIndex >= BankPositions.Count)
		{
			return false;
		}
		if (player.Position.DistanceTo(BankPositions[bankInteractionIndex]) > 5f)
		{
			sessionData.BankInteractionIndex = -1;
			return false;
		}
		return true;
	}

	[Interaction(ColShapeEnums.BankInteraction, false, false)]
	public static void BankInteraction(ExtPlayer player, int id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ProcessDailyCardPayment(player);
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			sessionData.BankInteractionIndex = id;
			if (!FunctionsAccess.IsWorking("BankSystem"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (characterData.Bank > 0 && !Bank.Accounts.ContainsKey(characterData.Bank) && Trigger.IsOnMainThread)
			{
				int bankId = characterData.Bank;
				int hopId = id;
				if (Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					Bank.EnsureAccountLoaded(bankId);
					Trigger.SetMainTask(() =>
					{
						BankInteraction(player, hopId);
					}, "BankInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 369);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 366) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			long num = 0L;
			if (characterData.Bank > 0 && Bank.AccountExists(characterData.Bank))
			{
				num = Bank.GetBalance(characterData.Bank);
			}
			characterData.BankMoney = num;
			ClientEvents.client_charStore_BankMoney(player, num);
			var list = CardTypes.Select((KeyValuePair<CardType, CardData> c) => new
			{
				type = (int)c.Key,
				name = c.Key.ToString(),
				monthlyFee = c.Value.MonthlyFee,
				transferLimit = c.Value.TransferLimit,
				commissionPercent = c.Value.CommissionPercent,
				commissionMax = c.Value.CommissionMax,
				cashbackPercent = c.Value.CashbackPercent,
				cashbackPerOperationLimit = c.Value.CashbackPerOperationLimit,
				cashbackMonthlyLimit = c.Value.CashbackMonthlyLimit,
				connectionPrice = c.Value.ConnectionPrice,
				dailyPayment = c.Value.DailyPayment,
				atmInLimit = c.Value.AtmInLimit,
				atmOutLimit = c.Value.AtmOutLimit,
				transferDailyLimit = c.Value.TransferDailyLimit
			}).ToList();
			list.Insert(0, new
			{
				type = 0,
				name = "Стандартная",
				monthlyFee = 0L,
				transferLimit = 0L,
				commissionPercent = 0.0,
				commissionMax = 0L,
				cashbackPercent = 0.0,
				cashbackPerOperationLimit = 0L,
				cashbackMonthlyLimit = 0L,
				connectionPrice = 0L,
				dailyPayment = 0L,
				atmInLimit = 0L,
				atmOutLimit = 0L,
				transferDailyLimit = 0L
			});
			var depositTypes = DepositTypes.Select((KeyValuePair<DepositType, DepositData> d) => new
			{
				type = (int)d.Key,
				name = d.Key.ToString(),
				minAmount = d.Value.MinAmount,
				maxAmount = d.Value.MaxAmount,
				minHours = d.Value.MinHours,
				maxHours = d.Value.MaxHours,
				interestRate = d.Value.InterestRate,
				canTopUp = d.Value.CanTopUp,
				canEarlyClose = d.Value.CanEarlyClose
			}).ToList();
			var deposits = (from d in Deposits.Values
				where d.UUID == characterData.UUID && !d.IsClosed
				select new
				{
					id = d.ID,
					type = (int)d.Type,
					typeName = d.Type.ToString(),
					amount = d.Amount,
					hours = d.Hours,
					startTime = d.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
					endTime = d.EndTime.ToString("yyyy-MM-dd HH:mm:ss"),
					interestRate = d.InterestRate,
					canTopUp = d.CanTopUp,
					canEarlyClose = d.CanEarlyClose,
					topUpAmount = d.TopUpAmount
				}).ToList();
			int cardType = 0;
			long atmInLimit = 0L;
			long atmOutLimit = 0L;
			long transferDailyLimit = 0L;
			long usedAtmInAmount = 0L;
			long usedAtmOutAmount = 0L;
			long usedTransferAmount = 0L;
			CardType? cardType2 = null;
			if (PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType2 = PlayerCardTypes[characterData.UUID];
				cardType = (int)cardType2.Value;
				if (CardTypes.ContainsKey(cardType2.Value))
				{
					CardData cardData = CardTypes[cardType2.Value];
					atmInLimit = cardData.AtmInLimit;
					atmOutLimit = cardData.AtmOutLimit;
					transferDailyLimit = cardData.TransferDailyLimit;
				}
			}
			if (cardType2.HasValue)
			{
				usedAtmInAmount = GetUsedAmount(characterData.UUID, "AtmIn", cardType2);
				usedAtmOutAmount = GetUsedAmount(characterData.UUID, "AtmOut", cardType2);
				usedTransferAmount = GetUsedAmount(characterData.UUID, "Transfer", cardType2);
			}
			string a = JsonConvert.SerializeObject(new
			{
				balance = num,
				bankId = characterData.Bank,
				accountNumber = ((characterData.Bank > 0) ? characterData.Bank.ToString() : ""),
				cardTypes = list,
				depositTypes = depositTypes,
				deposits = deposits,
				cardType = cardType,
				atmInLimit = atmInLimit,
				atmOutLimit = atmOutLimit,
				transferDailyLimit = transferDailyLimit,
				usedAtmInAmount = usedAtmInAmount,
				usedAtmOutAmount = usedAtmOutAmount,
				usedTransferAmount = usedTransferAmount
			});
			ClientEvents.client_bankSystem_show(player, id, a);
		}
		catch (Exception ex)
		{
			Log.Write("BankInteraction Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	private static bool TryResolveBankAmount(string? dataJson, object[] data, out long amount)
	{
		amount = 0L;
		if (!string.IsNullOrWhiteSpace(dataJson) && dataJson.TrimStart().StartsWith("{") && ModulePayloadParser.TryParse<BankModulePayload>(dataJson, out BankModulePayload result, out string _) && result != null && result.Sum >= 1)
		{
			amount = result.Sum;
			return true;
		}
		if (data != null && data.Length != 0 && long.TryParse(data[0]?.ToString(), out amount) && amount >= 1)
		{
			return true;
		}
		return false;
	}

	[CustomEvent("bankSystem.action")]
	public static void BankSystemAction(ExtPlayer player, string type, string dataJson)
	{
		try
		{
			if (!InboundArgs.bankSystem_actionArgs.TryParse(new object[2] { type, dataJson }, out var dto, out var _))
			{
				return;
			}
			type = dto.A0;
			dataJson = dto.A1;
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || ((type == "withdraw" || type == "replenish") && !EconomyActionCooldown.TryAcquire(player.Value, 800)))
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("BankSystem"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			switch (type)
			{
			case "withdraw":
			case "replenish":
			case "openCard":
			case "createDeposit":
			case "transferAccount":
			case "transferPhone":
			case "closeDeposit":
				if (!ValidateBankSession(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
					return;
				}
				break;
			}
			object[] array = ((!string.IsNullOrEmpty(dataJson) && JsonText.LooksLikeJson(dataJson)) ? (JsonConvert.DeserializeObject<object[]>(dataJson) ?? Array.Empty<object>()) : Array.Empty<object>());
			if (type == null)
			{
				return;
			}
			long result2;
			BankTransferRecipientKind recipientKind;
			switch (type.Length)
			{
			case 8:
				switch (type[0])
				{
				case 'o':
				{
					if (!(type == "openCard") || array.Length == 0 || !int.TryParse(array[0].ToString(), out var result))
					{
						break;
					}
					if (result == 0)
					{
						if (characterData.Bank == 0)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
							break;
						}
						if (!Bank.AccountExists(characterData.Bank))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка банковского счета", 3000);
							break;
						}
						PlayerCardTypes.TryRemove(characterData.UUID, out var _);
						PlayerCardLastPayment.TryRemove(characterData.UUID, out var _);
						characterData.CardType = 0;
						NeptuneEvo.Character.Save.Repository.SaveCardType(player);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Переход на стандартную карту выполнен", 3000);
						RefreshBankData(player);
						break;
					}
					CardType cardType3 = (CardType)result;
					if (!CardTypes.ContainsKey(cardType3))
					{
						break;
					}
					if (characterData.Bank == 0)
					{
						if (!OpeningBankCard.TryAdd(characterData.UUID, 0))
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Подождите несколько секунд и попробуйте еще раз...", 3000);
							break;
						}
						int openUuid = characterData.UUID;
						int openPlayerId = player.Value;
						int openGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							_ = 1;
							try
							{
								int bankId3 = await Bank.Create(openUuid, 1, 0L).ConfigureAwait(continueOnCapturedContext: false);
								await Trigger.RunOnMainThreadAsync(() =>
								{
									bool flag = true;
									byte value8;
									try
									{
										if (Trigger.TryGetPlayerGeneration(openPlayerId, openGeneration, out ExtPlayer openLive) && openLive.IsCharacterData())
										{
											characterData = openLive.GetCharacterData();
											if (characterData != null && characterData.UUID == openUuid)
											{
												if (bankId3 <= 0)
												{
													Notify.Send(openLive, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при открытии карты", 3000);
												}
												else
												{
													if (characterData.Bank > 0)
													{
														Bank.Remove(bankId3);
													}
													else
													{
														characterData.Bank = bankId3;
														Main.RegisterPersonalBank(characterData.UUID, bankId3);
														NeptuneEvo.Character.Save.Repository.SaveBank(openLive);
													}
													if (!Bank.AccountExists(characterData.Bank))
													{
														Notify.Send(openLive, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка банковского счета", 3000);
													}
													else
													{
														CardData cardData2 = CardTypes[cardType3];
														int debitBankId = characterData.Bank;
														long connectionPrice = cardData2.ConnectionPrice;
														CardType openedCardType = cardType3;
														flag = false;
														if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
														{
															bool ok = await BankTransferStore.TryDebitAsync(debitBankId, connectionPrice, openLive).ConfigureAwait(continueOnCapturedContext: false);
															await Trigger.RunOnMainThreadAsync(() =>
															{
																try
																{
																	if (Trigger.TryGetPlayerGeneration(openPlayerId, openGeneration, out ExtPlayer player2) && player2.IsCharacterData())
																	{
																		CharacterData characterData2 = player2.GetCharacterData();
																		if (characterData2 != null && characterData2.UUID == openUuid)
																		{
																			if (!ok)
																			{
																				Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете для оплаты подключения", 3000);
																			}
																			else
																			{
																				PlayerCardTypes[characterData2.UUID] = openedCardType;
																				PlayerCardLastPayment[characterData2.UUID] = ServerTime.NowMsk.Date;
																				characterData2.CardType = (int)openedCardType;
																				NeptuneEvo.Character.Save.Repository.SaveCardType(player2);
																				Zdobich.TryComplete(player2, zdobich_quests.BankBronze);
																				Zdobich.TryAutoComplete(player2);
																				Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Банковская карта {openedCardType} открыта! Оплата подключения: {Wallet.Format(connectionPrice)}$", 3000);
																				RefreshBankData(player2);
																			}
																		}
																	}
																}
																catch (Exception arg3)
																{
																	Log.Write($"Card open debit ack Exception: {arg3}");
																}
																finally
																{
																	OpeningBankCard.TryRemove(openUuid, out var _);
																}
															}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 655).ConfigureAwait(continueOnCapturedContext: false);
														}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 651) != TaskQueueAdmitResult.Accepted)
														{
															OpeningBankCard.TryRemove(openUuid, out value8);
															Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
														}
													}
												}
											}
										}
									}
									catch (Exception arg2)
									{
										Log.Write($"Card open SetMainTask Exception: {arg2}");
									}
									finally
									{
										if (flag)
										{
											OpeningBankCard.TryRemove(openUuid, out value8);
										}
									}
								}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 611).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg)
							{
								OpeningBankCard.TryRemove(openUuid, out var _);
								Log.Write($"Card open Create Exception: {arg}");
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 606) != TaskQueueAdmitResult.Accepted)
						{
							OpeningBankCard.TryRemove(openUuid, out var _);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер перегружен, попробуйте ещё раз", 3000);
						}
						break;
					}
					if (!Bank.AccountExists(characterData.Bank))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка банковского счета", 3000);
						break;
					}
					CardData cardData = CardTypes[cardType3];
					CardType? cardType4 = null;
					if (PlayerCardTypes.ContainsKey(characterData.UUID))
					{
						cardType4 = PlayerCardTypes[characterData.UUID];
					}
					if (cardType4.HasValue && cardType4.Value == cardType3)
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"У вас уже подключен тариф {cardType3}", 3000);
						break;
					}
					int changeBankId = characterData.Bank;
					long changePrice = cardData.ConnectionPrice;
					CardType changeCardType = cardType3;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						bool ok = await BankTransferStore.TryDebitAsync(changeBankId, changePrice, player).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							CharacterData characterData2 = player.GetCharacterData();
							if (characterData2 != null)
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете для оплаты подключения", 3000);
								}
								else
								{
									PlayerCardTypes[characterData2.UUID] = changeCardType;
									PlayerCardLastPayment[characterData2.UUID] = ServerTime.NowMsk.Date;
									characterData2.CardType = (int)changeCardType;
									NeptuneEvo.Character.Save.Repository.SaveCardType(player);
									Zdobich.TryComplete(player, zdobich_quests.BankBronze);
									Zdobich.TryAutoComplete(player);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Тариф карты изменен на {changeCardType}! Оплата подключения: {Wallet.Format(changePrice)}$", 3000);
									RefreshBankData(player);
								}
							}
						}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 742).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 738) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					break;
				}
				case 'w':
					if (!(type == "withdraw"))
					{
						break;
					}
					if (!CanPerformCashOperations())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Банк работает с 9:00 до 22:00, с обеденным перерывом 13:00–14:00", 4000);
					}
					else if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
					}
					else
					{
						if (!TryResolveBankAmount(dataJson, array, out var withdrawAmount))
						{
							break;
						}
						if (withdrawAmount < 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
							break;
						}
						CardType? cardType2 = null;
						if (PlayerCardTypes.ContainsKey(characterData.UUID))
						{
							cardType2 = PlayerCardTypes[characterData.UUID];
						}
						int uuid2 = characterData.UUID;
						int bankId2 = characterData.Bank;
						int adminLevel2 = characterData.AdminLVL;
						long commissionOut = Bank.CalculateAtmCommission(withdrawAmount, "AtmOut", cardType2, uuid2);
						long totalDebitOut = withdrawAmount + commissionOut;
						if (Bank.GetBalance(bankId2) < totalDebitOut)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете", 3000);
						}
						else if (TryBeginCashBankExchange(uuid2) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							_ = 1;
							try
							{
								bool ok = await CashBankExchangeStore.TryBankToCashAsync(uuid2, bankId2, totalDebitOut, withdrawAmount, player, 0, 0L).ConfigureAwait(continueOnCapturedContext: false);
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (!ok)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете", 3000);
									}
									else
									{
										CharacterData characterData2 = player.GetCharacterData();
										if (characterData2 != null)
										{
											ClientEvents.client_charStore_BankMoney(a0: characterData2.BankMoney = Bank.GetBalance(bankId2), player: player);
											ClientEvents.client_charStore_Money(player, characterData2.Money);
										}
										RunWithDailyLimitLock(uuid2, () =>
										{
											UpdateUsedAmountInternal(uuid2, withdrawAmount, "AtmOut", cardType2);
										});
										player.Eval("mp.game.audio.playSoundFrontend(-1, \"Bus_Schedule_Pickup\", \"DLC_PRISON_BREAK_HEIST_SOUNDS\", true);");
										if (adminLevel2 <= 7)
										{
											GameLog.Money($"bank({bankId2})", $"player({uuid2})", withdrawAmount, "bankWithdraw");
										}
										if (commissionOut > 0)
										{
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(withdrawAmount) + "$ со своего банковского счета. Комиссия: " + Wallet.Format(commissionOut) + "$. Итого списано: " + Wallet.Format(totalDebitOut) + "$", 3000);
										}
										else
										{
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + Wallet.Format(withdrawAmount) + "$ со своего банковского счета", 3000);
										}
										RefreshBankData(player);
									}
								}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 817).ConfigureAwait(continueOnCapturedContext: false);
							}
							finally
							{
								EndCashBankExchange(uuid2);
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 810) != TaskQueueAdmitResult.Accepted)
						{
							EndCashBankExchange(uuid2);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
					break;
				}
				break;
			case 13:
				switch (type[0])
				{
				default:
					return;
				case 'c':
				{
					if (!(type == "createDeposit") || array.Length <= 2 || !int.TryParse(array[0].ToString(), out var result3) || !long.TryParse(array[1].ToString(), out var depositAmount) || !int.TryParse(array[2].ToString(), out var depositHours))
					{
						return;
					}
					DepositType depositType = (DepositType)result3;
					if (!DepositTypes.ContainsKey(depositType))
					{
						return;
					}
					DepositData depositData = DepositTypes[depositType];
					if (depositAmount < depositData.MinAmount || depositAmount > depositData.MaxAmount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма вклада должна быть от " + Wallet.Format(depositData.MinAmount) + "$ до " + Wallet.Format(depositData.MaxAmount) + "$", 3000);
					}
					else if (depositHours < depositData.MinHours || depositHours > depositData.MaxHours)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Срок вклада должен быть от {depositData.MinHours} до {depositData.MaxHours} часов", 3000);
					}
					else if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
					}
					else
					{
						int createBankId = characterData.Bank;
						int createUuid = characterData.UUID;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							bool ok = await BankTransferStore.TryDebitAsync(createBankId, depositAmount, player).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете", 3000);
								}
								else
								{
									CreateDeposit(createUuid, depositType, depositAmount, depositHours, depositData.InterestRate, depositData.CanTopUp, depositData.CanEarlyClose);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вклад \"{depositType}\" на сумму {Wallet.Format(depositAmount)}$ открыт!", 3000);
									RefreshBankData(player);
								}
							}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 978).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 974) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
					return;
				}
				case 't':
					break;
				}
				if (!(type == "transferPhone"))
				{
					break;
				}
				goto IL_0f2b;
			case 12:
				switch (type[0])
				{
				case 't':
				{
					if (!(type == "topUpDeposit") || array.Length <= 1 || !int.TryParse(array[0].ToString(), out var topUpDepositId) || !long.TryParse(array[1].ToString(), out var topUpAmount))
					{
						break;
					}
					if (Deposits.TryGetValue(topUpDepositId, out Deposit value3) && value3.UUID == characterData.UUID && value3.CanTopUp && !value3.IsClosed)
					{
						if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
							break;
						}
						if (topUpAmount < 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
							break;
						}
						int topUpBankId = characterData.Bank;
						DepositType depositTypeName = value3.Type;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							bool ok = await BankTransferStore.TryDebitAsync(topUpBankId, topUpAmount, player).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счете", 3000);
								}
								else
								{
									TopUpDeposit(topUpDepositId, topUpAmount);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вклад \"{depositTypeName}\" пополнен на {Wallet.Format(topUpAmount)}$", 3000);
									RefreshBankData(player);
								}
							}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 1017).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 1013) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось пополнить вклад", 3000);
					}
					break;
				}
				case 'c':
				{
					if (!(type == "closeDeposit") || array.Length == 0 || !int.TryParse(array[0].ToString(), out var closeDepositId))
					{
						break;
					}
					if (Deposits.TryGetValue(closeDepositId, out Deposit value) && value.UUID == characterData.UUID && !value.IsClosed && (value.CanEarlyClose || DateTime.Now >= value.EndTime))
					{
						if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
							break;
						}
						long returnAmount = CloseDeposit(closeDepositId);
						if (returnAmount > 0)
						{
							int closeBankId = characterData.Bank;
							DepositType closedType = value.Type;
							int closePlayerId = player.Value;
							int closeGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
							int closeUuid = characterData.UUID;
							string opKey = $"bank:deposit-close:{closeDepositId}";
							if (!DurableWorkRegistry.Enqueue(opKey, async (CancellationToken ct) =>
							{
								if (!(await EconomyGrants.CreditBankAsync(opKey, "bank", "deposit_close", closeBankId, returnAmount, "deposit_close").ConfigureAwait(continueOnCapturedContext: false)))
								{
									return false;
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Trigger.TryGetPlayerGeneration(closePlayerId, closeGeneration, out ExtPlayer player2))
									{
										Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Вклад \"{closedType}\" закрыт. Возвращено {Wallet.Format(returnAmount)}$", 3000);
										RefreshBankData(player2);
									}
								}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 1091).ConfigureAwait(continueOnCapturedContext: false);
								return true;
							}, new DurableWorkOptions
							{
								MaxLoginAttempts = 5,
								OwnerUuid = closeUuid,
								OnTerminal = (string _) =>
								{
									AlertDepositCloseCreditTerminal(opKey, closeBankId, closeUuid, closeDepositId, returnAmount);
								}
							}))
							{
								if (Deposits.TryGetValue(closeDepositId, out Deposit value2))
								{
									value2.IsClosed = false;
								}
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
							}
						}
						else
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вклад \"{value.Type}\" закрыт. Возвращено {Wallet.Format(returnAmount)}$", 3000);
							RefreshBankData(player);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось закрыть вклад", 3000);
					}
					break;
				}
				}
				break;
			case 9:
				if (!(type == "replenish"))
				{
					break;
				}
				if (!CanPerformCashOperations())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Банк работает с 9:00 до 22:00, с обеденным перерывом 13:00–14:00", 4000);
				}
				else if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет банковского счета", 3000);
				}
				else
				{
					if (!TryResolveBankAmount(dataJson, array, out var replenishAmount))
					{
						break;
					}
					if (replenishAmount < 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
						break;
					}
					CardType? cardType = null;
					if (PlayerCardTypes.ContainsKey(characterData.UUID))
					{
						cardType = PlayerCardTypes[characterData.UUID];
					}
					int uuid = characterData.UUID;
					int bankId = characterData.Bank;
					int adminLevel = characterData.AdminLVL;
					long commissionIn = Bank.CalculateAtmCommission(replenishAmount, "AtmIn", cardType, uuid);
					long totalCashDebit = replenishAmount + commissionIn;
					if (TryBeginCashBankExchange(uuid) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							bool ok = await CashBankExchangeStore.TryCashToBankAsync(uuid, bankId, totalCashDebit, replenishAmount, player, 0, 0L).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
								}
								else
								{
									CharacterData characterData2 = player.GetCharacterData();
									if (characterData2 != null)
									{
										ClientEvents.client_charStore_BankMoney(a0: characterData2.BankMoney = Bank.GetBalance(bankId), player: player);
										ClientEvents.client_charStore_Money(player, characterData2.Money);
									}
									RunWithDailyLimitLock(uuid, () =>
									{
										UpdateUsedAmountInternal(uuid, replenishAmount, "AtmIn", cardType);
									});
									player.Eval("mp.game.audio.playSoundFrontend(-1, \"Bus_Schedule_Pickup\", \"DLC_PRISON_BREAK_HEIST_SOUNDS\", true);");
									if (adminLevel <= 7)
									{
										GameLog.Money($"player({uuid})", $"bank({bankId})", replenishAmount, "bankReplenish");
									}
									if (replenishAmount >= 10)
									{
										NeptuneEvo.BattlePass.Repository.UpdateReward(player, 5);
									}
									if (commissionIn > 0)
									{
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пополнили банковский счет на " + Wallet.Format(replenishAmount) + "$. Комиссия: " + Wallet.Format(commissionIn) + "$. Итого списано: " + Wallet.Format(totalCashDebit) + "$", 3000);
									}
									else
									{
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пополнили банковский счет на " + Wallet.Format(replenishAmount) + "$", 3000);
									}
									RefreshBankData(player);
								}
							}, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 903).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							EndCashBankExchange(uuid);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BankSystemAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 896) != TaskQueueAdmitResult.Accepted)
					{
						EndCashBankExchange(uuid);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
				break;
			case 15:
				if (!(type == "transferAccount"))
				{
					break;
				}
				goto IL_0f2b;
			case 10:
			case 11:
			case 14:
				break;
				IL_0f2b:
				if (array == null || array.Length < 2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Заполните все поля", 3000);
					break;
				}
				if (!long.TryParse(array[0].ToString(), out result2) || result2 < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сумма не может быть меньше $1", 3000);
					break;
				}
				recipientKind = ((type == "transferPhone") ? BankTransferRecipientKind.PhoneNumber : BankTransferRecipientKind.AccountId);
				BankTransferService.TryPrepare(player, result2, recipientKind, array[1]?.ToString() ?? string.Empty, BankTransferChannel.BankApp);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("BankSystemAction Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void CreateDeposit(int uuid, DepositType depositType, long amount, int hours, double interestRate, bool canTopUp, bool canEarlyClose)
	{
		try
		{
			Deposit deposit = new Deposit
			{
				ID = NextDepositID++,
				UUID = uuid,
				Type = depositType,
				Amount = amount,
				Hours = hours,
				StartTime = DateTime.Now,
				EndTime = DateTime.Now.AddHours(hours),
				InterestRate = interestRate,
				CanTopUp = canTopUp,
				CanEarlyClose = canEarlyClose,
				TopUpAmount = 0L,
				IsClosed = false
			};
			Deposits.TryAdd(deposit.ID, deposit);
		}
		catch (Exception ex)
		{
			Log.Write("CreateDeposit Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void TopUpDeposit(int depositId, long amount)
	{
		try
		{
			if (Deposits.TryGetValue(depositId, out Deposit value))
			{
				value.TopUpAmount += amount;
			}
		}
		catch (Exception ex)
		{
			Log.Write("TopUpDeposit Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	internal static void ProcessDepositCloseLoginRetries(int uuid)
	{
		DurableWorkRegistry.ProcessLoginRetries(uuid);
	}

	private static void AlertDepositCloseCreditTerminal(string opKey, int bankId, int uuid, int depositId, long amount)
	{
		EconomyIntegrityDiagnostics.AlertOperational("bank_deposit_close_credit", $"op={opKey} bank={bankId} uuid={uuid} deposit={depositId} amount={amount}");
		if (Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			await EconomyGrants.CreditBankAsync(opKey, "bank", "deposit_close", bankId, amount, "deposit_close_terminal").ConfigureAwait(continueOnCapturedContext: false);
		}, opKey + ":terminal-ledger", -1, default, 0, TaskQueueWorkPolicy.MustRun, "AlertDepositCloseCreditTerminal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 1184) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AlertDepositCloseCreditTerminal admit rejected op=" + opKey, nLog.Type.Warn);
		}
	}

	public static long CloseDeposit(int depositId)
	{
		try
		{
			if (Deposits.TryGetValue(depositId, out Deposit value))
			{
				value.IsClosed = true;
				long num = value.Amount + value.TopUpAmount;
				if (DateTime.Now >= value.EndTime)
				{
					num += (long)((double)num * value.InterestRate * (double)value.Hours / 100.0);
				}
				return num;
			}
			return 0L;
		}
		catch (Exception ex)
		{
			Log.Write("CloseDeposit Exception: " + ex.ToString(), nLog.Type.Error);
			return 0L;
		}
	}

	public static bool CanTransfer(int uuid, long amount, CardType? cardType)
	{
		return true;
	}

	public static void UpdateTransferLimit(int uuid, long amount, CardType? cardType)
	{
		RunWithDailyLimitLock(uuid, () =>
		{
			UpdateUsedAmountInternal(uuid, amount, "Transfer", cardType);
		});
	}

	public static long GetUsedAmount(int uuid, string operationType, CardType? cardType)
	{
		using (PlayerSyncLocks.AcquireDailyLimitLock(uuid))
		{
			return GetUsedAmountInternal(uuid, operationType, cardType);
		}
	}

	internal static long GetUsedAmountInternal(int uuid, string operationType, CardType? cardType)
	{
		try
		{
			if (!cardType.HasValue || !CardTypes.ContainsKey(cardType.Value))
			{
				return 0L;
			}
			DateTime now = DateTime.Now;
			switch (operationType)
			{
			case "AtmIn":
			{
				if (!DailyAtmIn.ContainsKey(uuid))
				{
					return 0L;
				}
				DailyAtmInData dailyAtmInData = DailyAtmIn[uuid];
				if (dailyAtmInData.Date != now.Date)
				{
					return 0L;
				}
				return dailyAtmInData.UsedAmount;
			}
			case "AtmOut":
			{
				if (!DailyAtmOut.ContainsKey(uuid))
				{
					return 0L;
				}
				DailyAtmOutData dailyAtmOutData = DailyAtmOut[uuid];
				if (dailyAtmOutData.Date != now.Date)
				{
					return 0L;
				}
				return dailyAtmOutData.UsedAmount;
			}
			case "Transfer":
			{
				if (!DailyTransfers.ContainsKey(uuid))
				{
					return 0L;
				}
				DailyTransferData dailyTransferData = DailyTransfers[uuid];
				if (dailyTransferData.Date != now.Date)
				{
					return 0L;
				}
				return dailyTransferData.UsedAmount;
			}
			default:
				return 0L;
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetUsedAmount Exception: " + ex.ToString(), nLog.Type.Error);
			return 0L;
		}
	}

	public static void UpdateUsedAmount(int uuid, long amount, string operationType, CardType? cardType)
	{
		using (PlayerSyncLocks.AcquireDailyLimitLock(uuid))
		{
			UpdateUsedAmountInternal(uuid, amount, operationType, cardType);
		}
	}

	public static void RunWithDailyLimitLock(int uuid, Action action)
	{
		using (PlayerSyncLocks.AcquireDailyLimitLock(uuid))
		{
			action();
		}
	}

	internal static void UpdateUsedAmountInternal(int uuid, long amount, string operationType, CardType? cardType)
	{
		try
		{
			if (!cardType.HasValue || !CardTypes.ContainsKey(cardType.Value))
			{
				return;
			}
			DateTime now = DateTime.Now;
			switch (operationType)
			{
			case "AtmIn":
			{
				if (!DailyAtmIn.ContainsKey(uuid))
				{
					DailyAtmIn[uuid] = new DailyAtmInData
					{
						Date = now.Date,
						UsedAmount = 0L
					};
				}
				DailyAtmInData dailyAtmInData = DailyAtmIn[uuid];
				if (dailyAtmInData.Date != now.Date)
				{
					dailyAtmInData.Date = now.Date;
					dailyAtmInData.UsedAmount = 0L;
				}
				dailyAtmInData.UsedAmount += amount;
				break;
			}
			case "AtmOut":
			{
				if (!DailyAtmOut.ContainsKey(uuid))
				{
					DailyAtmOut[uuid] = new DailyAtmOutData
					{
						Date = now.Date,
						UsedAmount = 0L
					};
				}
				DailyAtmOutData dailyAtmOutData = DailyAtmOut[uuid];
				if (dailyAtmOutData.Date != now.Date)
				{
					dailyAtmOutData.Date = now.Date;
					dailyAtmOutData.UsedAmount = 0L;
				}
				dailyAtmOutData.UsedAmount += amount;
				break;
			}
			case "Transfer":
			{
				if (!DailyTransfers.ContainsKey(uuid))
				{
					DailyTransfers[uuid] = new DailyTransferData
					{
						Date = now.Date,
						UsedAmount = 0L
					};
				}
				DailyTransferData dailyTransferData = DailyTransfers[uuid];
				if (dailyTransferData.Date != now.Date)
				{
					dailyTransferData.Date = now.Date;
					dailyTransferData.UsedAmount = 0L;
				}
				dailyTransferData.UsedAmount += amount;
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateUsedAmount Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void ProcessDailyCardPayment(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				return;
			}
			CardType key = PlayerCardTypes[characterData.UUID];
			if (!CardTypes.ContainsKey(key))
			{
				return;
			}
			CardData cardData = CardTypes[key];
			DateTime now = ServerTime.NowMsk;
			if (!PlayerCardLastPayment.ContainsKey(characterData.UUID))
			{
				PlayerCardLastPayment[characterData.UUID] = now.Date;
				return;
			}
			DateTime dateTime = PlayerCardLastPayment[characterData.UUID];
			if (now.Date <= dateTime.Date)
			{
				return;
			}
			int daysPassed = (now.Date - dateTime.Date).Days;
			if (daysPassed < 1)
			{
				return;
			}
			if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
			{
				PlayerCardTypes.TryRemove(characterData.UUID, out var _);
				PlayerCardLastPayment.TryRemove(characterData.UUID, out var _);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Тариф карты отключен: недостаточно средств для оплаты", 3000);
				return;
			}
			long totalPayment = cardData.DailyPayment * daysPassed;
			int dailyBankId = characterData.Bank;
			int dailyUuid = characterData.UUID;
			int dailyPlayerId = player.Value;
			int dailyGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			DurableWorkRegistry.Enqueue($"bank:card-daily:{dailyUuid}:{now:yyyyMMdd}", async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryDebitAsync(dailyBankId, totalPayment, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(dailyPlayerId, dailyGeneration, out ExtPlayer player2) && player2.GetUUID() == dailyUuid)
					{
						if (!ok)
						{
							PlayerCardTypes.TryRemove(dailyUuid, out var _);
							PlayerCardLastPayment.TryRemove(dailyUuid, out var _);
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Тариф карты отключен: недостаточно средств для оплаты", 3000);
						}
						else
						{
							PlayerCardLastPayment[dailyUuid] = now.Date;
							if (daysPassed > 1)
							{
								Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, $"Списано за тариф карты: {Wallet.Format(totalPayment)}$ за {daysPassed} дней", 3000);
							}
							else
							{
								Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Списано за тариф карты: " + Wallet.Format(cardData.DailyPayment) + "$", 3000);
							}
						}
					}
				}, "ProcessDailyCardPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BankSystem.cs", 1443).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			});
		}
		catch (Exception ex)
		{
			Log.Write("ProcessDailyCardPayment Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void PushAtmLimitsData(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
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
			if (PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType = PlayerCardTypes[characterData.UUID];
				num = (int)cardType.Value;
				if (CardTypes.ContainsKey(cardType.Value))
				{
					CardData cardData = CardTypes[cardType.Value];
					num2 = cardData.AtmInLimit;
					num3 = cardData.AtmOutLimit;
					num4 = cardData.TransferDailyLimit;
				}
			}
			if (cardType.HasValue)
			{
				num5 = GetUsedAmount(characterData.UUID, "AtmIn", cardType);
				num6 = GetUsedAmount(characterData.UUID, "AtmOut", cardType);
				num7 = GetUsedAmount(characterData.UUID, "Transfer", cardType);
			}
			ClientEvents.client_atm_set_data(player, EventJson.Of(new ClientatmSetDataA0Payload
			{
				cardType = num,
				atmInLimit = num2,
				atmOutLimit = num3,
				transferDailyLimit = num4,
				usedAtmInAmount = num5,
				usedAtmOutAmount = num6,
				usedTransferAmount = num7
			}));
		}
		catch (Exception ex)
		{
			Log.Write("PushAtmLimitsData Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	[CustomEvent("bankSystem.refresh")]
	public static void RefreshBankData(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			long num = 0L;
			if (characterData.Bank > 0 && Bank.AccountExists(characterData.Bank))
			{
				num = Bank.GetBalance(characterData.Bank);
			}
			characterData.BankMoney = num;
			ClientEvents.client_charStore_BankMoney(player, num);
			var list = CardTypes.Select((KeyValuePair<CardType, CardData> c) => new
			{
				type = (int)c.Key,
				name = c.Key.ToString(),
				monthlyFee = c.Value.MonthlyFee,
				transferLimit = c.Value.TransferLimit,
				commissionPercent = c.Value.CommissionPercent,
				commissionMax = c.Value.CommissionMax,
				cashbackPercent = c.Value.CashbackPercent,
				cashbackPerOperationLimit = c.Value.CashbackPerOperationLimit,
				cashbackMonthlyLimit = c.Value.CashbackMonthlyLimit,
				connectionPrice = c.Value.ConnectionPrice,
				dailyPayment = c.Value.DailyPayment,
				atmInLimit = c.Value.AtmInLimit,
				atmOutLimit = c.Value.AtmOutLimit,
				transferDailyLimit = c.Value.TransferDailyLimit
			}).ToList();
			list.Insert(0, new
			{
				type = 0,
				name = "Стандартная",
				monthlyFee = 0L,
				transferLimit = 0L,
				commissionPercent = 0.0,
				commissionMax = 0L,
				cashbackPercent = 0.0,
				cashbackPerOperationLimit = 0L,
				cashbackMonthlyLimit = 0L,
				connectionPrice = 0L,
				dailyPayment = 0L,
				atmInLimit = 0L,
				atmOutLimit = 0L,
				transferDailyLimit = 0L
			});
			var depositTypes = DepositTypes.Select((KeyValuePair<DepositType, DepositData> d) => new
			{
				type = (int)d.Key,
				name = d.Key.ToString(),
				minAmount = d.Value.MinAmount,
				maxAmount = d.Value.MaxAmount,
				minHours = d.Value.MinHours,
				maxHours = d.Value.MaxHours,
				interestRate = d.Value.InterestRate,
				canTopUp = d.Value.CanTopUp,
				canEarlyClose = d.Value.CanEarlyClose
			}).ToList();
			var deposits = (from d in Deposits.Values
				where d.UUID == characterData.UUID && !d.IsClosed
				select new
				{
					id = d.ID,
					type = (int)d.Type,
					typeName = d.Type.ToString(),
					amount = d.Amount,
					hours = d.Hours,
					startTime = d.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
					endTime = d.EndTime.ToString("yyyy-MM-dd HH:mm:ss"),
					interestRate = d.InterestRate,
					canTopUp = d.CanTopUp,
					canEarlyClose = d.CanEarlyClose,
					topUpAmount = d.TopUpAmount
				}).ToList();
			int num2 = 0;
			long num3 = 0L;
			long num4 = 0L;
			long num5 = 0L;
			long num6 = 0L;
			long num7 = 0L;
			long num8 = 0L;
			CardType? cardType = null;
			if (PlayerCardTypes.ContainsKey(characterData.UUID))
			{
				cardType = PlayerCardTypes[characterData.UUID];
				num2 = (int)cardType.Value;
				if (CardTypes.ContainsKey(cardType.Value))
				{
					CardData cardData = CardTypes[cardType.Value];
					num3 = cardData.AtmInLimit;
					num4 = cardData.AtmOutLimit;
					num5 = cardData.TransferDailyLimit;
				}
			}
			if (cardType.HasValue)
			{
				num6 = GetUsedAmount(characterData.UUID, "AtmIn", cardType);
				num7 = GetUsedAmount(characterData.UUID, "AtmOut", cardType);
				num8 = GetUsedAmount(characterData.UUID, "Transfer", cardType);
			}
			ClientEvents.client_bankSystem_set_data(player, EventJson.Of(new ClientbankSystemSetDataA0Payload
			{
				balance = num,
				bankId = characterData.Bank,
				accountNumber = ((characterData.Bank > 0) ? characterData.Bank.ToString() : ""),
				cardTypes = list,
				depositTypes = depositTypes,
				deposits = deposits,
				cardType = num2,
				atmInLimit = num3,
				atmOutLimit = num4,
				transferDailyLimit = num5,
				usedAtmInAmount = num6,
				usedAtmOutAmount = num7,
				usedTransferAmount = num8
			}));
		}
		catch (Exception ex)
		{
			Log.Write("RefreshBankData Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}
}
