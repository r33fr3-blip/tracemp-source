using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class Donate : Script
{
	private class DonateClothesData
	{
		public int PriceRB { get; set; }

		public ItemId ItemId { get; set; }

		public string Data { get; set; } = "";

		public DonateClothesData(int PriceRB, ItemId ItemId, string Data)
		{
			this.PriceRB = PriceRB;
			this.ItemId = ItemId;
			this.Data = Data;
		}
	}

	private static readonly nLog Log = new nLog("Chars.Donate");

	private static readonly AsyncKeyedGate DonateGates = new AsyncKeyedGate();

	public static DonatePremiumData[] DonatesPremiumData = new DonatePremiumData[4]
	{
		new DonatePremiumData
		{
			Price = 299
		},
		new DonatePremiumData
		{
			Price = 499
		},
		new DonatePremiumData
		{
			Price = 699
		},
		new DonatePremiumData
		{
			Price = 999
		}
	};

	private static IReadOnlyDictionary<int, DonateClothesData> DonateClothesList = new Dictionary<int, DonateClothesData>
	{
		{
			0,
			new DonateClothesData(30000, ItemId.Mask, "127_0_True")
		},
		{
			1,
			new DonateClothesData(1000, ItemId.Mask, "182_0_True")
		},
		{
			2,
			new DonateClothesData(2000, ItemId.Mask, "183_0_True")
		},
		{
			3,
			new DonateClothesData(35000, ItemId.Mask, "190_0_True")
		},
		{
			4,
			new DonateClothesData(10000, ItemId.Glasses, "30_0_True")
		},
		{
			5,
			new DonateClothesData(30000, ItemId.Hat, "91_0_True")
		},
		{
			6,
			new DonateClothesData(1500, ItemId.Hat, "149_0_True")
		},
		{
			7,
			new DonateClothesData(4200, ItemId.Hat, "153_0_True")
		},
		{
			8,
			new DonateClothesData(25000, ItemId.Leg, "77_0_True")
		},
		{
			9,
			new DonateClothesData(20000, ItemId.Leg, "85_0_True")
		},
		{
			10,
			new DonateClothesData(20000, ItemId.Leg, "106_4_True")
		},
		{
			11,
			new DonateClothesData(5000, ItemId.Leg, "132_0_True")
		},
		{
			12,
			new DonateClothesData(30000, ItemId.Leg, "138_0_True")
		},
		{
			13,
			new DonateClothesData(25000, ItemId.Feet, "55_0_True")
		},
		{
			14,
			new DonateClothesData(3000, ItemId.Feet, "67_4_True")
		},
		{
			15,
			new DonateClothesData(15000, ItemId.Top, "178_0_True")
		},
		{
			16,
			new DonateClothesData(10000, ItemId.Top, "201_0_True")
		},
		{
			17,
			new DonateClothesData(10000, ItemId.Top, "274_4_True")
		},
		{
			18,
			new DonateClothesData(30000, ItemId.Top, "362_0_True")
		},
		{
			19,
			new DonateClothesData(5000, ItemId.Top, "381_2_True")
		},
		{
			20,
			new DonateClothesData(1000, ItemId.Mask, "182_0_False")
		},
		{
			21,
			new DonateClothesData(2000, ItemId.Mask, "183_0_False")
		},
		{
			22,
			new DonateClothesData(35000, ItemId.Mask, "190_0_False")
		},
		{
			23,
			new DonateClothesData(10000, ItemId.Glasses, "32_0_False")
		},
		{
			24,
			new DonateClothesData(30000, ItemId.Hat, "90_0_False")
		},
		{
			25,
			new DonateClothesData(1500, ItemId.Hat, "148_0_False")
		},
		{
			26,
			new DonateClothesData(25000, ItemId.Leg, "79_0_False")
		},
		{
			27,
			new DonateClothesData(20000, ItemId.Leg, "88_0_False")
		},
		{
			28,
			new DonateClothesData(20000, ItemId.Leg, "113_5_False")
		},
		{
			29,
			new DonateClothesData(10000, ItemId.Feet, "58_0_False")
		},
		{
			30,
			new DonateClothesData(3000, ItemId.Feet, "70_0_False")
		},
		{
			31,
			new DonateClothesData(15000, ItemId.Top, "180_0_False")
		},
		{
			32,
			new DonateClothesData(10000, ItemId.Top, "203_0_False")
		},
		{
			33,
			new DonateClothesData(10000, ItemId.Top, "287_5_False")
		},
		{
			34,
			new DonateClothesData(2000, ItemId.Top, "372_0_False")
		},
		{
			35,
			new DonateClothesData(4000, ItemId.Top, "400_22_False")
		}
	};

	private List<List<object>> VehicleNumberData = new List<List<object>>
	{
		new List<object> { 500000, "$", "Обычный" },
		new List<object> { 5000, "TC", "Редкий" },
		new List<object> { 7000, "TC", "Уникальный" },
		new List<object> { 10000, "TC", "Уникальный" },
		new List<object> { 15000, "TC", "Люкс" },
		new List<object> { 35000, "TC", "Люкс" }
	};

	private List<List<object>> SimData = new List<List<object>>
	{
		new List<object> { 55000, "TC", "Люкс" },
		new List<object> { 45000, "TC", "Люкс" },
		new List<object> { 35000, "TC", "Люкс" },
		new List<object> { 25000, "TC", "Редкий" },
		new List<object> { 20000, "TC", "Редкий" },
		new List<object> { 15000, "TC", "Уникальный" },
		new List<object> { 10000, "TC", "Уникальный" },
		new List<object> { 7500, "TC", "Уникальный" },
		new List<object> { 5000, "TC", "Обычный" }
	};

	private static KeyedOperationLease GetDonatePlayerLock(ExtPlayer player, StorefrontPurchases.Buyer buyer)
	{
		return new KeyedOperationLease(DonateGates, "account:" + (buyer.Account?.AccountId ?? 0), buyer.IsUnchanged);
	}

	public static void ClearPlayerCaches(int playerId)
	{
	}

	public static int GetPrice(int price)
	{
		try
		{
			return price;
		}
		catch (Exception ex)
		{
			Log.Write("GetPrice Exception: " + ex.ToString());
			return price;
		}
	}

	private static async Task TryBuyPremiumTier(ExtPlayer player, AccountData accountData, int shopId, PremiumTier tier, DataName boughtMsg, DataName successMsg, StorefrontPurchases.Buyer buyer)
	{
		if (shopId < 0 || shopId >= DonatesPremiumData.Length)
		{
			return;
		}
		CharacterData character = buyer.Character;
		if (character == null)
		{
			return;
		}
		switch (NeptuneEvo.Premium.Repository.ComputePromoGrant(character.PremiumTier, character.PremiumUntil, tier, 30).Result)
		{
		case NeptuneEvo.Premium.Repository.PromoGrantResult.SkippedLower:
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumAlreadyHigher), 5000);
			return;
		case NeptuneEvo.Premium.Repository.PromoGrantResult.Invalid:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось применить премиум, попробуйте позже", 3000);
			return;
		}
		if (accountData.RubleCoins < DonatesPremiumData[shopId].Price)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StarterPackNotEnoughRubles), 3000);
			return;
		}
		await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
		{
			Price = DonatesPremiumData[shopId].Price,
			PremiumTier = (byte)tier,
			PremiumDays = 30,
			Name = "VIP"
		}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	[CustomEvent("server.donate.buy.premium")]
	public void BuyPremium(ExtPlayer player, int id)
	{
		if (InboundArgs.server_donate_buy_premiumArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			int buyId = id;
			StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
				try
				{
					await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
					if (player.IsCharacterData())
					{
						AccountData account = buyer.Account;
						if (account != null)
						{
							switch (buyId)
							{
							case 1:
								await TryBuyPremiumTier(player, account, 0, PremiumTier.Bronze, DataName.BoughtBronzeVIP, DataName.BuyBronzeVIP, buyer);
								break;
							case 2:
								await TryBuyPremiumTier(player, account, 1, PremiumTier.Silver, DataName.BoughtSilverVIP, DataName.BuySilverVIP, buyer);
								break;
							case 3:
								await TryBuyPremiumTier(player, account, 2, PremiumTier.Gold, DataName.BoughtGoldVIP, DataName.BuyGoldVIP, buyer);
								break;
							case 4:
								await TryBuyPremiumTier(player, account, 3, PremiumTier.Platinum, DataName.BoughtPlatinumVIP, DataName.BuyPlatinumVIP, buyer);
								break;
							}
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("BuyPremium Exception: " + ex.ToString());
				}
				finally
				{
					playerLock.Release();
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyPremium", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 122) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("server.donate.load")]
	public void LoadPack(ExtPlayer player)
	{
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || accountData == null)
		{
			ClientEvents.client_donate_init(player, EventJson.Of(new List<ClientdonateInitA0Item>()), EventJson.Of(new List<DonateCaseRow>()), EventJson.Of(new List<int>()));
			return;
		}
		List<DonateCaseRow> list = Repository.BuildRouletteCasesDataJson(characterData.Gender, includeItems: false);
		if (list == null || list.Count == 0)
		{
			Log.Write("Donate.LoadPack: RouletteCasesData empty for " + player.Name);
		}
		ClientEvents.client_donate_init(player, EventJson.Of(DonatesPremiumData.Select((DonatePremiumData d) => new ClientdonateInitA0Item
		{
			Price = d.Price,
			GiveRb = d.GiveRb,
			GiveMoney = d.GiveMoney
		}).ToList()), EventJson.Of(list), EventJson.Of(characterData.StarterPacksBought ?? new List<int>()));
	}

	[CustomEvent("server.donate.roulette.load")]
	public void LoadRoulette(ExtPlayer player)
	{
		LoadPack(player);
	}

	[CustomEvent("server.donate.buy.char")]
	public void BuyChar(ExtPlayer player, int id, string name)
	{
		if (!InboundArgs.server_donate_buy_charArgs.TryParse(new object[2] { id, name }, out var dto, out var _))
		{
			return;
		}
		id = dto.A0;
		name = dto.A1;
		int buyCharId = id;
		if (buyCharId == 2 || buyCharId == 5 || buyCharId == 6 || buyCharId == 7)
		{
			StorefrontPurchases.BuyPunishmentRemoval(player, (byte)((buyCharId == 2) ? 4u : ((uint)buyCharId)));
			return;
		}
		string buyCharName = name;
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
			try
			{
				await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				AccountData accountData = buyer.Account;
				if (accountData != null)
				{
					CharacterData characterData = buyer.Character;
					if (characterData != null)
					{
						(bool, string, int) tuple = await Trigger.RunOnMainThreadAsync(() => (!buyer.IsUnchanged() || !Main.SafeEntityExists(player)) ? (Ok: false, Name: "", Value: 0) : (Ok: true, Name: player.Name ?? "", Value: player.Value), "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 227).ConfigureAwait(continueOnCapturedContext: false);
						if (tuple.Item1)
						{
							string playerName = tuple.Item2;
							switch (buyCharId)
							{
							case 1:
							{
								SessionData session = buyer.Session;
								if (session != null && player.IsCharacterData())
								{
									if (session.CuffedData.Cuffed)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
									}
									else if (session.DeathData.InDeath)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
									}
									else if (accountData.TraceCoins < 1000)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
									}
									else if (characterData.DemorganTime != 0 || characterData.ArrestTime != 0)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCreatorDemorgan), 5000);
									}
									else if (session.CreatorData.Inside)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже находитесь в редакторе внешности", 3000);
									}
									else if (!(await Trigger.RunOnMainThreadAsync(() =>
									{
										if (!buyer.IsUnchanged() || !Main.SafeEntityExists(player))
										{
											return false;
										}
										if (!Customization.SendToCreator(player))
										{
											return false;
										}
										SessionData sessionData = player.GetSessionData();
										if (sessionData != null)
										{
											sessionData.CreatorData.PaidChange = true;
										}
										return true;
									}, "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 275).ConfigureAwait(continueOnCapturedContext: false)))
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть редактор внешности, попробуйте позже", 3000);
									}
								}
								break;
							}
							case 0:
								if (accountData.TraceCoins < 800)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
								}
								else if (!Main.IsKnownPlayerName(playerName))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сменить имя, перезайдите на сервер", 3000);
								}
								else
								{
									(bool, string, string) tuple2 = await Trigger.RunOnMainThreadAsync(() => (Ok: NeptuneEvo.Character.Change.Repository.TryValidateChangeName(buyCharName, playerName, out string normalizedName, out string errorMessage), Name: normalizedName, Error: errorMessage), ct, "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 305).ConfigureAwait(continueOnCapturedContext: false);
									if (!tuple2.Item1)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, tuple2.Item3 ?? "Неверное имя", 3000);
									}
									else
									{
										buyCharName = tuple2.Item2;
										if (await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
										{
											Price = 800,
											UseTraceCoins = true,
											Name = "Смена имени",
											OldName = playerName,
											NewName = buyCharName
										}, ct).ConfigureAwait(continueOnCapturedContext: false))
										{
										}
									}
								}
								break;
							case 8:
								if (accountData.RubleCoins < 250)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Ruble Coins!", 3000);
								}
								else
								{
									List<bool> list = characterData.Licenses;
									if (list == null)
									{
										list = (characterData.Licenses = new List<bool>());
									}
									while (list.Count < 10)
									{
										list.Add(item: false);
									}
									if (list[9])
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть военный билет", 3000);
									}
									else if (await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
									{
										Price = 250,
										Name = "Военный билет",
										MilitaryLicense = true
									}, ct).ConfigureAwait(continueOnCapturedContext: false))
									{
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно купили военный билет", 3000);
									}
								}
								break;
							case 9:
								if (await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.GetActiveCountAsync(characterData.UUID).ConfigureAwait(continueOnCapturedContext: false) <= 0)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет активной судимости", 3000);
								}
								else if (accountData.RubleCoins < 150)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Ruble Coins!", 3000);
								}
								else if (await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
								{
									Price = 150,
									Name = "Снятие судимости",
									ClearCriminalRecords = true
								}, ct).ConfigureAwait(continueOnCapturedContext: false))
								{
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно сняли судимость", 3000);
								}
								break;
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("BuyChar Exception: " + ex.ToString());
			}
			finally
			{
				playerLock.Release();
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 214) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[CustomEvent("server.donate.change")]
	public void Change(ExtPlayer player, int amount)
	{
		if (!InboundArgs.server_donate_changeArgs.TryParse(new object[1] { amount }, out var dto, out var _))
		{
			return;
		}
		amount = dto.A0;
		try
		{
			if (player.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обмен TraceCoins доступен только в казино.", 4000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Change Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.buySlots")]
	public void BuyChar(ExtPlayer player, int slotId)
	{
		if (!InboundArgs.server_buySlotsArgs.TryParse(new object[1] { slotId }, out var dto, out var _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось купить слот. Попробуйте ещё раз.", 3000);
			return;
		}
		slotId = dto.A0;
		int buySlotId = slotId;
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
			try
			{
				await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				AccountData account = buyer.Account;
				if (account == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден. Войдите ещё раз.", 3000);
				}
				else if (buySlotId < 0 || buySlotId >= account.Chars.Count)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот слот нельзя купить.", 3000);
				}
				else if (account.Chars[buySlotId] != -2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Already3Slot), 3000);
				}
				else if (account.RubleCoins < 1000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Ruble Coins! ", 3000);
				}
				else
				{
					bool bought = await DonateSlotPurchases.BuyAsync(buyer, buySlotId, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (buyer.IsUnchanged())
						{
							Notify.Send(player, (!bought) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, bought ? "Слот оплачен, бонус VIP сохранён." : "Слот не куплен: проверьте баланс и доступность.", 4000);
						}
					}, ct, "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 438).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write("BuyChar Exception: " + ex.ToString());
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось купить слот. Попробуйте ещё раз.", 3000);
			}
			finally
			{
				playerLock.Release();
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyChar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 410) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[CustomEvent("server.donate.buy.clothes")]
	public void BuyClothes(ExtPlayer player, int id)
	{
		if (InboundArgs.server_donate_buy_clothesArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			int clothesId = id;
			StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
				try
				{
					await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
					if (DonateClothesList.ContainsKey(clothesId))
					{
						DonateClothesData donateClothesData = DonateClothesList[clothesId];
						AccountData account = buyer.Account;
						if (account != null)
						{
							if (account.TraceCoins < donateClothesData.PriceRB)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
							}
							else if (buyer.Character != null && Repository.isFreeSlots(player, donateClothesData.ItemId) == 0 && await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
							{
								Price = donateClothesData.PriceRB,
								UseTraceCoins = true,
								Inventory = true,
								Name = "Одежда",
								Items = 
								{
									new StorefrontItem
									{
										Id = (short)donateClothesData.ItemId,
										Data = donateClothesData.Data
									}
								}
							}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (buyer.IsUnchanged())
									{
										NeptuneEvo.BattlePass.Repository.UpdateReward(player, 182);
									}
								}, "BuyClothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 554).ConfigureAwait(continueOnCapturedContext: false);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumClothesBuy), 3000);
							}
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("BuyClothes Exception: " + ex.ToString());
				}
				finally
				{
					playerLock.Release();
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyClothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 518) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static int GetVehicleNumberPrice(string number)
	{
		_ = new object[3] { 30000, "TC", "Люкс" };
		if (new Regex("([A-Za-z]{1,1})([0-9]{1,1})([0-9]{1,1})([0-9]{1,1})([A-Za-z]{1,1})", RegexOptions.IgnoreCase).IsMatch(number))
		{
			int num = 0;
			for (int i = 1; i < 4; i++)
			{
				for (int j = i + 1; j < 4; j++)
				{
					if (number[i] == number[j])
					{
						num++;
					}
				}
			}
			if (number[0] != number[4])
			{
				switch (num)
				{
				case 0:
					return 0;
				case 1:
					if (number[1] != number[3])
					{
						return 1;
					}
					break;
				}
				if (num == 1 && number[1] == number[3])
				{
					return 2;
				}
				if (num == 3)
				{
					return 3;
				}
			}
			else if (number[0] == number[4])
			{
				switch (num)
				{
				case 0:
					return 1;
				case 1:
					if (number[1] != number[3])
					{
						return 2;
					}
					break;
				}
				if (num == 1 && number[1] == number[3])
				{
					return 3;
				}
				if (num == 3)
				{
					return 4;
				}
			}
		}
		return 5;
	}

	private static void UnlockDonateBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_donate_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.donate.buyVehNumber")]
	public async Task BuyVehNumber(ExtPlayer player, string number)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			StorefrontPurchases.Buyer mainBuyer = new StorefrontPurchases.Buyer(player);
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				if (mainBuyer.IsUnchanged())
				{
					await BuyVehNumber(live, number).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyVehNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 641) != TaskQueueAdmitResult.Accepted)
			{
				UnlockDonateBuy(player);
			}
			return;
		}
		if (!InboundArgs.server_donate_buyVehNumberArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			UnlockDonateBuy(player);
			return;
		}
		number = Convert.ToString(dto.A0) ?? "";
		string buyNumber = number;
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
			try
			{
				await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (buyer.Account != null && buyer.Character != null)
				{
					if (!FunctionsAccess.IsWorking("donatebuyVehNumber"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
					}
					else
					{
						buyNumber = buyNumber.ToUpper();
						if (!new Regex("^[A-Z0-9]+$", RegexOptions.IgnoreCase).IsMatch(buyNumber))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IncorrectInputNewNumber), 3000);
						}
						else if (VehicleManager.VehicleNumbers.Contains(buyNumber))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Номер уже существует", 3000);
						}
						else
						{
							List<object> list = VehicleNumberData[GetVehicleNumberPrice(buyNumber)];
							int num = NeptuneEvo.Utils.Repository.SafeConvert(list[0], 0);
							if ((!(list[1].ToString() == "$") || UpdateData.CanIChange(player, num, errortext: true) == byte.MaxValue) && Repository.isFreeSlots(player, ItemId.VehicleNumber) == 0 && await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
							{
								Price = num,
								UseTraceCoins = true,
								PayWithCash = (list[1].ToString() == "$"),
								Inventory = true,
								UniqueItem = true,
								Name = "Номер",
								Items = 
								{
									new StorefrontItem
									{
										Id = 272,
										Data = buyNumber
									}
								}
							}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) && buyer.IsUnchanged())
							{
								ClientEvents.client_donate_close(player);
							}
						}
					}
				}
			}
			finally
			{
				playerLock.Release();
				UnlockDonateBuy(player);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyVehNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 662) != TaskQueueAdmitResult.Accepted)
		{
			UnlockDonateBuy(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[CustomEvent("server.donate.buySim")]
	public void BuyVehNumber(ExtPlayer player, int sim)
	{
		if (!InboundArgs.server_donate_buySimArgs.TryParse(new object[1] { sim }, out var dto, out var _))
		{
			UnlockDonateBuy(player);
			return;
		}
		sim = dto.A0;
		int buySim = sim;
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			KeyedOperationLease playerLock = GetDonatePlayerLock(player, buyer);
			try
			{
				await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (buyer.Account != null && buyer.Character != null)
				{
					if (!FunctionsAccess.IsWorking("donatebuySim"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
					}
					else if (buySim < 1 || buySim > 999999999)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат номера", 3000);
					}
					else if (NeptuneEvo.Players.Phone.Sim.Repository.Contains(buySim))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Номер уже существует", 3000);
					}
					else
					{
						List<object> list = SimData[buySim.ToString().Length - 1];
						int money = NeptuneEvo.Utils.Repository.SafeConvert(list[0], 0);
						if (Repository.isFreeSlots(player, ItemId.SimCard) == 0 && await StorefrontPurchases.BuyAsync(buyer, new StorefrontPurchase
						{
							Price = money,
							UseTraceCoins = true,
							Inventory = true,
							UniqueItem = true,
							Name = "SIM",
							Items = 
							{
								new StorefrontItem
								{
									Id = 271,
									Data = buySim.ToString()
								}
							}
						}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) && buyer.IsUnchanged())
						{
							NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.DonSimBuy, buySim, money), ServerTime.NowMsk);
							ClientEvents.client_donate_close(player);
						}
					}
				}
			}
			finally
			{
				playerLock.Release();
				UnlockDonateBuy(player);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyVehNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Donate.cs", 747) != TaskQueueAdmitResult.Accepted)
		{
			UnlockDonateBuy(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}
}
