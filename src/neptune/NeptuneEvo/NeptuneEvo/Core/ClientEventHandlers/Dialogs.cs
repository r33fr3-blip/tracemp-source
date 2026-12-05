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
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.VehicleMarket;
using NeptuneEvo.Businesses.VehicleMarket.Classes;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Friend;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.ExChangeProps;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.EternalFactions.Arrest;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Functions;
using NeptuneEvo.GUI;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Tent;
using NeptuneEvo.Inventory.Tent.Models;
using NeptuneEvo.Jobs;
using NeptuneEvo.Minigames.Dice;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.CrewSystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Property.Businesses;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Dialogs : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.Dialogs");

	private static int _moneyAttemptSeq;

	[CustomEvent("inputCallback")]
	public void ClientEvent_inputCallback(ExtPlayer player, string callback, string text)
	{
		if (!InboundArgs.inputCallbackArgs.TryParse(new object[2] { callback, text }, out var dto, out var _))
		{
			return;
		}
		callback = dto.A0;
		text = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (Spawn.IHaveDemorgan(player, withsmg: true))
			{
				if (sessionData.SellItemData.Seller != null)
				{
					ExtPlayer seller = sessionData.SellItemData.Seller;
					sessionData.SellItemData = new SellItemData();
					SessionData sessionData2 = seller.GetSessionData();
					if (sessionData2 != null && seller != player)
					{
						sessionData2.SellItemData = new SellItemData();
					}
				}
				if (sessionData.TicketsData.Target != null)
				{
					ExtPlayer target = sessionData.TicketsData.Target;
					sessionData.TicketsData = new TicketsData();
					SessionData sessionData3 = target.GetSessionData();
					if (sessionData3 != null && target != player)
					{
						sessionData3.TicketsData = new TicketsData();
					}
				}
				if (sessionData.DiceData.Target != null)
				{
					ExtPlayer target2 = sessionData.DiceData.Target;
					sessionData.DiceData = new DiceData();
					SessionData sessionData4 = target2.GetSessionData();
					if (sessionData4 != null && target2 != player)
					{
						sessionData4.DiceData = new DiceData();
					}
				}
				PlayerOfferGate.ClearInput(player);
				return;
			}
			if (callback == null)
			{
				callback = "";
			}
			if (text == null)
			{
				text = "";
			}
			if (sessionData.PendingInputCallback != callback)
			{
				PlayerOfferGate.ClearInput(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтверждение отклонено.", 3000);
				return;
			}
			PlayerOfferGate.ClearInput(player);
			int result = 0;
			if (callback == null)
			{
				return;
			}
			switch (callback.Length)
			{
			case 12:
				switch (callback[0])
				{
				case 'E':
				{
					if (!(callback == "ETERNAL_DICE"))
					{
						break;
					}
					if (!long.TryParse(text, out var result5) || result5 <= 0)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						break;
					}
					ExtPlayer selectedPlayer = sessionData.SelectData.SelectedPlayer;
					if ((object)selectedPlayer == null || player.Position.DistanceTo(selectedPlayer.Position) > 10f)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко", 3000);
						break;
					}
					CharacterData characterData3 = selectedPlayer.GetCharacterData();
					if (characterData3 == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден!", 3000);
					}
					else if (characterData.ArrestTime > 0 || characterData.DemorganTime > 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя играть в кости, находясь в КПЗ/деморгане.", 3000);
					}
					else if (characterData3.ArrestTime > 0 || characterData3.DemorganTime > 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не может играть в кости, так как находится в КПЗ/деморгане.", 3000);
					}
					else
					{
						NeptuneEvo.Minigames.Dice.Controller.SendRequest(player, selectedPlayer, result5);
					}
					break;
				}
				case 'w':
					if (callback == "weaptransfer")
					{
						result = 0;
						if (text.Contains('.'))
						{
							text = text.Replace(".", null);
						}
						if (!int.TryParse(text, out result) || result <= 0)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						}
					}
					break;
				case 's':
				{
					if (!(callback == "sell_festive"))
					{
						break;
					}
					if (!TransactionHelper.TryStartOperation(player, "sell_festive", 3000))
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите перед следующей операцией обмена", 3000);
						TCoinsLogger.LogSuspiciousActivity(player, "sell_festive", "Слишком частые попытки обмена");
						break;
					}
					bool flag = false;
					try
					{
						if (text.Contains('.'))
						{
							text = text.Replace(".", null);
						}
						if (!int.TryParse(text, out result))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
							break;
						}
						if (result <= 0 || result > 500)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AmountIncorrect), 3000);
							TCoinsLogger.LogSuspiciousActivity(player, "sell_festive", $"Некорректное количество: {result}");
							break;
						}
						if (Spawn.IHaveDemorgan(player))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Операция недоступна в деморгане", 3000);
							break;
						}
						int countItem = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", Festive.EventCoins, bagsToggled: false);
						if (result > countItem)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
							TCoinsLogger.LogSuspiciousActivity(player, "sell_festive", $"Попытка обменять {result}, имеет {countItem}");
							break;
						}
						int uuid = characterData.UUID;
						int amount = result;
						int balanceBefore = accountData.TraceCoins;
						ItemId coinId = Festive.EventCoins;
						flag = true;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							try
							{
								bool removed = await NeptuneEvo.Chars.Repository.RemoveAsync(player, $"char_{uuid}", "inventory", coinId, amount).ConfigureAwait(continueOnCapturedContext: false);
								Trigger.SetMainTask(() =>
								{
									if (!removed || !player.IsCharacterData())
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка операции. Обратитесь к администрации", 5000);
									}
									else
									{
										string text6 = "";
										if (amount == 2 || amount == 3 || amount == 4)
										{
											text6 = "а";
										}
										else if (amount > 4)
										{
											text6 = "ов";
										}
										int num = amount * 10;
										UpdateData.TraceCoins(player, num, LangFunc.GetText(LangType.Ru, DataName.ExchangeCoins, Festive.EventCoinsName), immediateSave: true);
										TCoinsLogger.LogEventCoinOperation(player, "sell_festive", amount, coinId.ToString(), $"Обменяно на {num} TC (баланс: {balanceBefore} -> {accountData.TraceCoins})");
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucTradeCoins, amount, text6, num), 3000);
									}
								}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 474);
							}
							finally
							{
								TransactionHelper.EndOperation(player, "sell_festive");
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 469) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Dialogs admit rejected");
						}
						break;
					}
					finally
					{
						if (!flag)
						{
							TransactionHelper.EndOperation(player, "sell_festive");
						}
					}
				}
				}
				break;
			case 13:
				switch (callback[0])
				{
				default:
					return;
				case 'c':
					if (callback == "club_setprice")
					{
						result = 0;
						if (text.Contains('.'))
						{
							text = text.Replace(".", null);
						}
						if (!int.TryParse(text, out result) || result < 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						}
						else
						{
							AlcoFabrication.SetAlcoholPrice(player, result);
						}
					}
					return;
				case 'u':
					break;
				case 'p':
				{
					if (!(callback == "player_medkit"))
					{
						return;
					}
					result = 0;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!int.TryParse(text, out result) || result <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						return;
					}
					ExtPlayer buyer = sessionData.SelectData.SelectedPlayer;
					if (buyer == null || !buyer.IsCharacterData() || player.Position.DistanceTo(buyer.Position) > 5f)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					}
					else
					{
						FractionCommands.sellMedKitToTarget(player, buyer, result);
					}
					return;
				}
				case 'm':
					if (!(callback == "make_ped_name"))
					{
						return;
					}
					if (string.IsNullOrEmpty(text))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						return;
					}
					text = Main.BlockSymbols(text);
					if (text.Length >= 36)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Name36ogran), 3000);
					}
					else if (!(sessionData.SelectPed == null))
					{
						NeptuneEvo.PedSystem.Pet.Repository.UpdateName(player, sessionData.SelectPed, text);
						sessionData.SelectPed = null;
					}
					return;
				}
				if (!(callback == "unloadmedkits"))
				{
					break;
				}
				goto IL_0ab3;
			case 19:
				switch (callback[7])
				{
				case 'o':
				{
					if (!(callback == "player_offerbizsell"))
					{
						break;
					}
					result = 0;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!int.TryParse(text, out result) || result <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						break;
					}
					ExtPlayer buyer = sessionData.SelectData.SelectedPlayer;
					if (buyer == null || !buyer.IsCharacterData() || player.Position.DistanceTo(buyer.Position) > 2f)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					}
					else
					{
						BusinessManager.sellBusinessCommand(player, buyer, result, sessionData.SelectData.SelectedBiz);
					}
					break;
				}
				case 't':
					if (callback == "player_ticketreason")
					{
						TicketsData ticketsData = sessionData.TicketsData;
						if (string.IsNullOrEmpty(text))
						{
							ticketsData.Target = null;
							ticketsData.Price = 0;
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						}
						else if (!(ticketsData.Target == null))
						{
							FractionCommands.ticketToTarget(player, ticketsData.Target, ticketsData.Price, text);
							ticketsData.Target = null;
							ticketsData.Price = 0;
						}
					}
					break;
				}
				break;
			case 9:
			{
				char c = callback[0];
				if ((uint)c <= 108u)
				{
					switch (c)
					{
					default:
						return;
					case 'b':
						if (callback == "buy_drugs")
						{
							result = 0;
							if (text.Contains('.'))
							{
								text = text.Replace(".", null);
							}
							if (!int.TryParse(text, out result) || result <= 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
							}
							else
							{
								Gangs.BuyDrugs(player, result);
							}
						}
						return;
					case 'l':
						break;
					}
					if (!(callback == "loaddrugs"))
					{
						break;
					}
					goto IL_0ab3;
				}
				switch (c)
				{
				default:
					return;
				case 'p':
					break;
				case 's':
				{
					if (!(callback == "sell_tent"))
					{
						return;
					}
					if (!int.TryParse(text, out result))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						return;
					}
					if (result <= 0 || result > 99999999)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AmountIncorrect), 3000);
						return;
					}
					int tentIndex = sessionData.TentIndex;
					if (tentIndex == -1 || !NeptuneEvo.Inventory.Tent.Repository.TentsData.ContainsKey(tentIndex))
					{
						return;
					}
					TentData tentData = NeptuneEvo.Inventory.Tent.Repository.TentsData[tentIndex];
					InventoryTentData inventoryTentData = sessionData.InventoryTentData;
					if (inventoryTentData == null || string.IsNullOrEmpty(inventoryTentData.ArrayName))
					{
						return;
					}
					InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, inventoryTentData.ArrayName, inventoryTentData.Index);
					if (itemData.ItemId == ItemId.Debug)
					{
						return;
					}
					string text4 = "tent";
					string text5 = $"{text4}_{characterData.UUID}";
					int price = itemData.Price;
					itemData.Price = result;
					ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[itemData.ItemId];
					if (tentData.isBlack && !BodyArmorCatalog.IsBodyArmor(itemData.ItemId) && itemData.ItemId != ItemId.Drugs && itemData.ItemId != ItemId.Material && itemsInfo.functionType != newItemType.Weapons && itemsInfo.functionType != newItemType.MeleeWeapons && itemsInfo.functionType != newItemType.Ammo)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSellItem), 3000);
						return;
					}
					if (!NeptuneEvo.Chars.Repository.InventoryMaxSlots.ContainsKey(text4))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						return;
					}
					ushort playerId = player.Id;
					if (!InventoryBusy.TryEnter(playerId))
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						return;
					}
					string tentLoc = text5;
					string tentLocKey = text4;
					InventoryItemData tentItem = itemData;
					int tentMaxSlots = NeptuneEvo.Chars.Repository.GetMaxSlots(player, text4);
					string tentSrcArray = inventoryTentData.ArrayName;
					int tentSrcIndex = inventoryTentData.Index;
					int tentSrcPrice = price;
					int tentPrice = result;
					int tentValue = inventoryTentData.Value;
					bool tentFullStack = inventoryTentData.Value == itemData.Count;
					string tentItemName = NeptuneEvo.Chars.Repository.ItemsInfo[itemData.ItemId].Name;
					ItemId tentItemId = itemData.ItemId;
					string tentItemData = itemData.Data;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 3;
						try
						{
							if (tentFullStack)
							{
								if (await NeptuneEvo.Chars.Repository.AddItemAsync(player, tentLoc, tentLocKey, tentItem, tentMaxSlots).ConfigureAwait(continueOnCapturedContext: false) == -1)
								{
									Trigger.SetMainTaskCoalesced($"inv-resync:{player.Value}", () =>
									{
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
									}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 608);
								}
								else
								{
									if (tentItem.Count > 0)
									{
										if (tentItem.SqlId <= 0)
										{
											Trigger.SetMainTaskCoalesced($"inv-resync:{player.Value}", () =>
											{
												NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
											}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 619);
											return;
										}
										tentItem.Index = tentSrcIndex;
										tentItem.Price = tentSrcPrice;
										await NeptuneEvo.Chars.Repository.SetItemDataAsync(player, tentSrcArray, tentSrcIndex, tentItem, send: true).ConfigureAwait(continueOnCapturedContext: false);
									}
									else
									{
										NeptuneEvo.Chars.Repository.ClearSlotAfterSqlMove(player, tentSrcArray, tentSrcIndex);
									}
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellItemTent, tentItemName, tentPrice), 10000);
								}
							}
							else
							{
								(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, tentLoc, tentLocKey, tentItemId, tentValue, tentItemData, stack: true, tentMaxSlots, isInfo: true, tentPrice).ConfigureAwait(continueOnCapturedContext: false);
								if (tuple.Item1 == -1)
								{
									Trigger.SetMainTaskCoalesced($"inv-resync:{player.Value}", () =>
									{
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
									}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 643);
								}
								else
								{
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellItemTent, tentItemName, tentPrice), 10000);
									int num = tentValue - tuple.Item2;
									if (num > 0)
									{
										await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, tentSrcArray, tentSrcIndex, num).ConfigureAwait(continueOnCapturedContext: false);
									}
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"sell_tent Exception: {arg}");
							Trigger.SetMainTaskCoalesced($"inv-resync:{player.Value}", () =>
							{
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 658);
						}
						finally
						{
							InventoryBusy.Exit(playerId);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 597) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Dialogs admit rejected");
					}
					return;
				}
				}
				if (!(callback == "put_stock"))
				{
					break;
				}
				goto IL_0ca2;
			}
			case 8:
				switch (callback[0])
				{
				default:
					return;
				case 'l':
					break;
				case 'r':
				{
					if (!(callback == "rentname") || sessionData.TentIndex == -1)
					{
						return;
					}
					int tentIndex = sessionData.TentIndex;
					if (tentIndex != -1 && NeptuneEvo.Inventory.Tent.Repository.TentsData.ContainsKey(tentIndex))
					{
						if (string.IsNullOrEmpty(text))
						{
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
							return;
						}
						text = Main.BlockSymbols(text);
						string input = Regex.Replace(text, "\\s+", " ");
						text = new Regex("[^a-zA-Zа-яА-Я0-9 -]").Replace(input, "");
						NeptuneEvo.Inventory.Tent.Repository.UpdateTentLabel(tentIndex, text);
						GameLog.AddInfo($"(RentName) player({characterData.UUID}) {text}");
						Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.TentPostavil, player.Name, player.Value, text), 0);
					}
					return;
				}
				}
				if (!(callback == "loadmats"))
				{
					break;
				}
				goto IL_0ab3;
			case 10:
				switch (callback[0])
				{
				default:
					return;
				case 'u':
					break;
				case 't':
					goto IL_0573;
				case 's':
					goto IL_0588;
				}
				if (!(callback == "unloadmats"))
				{
					break;
				}
				goto IL_0ab3;
			case 11:
				switch (callback[0])
				{
				default:
					return;
				case 'u':
					if (!(callback == "unloaddrugs"))
					{
						return;
					}
					break;
				case 'l':
					if (!(callback == "loadmedkits"))
					{
						return;
					}
					break;
				case 'p':
				{
					if (!(callback == "player_heal"))
					{
						return;
					}
					result = 0;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!int.TryParse(text, out result) || result <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						return;
					}
					ExtPlayer buyer = sessionData.SelectData.SelectedPlayer;
					if (buyer == null || !buyer.IsCharacterData() || player.Position.DistanceTo(buyer.Position) > 5f)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					}
					else
					{
						FractionCommands.healTarget(player, buyer, result);
					}
					return;
				}
				}
				goto IL_0ab3;
			case 16:
				switch (callback[7])
				{
				case 'g':
					if (callback == "player_givemoney")
					{
						Selecting.PrepareCashTransfer(player, text);
					}
					break;
				case 't':
					if (!(callback == "player_ticketsum"))
					{
						break;
					}
					result = 0;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!int.TryParse(text, out result) || result <= 0)
					{
						sessionData.TicketsData = new TicketsData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						break;
					}
					sessionData.TicketsData.Price = result;
					if (!Trigger.OpenInput(player, "Выписать штраф (причина)", "Причина", 50, "player_ticketreason"))
					{
						sessionData.TicketsData = new TicketsData();
					}
					break;
				}
				break;
			case 28:
			{
				if (!(callback == "ETERNAL::VEHICLE:MARKET:COST") || player == null)
				{
					break;
				}
				if (!long.TryParse(text, out var result3))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
					break;
				}
				int sharedData = Main.GetSharedData(player, "VEHICLE:MARKET::AREA_ID", 0);
				if (sharedData != 0 && NeptuneEvo.Businesses.VehicleMarket.Controller.GetArea(sharedData, out Area area))
				{
					area?.TrySale(player, result3);
				}
				break;
			}
			case 21:
			{
				if (!(callback == "player_offerhousesell"))
				{
					break;
				}
				long result4 = 0L;
				if (text.Contains('.'))
				{
					text = text.Replace(".", null);
				}
				if (!long.TryParse(text, out result4) || result4 <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
					break;
				}
				ExtPlayer buyer = sessionData.SelectData.SelectedPlayer;
				if (buyer == null || !buyer.IsCharacterData() || player.Position.DistanceTo(buyer.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else
				{
					HouseManager.OfferHouseSell(player, buyer, result4, sessionData.SelectData.SelectedHouse);
				}
				break;
			}
			case 7:
				{
					if (!(callback == "sellcar"))
					{
						break;
					}
					ExtPlayer buyer = sessionData.SellItemData.Buyer;
					string number = sessionData.SellItemData.Number;
					CharacterData characterData2 = (((object)buyer != null) ? buyer.GetCharacterData() : null);
					if (buyer == null || characterData2 == null || player.Position.DistanceTo(buyer.Position) > 5f)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
						break;
					}
					long result2 = 0L;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!long.TryParse(text, out result2) || result2 < 1)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						break;
					}
					House house = HouseManager.GetHouse(buyer, checkOwner: true);
					if (house != null)
					{
						Garage garageData = house.GetGarageData();
						if (garageData == null)
						{
							sessionData.SellItemData = new SellItemData();
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNoGarage), 3000);
							break;
						}
						if (VehicleManager.GetVehiclesCarCountToPlayer(characterData2.UUID) >= GarageManager.GarageTypes[garageData.Type].MaxCars)
						{
							sessionData.SellItemData = new SellItemData();
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerMaxVehGarage), 3000);
							break;
						}
					}
					else if (VehicleManager.GetVehiclesCarCountToPlayer(characterData2.UUID) >= GarageManager.GetMaxOwnedVehicles(buyer))
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerMaxVeh), 3000);
						break;
					}
					if (characterData2.Money < result2)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
						break;
					}
					if (string.IsNullOrEmpty(number))
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNotExists), 3000);
						break;
					}
					if (VehicleManager.NeedsVehicleLoadByNumber(number) && Trigger.IsOnMainThread)
					{
						string hopNumber = number;
						string hopText = text;
						if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
						{
							await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
							Trigger.SetMainTask(() =>
							{
								ClientEvent_inputCallback(live, "sellcar", hopText);
							}, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 345);
						}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_inputCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 342) != TaskQueueAdmitResult.Accepted)
						{
							sessionData.SellItemData = new SellItemData();
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
						break;
					}
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
					if (vehicleToNumber == null)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNotExists), 3000);
						break;
					}
					if (vehicleToNumber.OwnerUuid != characterData.UUID)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNeVladeetVehTrade), 3000);
						break;
					}
					SessionData sessionData5 = buyer.GetSessionData();
					if (sessionData5 == null)
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
						break;
					}
					if ((sessionData5.SellItemData.Seller != null || sessionData5.SellItemData.Buyer != null) && NeptuneEvo.Chars.Repository.TradeGet(buyer))
					{
						sessionData.SellItemData = new SellItemData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerAlreadyTraded), 3000);
						break;
					}
					if (PlayerOfferGate.IsBusy(sessionData5))
					{
						sessionData.SellItemData = new SellItemData();
						PlayerOfferGate.NotifyOfferBusy(player);
						break;
					}
					string text2 = vehicleToNumber.Model ?? "";
					sessionData5.SellItemData.Seller = player;
					sessionData5.SellItemData.Buyer = buyer;
					sessionData5.SellItemData.Number = number;
					sessionData5.SellItemData.Price = result2;
					sessionData.SellItemData.Seller = player;
					sessionData.SellItemData.Buyer = buyer;
					sessionData.SellItemData.Number = number;
					sessionData.SellItemData.Price = result2;
					string text3 = LangFunc.GetText(LangType.Ru, DataName.BuycarOffered, player.Value, text2, number, Wallet.Format(result2));
					text3 = text3.Replace("автомобиль", "<span class=\"confirm-highlight\">автомобиль</span>").Replace("\n", "<br/>");
					if (!Trigger.OpenConfirmDialog(buyer, "BUY_CAR", text3))
					{
						sessionData5.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
						PlayerOfferGate.NotifyOfferBusy(player);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BuycarOffer, buyer.Name, text2, number, Wallet.Format(result2)), 5000);
					}
					break;
				}
				IL_0588:
				if (callback == "streetrace")
				{
					result = 0;
					if (text.Contains('.'))
					{
						text = text.Replace(".", null);
					}
					if (!int.TryParse(text, out result) || result < 0 || result > 100000)
					{
						Trigger.OpenInput(player, "Уличная гонка", LangFunc.GetText(LangType.Ru, DataName.InputBet0100k), 6, "streetrace");
					}
					else
					{
						StreetRace.SelectRate(player, result);
					}
				}
				break;
				IL_0573:
				if (!(callback == "take_stock"))
				{
					break;
				}
				goto IL_0ca2;
				IL_0ab3:
				Stocks.fracgarage(player, callback, text);
				break;
				IL_0ca2:
				result = 0;
				if (text.Contains('.'))
				{
					text = text.Replace(".", null);
				}
				if (!int.TryParse(text, out result) || result < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				}
				else if (Admin.IsServerStoping)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ServerCantAccept), 3000);
				}
				else
				{
					Stocks.inputStocks(player, 0, callback, result);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_inputCallback Exception: " + ex.ToString());
		}
	}

	[CustomEvent("acceptPressed")]
	public void RemoteEvent_acceptPressed(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !sessionData.RequestData.IsRequested)
			{
				return;
			}
			if (DateTime.Now >= sessionData.RequestData.Time)
			{
				sessionData.RequestData = new RequestData();
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OfferTimeout), 1500);
				StreetRace.ClearData(player, -1);
				return;
			}
			if (Spawn.IHaveDemorgan(player, withsmg: true))
			{
				sessionData.RequestData = new RequestData();
				return;
			}
			sessionData.RequestData.IsRequested = false;
			string request = sessionData.RequestData.Request;
			if (request == null)
			{
				return;
			}
			switch (request.Length)
			{
			case 17:
				switch (request[0])
				{
				default:
					return;
				case 'E':
					if (request == "Events.StreetRace")
					{
						StreetRace.Accept(player);
					}
					return;
				case 'a':
					if (request == "acceptCertificate")
					{
						Docs.AcceptCertificate(player);
					}
					return;
				case 'P':
					break;
				}
				if (!(request == "PAIRED_HOLD_HANDS"))
				{
					break;
				}
				goto IL_04ca;
			case 10:
				switch (request[6])
				{
				case 'P':
					if (request == "acceptPass")
					{
						Docs.AcceptPasport(player);
					}
					break;
				case 'L':
					if (request == "acceptLics")
					{
						Docs.AcceptLicenses(player);
					}
					break;
				}
				break;
			case 11:
				switch (request[7])
				{
				default:
					return;
				case 'T':
					if (request == "OFFER_ITEMS" && !(sessionData.RequestData.From == null))
					{
						NeptuneEvo.Chars.Repository.StartTrade(player, sessionData.RequestData.From);
					}
					return;
				case 'o':
					if (request == "trade_house" && !(sessionData.RequestData.From == null))
					{
						NeptuneEvo.Chars.Repository.TradeStart(player, sessionData.RequestData.From, "house");
					}
					return;
				case 'K':
					if (!(request == "PAIRED_KISS"))
					{
						return;
					}
					break;
				case 'F':
					if (!(request == "PAIRED_FIVE"))
					{
						return;
					}
					break;
				case 'S':
					if (!(request == "PAIRED_SLAP"))
					{
						return;
					}
					break;
				case 'V':
					if (request == "CREW:INVITE")
					{
						NeptuneEvo.Organizations.CrewSystem.Manager.PlayerAcceptInvite(player);
					}
					return;
				}
				goto IL_04ca;
			case 7:
				switch (request[6])
				{
				default:
					return;
				case 'P':
					if (request == "HANDSUP")
					{
						FractionCommands.playerHandsupOfferAgree(player);
					}
					return;
				case '0':
					if (!(request == "carry_0"))
					{
						return;
					}
					break;
				case '1':
					if (!(request == "carry_1"))
					{
						return;
					}
					break;
				case '2':
					if (!(request == "carry_2"))
					{
						return;
					}
					break;
				case '3':
					if (!(request == "carry_3"))
					{
						return;
					}
					break;
				}
				if (!(sessionData.RequestData.From == null))
				{
					Selecting.StartCarry(sessionData.RequestData.From, player, sessionData.RequestData.Request);
				}
				break;
			case 14:
				switch (request[0])
				{
				default:
					return;
				case 't':
					if (request == "trade_business" && !(sessionData.RequestData.From == null))
					{
						NeptuneEvo.Chars.Repository.TradeStart(player, sessionData.RequestData.From, "business");
					}
					return;
				case 'P':
					break;
				}
				if (!(request == "PAIRED_EMBRACE"))
				{
					break;
				}
				goto IL_04ca;
			case 12:
				if (request == "acceptIdcard")
				{
					Docs.AcceptIdcard(player);
				}
				break;
			case 9:
				if (request == "HANDSHAKE")
				{
					NeptuneEvo.Character.Friend.Repository.Handshake(player);
				}
				break;
			case 13:
				if (request == "trade_vehicle" && !(sessionData.RequestData.From == null))
				{
					NeptuneEvo.Chars.Repository.TradeStart(player, sessionData.RequestData.From, "vehicle");
				}
				break;
			case 15:
				if (!(request == "TAKE_FROM_TRUNK"))
				{
					break;
				}
				lock (NeptuneEvo.Chars.Repository.TrunkTakeRequestsLock)
				{
					if (characterData == null || !NeptuneEvo.Chars.Repository.TrunkTakeRequests.TryGetValue(characterData.UUID, out NeptuneEvo.Chars.Repository.TrunkTakeRequestData value))
					{
						break;
					}
					NeptuneEvo.Chars.Repository.TrunkTakeRequests.TryRemove(characterData.UUID, out NeptuneEvo.Chars.Repository.TrunkTakeRequestData _);
					sessionData.RequestData = new RequestData();
					if (value.RequestPlayer != null && value.RequestPlayer.IsCharacterData())
					{
						SessionData sessionData2 = value.RequestPlayer.GetSessionData();
						if (sessionData2 != null)
						{
							sessionData2.TrunkTakeAllowed = true;
							sessionData2.TrunkTakeAllowedTime = DateTime.Now.AddSeconds(10.0);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы разрешили взять предмет из багажника", 3000);
							Notify.Send(value.RequestPlayer, NotifyType.Success, NotifyPosition.BottomCenter, "Владелец разрешил взять предмет из багажника. Повторите действие", 3000);
						}
					}
					break;
				}
			case 8:
			case 16:
				break;
				IL_04ca:
				Selecting.pairedAnimationAccept(player, sessionData.RequestData.Request);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_acceptPressed Exception: " + ex.ToString());
		}
	}

	[CustomEvent("cancelPressed")]
	public void RemoteEvent_cancelPressed(ExtPlayer player)
	{
		try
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
			StreetRace.ClearData(player, -1);
			if (!sessionData.RequestData.IsRequested)
			{
				return;
			}
			if (DateTime.Now >= sessionData.RequestData.Time)
			{
				sessionData.RequestData = new RequestData();
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OfferTimeout), 1500);
				return;
			}
			if (Spawn.IHaveDemorgan(player, withsmg: true))
			{
				sessionData.RequestData = new RequestData();
				return;
			}
			sessionData.RequestData.IsRequested = false;
			switch (sessionData.RequestData.Request)
			{
			case "acceptPass":
				if (characterData.Gender)
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HePassNo));
				}
				else
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.ShePassNo));
				}
				break;
			case "acceptLics":
				if (characterData.Gender)
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HeLicNo));
				}
				else
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SheLicNo));
				}
				break;
			case "HANDSUP":
				if (characterData.Gender)
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.NoHandsUp));
				}
				else
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SheNoHandsUp));
				}
				break;
			case "CREW:INVITE":
				NeptuneEvo.Organizations.CrewSystem.Manager.PlayerDenyInvite(player);
				break;
			case "TAKE_FROM_TRUNK":
				lock (NeptuneEvo.Chars.Repository.TrunkTakeRequestsLock)
				{
					if (characterData != null && NeptuneEvo.Chars.Repository.TrunkTakeRequests.TryGetValue(characterData.UUID, out NeptuneEvo.Chars.Repository.TrunkTakeRequestData value))
					{
						NeptuneEvo.Chars.Repository.TrunkTakeRequests.TryRemove(characterData.UUID, out NeptuneEvo.Chars.Repository.TrunkTakeRequestData _);
						if (value.RequestPlayer != null && value.RequestPlayer.IsCharacterData())
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы отказали в запросе на взятие предмета из багажника", 3000);
							Notify.Send(value.RequestPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец отказал в запросе на взятие предмета из багажника", 3000);
						}
					}
				}
				break;
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CancelOffer), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_cancelPressed Exception: " + ex.ToString());
		}
	}

	[CustomEvent("dialogCallback")]
	public async Task RemoteEvent_DialogCallback(ExtPlayer player, string callback, bool yes)
	{
		if (!InboundArgs.dialogCallbackArgs.TryParse(new object[2] { callback, yes }, out var dto, out var _))
		{
			return;
		}
		callback = Convert.ToString(dto.A0) ?? "";
		yes = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(dto.A1);
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (Spawn.IHaveDemorgan(player, withsmg: true))
			{
				if (sessionData.SellItemData.Seller != null)
				{
					ExtPlayer seller = sessionData.SellItemData.Seller;
					sessionData.SellItemData = new SellItemData();
					SessionData sessionData2 = seller.GetSessionData();
					if (sessionData2 != null && seller != player)
					{
						sessionData2.SellItemData = new SellItemData();
					}
				}
				if (sessionData.TicketsData.Target != null)
				{
					ExtPlayer target = sessionData.TicketsData.Target;
					sessionData.TicketsData = new TicketsData();
					SessionData sessionData3 = target.GetSessionData();
					if (sessionData3 != null && target != player)
					{
						sessionData3.TicketsData = new TicketsData();
					}
				}
				if (sessionData.DiceData.Target != null)
				{
					ExtPlayer target2 = sessionData.DiceData.Target;
					sessionData.DiceData = new DiceData();
					SessionData sessionData4 = target2.GetSessionData();
					if (sessionData4 != null && target2 != player)
					{
						sessionData4.DiceData = new DiceData();
					}
				}
				sessionData.InviteData = new InviteData();
				sessionData.WeddingData = null;
				sessionData.Pledge = 0;
				if (sessionData.RequestData != null)
				{
					sessionData.RequestData = new RequestData();
				}
				sessionData.PendingConfirmCallback = null;
				return;
			}
			if (sessionData.PendingConfirmCallback != callback)
			{
				ExtPlayer seller2 = sessionData.SellItemData.Seller;
				sessionData.SellItemData = new SellItemData();
				if (seller2 != null)
				{
					SessionData sessionData5 = seller2.GetSessionData();
					if (sessionData5 != null)
					{
						sessionData5.SellItemData = new SellItemData();
					}
				}
				sessionData.PendingConfirmCallback = null;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтверждение отклонено.", 3000);
				return;
			}
			sessionData.PendingConfirmCallback = null;
			if (callback.StartsWith("AcceptCashTransfer:", StringComparison.Ordinal))
			{
				string rawToken = callback.Substring("AcceptCashTransfer:".Length);
				if (yes)
				{
					Selecting.ConfirmCashTransfer(player, rawToken);
				}
				else
				{
					Selecting.RejectCashTransfer(player);
				}
				return;
			}
			if (callback == "AIR_DROP_SIDE")
			{
				NeptuneEvo.Events.AirDrop.Repository.AirdropChangePlayerDimension(player, yes ? 3 : 4);
				return;
			}
			string text;
			if (yes)
			{
				text = callback;
				if (text == null)
				{
					return;
				}
				int fractionId;
				long catalogPrice;
				switch (text.Length)
				{
				case 12:
					switch (text[0])
					{
					case 'E':
						if (text == "ETERNAL_DICE")
						{
							NeptuneEvo.Minigames.Dice.Controller.Accept(player);
						}
						break;
					case 'I':
						if (!(text == "INVITED_FRAC"))
						{
							break;
						}
						try
						{
							if (sessionData.InviteData.Fraction != -1)
							{
								fractionId = sessionData.InviteData.Fraction;
								if (characterData.LVL < 3 && (!NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(fractionId, out var value) || value != FractionsType.Gangs))
								{
									sessionData.InviteData = new InviteData();
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для вступления во фракцию необходим как минимум 3 уровень", 3000);
									break;
								}
								ExtPlayer sender = sessionData.InviteData.Sender;
								sessionData.InviteData = new InviteData();
								if (sender == null || !sender.IsFractionMemberData())
								{
									break;
								}
								ExtPlayer fracInviter = sender;
								bool flag = NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.IsGovFraction(fractionId);
								if (flag)
								{
									flag = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.HasActiveAsync(characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								}
								if (flag)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас активная судимость, вступление в гос. структуры запрещено", 5000);
									break;
								}
								if (NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.IsBlacklisted(fractionId, characterData.UUID))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы в чёрном списке этой фракции и не можете вступить", 5000);
									break;
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									string name = fracInviter.Name;
									string name2 = player.Name;
									if (player.AddFractionMemberData(fractionId, 1, name))
									{
										Zdobich.TryComplete(player, zdobich_quests.JoinFraction);
										EventSys.SendCoolMsg(player, "Фракция", "Добро пожаловать!", LangFunc.GetText(LangType.Ru, DataName.JoinFrac, NeptuneEvo.Fractions.Manager.GetName(fractionId) ?? $"Frac#{fractionId}"), "", 8000);
										Notify.Send(fracInviter, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AcceptJoinFrac, name2), 3000);
										GameLog.FracLog(fractionId, fracInviter.GetUUID(), characterData.UUID, name, name2, "invite");
										NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(fracInviter, FractionLogsType.Invite, LangFunc.GetText(LangType.Ru, DataName.AcceptedFrac, name2, characterData.UUID));
										NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Invite, LangFunc.GetText(LangType.Ru, DataName.InvitedFrac, name, fracInviter.GetUUID()));
									}
								}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1350);
							}
							else
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InvitedOffline), 3000);
							}
							break;
						}
						catch
						{
							Log.Write("RemoteEvent_DialogCallback23 ERROR");
							break;
						}
					case 'B':
						if (text == "BUSINESS_BUY")
						{
							BusinessManager.acceptBuyBusiness(player);
						}
						break;
					}
					break;
				case 15:
					switch (text[0])
					{
					case 'E':
						if (text == "EXCHANGE_ACCEPT")
						{
							NeptuneEvo.Core.ExChangeProps.Controller.ConfirmRequest(player);
						}
						break;
					case 'C':
						if (text == "CREATE_REF_CODE")
						{
							Commands.CreateRefCode(player);
						}
						break;
					case 'A':
						if (text == "AutoLombardSell")
						{
							AutoLombard.TryConfirmSell(player);
						}
						break;
					}
					break;
				case 11:
					switch (text[1])
					{
					case 'e':
					{
						if (!(text == "RepairMyVeh") || !player.IsInVehicle || player.Vehicle == null)
						{
							break;
						}
						ExtVehicle vehicle = ExtVehicle.FromVehicle(player.Vehicle);
						if (vehicle == null || !vehicle.Exists)
						{
							break;
						}
						string businessId = vehicle.NumberPlate ?? "";
						string operationKey2 = EconomyOperationKeys.ForAttempt("dialog", "vehicle_repair", characterData.UUID, businessId, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "dialog", "vehicle_repair", 500L, "serviceMechanic")))
						{
							Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyMech), 3000);
							break;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!(vehicle == null) && vehicle.Exists)
							{
								VehicleManager.RepairCar(vehicle);
								GameLog.Money($"player({characterData.UUID})", "server", 500L, "serviceMechanic");
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairPayed), 3000);
								NeptuneEvo.BattlePass.Repository.UpdateReward(player, 13);
								Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.RepairVehi));
							}
						}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1042).ConfigureAwait(continueOnCapturedContext: false);
						break;
					}
					case 'T':
						if (text == "STOP_SERVER")
						{
							Admin.stopServer(player);
						}
						break;
					case 'N':
						if (!(text == "INVITED_ORG"))
						{
							break;
						}
						try
						{
							if (sessionData.InviteData.Organization == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InvitedOffline), 3000);
								break;
							}
							ExtPlayer sender2 = sessionData.InviteData.Sender;
							int orgId = sessionData.InviteData.Organization;
							if (characterData.LVL < 3)
							{
								sessionData.InviteData = new InviteData();
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для вступления в семью необходим как минимум 3 уровень", 3000);
								break;
							}
							sessionData.InviteData = new InviteData();
							if (sender2 == null)
							{
								Log.Write("Target character data not found in INVITED_ORG case");
								break;
							}
							ExtPlayer orgInviter = sender2;
							CharacterData targetCharacterData = orgInviter.GetCharacterData();
							if (targetCharacterData == null)
							{
								Log.Write("Target character data not found in INVITED_ORG case");
								break;
							}
							OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
							if (organizationMemberData != null)
							{
								Log.Write($"Player already in organization ({organizationMemberData})");
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже состоите в другой организации", 3000);
								break;
							}
							OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
							if (organizationData == null)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Организация не найдена", 3000);
								break;
							}
							if (NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.IsBlacklisted(orgId, characterData.UUID))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы в чёрном списке этой семьи и не можете вступить", 5000);
								break;
							}
							OrganizationProgress.EnsureDefaults(organizationData);
							if (((NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value2) && value2 != null) ? value2.Count : 0) >= organizationData.MaxMembers)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"В семье нет свободных слотов ({organizationData.MaxMembers})", 3000);
								break;
							}
							if (organizationData.Ranks == null || organizationData.Ranks.Count == 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В семье нет рангов", 3000);
								break;
							}
							int orgMinRank = organizationData.Ranks.Keys.Min();
							string orgJoinName = organizationData.Name;
							Color orgJoinColor = organizationData.Color;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								string name = orgInviter.Name;
								string name2 = player.Name;
								if (player.AddOrganizationMemberData(orgId, orgMinRank, name))
								{
									player.SetSharedData("family", Main.RgbaToHex(orgJoinColor.Red, orgJoinColor.Green, orgJoinColor.Blue, orgJoinName ?? ""));
									OrganizationData playerOrgData = player.GetOrganizationData();
									if (playerOrgData != null && playerOrgData.HouseId > 0 && !playerOrgData.IsLeader(player.GetUUID()))
									{
										House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == playerOrgData.HouseId);
										if (house != null && house.IsOwned && house.GarageID > 0 && GarageManager.Garages.ContainsKey(house.GarageID))
										{
											GarageWorldMarkers.SyncFamily(player, GarageManager.Garages[house.GarageID].Position);
										}
									}
									EventSys.SendCoolMsg(player, "Организация", "Добро пожаловать!", LangFunc.GetText(LangType.Ru, DataName.JoinFrac, orgJoinName), "", 8000);
									Notify.Send(orgInviter, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AcceptedOrg, name2), 3000);
									NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(orgInviter, OrganizationLogsType.Invite, LangFunc.GetText(LangType.Ru, DataName.AcceptedFrac, name2, characterData.UUID));
									NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.Invite, LangFunc.GetText(LangType.Ru, DataName.InvitedFrac, name, targetCharacterData.UUID));
								}
							}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1455);
							break;
						}
						catch (Exception arg)
						{
							Log.Write($"RemoteEvent_DialogCallback23 ERROR: {arg}");
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при вступлении в организацию", 3000);
							break;
						}
					case 'O':
						if (text == "ROOM_INVITE")
						{
							HouseManager.acceptRoomInvite(player);
						}
						break;
					case 'A':
						if (text == "CARWASH_PAY")
						{
							BusinessManager.Carwash_Pay(player);
						}
						break;
					case 'a':
					{
						if (!(text == "KachalkaBuy"))
						{
							break;
						}
						string operationKey = EconomyOperationKeys.ForAttempt("dialog", "kachalka_aboniment", characterData.UUID, "aboniment", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "dialog", "kachalka_aboniment", 5000000L, "kachalkaBuy")))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							break;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили лицензию абонимент в качалку на 2 часа за 5.000.000$", 5000);
							characterData.AbonimentTime = 7200;
							if (sessionData.TimersData.AbonimentTimer != null)
							{
								Timers.Stop(sessionData.TimersData.AbonimentTimer);
								sessionData.TimersData.AbonimentTimer = null;
							}
							sessionData.TimersData.AbonimentTimer = Timers.Start(1000, () =>
							{
								Kachalka.AbonimentTimer(player);
							}, isnapitask: true, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1769);
						}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1760).ConfigureAwait(continueOnCapturedContext: false);
						break;
					}
					}
					break;
				case 14:
					switch (text[0])
					{
					case 'F':
						if (text == "FORGET_FRIENDS")
						{
							if (characterData.Friends.Count < 1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HaveNoFriends), 3000);
								break;
							}
							NeptuneEvo.Character.Friend.Repository.ClearFriends(player, player.Name);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ForgotFriends), 3000);
						}
						break;
					case 'B':
						if (text == "BIZ_SELL_TOGOV")
						{
							NeptuneEvo.Players.Phone.Property.Businesses.Repository.OnSellConfirm(player);
						}
						break;
					case 'C':
					{
						if (!(text == "CAR_SELL_TOGOV") || string.IsNullOrEmpty(sessionData.CarSellGov))
						{
							break;
						}
						string carSellGov = sessionData.CarSellGov;
						if (VehicleManager.NeedsVehicleLoadByNumber(carSellGov) && Trigger.IsOnMainThread)
						{
							string hopNumber = carSellGov;
							if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
							{
								await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
								Trigger.SetMainTask(() =>
								{
									RemoteEvent_DialogCallback(live, "CAR_SELL_TOGOV", yes: true);
								}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1523);
							}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1520) != TaskQueueAdmitResult.Accepted)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
							}
							break;
						}
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(carSellGov);
						sessionData.CarSellGov = null;
						sessionData.CarSellGovKind = CarSellGovKind.None;
						long payout;
						if (vehicleToNumber == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
						}
						else if (string.IsNullOrEmpty(vehicleToNumber.Model) || !AirAutoRoom.isAirCar(vehicleToNumber.Model))
						{
							VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSellUseSvalka);
						}
						else if (!Ticket.IsVehicleTickets(vehicleToNumber.SqlId) && vehicleToNumber.CanBuyProperty(player) && !string.IsNullOrEmpty(vehicleToNumber.Model) && VehicleGovSellPricing.TryGetGovSellPayout(vehicleToNumber.Model, out payout, out catalogPrice))
						{
							EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("dialog", "car_sell_gov", characterData.UUID, characterData.UUID, $"gov:{carSellGov}:{vehicleToNumber.SqlId}"), "dialog", "car_sell_gov", characterData.UUID, payout, "carSell(" + vehicleToNumber.Model + ", " + carSellGov + ")");
							GameLog.Money("server", $"player({characterData.UUID})", payout, "carSell(" + vehicleToNumber.Model + ", " + carSellGov + ")");
							NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.YouSellCar, vehicleToNumber.Model, carSellGov, Wallet.Format(payout)), ServerTime.NowMsk);
							VehicleManager.Remove(carSellGov);
						}
						break;
					}
					}
					break;
				case 10:
					switch (text[0])
					{
					case 'P':
						if (text == "PAY_MEDKIT")
						{
							Ems.payMedkit(player);
						}
						break;
					case 'R':
						if (text == "REPAIR_CAR")
						{
							AutoMechanic.mechanicPay(player);
						}
						break;
					case 'H':
						if (text == "HOUSE_SELL")
						{
							HouseManager.acceptHouseSell(player);
							sessionData.PendingConfirmCallback = null;
						}
						break;
					case 'S':
					{
						if (!(text == "SvalkaSell"))
						{
							break;
						}
						string number1 = sessionData.CarSellGov;
						CarSellGovKind sellKind = sessionData.CarSellGovKind;
						sessionData.CarSellGov = null;
						sessionData.CarSellGovKind = CarSellGovKind.None;
						if (string.IsNullOrEmpty(number1))
						{
							VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNotInVehicle);
							break;
						}
						if (!(await Trigger.RunOnMainThreadAsync(() => VehicleGovSellPricing.IsSeatedInNumber(player, number1), "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1647).ConfigureAwait(continueOnCapturedContext: false)))
						{
							VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNotInVehicle);
							break;
						}
						if (sellKind == CarSellGovKind.Organization)
						{
							await NeptuneEvo.Organizations.Manager.ConfirmOrgVehicleSvalkaSell(player, number1).ConfigureAwait(continueOnCapturedContext: false);
							break;
						}
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(number1);
						if (vehicleToNumber2 == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
							break;
						}
						if (!VehicleGovSellPricing.TryValidatePersonalForSvalka(player, vehicleToNumber2, number1, requireInVehicle: false, out DataName errorKey, out object[] errorArgs))
						{
							VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
							break;
						}
						if (string.IsNullOrEmpty(vehicleToNumber2.Model) || !VehicleGovSellPricing.TryGetGovSellPayout(vehicleToNumber2.Model, out var payout2, out catalogPrice))
						{
							VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
							break;
						}
						EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("dialog", "svalka_sell", characterData.UUID, characterData.UUID, $"svalka:{number1}:{vehicleToNumber2.SqlId}"), "dialog", "svalka_sell", characterData.UUID, payout2, "svalkaSell(" + vehicleToNumber2.Model + "," + number1 + ")");
						GameLog.Money("server", $"player({characterData.UUID})", payout2, "svalkaSell(" + vehicleToNumber2.Model + "," + number1 + ")");
						Admin.AdminsLog(1, $"[Свалка] {player.Name}({player.Value}) сдал {vehicleToNumber2.Model} ({number1}) за {Wallet.Format(payout2)}$", 1, "#FFB833", highRankActionHide: true, 8);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно сдали автомобиль на свалку!", 3000);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ExtVehicle vehicleToNumber3 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number1);
							if (vehicleToNumber3 != null)
							{
								VehicleManager.WarpOccupantsOutAndDelete(vehicleToNumber3);
							}
							VehicleManager.Remove(number1);
						}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1695).ConfigureAwait(continueOnCapturedContext: false);
						break;
					}
					case 'D':
						if (text == "DelObjects" && CommandsAccess.CanUseCmd(player, "delobjects") && !string.IsNullOrEmpty(sessionData.DelObjects) && NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(sessionData.DelObjects))
						{
							NeptuneEvo.Chars.Repository.RemoveAll(sessionData.DelObjects);
							GameLog.Admin(player.GetCharacterData()?.UUID, "DelObjects(" + sessionData.DelObjects + ")");
						}
						break;
					}
					break;
				case 8:
					switch (text[0])
					{
					case 'P':
						if (text == "PAY_HEAL")
						{
							Ems.payHeal(player);
						}
						break;
					case 'F':
						if (text == "FUEL_CAR")
						{
							AutoMechanic.mechanicPayFuel(player);
						}
						break;
					case 'b':
						if (text == "buy_tent")
						{
							InventoryTentData inventoryTentData = sessionData.InventoryTentData;
							if (inventoryTentData != null && !string.IsNullOrEmpty(inventoryTentData.ArrayName))
							{
								NeptuneEvo.Chars.Repository.ItemBuy(player, inventoryTentData.ArrayName, inventoryTentData.Index, inventoryTentData.Value);
							}
						}
						break;
					case 's':
						if (text == "sell_pet" && !(sessionData.SelectPed == null))
						{
							NeptuneEvo.PedSystem.Pet.Repository.ConfirmSell(player, sessionData.SelectPed);
							sessionData.SelectPed = null;
						}
						break;
					}
					break;
				case 17:
					switch (text[9])
					{
					case 'D':
					{
						if (!(text == "RENTCARI_DATETIME") || sessionData.RentData == null)
						{
							break;
						}
						RentData rentData = sessionData.RentData;
						if (rentData.Date >= DateTime.Now.AddMinutes(480.0))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyRentMaxTime), 8000);
							break;
						}
						long price = Rentcar.GetRentCarCash((int)NeptuneEvo.Premium.Repository.GetTier(player), characterData.LVL, rentData.Price);
						int bankId = characterData.Bank;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							bool ok = await BankTransferStore.TryDebitAsync(bankId, price, player).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBankMoney), 5000);
								}
								else
								{
									RentData rentData2 = sessionData.RentData;
									if (rentData2 != null)
									{
										rentData2.Date = rentData2.Date.AddMinutes(59.0);
										VehicleLocalData vehicleLocalData = rentData2.Vehicle?.GetVehicleLocalData();
										if (vehicleLocalData != null)
										{
											vehicleLocalData.RentCarTime = rentData2.Date;
										}
										NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText(LangType.Ru, DataName.SuccessfullRentExpand, ServerTime.FormatPlayer(rentData2.Date)), ServerTime.NowMsk);
									}
								}
							}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1163).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1159) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Dialogs admit rejected");
						}
						break;
					}
					case 'S':
						if (text == "RENTCARI_STOPRENT")
						{
							Rentcar.OnReturnVehicle(player, msg: true);
						}
						break;
					}
					break;
				case 7:
					switch (text[0])
					{
					case 'B':
					{
						if (!(text == "BUY_CAR"))
						{
							break;
						}
						ExtPlayer seller3 = sessionData.SellItemData.Seller;
						SessionData sessionData8 = (((object)seller3 != null) ? seller3.GetSessionData() : null);
						CharacterData characterData3 = (((object)seller3 != null) ? seller3.GetCharacterData() : null);
						if (seller3 == null || sessionData8 == null || characterData3 == null)
						{
							sessionData.SellItemData = new SellItemData();
							break;
						}
						string number2 = sessionData.SellItemData.Number;
						long price2 = sessionData.SellItemData.Price;
						if (string.IsNullOrEmpty(number2))
						{
							sessionData8.SellItemData = new SellItemData();
							sessionData.SellItemData = new SellItemData();
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNotExists), 3000);
							break;
						}
						if (player.Position.DistanceTo(seller3.Position) > 3f)
						{
							sessionData8.SellItemData = new SellItemData();
							sessionData.SellItemData = new SellItemData();
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
							break;
						}
						string hopNumber2 = number2;
						long hopPrice = price2;
						int hopSellerId = seller3.Value;
						int hopSellerGen = seller3.GetSessionData()?.SessionGeneration ?? 0;
						int hopBuyerUuid = characterData.UUID;
						int hopSellerUuid = characterData3.UUID;
						string hopSellerName = seller3.Name;
						sessionData8.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
						if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
						{
							try
							{
								if (!string.IsNullOrEmpty(hopNumber2))
								{
									await VehicleManager.EnsureVehicleLoadedAsync(hopNumber2).ConfigureAwait(continueOnCapturedContext: false);
								}
								if (!Trigger.TryGetPlayerGeneration(hopSellerId, hopSellerGen, out ExtPlayer liveSeller))
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNotExists), 3000);
									}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1233).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(hopNumber2);
									if (vehicleData == null)
									{
										await Trigger.RunOnMainThreadAsync(() =>
										{
											Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
										}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1242).ConfigureAwait(continueOnCapturedContext: false);
									}
									else if (vehicleData.OwnerUuid == hopSellerUuid)
									{
										long commission = (long)((double)hopPrice * 0.15);
										long sellerAmount = hopPrice - commission;
										string buyCarBiz = $"{hopSellerUuid}:{hopNumber2}:{hopPrice}";
										string buyCarReceipt = EconomyOperationKeys.ForActorAction("dialog", "buy_car", hopBuyerUuid, buyCarBiz);
										string buyCarFeeKey = EconomyOperationKeys.ForActorAction("dialog", "buy_car_fee", hopBuyerUuid, buyCarBiz);
										bool flag2 = commission > 0;
										if (flag2)
										{
											flag2 = !(await EconomyMoneyDebit.TryDebitCharacterAsync(live, buyCarFeeKey, "dialog", "buy_car_fee", commission, "buyCarFee(" + vehicleData.Model + ", " + hopNumber2 + ")").ConfigureAwait(continueOnCapturedContext: false));
										}
										if (flag2)
										{
											await Trigger.RunOnMainThreadAsync(() =>
											{
												Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
											}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1260).ConfigureAwait(continueOnCapturedContext: false);
										}
										else
										{
											flag2 = sellerAmount > 0;
											if (flag2)
											{
												flag2 = !(await PeerTransferStore.TryPeerCashTransferAsync(live, liveSeller, sellerAmount, "dialog", "buy_car", buyCarReceipt).ConfigureAwait(continueOnCapturedContext: false));
											}
											if (flag2)
											{
												if (commission > 0)
												{
													EconomyMoneyDebit.EnqueueRefund(buyCarFeeKey, "dialog", hopBuyerUuid, commission, "buyCarFeeRefund");
												}
												await Trigger.RunOnMainThreadAsync(() =>
												{
													Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
												}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1270).ConfigureAwait(continueOnCapturedContext: false);
											}
											else
											{
												bool assignOk = false;
												await Trigger.RunOnMainThreadAsync(() =>
												{
													assignOk = VehicleManager.AssignPersonalVehicleToOwner(live, vehicleData, spawnIfPossible: false) != VehicleManager.PersonalVehicleAssignResult.Failed;
													if (assignOk)
													{
														GameLog.Money($"player({hopBuyerUuid})", $"player({hopSellerUuid})", hopPrice, "buyCar(" + vehicleData.Model + ", " + hopNumber2 + ")");
														GameLog.Money($"player({hopSellerUuid})", "server", commission, "carSaleCommission(" + vehicleData.Model + ", " + hopNumber2 + ")");
														Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили " + vehicleData.Model + " (" + hopNumber2 + ") за " + Wallet.Format(hopPrice) + "$ у " + hopSellerName, 3000);
														Notify.Send(liveSeller, NotifyType.Success, NotifyPosition.BottomCenter, live.Name + " купил у Вас " + vehicleData.Model + " (" + hopNumber2 + ") за " + Wallet.Format(hopPrice) + "$", 3000);
														Zdobich.TryComplete(live, zdobich_quests.BuyCar);
														SessionData sessionData11 = live.GetSessionData();
														if (sessionData11 != null)
														{
															sessionData11.PendingConfirmCallback = null;
														}
													}
												}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1277).ConfigureAwait(continueOnCapturedContext: false);
												if (!assignOk)
												{
													if (sellerAmount > 0)
													{
														string receiptKey = EconomyOperationKeys.ForActorAction("dialog", "buy_car_rev", hopBuyerUuid, buyCarBiz);
														await PeerTransferStore.TryPeerCashTransferAsync(liveSeller, live, sellerAmount, "dialog", "buy_car_rev", receiptKey).ConfigureAwait(continueOnCapturedContext: false);
													}
													if (commission > 0)
													{
														EconomyMoneyDebit.EnqueueRefund(buyCarFeeKey, "dialog", hopBuyerUuid, commission, "buyCarFeeRefund");
													}
													await Trigger.RunOnMainThreadAsync(() =>
													{
														Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Сделка не удалась", 3000);
													}, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1302).ConfigureAwait(continueOnCapturedContext: false);
												}
											}
										}
									}
								}
							}
							catch (Exception arg2)
							{
								Log.Write($"BUY_CAR hop Exception: {arg2}");
							}
						}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1224) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
						break;
					}
					case 'G':
						if (text == "GUN_LIC")
						{
							FractionCommands.acceptGunLic(player);
						}
						break;
					case 'W':
						if (text == "Wedding")
						{
							WeddingData weddingData2 = sessionData.WeddingData;
							sessionData.WeddingData = null;
							if (weddingData2 != null)
							{
								Wedding.ConfirmOffer(player, weddingData2);
							}
						}
						break;
					}
					break;
				case 6:
					switch (text[0])
					{
					case 'P':
						if (text == "PM_LIC")
						{
							FractionCommands.acceptPmLic(player);
						}
						break;
					case 'T':
						if (text == "TICKET")
						{
							FractionCommands.ticketConfirm(player, confirm: true);
						}
						break;
					}
					break;
				case 22:
					switch (text[1])
					{
					case 'O':
					{
						if (!(text == "CONFIRM_BUY_BODYARMOUR"))
						{
							break;
						}
						if (Thread.CurrentThread.Name == "Main")
						{
							if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
							{
								await RemoteEvent_DialogCallback(live, "CONFIRM_BUY_BODYARMOUR", yes: true).ConfigureAwait(continueOnCapturedContext: false);
							}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_DialogCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Dialogs.cs", 1597) != TaskQueueAdmitResult.Accepted)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
							}
							break;
						}
						fractionId = player.GetFractionId();
						if (fractionId == 0 || NeptuneEvo.Fractions.Manager.GovIds.Contains(fractionId))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CrimeBuyBronik), 3000);
							break;
						}
						ItemStruct mItem = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Material);
						if ((mItem?.Item?.Count).GetValueOrDefault() < 150)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMats), 3000);
						}
						else if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.BodyArmorLightCriminal, 1, BodyArmorSerial.BlackMarket(50)).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						}
						else if (mItem != null && !string.IsNullOrEmpty(mItem.Location))
						{
							await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, mItem.Location, mItem.Index, 150).ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Bronik50Crafted), 3000);
						}
						break;
					}
					case 'I':
						if (text == "BIZ_CONFIRM_BUY_ORDERS")
						{
							NeptuneEvo.Players.Phone.Property.Businesses.Repository.MaxProductsConfirm(player);
						}
						break;
					case 'a':
						if (text == "CallPoliceMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 7);
						}
						break;
					}
					break;
				case 18:
					switch (text[1])
					{
					case 'u':
						if (text == "AutoLombardBuyback")
						{
							AutoLombard.TryConfirmBuyback(player);
						}
						break;
					case 'c':
						if (text == "AcceptBankTransfer")
						{
							ATM.AcceptTransfer(player);
						}
						break;
					}
					break;
				case 19:
					switch (text[4])
					{
					case 'I':
						if (text == "CONFIRM_HOUSE_TRADE")
						{
							NeptuneEvo.Chars.Repository.TradeHouseConfirmed(player, toggled: true);
						}
						break;
					case 'G':
						if (text == "CallGovMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 6);
						}
						break;
					case 'E':
						if (text == "CallEmsMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 8);
						}
						break;
					case 'F':
						if (text == "CallFibMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 9);
						}
						break;
					}
					break;
				case 23:
					switch (text[1])
					{
					case 'h':
						if (text == "ChangeAutoNumberConfirm")
						{
							NeptuneEvo.Chars.Repository.ChangeAutoNumberConfirm(player, toggled: true);
						}
						break;
					case 'a':
						if (text == "CallSheriffMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 18);
						}
						break;
					}
					break;
				case 20:
					switch (text[4])
					{
					case 'A':
						if (text == "CallArmyMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 14);
						}
						break;
					case 'N':
						if (text == "CallNewsMemberDialog")
						{
							NeptuneEvo.Fractions.Manager.AcceptCallFractionMemberDialog(player, 15);
						}
						break;
					}
					break;
				case 26:
					if (text == "ETERNAL::ARRESTMENU:PLEDGE")
					{
						NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PledgeConfirm(player);
					}
					break;
				case 9:
				{
					if (!(text == "DICE_PLAY") || !(sessionData.DiceData.Target != null))
					{
						break;
					}
					ExtPlayer target3 = sessionData.DiceData.Target;
					CharacterData characterData2 = target3.GetCharacterData();
					if (characterData2 == null)
					{
						sessionData.DiceData = new DiceData();
						SessionData sessionData6 = target3.GetSessionData();
						if (sessionData6 != null)
						{
							sessionData6.DiceData = new DiceData();
						}
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OpponentNotFound), 3000);
						break;
					}
					SessionData sessionData7 = target3.GetSessionData();
					if (sessionData7 == null)
					{
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OpponentNotFound), 3000);
						break;
					}
					if (characterData.ArrestTime > 0 || characterData.DemorganTime > 0 || characterData2.ArrestTime > 0 || characterData2.DemorganTime > 0)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя играть в кости, находясь в КПЗ/деморгане.", 3000);
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя играть в кости, находясь в КПЗ/деморгане.", 3000);
						break;
					}
					long money = sessionData.DiceData.Money;
					if (characterData.Money < money)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					}
					else if (characterData2.Money < money)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					}
					else if (!characterData.InCasino || !characterData2.InCasino)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelCuzNoCasino), 3000);
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelCuzNoCasino), 3000);
					}
					else if (sessionData.IsCasinoGame != null)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
					}
					else if (sessionData7.IsCasinoGame != null)
					{
						sessionData7.DiceData = new DiceData();
						sessionData.DiceData = new DiceData();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
						Notify.Send(target3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
					}
					else
					{
						Notify.Send(target3, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerAcceptOffer, player.Value), 3000);
						Commands.AcceptDice(player, target3, money);
					}
					break;
				}
				case 16:
					if (text == "HOUSE_SELL_TOGOV")
					{
						HouseManager.acceptHouseSellToGov(player, sessionData.SelectData.SelectedHouse);
					}
					break;
				case 25:
					if (text == "CONFIRM_BUY_ORGBODYARMOUR")
					{
						NeptuneEvo.Organizations.Manager.CraftBodyArmor(player);
					}
					break;
				case 24:
					if (text == "IssueFractionCertificate")
					{
						FractionIdentityService.Issue(player);
					}
					break;
				case 4:
					if (text == "Boda")
					{
						WeddingData weddingData = sessionData.WeddingData;
						sessionData.WeddingData = null;
						if (weddingData != null && !(weddingData.player == null))
						{
							Wedding.ConfirmMarriage(player, weddingData);
						}
					}
					break;
				}
				return;
			}
			sessionData.PendingConfirmCallback = null;
			ExtPlayer seller4 = sessionData.SellItemData.Seller;
			SessionData sessionData9 = (((object)seller4 != null) ? seller4.GetSessionData() : null);
			text = callback;
			if (text == null)
			{
				return;
			}
			switch (text.Length)
			{
			default:
				return;
			case 12:
			{
				char c = text[0];
				if ((uint)c <= 69u)
				{
					switch (c)
					{
					case 'E':
						if (text == "ETERNAL_DICE")
						{
							NeptuneEvo.Minigames.Dice.Controller.Cancel(player);
						}
						break;
					case 'B':
						if (text == "BUSINESS_BUY")
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelBuyBiz), 3000);
							if (seller4 == null || sessionData9 == null)
							{
								sessionData.SellItemData = new SellItemData();
								break;
							}
							Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelBuyBiz), 3000);
							sessionData9.SellItemData = new SellItemData();
							sessionData.SellItemData = new SellItemData();
						}
						break;
					}
					return;
				}
				if (c != 'I')
				{
					if (c != 'T' || !(text == "TRUCKER_RENT"))
					{
						return;
					}
					goto IL_3fb6;
				}
				if (!(text == "INVITED_FRAC"))
				{
					return;
				}
				goto IL_409b;
			}
			case 15:
				switch (text[0])
				{
				case 'E':
					if (text == "EXCHANGE_ACCEPT")
					{
						NeptuneEvo.Core.ExChangeProps.Controller.RefusalRequest(player);
					}
					break;
				case 'A':
					if (text == "AutoLombardSell")
					{
						sessionData.CarLombardSell = null;
					}
					break;
				}
				return;
			case 10:
				switch (text[0])
				{
				case 'S':
					break;
				case 'R':
					goto IL_3734;
				case 'H':
					goto IL_374a;
				case 'P':
					goto IL_3760;
				case 'M':
					goto IL_3776;
				default:
					return;
				}
				if (!(text == "SvalkaSell"))
				{
					return;
				}
				goto IL_3994;
			case 18:
				switch (text[1])
				{
				default:
					return;
				case 'u':
					if (text == "AutoLombardBuyback")
					{
						sessionData.LombardBuybackId = -1;
					}
					return;
				case 'c':
					if (!(text == "AcceptBankTransfer"))
					{
						if (!(text == "AcceptCashTransfer"))
						{
							return;
						}
						break;
					}
					BankTransferService.ClearPending(player);
					return;
				case 'e':
					if (!(text == "RejectCashTransfer"))
					{
						return;
					}
					break;
				}
				Selecting.RejectCashTransfer(player);
				return;
			case 7:
			{
				char c = text[0];
				if (c != 'B')
				{
					if (c != 'G')
					{
						if (c != 'W' || !(text == "Wedding"))
						{
							return;
						}
						break;
					}
					if (!(text == "GUN_LIC"))
					{
						return;
					}
					goto IL_3a03;
				}
				if (text == "BUY_CAR")
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelVeh), 3000);
					if (seller4 == null || sessionData9 == null)
					{
						sessionData.SellItemData = new SellItemData();
						return;
					}
					Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelVeh), 3000);
					sessionData9.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
				}
				return;
			}
			case 6:
				switch (text[0])
				{
				default:
					return;
				case 'P':
					break;
				case 'T':
					if (text == "TICKET")
					{
						FractionCommands.ticketConfirm(player, confirm: false);
					}
					return;
				}
				if (!(text == "PM_LIC"))
				{
					return;
				}
				goto IL_3a03;
			case 8:
				switch (text[0])
				{
				case 'F':
					if (text == "FUEL_CAR")
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelZapravka), 3000);
						if (seller4 == null || sessionData9 == null)
						{
							sessionData.SellItemData = new SellItemData();
							return;
						}
						Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelFuel), 3000);
						sessionData9.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
					}
					return;
				case 'P':
					if (text == "PAY_HEAL")
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelHeal), 3000);
						if (seller4 == null || sessionData9 == null)
						{
							sessionData.SellItemData = new SellItemData();
							return;
						}
						Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelHeal), 3000);
						sessionData9.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
					}
					return;
				case 'B':
					if (!(text == "BUS_RENT"))
					{
						return;
					}
					break;
				case 'R':
					if (!(text == "RENT_CAR"))
					{
						return;
					}
					break;
				case 'T':
					if (text == "TAXI_PAY")
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelPayBus), 3000);
						if (seller4 == null || sessionData9 == null)
						{
							sessionData.SellItemData = new SellItemData();
							return;
						}
						Notify.Send(seller4, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelPayBus), 3000);
						sessionData9.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
					}
					return;
				default:
					return;
				}
				goto IL_3fb6;
			case 9:
				switch (text[0])
				{
				default:
					return;
				case 'D':
				{
					if (!(text == "DICE_PLAY"))
					{
						return;
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelDice), 3000);
					ExtPlayer extPlayer = sessionData.DiceData?.Target;
					sessionData.DiceData = new DiceData();
					if (extPlayer != null)
					{
						SessionData sessionData10 = extPlayer.GetSessionData();
						if (sessionData10 != null)
						{
							sessionData10.DiceData = new DiceData();
						}
						Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelDice), 3000);
					}
					return;
				}
				case 'T':
					break;
				}
				if (!(text == "TAXI_RENT"))
				{
					return;
				}
				goto IL_3fb6;
			case 11:
				switch (text[0])
				{
				default:
					return;
				case 'R':
					if (text == "ROOM_INVITE")
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelHomeGo), 3000);
						if (seller4 == null || sessionData9 == null)
						{
							sessionData.SellItemData = new SellItemData();
							sessionData.PendingConfirmCallback = null;
							return;
						}
						Notify.Send(seller4, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelHomeGo), 3000);
						sessionData9.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
						sessionData.PendingConfirmCallback = null;
					}
					return;
				case 'I':
					break;
				}
				if (!(text == "INVITED_ORG"))
				{
					return;
				}
				goto IL_409b;
			case 26:
				if (text == "ETERNAL::ARRESTMENU:PLEDGE")
				{
					sessionData.Pledge = 0;
				}
				return;
			case 14:
				if (!(text == "CAR_SELL_TOGOV"))
				{
					return;
				}
				goto IL_3994;
			case 19:
				if (text == "CONFIRM_HOUSE_TRADE")
				{
					NeptuneEvo.Chars.Repository.TradeHouseConfirmed(player, toggled: false);
				}
				return;
			case 23:
				if (text == "ChangeAutoNumberConfirm")
				{
					NeptuneEvo.Chars.Repository.ChangeAutoNumberConfirm(player, toggled: false);
				}
				return;
			case 4:
				if (!(text == "Boda"))
				{
					return;
				}
				break;
			case 5:
			case 13:
			case 16:
			case 17:
			case 20:
			case 21:
			case 22:
			case 24:
			case 25:
				return;
				IL_409b:
				sessionData.InviteData = new InviteData();
				return;
				IL_3734:
				if (text == "REPAIR_CAR")
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelRepairVeh), 3000);
					if (seller4 == null || sessionData9 == null)
					{
						sessionData.SellItemData = new SellItemData();
						return;
					}
					Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelRepairVeh), 3000);
					sessionData9.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
				}
				return;
				IL_3760:
				if (text == "PAY_MEDKIT")
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelMedkit), 3000);
					if (seller4 == null || sessionData9 == null)
					{
						sessionData.SellItemData = new SellItemData();
						return;
					}
					Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelMedkit), 3000);
					sessionData9.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
				}
				return;
				IL_3fb6:
				VehicleManager.WarpPlayerOutOfVehicle(player);
				return;
				IL_3994:
				sessionData.CarSellGov = null;
				sessionData.CarSellGovKind = CarSellGovKind.None;
				return;
				IL_3776:
				if (!(text == "MOWER_RENT"))
				{
					return;
				}
				goto IL_3fb6;
				IL_3a03:
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucCancelBuyLic), 3000);
				if (seller4 == null || sessionData9 == null)
				{
					sessionData.SellItemData = new SellItemData();
					return;
				}
				Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelBuyLic), 3000);
				sessionData9.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
				IL_374a:
				if (text == "HOUSE_SELL")
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelBuyHome), 3000);
					if (seller4 == null || sessionData9 == null)
					{
						sessionData.SellItemData = new SellItemData();
						return;
					}
					Notify.Send(seller4, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCancelBuyHome), 3000);
					sessionData9.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
				}
				return;
			}
			sessionData.WeddingData = null;
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_DialogCallback Exception: " + ex.ToString());
		}
	}
}
