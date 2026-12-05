using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Fishing.Data;
using NeptuneEvo.Jobs.Fishing.Store.Classes;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing.Store;

public class StorePlace
{
	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("StorePlace");

	public string? Name { get; set; }

	public string? PedName { get; set; }

	public Vector3 Position { get; set; }

	public float Heading { get; set; }

	public float BlipSize { get; set; }

	public uint BlipSprite { get; set; }

	public byte BlipColor { get; set; }

	public string? PedHash { get; set; }

	public ColShapeEnums ColShape { get; set; }

	public Dictionary<string, List<StoreItem>> Items { get; set; } = new Dictionary<string, List<StoreItem>>();

	public StorePlace(string name, string pedname, Vector3 position, float heading, float blipSize, uint blipSprite, byte blipColor, string pedHash, ColShapeEnums colshape, Dictionary<string, List<StoreItem>> items)
	{
		Name = name;
		PedName = pedname;
		Position = position;
		Heading = heading;
		BlipSprite = blipSprite;
		BlipSize = blipSize;
		BlipColor = blipColor;
		PedHash = pedHash;
		ColShape = colshape;
		Items = items;
	}

	public void GTAElements()
	{
		NeptuneEvo.PedSystem.Repository.CreateQuest(PedHash ?? string.Empty, Position, Heading, 0u, null, title: PedName, colShapeEnums: ColShape);
		NAPI.Blip.CreateBlip(BlipSprite, Position, BlipSize, BlipColor, Name ?? string.Empty, byte.MaxValue, 0f, shortRange: true, 0, 0u);
	}

	public void UpdatePrices()
	{
		foreach (KeyValuePair<string, List<StoreItem>> item in Items)
		{
			item.Value.ForEach((StoreItem storeItem) =>
			{
				if (storeItem.IsUpdated || storeItem.Price == 0)
				{
					if (storeItem.MinPrice >= storeItem.MaxPrice)
					{
						storeItem.Price = storeItem.MinPrice;
					}
					else
					{
						storeItem.Price = ThreadSafeRandom.Next(storeItem.MinPrice, storeItem.MaxPrice);
					}
				}
			});
		}
	}

	public static void FishingShopBuy(ExtPlayer player, int index, int count = 1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				FishingShopBuy(live, index, count);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FishingShopBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 100) != TaskQueueAdmitResult.Accepted)
			{
				BusinessManager.UnlockSmBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (player.GetCharacterData() == null || !EconomyInputValidation.IsPositiveAmount(count, 100))
			{
				return;
			}
			ExtColShapeData colShape = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FishBuyMarket || x.ColShapeId == ColShapeEnums.FishSellMarket);
			if (colShape == null)
			{
				return;
			}
			StorePlace storePlace = null;
			if (colShape.Index >= Config.STORES.Count)
			{
				storePlace = Config.STORES.FirstOrDefault((StorePlace s) => s.ColShape == colShape.ColShapeId);
				if (storePlace == null)
				{
					return;
				}
			}
			else
			{
				storePlace = Config.STORES.ElementAt(colShape.Index);
				if (storePlace == null)
				{
					return;
				}
			}
			storePlace.FishingShopBuy_Next(player, index, count);
		}
		catch (Exception ex)
		{
			Console.WriteLine("FishingShopBuy: " + ex.ToString());
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	public async Task FishingShopBuy_Next(ExtPlayer player, int index, int count = 1)
	{
		_ = 1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int num = 0;
			ItemId item_ItemId = ItemId.Debug;
			string item_Name = "";
			int num2 = 0;
			foreach (KeyValuePair<string, List<StoreItem>> item in Items)
			{
				foreach (StoreItem item2 in item.Value)
				{
					if (num2 == index)
					{
						num = item2.Price;
						item_ItemId = item2.ItemId;
						item_Name = NeptuneEvo.Chars.Repository.ItemsInfo[item2.ItemId].Name ?? string.Empty;
						break;
					}
					num2++;
				}
				if (num > 0)
				{
					break;
				}
			}
			if (num == 0 || item_ItemId == ItemId.Debug || string.IsNullOrEmpty(item_Name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка выбора товара", 3000);
				return;
			}
			int totalPrice = num * count;
			if (characterData.Money < totalPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
			}
			else
			{
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, item_ItemId, count) != 0)
				{
					return;
				}
				string fishBuyOp = EconomyOperationKeys.ForAttempt("fishstore", "buy", characterData.UUID, $"{(int)item_ItemId}:{count}:{totalPrice}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, fishBuyOp, "fishstore", "buy", totalPrice, "fishBuy(" + item_Name + ")")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
					return;
				}
				(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", item_ItemId, count).ConfigureAwait(continueOnCapturedContext: false);
				if (tuple.Item1 < 0 || tuple.Item2 > 0)
				{
					EconomyMoneyDebit.EnqueueRefund(fishBuyOp, "fishstore", characterData.UUID, totalPrice, "fishBuyRefund");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (count > 1) ? $"Вы купили {item_Name} x{count} за {totalPrice}$" : $"Вы купили {item_Name} за {totalPrice}$", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("FishingShopBuy_Next: " + ex.ToString());
		}
	}

	public async Task Action(ExtPlayer player, string category, int index, int value)
	{
		_ = 2;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || index < 0 || value <= 0 || !Items.TryGetValue(category, out List<StoreItem> value2) || index >= value2.Count)
			{
				return;
			}
			StoreItem item = value2[index];
			if (item == null)
			{
				return;
			}
			int totalPrice;
			if (item.IsSell)
			{
				string locationName = $"char_{characterData.UUID}";
				int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, "inventory", item.ItemId);
				if (countToLacationItem < value)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет столько предметов!", 3000);
					return;
				}
				int num = countToLacationItem;
				for (int i = 0; i < value; i++)
				{
					NeptuneEvo.Chars.Repository.Remove(player, locationName, "inventory", item.ItemId);
				}
				if (num - NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, "inventory", item.ItemId) != value)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка продажи", 3000);
					return;
				}
				totalPrice = item.Price * value;
				if (!item.IsDonate)
				{
					EconomyGrants.EnqueueCharacterCredit(EconomyOperationKeys.ForAttempt("fishstore", "sell", characterData.UUID, $"{(int)item.ItemId}:{value}:{totalPrice}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()), "fishstore", "sell", characterData.UUID, totalPrice, "fishSell(" + item.Name + ")");
				}
				else if (!(await UpdateData.TraceCoinsTryApplyAsync(player, totalPrice, "Продажа предмета").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					Console.WriteLine($"FishingShopSell TC credit failed uuid={characterData.UUID} amount={totalPrice}");
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы продали {item.Name} x{value} за {totalPrice}$", 3000);
				return;
			}
			totalPrice = item.Price * value;
			if (characterData.Money < totalPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
				return;
			}
			string fishBuy2Op = EconomyOperationKeys.ForAttempt("fishstore", "buy", characterData.UUID, $"{(int)item.ItemId}:{value}:{totalPrice}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, fishBuy2Op, "fishstore", "buy", totalPrice, "fishBuy(" + item.Name + ")")))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
				return;
			}
			(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", item.ItemId, value).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item1 < 0 || tuple.Item2 > 0)
			{
				EconomyMoneyDebit.EnqueueRefund(fishBuy2Op, "fishstore", characterData.UUID, totalPrice, "fishBuyRefund");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили {item.Name} x{value} за {totalPrice}$", 3000);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Action: " + ex.ToString());
		}
	}

	public static void OnAction(ExtPlayer player, string category, int index, int value)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			ExtColShapeData colShape = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FishBuyMarket || x.ColShapeId == ColShapeEnums.FishSellMarket);
			if (colShape == null)
			{
				return;
			}
			StorePlace storePlace = null;
			if (colShape.Index >= Config.STORES.Count)
			{
				storePlace = Config.STORES.FirstOrDefault((StorePlace s) => s.ColShape == colShape.ColShapeId);
				if (storePlace == null)
				{
					return;
				}
			}
			else
			{
				storePlace = Config.STORES.ElementAt(colShape.Index);
				if (storePlace == null)
				{
					return;
				}
			}
			storePlace.Action(player, category, index, value);
		}
		catch (Exception ex)
		{
			Console.WriteLine("OnAction: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FishBuyMarket, false, false)]
	public static void FishBuyMarket(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					player.SelectQuest(new PlayerQuestModel("npc_FishBuyMarket", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_FishBuyMarket", 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("FishBuyMarket Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FishSellMarket, false, false)]
	public static void FishSellMarket(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					player.SelectQuest(new PlayerQuestModel("npc_FishSellMarket", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_FishSellMarket", 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("FishSellMarket Exception: " + ex.ToString());
		}
	}

	public static void Perform(ExtPlayer player, byte index)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			ExtColShapeData colShape = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FishBuyMarket || x.ColShapeId == ColShapeEnums.FishSellMarket);
			if (colShape == null)
			{
				return;
			}
			StorePlace storePlace = null;
			if (colShape.Index >= Config.STORES.Count)
			{
				storePlace = Config.STORES.FirstOrDefault((StorePlace s) => s.ColShape == colShape.ColShapeId);
				if (storePlace == null)
				{
					return;
				}
			}
			else
			{
				storePlace = Config.STORES.ElementAt(colShape.Index);
				if (storePlace == null)
				{
					return;
				}
			}
			storePlace.Perform_Next(player, index);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Perform Exception: " + ex.ToString());
		}
	}

	public void Perform_Next(ExtPlayer player, byte index)
	{
		try
		{
			switch (index)
			{
			case 1:
			{
				List<ClientsmOpenShopA0Item> list = new List<ClientsmOpenShopA0Item>();
				int num2 = 0;
				foreach (KeyValuePair<string, List<StoreItem>> item in Items)
				{
					foreach (StoreItem item2 in item.Value)
					{
						if (!item2.IsSell)
						{
							list.Add(new ClientsmOpenShopA0Item
							{
								Id = num2,
								Name = NeptuneEvo.Chars.Repository.ItemsInfo[item2.ItemId].Name,
								Icon = NeptuneEvo.Chars.Repository.ItemsInfo[item2.ItemId].Icon,
								Price = $"{item2.Price}$",
								ItemId = (int)item2.ItemId,
								MaterialsCost = -1,
								MaterialsCostText = null
							});
						}
						num2++;
					}
				}
				ClientEvents.client_sm_openFishingShop(player, EventJson.Of(list));
				break;
			}
			case 2:
			{
				Dictionary<int, object> dictionary = new Dictionary<int, object>();
				int num = 0;
				foreach (KeyValuePair<string, List<StoreItem>> item3 in Items)
				{
					foreach (StoreItem item4 in item3.Value)
					{
						if (item4.IsSell)
						{
							dictionary.Add(num, new
							{
								Price = item4.Price,
								ItemId = (int)item4.ItemId,
								Remain = FishSellQuota.GetRemain(item4.ItemId)
							});
						}
						num++;
					}
				}
				ClientEvents.resourceSell_openMenu(player, 2, EventJson.Of(dictionary));
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Perform_Next Exception: " + ex.ToString());
		}
	}

	public static void RemoteEvent_PlayerSellFish(ExtPlayer player, int stock_item_index, int amount)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("PlayerSellFish"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					RemoteEvent_PlayerSellFish(player, stock_item_index, amount);
				}, "RemoteEvent_PlayerSellFish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 518);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !EconomyInputValidation.IsPositiveAmount(amount, 100000) || stock_item_index < 0)
			{
				return;
			}
			ExtColShapeData colShape = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FishBuyMarket || x.ColShapeId == ColShapeEnums.FishSellMarket);
			if (colShape == null)
			{
				return;
			}
			StorePlace storePlace = null;
			if (colShape.Index >= Config.STORES.Count)
			{
				storePlace = Config.STORES.FirstOrDefault((StorePlace s) => s.ColShape == colShape.ColShapeId);
				if (storePlace == null)
				{
					return;
				}
			}
			else
			{
				storePlace = Config.STORES.ElementAt(colShape.Index);
				if (storePlace == null)
				{
					return;
				}
			}
			StoreItem storeItem = null;
			int num = 0;
			foreach (KeyValuePair<string, List<StoreItem>> item in storePlace.Items)
			{
				foreach (StoreItem item2 in item.Value)
				{
					if (item2.IsSell && num == stock_item_index)
					{
						storeItem = item2;
						break;
					}
					if (item2.IsSell)
					{
						num++;
					}
				}
				if (storeItem != null)
				{
					break;
				}
			}
			if (storeItem == null)
			{
				return;
			}
			ItemId item_type = storeItem.ItemId;
			int price = storeItem.Price;
			if (price <= 0)
			{
				return;
			}
			long totalmoney = (long)price * (long)amount;
			if (EconomyInputValidation.IsPositiveAmount(totalmoney, 100000000000L))
			{
				int uuid = characterData.UUID;
				string dataId = $"char_{uuid}";
				DateTime window = FishSellQuota.GetWindowStart();
				string operationId = "fish-sale:" + Guid.NewGuid().ToString("N");
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					try
					{
						await InventoryWriteChannel.RunAsync(new string[2]
						{
							InventoryWriteChannel.BagKey(dataId),
							EconomyWriteCoordinator.Character(uuid)
						}, async (CancellationToken token) =>
						{
							if (!(await Trigger.RunOnMainThreadAsync(() => live.GetSessionData() == sessionData && live.GetCharacterData() == characterData, "RemoteEvent_PlayerSellFish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 593).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new OperationCanceledException("Fishing character changed");
							}
							FishSaleResult result;
							await using (MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString()))
							{
								await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
								await SqlTransactionTables.RequireInnoDbAsync(connection, token, "economy_ledger", "characters").ConfigureAwait(continueOnCapturedContext: false);
								FishSaleResult sale = await FishSaleStore.SellAsync(connection, operationId, uuid, (short)item_type, amount, price, window, 1500, async (MySqlConnection c, MySqlTransaction tx, CancellationToken rewardToken) =>
								{
									await using MySqlCommand target = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@u FOR UPDATE", c, tx);
									target.Parameters.AddWithValue("@u", uuid);
									if (await target.ExecuteScalarAsync(rewardToken).ConfigureAwait(continueOnCapturedContext: false) == null)
									{
										throw new InvalidOperationException("Fishing reward target missing");
									}
									if (!(await EconomyLedger.EnqueueInTransaction(c, tx, operationId, "character", uuid, totalmoney, "fishing_pay", requireFunds: false, null, null, "cash", rewardToken).ConfigureAwait(continueOnCapturedContext: false)))
									{
										throw new InvalidOperationException("Fish reward was not accepted");
									}
								}, token).ConfigureAwait(continueOnCapturedContext: false);
								await ItemRamHydrator.HydrateCommittedAsync(dataId, "inventory", sale.Snaps).ConfigureAwait(continueOnCapturedContext: false);
								FishSellQuota.ObserveCommitted(item_type, window, sale.Sold);
								result = sale;
							}
							return result;
						}, ct, operationId).ConfigureAwait(continueOnCapturedContext: false);
						bool paid = false;
						string paymentStatus = "unknown";
						try
						{
							await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
							paymentStatus = await EconomyLedger.ReadStatusByCreditKeyAsync(operationId, ct).ConfigureAwait(continueOnCapturedContext: false);
							paid = paymentStatus == "applied";
						}
						catch (Exception ex2)
						{
							Console.WriteLine("Fish sale " + operationId + " committed; reward remains durable: " + ex2.GetType().Name);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (live.GetSessionData() == sessionData && live.GetCharacterData() == characterData)
							{
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(live);
								Zdobich.AddWorkQuestEarnings(live, totalmoney);
								GameLog.Money("server", $"player({uuid})", totalmoney, $"sellFish({stock_item_index},{amount})");
								if (totalmoney >= 2000000)
								{
									NeptuneEvo.BattlePass.Repository.UpdateReward(live, 155);
								}
								ExtPlayer player2 = live;
								int type = (paid ? 2 : 3);
								string msg = (paid ? LangFunc.GetText(LangType.Ru, DataName.SellResources, Wallet.Format(totalmoney)) : ((paymentStatus == "pending") ? "Продажа сохранена. Выплата ожидает обработки" : "Продажа сохранена. Выплата пока не подтверждена — сообщите администрации"));
								Notify.Send(player2, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
							}
						}, "RemoteEvent_PlayerSellFish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 626).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex3)
					{
						Exception error = ex3;
						Console.WriteLine($"Fish sale {operationId}: {error}");
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (live.GetSessionData() == sessionData && live.GetCharacterData() == characterData)
							{
								ExtPlayer player2 = live;
								string msg = ((error.Message == "fish_quota_exhausted") ? "Лимит скупщика исчерпан" : ((error.Message == "fish_not_enough") ? "Недостаточно рыбы" : "Не удалось подтвердить продажу. Обновите инвентарь"));
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
							}
						}, "RemoteEvent_PlayerSellFish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 642).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_PlayerSellFish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Fishing\\Store\\StorePlace.cs", 584) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("PlayerSellFish Exception: " + ex.ToString());
		}
	}
}
