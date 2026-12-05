using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Stocks : Script
{
	private static int _moneyAttemptSeq;

	public static int MaxCargobobMats = 10000;

	public static int CargobobMats = MaxCargobobMats;

	public static Dictionary<int, Vector3> stockCoords = new Dictionary<int, Vector3>
	{
		{
			1,
			new Vector3(-244.46977, -1493.98, 32.63961)
		},
		{
			2,
			new Vector3(-72.41129, -1812.4315, 26.641668)
		},
		{
			3,
			new Vector3(960.78125, -1854.7251, 35.236236)
		},
		{
			4,
			new Vector3(1041.4584, -2551.8289, 28.002504)
		},
		{
			5,
			new Vector3(479.05032, -1318.087, 28.903041)
		},
		{
			6,
			new Vector3()
		},
		{
			7,
			new Vector3()
		},
		{
			8,
			new Vector3()
		},
		{
			9,
			new Vector3()
		},
		{
			10,
			new Vector3(1402.818, 1154.9333, 114.3)
		},
		{
			11,
			new Vector3(-1515.2659, 112.86739, 46.667434)
		},
		{
			12,
			new Vector3(-2953.5757, 43.640083, 7.6445767)
		},
		{
			13,
			new Vector3(-1883.8257, 2056.7659, 136.47971)
		},
		{
			14,
			new Vector3()
		},
		{
			15,
			new Vector3()
		},
		{
			16,
			new Vector3(976.768738, -103.651985, 73.725174)
		},
		{
			17,
			new Vector3(2039.182, 2934.093, -63.02208)
		},
		{
			18,
			new Vector3()
		}
	};

	public static Dictionary<int, Vector3> matsCoords = new Dictionary<int, Vector3>
	{
		{
			1,
			new Vector3(-244.7232, -1536.6584, 30.54759)
		},
		{
			2,
			new Vector3(-67.937775, -1836.2489, 25.880058)
		},
		{
			3,
			new Vector3(994.9304, -1859.0269, 29.886084)
		},
		{
			4,
			new Vector3(1045.1519, -2505.3064, 27.366106)
		},
		{
			5,
			new Vector3(477.73477, -1379.0939, 28.45173)
		},
		{
			6,
			new Vector3(-633.5325, -74.0309, 39.304416)
		},
		{
			7,
			new Vector3(448.07755, -1015.6251, 29.195836)
		},
		{
			8,
			new Vector3(1149.6564, -1581.4115, 33.600802)
		},
		{
			9,
			new Vector3(2489.902, -436.6158, 92.992935)
		},
		{
			10,
			new Vector3(1413.687, 1118.036, 112.838)
		},
		{
			11,
			new Vector3(-1542.5757, 101.40306, 55.756420000000006)
		},
		{
			12,
			new Vector3(-2958.7537, 36.529293, 10.487742)
		},
		{
			13,
			new Vector3(-1927.8329, 2061.919, 139.71606)
		},
		{
			14,
			new Vector3(-2455.4917, 2984.853, 31.810383)
		},
		{
			15,
			new Vector3()
		},
		{
			16,
			new Vector3(977.1458, -132.7649, 72.84191)
		},
		{
			17,
			new Vector3(-203.054, -576.0139, 33.46199)
		},
		{
			18,
			SheriffLocations.MatsUnload.Position
		}
	};

	public static int maxMats(ExtVehicle vehicle)
	{
		if (!(vehicle == null))
		{
			return MaterialSupplyRules.VehicleCapacity(vehicle);
		}
		return 0;
	}

	public static int GetMaxStock(int id)
	{
		int num = 0;
		switch (id)
		{
		case 1:
		case 2:
		case 3:
		case 4:
		case 5:
		case 10:
		case 11:
		case 12:
		case 13:
		case 16:
			return 2000000;
		case 17:
			return 2000000;
		case 6:
			return 2000000;
		case 7:
		case 9:
		case 18:
			return 2000000;
		case 14:
			return 4000000;
		default:
			return 2000000;
		}
	}

	public static async Task inputStocks(ExtPlayer player, int where, string action, int amount)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await inputStocks(live, where, action, amount).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3524) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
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
			FractionData fractionData = player.GetFractionData();
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (where == 0 && (action == "take_stock" || action == "put_stock") && (sessionData.SelectData.SelectedStock == "mats" || sessionData.SelectData.SelectedStock == "technical" || (fractionData != null && MaterialSupplyRules.IsMajesticFraction(fractionData.Id) && sessionData.SelectData.SelectedStock == "medkits")))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Материалы перевозятся в грузовом транспорте или в ящиках в руках.", 4000);
				return;
			}
			if (fractionData == null || (organizationMemberData != null && sessionData.IsOrgStockActive))
			{
				if (where == 0)
				{
					await NeptuneEvo.Organizations.Manager.inputStocks(player, action, amount).ConfigureAwait(continueOnCapturedContext: false);
				}
				return;
			}
			if (MaterialSupplyRules.IsMajesticFraction(fractionData.Id))
			{
				string key;
				if (where != 0)
				{
					if (action.EndsWith("_mats", StringComparison.Ordinal))
					{
						key = "mats";
					}
					else if (action.EndsWith("_medkits", StringComparison.Ordinal))
					{
						key = "medkits";
					}
					else
					{
						key = (action.EndsWith("_technical", StringComparison.Ordinal) ? "technical" : null);
					}
				}
				else
				{
					key = sessionData.SelectData.SelectedStock;
				}
				string materialType = MaterialSupplyRules.StockType(key);
				if (materialType != null)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						int num2 = ((where == 0) ? fractionData.Id : sessionData.OnFracStock);
						FractionData fractionData3 = Manager.GetFractionData(num2);
						if (fractionData3 != null && MaterialSupplyRules.IsMajesticFraction(num2) && sessionData.OnFracStock == num2 && fractionData3.IsOpenStock && !sessionData.DeathData.InDeath && !sessionData.CuffedData.Cuffed && player.IsFractionAccess(RankToAccess.TakeStock, notify: false))
						{
							bool flag3 = action == "put_stock" || action.StartsWith("unload_", StringComparison.Ordinal);
							if (flag3 || MaterialSupplyRules.CanTakeMaterial(player, materialType))
							{
								Vector3 value;
								if (where == 0)
								{
									MaterialCargoStore.Transfer(player, num2, $"char_{characterData.UUID}", "inventory", MaterialSupplyRules.Resource(materialType), amount, flag3, 35);
								}
								else if (player.IsInVehicle && player.VehicleSeat == 0 && matsCoords.TryGetValue(num2, out value) && !(player.Position.DistanceTo(value) > 10f))
								{
									ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
									VehicleLocalData vehicleLocalData2 = (((object)extVehicle2 != null) ? extVehicle2.GetVehicleLocalData() : null);
									if (!(extVehicle2 == null) && vehicleLocalData2 != null && (vehicleLocalData2.CanMats || (materialType == "medical" && vehicleLocalData2.CanMedKits)) && (fractionData.Id == num2 || (flag3 && fractionData.Id == 14 && NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(num2))))
									{
										MaterialCargoStore.Transfer(player, num2, VehicleManager.GetVehicleToInventory(vehicleLocalData2.NumberPlate ?? extVehicle2.NumberPlate), "vehicle", MaterialSupplyRules.Resource(materialType), amount, flag3, vMain.GetMaxSlots(extVehicle2));
									}
								}
							}
						}
					}, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3563).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
			}
			string playerName = player.GetName();
			if (string.IsNullOrEmpty(playerName))
			{
				playerName = sessionData.Name ?? "";
			}
			int playerId = 0;
			bool inVehicle = false;
			ExtVehicle stockVehicle = null;
			uint stockVehicleModel = 0u;
			string stockVehiclePlate = "";
			int stockMatsCap = 0;
			int stockMaxSlots = 0;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (string.IsNullOrEmpty(playerName))
				{
					playerName = player.Name ?? "";
				}
				playerId = player.Value;
				inVehicle = player.IsInVehicle;
				if (inVehicle)
				{
					stockVehicle = ExtVehicle.FromVehicle(player.Vehicle);
					if (stockVehicle == null)
					{
						inVehicle = false;
					}
					else
					{
						stockVehicleModel = stockVehicle.Model;
						VehicleLocalData vehicleLocalData2 = stockVehicle.GetVehicleLocalData();
						stockVehiclePlate = ((vehicleLocalData2 != null && !string.IsNullOrEmpty(vehicleLocalData2.NumberPlate) && vehicleLocalData2.NumberPlate != "null") ? vehicleLocalData2.NumberPlate : (stockVehicle.NumberPlate ?? ""));
						stockMatsCap = maxMats(stockVehicle);
						stockMaxSlots = vMain.GetMaxSlots(stockVehicle);
					}
				}
			}, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3601).ConfigureAwait(continueOnCapturedContext: false);
			if (where == 0)
			{
				object stockLockObj = Manager.GetStockLock(fractionData.Id);
				bool stockLockHeld = false;
				try
				{
					Monitor.Enter(stockLockObj, ref stockLockHeld);
					string text = action;
					string item;
					long stockContains;
					long playerHave;
					if (!(text == "put_stock"))
					{
						if (!(text == "take_stock"))
						{
							return;
						}
						item = sessionData.SelectData.SelectedStock ?? "";
						stockContains = 0L;
						playerHave = 0L;
						switch (item)
						{
						case "mats":
							if (!player.IsFractionAccess(RankToAccess.TakeMats))
							{
								return;
							}
							stockContains = fractionData.Materials;
							playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Material);
							if (playerHave + amount > NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Material].Stack)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InventoryFilled), 3000);
								return;
							}
							break;
						case "drugs":
							if (!player.IsFractionAccess(RankToAccess.TakeDrugs))
							{
								return;
							}
							stockContains = fractionData.Drugs;
							playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Drugs);
							if (playerHave + amount > 50)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InventoryFilled), 3000);
								return;
							}
							break;
						case "money":
							if (!player.IsFractionAccess(RankToAccess.TakeMoney))
							{
								return;
							}
							stockContains = fractionData.Money;
							playerHave = characterData.Money;
							break;
						case "medkits":
							if (!player.IsFractionAccess(RankToAccess.TakeMedkits))
							{
								return;
							}
							stockContains = fractionData.MedKits;
							playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.HealthKit);
							break;
						}
						if (stockContains < amount)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseEmptyNet), 3000);
							return;
						}
						switch (item)
						{
						case "mats":
							if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Material, amount) != 0)
							{
								return;
							}
							if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Material, amount) == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
								return;
							}
							fractionData.Materials -= amount;
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.TakeMats, amount));
							Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakenMats, playerName, playerId, amount), inChat: true);
							break;
						case "drugs":
							if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Drugs, amount) != 0)
							{
								return;
							}
							if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Drugs, amount) == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
								return;
							}
							fractionData.Drugs -= amount;
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.TakeNarko, amount));
							Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakenDrugs, playerName, playerId, amount), inChat: true);
							break;
						case "money":
						{
							if (stockLockHeld)
							{
								Monitor.Exit(stockLockObj);
								stockLockHeld = false;
							}
							SemaphoreSlim gate = TreasuryBalance.FractionGate(fractionData.Id);
							await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
							bool flag = false;
							try
							{
								if (fractionData.Money < amount)
								{
									await StockNotifyAsync(NotifyType.Error, LangFunc.GetText(LangType.Ru, DataName.WarehouseEmptyNet));
									return;
								}
								long next = fractionData.Money;
								long before = next - amount;
								flag = await EconomyGrants.CreditCharacterAsync(EconomyRewardTicks.BuildReceiptKey("fraction", "stock_take", characterData.UUID, characterData.UUID, $"frac:{fractionData.Id}:amt:{amount}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "fraction", "stock_take", characterData.UUID, amount, "takeStock", null, requireFunds: false, TreasuryBalance.SetFraction(fractionData.Id, before)).ConfigureAwait(continueOnCapturedContext: false);
								if (flag)
								{
									fractionData.Money = TreasuryBalance.Merge(fractionData.Money, next, before);
								}
							}
							finally
							{
								gate.Release();
							}
							if (!flag)
							{
								await StockNotifyAsync(NotifyType.Error, "Не удалось выдать средства");
								return;
							}
							int takeFracId = fractionData.Id;
							int takeAmount = amount;
							int takeUuid = characterData.UUID;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
								{
									GameLog.Money($"frac({takeFracId})", $"player({takeUuid})", takeAmount, "takeStock");
									NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(value, FractionLogsType.TakeMoney, LangFunc.GetText(LangType.Ru, DataName.TakeMoney, Wallet.Format(takeAmount)), BalanceLogKind.StockOut);
									Manager.sendFractionMessage(takeFracId, LangFunc.GetText(LangType.Ru, DataName.FTakenMoney, playerName, playerId, Wallet.Format(takeAmount)), inChat: true);
								}
							}, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3905).ConfigureAwait(continueOnCapturedContext: false);
							break;
						}
						case "medkits":
							if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit, amount) != 0)
							{
								return;
							}
							if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit, amount) == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
								return;
							}
							fractionData.MedKits -= amount;
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.TakeHealthkits, amount));
							Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakenHealthKits, playerName, playerId, amount), inChat: true);
							break;
						}
						GameLog.Stock(fractionData.Id, characterData.UUID, playerName, item, amount, "out");
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseLeft, stockContains - amount, playerHave + amount), 3000);
						fractionData.UpdateLabel();
						return;
					}
					item = sessionData.SelectData.SelectedStock ?? "";
					stockContains = 0L;
					playerHave = 0L;
					switch (item)
					{
					case "mats":
					{
						stockContains = fractionData.Materials;
						int maxStock = GetMaxStock(fractionData.Id);
						if (stockContains + amount > maxStock)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseTooMuch), 3000);
							return;
						}
						playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Material);
						break;
					}
					case "drugs":
						stockContains = fractionData.Drugs;
						if (stockContains + amount > 10000)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NarkoWarehouseTooMuch), 3000);
							return;
						}
						playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Drugs);
						break;
					case "money":
						stockContains = fractionData.Money;
						playerHave = characterData.Money;
						break;
					case "medkits":
						stockContains = fractionData.MedKits;
						playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.HealthKit);
						break;
					}
					if (playerHave < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
						return;
					}
					switch (item)
					{
					case "mats":
						fractionData.Materials += amount;
						FractionContractsHelper.TryBumpFromGameplay(fractionData, "supply", amount);
						NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Material, amount);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.TakenMats, amount));
						Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FGetMats, playerName, playerId, amount), inChat: true);
						break;
					case "drugs":
						fractionData.Drugs += amount;
						NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Drugs, amount);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.TakenDrugs, amount));
						Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FGetDurgs, playerName, playerId, amount), inChat: true);
						break;
					case "money":
					{
						string putOp = EconomyOperationKeys.ForAttempt("fraction", "stock_put", characterData.UUID, $"frac:{fractionData.Id}:amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						if (stockLockHeld)
						{
							Monitor.Exit(stockLockObj);
							stockLockHeld = false;
						}
						SemaphoreSlim gate = TreasuryBalance.FractionGate(fractionData.Id);
						await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
						bool flag2;
						try
						{
							long before = fractionData.Money;
							long next = before + amount;
							flag2 = await EconomyMoneyDebit.TryDebitCharacterAsync(player, putOp, "fraction", "stock_put", amount, "putStock", null, TreasuryBalance.SetFraction(fractionData.Id, next)).ConfigureAwait(continueOnCapturedContext: false);
							if (flag2)
							{
								fractionData.Money = TreasuryBalance.Merge(fractionData.Money, before, next);
							}
						}
						finally
						{
							gate.Release();
						}
						if (!flag2)
						{
							await StockNotifyAsync(NotifyType.Error, LangFunc.GetText(LangType.Ru, DataName.NoCoins));
							return;
						}
						int putFracId = fractionData.Id;
						int putAmount = amount;
						int putUuid = characterData.UUID;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
							{
								GameLog.Money($"player({putUuid})", $"frac({putFracId})", putAmount, "putStock");
								NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(value, FractionLogsType.TakeMoney, LangFunc.GetText(LangType.Ru, DataName.TakenMoney, Wallet.Format(putAmount)), BalanceLogKind.StockIn);
								Manager.sendFractionMessage(putFracId, LangFunc.GetText(LangType.Ru, DataName.FGetMoney, playerName, playerId, Wallet.Format(putAmount)), inChat: true);
							}
						}, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3771).ConfigureAwait(continueOnCapturedContext: false);
						break;
					}
					case "medkits":
						fractionData.MedKits += amount;
						NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit, amount);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.TakenHealthkits, amount));
						Manager.sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FGetHealthKits, playerName, playerId, amount), inChat: true);
						break;
					}
					GameLog.Stock(fractionData.Id, characterData.UUID, playerName, item, amount, "in");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseLeft, stockContains + amount, playerHave - amount), 3000);
					fractionData.UpdateLabel();
				}
				finally
				{
					if (stockLockHeld)
					{
						Monitor.Exit(stockLockObj);
					}
				}
				return;
			}
			if (!inVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			ExtVehicle extVehicle = stockVehicle;
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (!vehicleLocalData.CanMats && !vehicleLocalData.CanDrugs && !vehicleLocalData.CanMedKits)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoving), 3000);
				return;
			}
			int onFracStock = sessionData.OnFracStock;
			FractionData fractionData2 = Manager.GetFractionData(onFracStock);
			if (fractionData2 == null)
			{
				return;
			}
			switch (action)
			{
			case "load_mats":
				if (!vehicleLocalData.CanMats)
				{
					break;
				}
				if (onFracStock != 14 && fractionData.Id != onFracStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(sessionData.OnFracStock)), 3000);
				}
				else
				{
					if (onFracStock != 14 && !player.IsFractionAccess(RankToAccess.TakeStock))
					{
						break;
					}
					if (stockVehicleModel == 4244420235u)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ThisVehNoMatsHere), 3000);
						break;
					}
					if (fractionData2.Materials < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SkaldNoMats), 3000);
						break;
					}
					int num = ((stockMatsCap > 0) ? stockMatsCap : 600);
					int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), ItemId.Material);
					if (countItem + amount > num)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LimitOnlyMats, num - countItem), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Material, amount, "", stack: true, stockMaxSlots) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData2.Materials -= amount;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLoadedMat), 3000);
					fractionData2.UpdateLabel();
					GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "mats", amount, "out");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.ZagruzilMatsSoSklad, Manager.GetName(onFracStock), amount));
				}
				break;
			case "unload_mats":
			{
				if (!vehicleLocalData.CanMats)
				{
					break;
				}
				int fractionId = player.GetFractionId();
				if (fractionId == 14)
				{
					if (!Manager.GovIds.Contains(onFracStock))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(onFracStock)), 3000);
						break;
					}
				}
				else if (fractionId != onFracStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(onFracStock)), 3000);
					break;
				}
				if (!fractionData2.IsOpenStock && onFracStock != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
					break;
				}
				int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Material);
				if (countToLacationItem < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InCarMats, countToLacationItem), 3000);
					break;
				}
				int maxStock2 = GetMaxStock(onFracStock);
				if (fractionData2.Materials + amount > maxStock2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseTooMuch), 3000);
					break;
				}
				if (stockVehicleModel == 4244420235u && onFracStock != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OnlyZankudo), 3000);
					break;
				}
				NeptuneEvo.Chars.Repository.Remove(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Material, amount);
				fractionData2.Materials += amount;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLoadedMats), 3000);
				fractionData2.UpdateLabel();
				GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "mats", amount, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedMats, Manager.GetName(onFracStock), amount));
				player.AddTableScore(TableTaskId.Item16);
				CheckAndRemovePostavkaStatus(extVehicle);
				break;
			}
			case "load_drugs":
				if (!vehicleLocalData.CanDrugs)
				{
					break;
				}
				if (fractionData.Id != onFracStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(sessionData.OnFracStock)), 3000);
				}
				else
				{
					if (!player.IsFractionAccess(RankToAccess.TakeStock))
					{
						break;
					}
					if (fractionData2.Drugs < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorNarkoSklad), 3000);
						break;
					}
					int countToLacationItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), ItemId.Drugs);
					if (countToLacationItem >= stockMaxSlots * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarMaxDrugs), 3000);
						break;
					}
					if (countToLacationItem + amount > stockMaxSlots * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InCarSpace, stockMaxSlots * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack - countToLacationItem), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Drugs, amount, "", stack: true, stockMaxSlots) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData2.Drugs -= amount;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LoadDrugs), 3000);
					fractionData2.UpdateLabel();
					GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "drugs", amount, "out");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.LloadedDrugs, Manager.GetName(onFracStock), amount));
				}
				break;
			case "unload_drugs":
			{
				int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Drugs);
				if (countToLacationItem < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoDrugs), 3000);
					break;
				}
				if (fractionData2.Drugs + amount > 10000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NarkoWarehouseTooMuch), 3000);
					break;
				}
				NeptuneEvo.Chars.Repository.Remove(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.Drugs, amount);
				fractionData2.Drugs += amount;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.UnloadedDrugs), 3000);
				fractionData2.UpdateLabel();
				GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "drugs", amount, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.LoadedDrugs, Manager.GetName(onFracStock), amount));
				player.AddTableScore(TableTaskId.Item33);
				CheckAndRemovePostavkaStatus(extVehicle);
				break;
			}
			case "load_medkits":
				if (vehicleLocalData.CanMedKits)
				{
					if (fractionData.Id != onFracStock)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(sessionData.OnFracStock)), 3000);
						break;
					}
					if (!sessionData.WorkData.OnDuty)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
						break;
					}
					if (fractionData2.MedKits < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorAptekasSklad), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), ItemId.HealthKit) + amount > stockMaxSlots)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorMedAmount), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.HealthKit, amount, "", stack: true, stockMaxSlots) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData.MedKits -= amount;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LoadAptekas), 3000);
					fractionData.UpdateLabel();
					GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "medkits", amount, "out");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedAptekasFromSklad, Manager.GetName(onFracStock), amount));
				}
				break;
			case "unload_medkits":
				if (NeptuneEvo.Chars.Repository.getCountToLacationItem(VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.HealthKit) < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoMedkits), 3000);
					break;
				}
				if (onFracStock == 8)
				{
					if (fractionData2.MedKits + amount > 1500)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SkladNoApteka), 3000);
						break;
					}
				}
				else if (fractionData2.MedKits + amount > 1000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SkladNoApteka), 3000);
					break;
				}
				NeptuneEvo.Chars.Repository.Remove(null, VehicleManager.GetVehicleToInventory(stockVehiclePlate), "vehicle", ItemId.HealthKit, amount);
				fractionData2.MedKits += amount;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.UnloadedAptekas), 3000);
				player.AddTableScore(TableTaskId.Item22);
				fractionData2.UpdateLabel();
				GameLog.Stock(fractionData.Id, characterData.UUID, playerName, "medkits", amount, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedAptekas, Manager.GetName(onFracStock), amount));
				CheckAndRemovePostavkaStatus(extVehicle);
				break;
			}
			async Task StockNotifyAsync(NotifyType type, string msg, int duration = 3000)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.IsPlayerTaskAlive(playerId) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
					{
						Notify.Send(value, type, NotifyPosition.BottomCenter, msg, duration);
					}
				}, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3625).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("inputStocks Exception: " + ex.ToString());
		}
	}

	public static void RefreshPostavkaStatus(ExtVehicle vehicle)
	{
		CheckAndRemovePostavkaStatus(vehicle);
	}

	private static void CheckAndRemovePostavkaStatus(ExtVehicle vehicle)
	{
		try
		{
			if (vehicle == null)
			{
				return;
			}
			if (Thread.CurrentThread.Name != "Main")
			{
				Trigger.SetMainTask(() =>
				{
					CheckAndRemovePostavkaStatus(vehicle);
				}, "CheckAndRemovePostavkaStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 4201);
			}
			else if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false) && !NeptuneEvo.Fractions.SupplyCombat.Repository.HasSupplyCargo(vehicle))
			{
				ForceClearPostavkaStatus(vehicle);
			}
		}
		catch (Exception arg)
		{
			Manager.Log.Write($"CheckAndRemovePostavkaStatus Exception: {arg}");
		}
	}

	private static void ForceClearPostavkaStatus(ExtVehicle vehicle)
	{
		if (!(vehicle == null))
		{
			NeptuneEvo.Fractions.SupplyCombat.Repository.OnPostavkaStatusCleared(vehicle);
		}
	}

	public static int inputStocksVZH(ExtPlayer player, string action, int amount)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return 0;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return 0;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return 0;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return 0;
			}
			if (!vehicleLocalData.CanMats && !vehicleLocalData.CanDrugs && !vehicleLocalData.CanMedKits)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoving), 3000);
				return 0;
			}
			int onFracStock = sessionData.OnFracStock;
			FractionData fractionData = Manager.GetFractionData(onFracStock);
			if (fractionData == null)
			{
				return 0;
			}
			if (MaterialSupplyRules.IsMajesticFraction(onFracStock) && (action == "unload_mats" || action == "unload_medkits"))
			{
				if (action == "unload_mats")
				{
					MaterialCargoStore.Unload(player);
				}
				return 0;
			}
			string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicleLocalData.NumberPlate ?? "");
			string name = player.GetName();
			switch (action)
			{
			case "unload_mats":
			{
				if (!vehicleLocalData.CanMats)
				{
					return 0;
				}
				int fractionId = player.GetFractionId();
				if (fractionId == 14)
				{
					if (!Manager.GovIds.Contains(onFracStock))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(onFracStock)), 3000);
						return 0;
					}
				}
				else if (fractionId != onFracStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(onFracStock)), 3000);
					return 0;
				}
				if (!fractionData.IsOpenStock && onFracStock != 14)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
					return 0;
				}
				int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(vehicleToInventory, "vehicle", ItemId.Material);
				if (countToLacationItem < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InCarMats, countToLacationItem), 3000);
					return 0;
				}
				int maxStock = GetMaxStock(onFracStock);
				int num = Math.Min(amount, Math.Max(0, maxStock - fractionData.Materials));
				if (num <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseTooMuch), 3000);
					return 0;
				}
				NeptuneEvo.Chars.Repository.Remove(null, vehicleToInventory, "vehicle", ItemId.Material, num);
				fractionData.Materials += num;
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "mats", num, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedMats, Manager.GetName(onFracStock), num));
				player.AddTableScore(TableTaskId.Item16);
				return num;
			}
			case "unload_drugs":
			{
				int countToLacationItem = NeptuneEvo.Chars.Repository.getCountToLacationItem(vehicleToInventory, "vehicle", ItemId.Drugs);
				if (countToLacationItem < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoDrugs), 3000);
					return 0;
				}
				int num = Math.Min(amount, Math.Max(0, 10000 - fractionData.Drugs));
				if (num <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NarkoWarehouseTooMuch), 3000);
					return 0;
				}
				NeptuneEvo.Chars.Repository.Remove(null, vehicleToInventory, "vehicle", ItemId.Drugs, num);
				fractionData.Drugs += num;
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "drugs", num, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.LoadedDrugs, Manager.GetName(onFracStock), num));
				player.AddTableScore(TableTaskId.Item33);
				CheckAndRemovePostavkaStatus(extVehicle);
				return num;
			}
			case "unload_medkits":
				if (NeptuneEvo.Chars.Repository.getCountToLacationItem(vehicleToInventory, "vehicle", ItemId.HealthKit) < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoMedkits), 3000);
					return 0;
				}
				NeptuneEvo.Chars.Repository.Remove(null, vehicleToInventory, "vehicle", ItemId.HealthKit, amount);
				fractionData.MedKits += amount;
				player.AddTableScore(TableTaskId.Item22);
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "medkits", amount, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedAptekas, Manager.GetName(onFracStock), amount));
				CheckAndRemovePostavkaStatus(extVehicle);
				return amount;
			case "Hummer_unload_mats":
			{
				int maxStock = GetMaxStock(onFracStock);
				int num = Math.Min(amount, Math.Max(0, maxStock - fractionData.Materials));
				if (num <= 0)
				{
					return 0;
				}
				fractionData.Materials += num;
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "mats", num, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedMats, Manager.GetName(onFracStock), num));
				player.AddTableScore(TableTaskId.Item16);
				return num;
			}
			case "Hummer_unload_drugs":
			{
				int num = Math.Min(amount, Math.Max(0, 10000 - fractionData.Drugs));
				if (num <= 0)
				{
					return 0;
				}
				fractionData.Drugs += num;
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "drugs", num, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeDrugs, LangFunc.GetText(LangType.Ru, DataName.LoadedDrugs, Manager.GetName(onFracStock), num));
				player.AddTableScore(TableTaskId.Item33);
				return num;
			}
			case "Hummer_unload_medkits":
				if (amount <= 0)
				{
					return 0;
				}
				fractionData.MedKits += amount;
				player.AddTableScore(TableTaskId.Item22);
				fractionData.UpdateLabel();
				GameLog.Stock(onFracStock, characterData.UUID, name, "medkits", amount, "in");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.LoadedAptekas, Manager.GetName(onFracStock), amount));
				return amount;
			default:
				return 0;
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("inputStocksVZH Exception: " + ex.ToString());
			return 0;
		}
	}

	[Interaction(ColShapeEnums.FractionStock, false, false)]
	public static void OnFractionStock(ExtPlayer player, int fractionId, int list)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			sessionData.OnFracStock = fractionId;
			switch (list)
			{
			case 1:
				MaterialCarryService.InteractStock(player, fractionId);
				break;
			case 2:
			{
				if (sessionData.OnFracStock == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotOnSkladPoint), 3000);
					break;
				}
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null)
				{
					break;
				}
				int id = fractionData.Id;
				if (id == 14)
				{
					if (!Manager.GovIds.Contains(sessionData.OnFracStock))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(sessionData.OnFracStock)), 3000);
						break;
					}
				}
				else if (id != sessionData.OnFracStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(sessionData.OnFracStock)), 3000);
					break;
				}
				if (!fractionData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
				}
				else
				{
					OpenFracStockMenu(player);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("interactPressed Exception: " + ex.ToString());
		}
	}

	public static async Task SaveFractions(ServerBD db)
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		int[] array = await Trigger.RunOnMainThreadAsync(() => Manager.Fractions.Keys.ToArray(), cancellationToken, "SaveFractions", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 4448).ConfigureAwait(continueOnCapturedContext: false);
		List<Exception> failures = new List<Exception>();
		int[] array2 = array;
		foreach (int fractionId in array2)
		{
			cancellationToken.ThrowIfCancellationRequested();
			SemaphoreSlim gate = TreasuryBalance.FractionGate(fractionId);
			await gate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				global::Database.Fractions snapshot = await Trigger.RunOnMainThreadAsync(() =>
				{
					FractionData fractionData = Manager.GetFractionData(fractionId);
					Dictionary<bool, List<FractionSetData>> value;
					return (fractionData == null) ? null : new global::Database.Fractions
					{
						Id = fractionId,
						Drugs = fractionData.Drugs,
						Money = Math.Max(0L, fractionData.Money),
						Mats = fractionData.Materials,
						Medkits = fractionData.MedKits,
						TechnicalMaterials = fractionData.TechnicalMaterials,
						Coalore = fractionData.CoalOre,
						Ironore = fractionData.IronOre,
						Sulfurore = fractionData.SulfurOre,
						Preciousore = fractionData.PreciousOre,
						Lastserial = WeaponRepository.FractionsLastSerial[fractionId],
						Isopen = Convert.ToSByte(fractionData.IsOpenStock),
						IsCraftEnabled = Convert.ToSByte(fractionData.IsCraftEnabled),
						CraftAccess = CraftAccessPersistence.SerializeMatrix(fractionData.CraftAccessMatrix),
						Isopengunstock = Convert.ToSByte(fractionData.IsOpenGunStock),
						Fuellimit = fractionData.FuelLimit,
						Fuelleft = fractionData.FuelLeft,
						Clothingsets = (FractionClothingSets.FractionSets.TryGetValue((NeptuneEvo.Fractions.Models.Fractions)fractionId, out value) ? JsonConvert.SerializeObject(value) : string.Empty)
					};
				}, cancellationToken, "SaveFractions", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 4457).ConfigureAwait(continueOnCapturedContext: false);
				if (snapshot == null)
				{
					goto end_IL_01a1;
				}
				await db.Fractions.Where((global::Database.Fractions f) => f.Id == snapshot.Id).Set((global::Database.Fractions f) => f.Drugs, snapshot.Drugs).Set((global::Database.Fractions f) => f.Money, snapshot.Money)
					.Set((global::Database.Fractions f) => f.Mats, snapshot.Mats)
					.Set((global::Database.Fractions f) => f.Medkits, snapshot.Medkits)
					.Set((global::Database.Fractions f) => f.TechnicalMaterials, snapshot.TechnicalMaterials)
					.Set((global::Database.Fractions f) => f.Coalore, snapshot.Coalore)
					.Set((global::Database.Fractions f) => f.Ironore, snapshot.Ironore)
					.Set((global::Database.Fractions f) => f.Sulfurore, snapshot.Sulfurore)
					.Set((global::Database.Fractions f) => f.Preciousore, snapshot.Preciousore)
					.Set((global::Database.Fractions f) => f.Lastserial, snapshot.Lastserial)
					.Set((global::Database.Fractions f) => f.Isopen, snapshot.Isopen)
					.Set((global::Database.Fractions f) => f.IsCraftEnabled, snapshot.IsCraftEnabled)
					.Set((global::Database.Fractions f) => f.CraftAccess, snapshot.CraftAccess)
					.Set((global::Database.Fractions f) => f.Isopengunstock, snapshot.Isopengunstock)
					.Set((global::Database.Fractions f) => f.Fuellimit, snapshot.Fuellimit)
					.Set((global::Database.Fractions f) => f.Fuelleft, snapshot.Fuelleft)
					.Set((global::Database.Fractions f) => f.Clothingsets, snapshot.Clothingsets)
					.UpdateAsync(cancellationToken)
					.ConfigureAwait(continueOnCapturedContext: false);
				continue;
				end_IL_01a1:;
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex2)
			{
				Manager.Log.Write($"saveStocksDic Foreach Exception frac={fractionId}: {ex2}");
				failures.Add(ex2);
				continue;
			}
			finally
			{
				gate.Release();
			}
		}
		if (failures.Count > 0)
		{
			throw new AggregateException("Fraction stock persistence failed", failures);
		}
		Manager.Log.Write("Stocks has been saved to DB", nLog.Type.Success);
	}

	public static async Task SaveFractionClothingSets(int fractionId)
	{
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			await db.Fractions.Where((global::Database.Fractions f) => f.Id == fractionId).Set((global::Database.Fractions f) => f.Clothingsets, FractionClothingSets.FractionSets.ContainsKey((NeptuneEvo.Fractions.Models.Fractions)fractionId) ? JsonConvert.SerializeObject(FractionClothingSets.FractionSets[(NeptuneEvo.Fractions.Models.Fractions)fractionId]) : string.Empty).UpdateAsync();
		}
		catch (Exception ex)
		{
			Manager.Log.Write("SaveFractionClothingSets Exception: " + ex.ToString());
		}
	}

	[CustomEvent("openWeaponStock")]
	public static void Event_openWeaponsStock(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				int fractionId = player.GetFractionId();
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (fractionId == 0 || (organizationMemberData != null && sessionData.IsOrgStockActive))
				{
					NeptuneEvo.Organizations.Manager.OpenWeaponStock(player);
				}
				else if (fractionId > 0 && sessionData.OnFracStock != 0 && fractionId == sessionData.OnFracStock && player.IsFractionAccess(RankToAccess.OpenWeaponStock))
				{
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", fractionId.ToString(), 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				}
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("Event_openWeaponsStock Exception: " + ex.ToString());
		}
	}

	public static void OpenFracGarageMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			bool flag = MaterialSupplyRules.IsMajesticFraction(sessionData.OnFracStock);
			ClientEvents.matsOpen(player, !vehicleLocalData.CanDrugs, vehicleLocalData.CanMedKits || (flag && vehicleLocalData.CanMats), flag);
			if (vehicleLocalData.Fraction != 14 || NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Coal) + NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Iron) + NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Gold) + NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Sulfur) + NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Emerald) + NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Ruby) < 1)
			{
				return;
			}
			if (sessionData.OnFracStock != 14)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разгрузить ресурсы можно только на склад армии.", 3000);
				return;
			}
			string text = "";
			for (int i = 0; i < 4; i++)
			{
				ItemId itemId = ItemId.Coal;
				switch (i)
				{
				case 1:
					itemId = ItemId.Iron;
					break;
				case 2:
					itemId = ItemId.Sulfur;
					break;
				case 3:
					itemId = ItemId.Emerald;
					break;
				}
				int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), itemId);
				if (countItem < 1)
				{
					continue;
				}
				NeptuneEvo.Chars.Repository.Remove(null, VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), "vehicle", itemId, countItem);
				FractionData fractionData = Manager.GetFractionData(14);
				if (fractionData != null)
				{
					switch (i)
					{
					case 0:
						fractionData.CoalOre += countItem;
						text += $"{countItem} шт. угля, ";
						break;
					case 1:
						fractionData.IronOre += countItem;
						text += $"{countItem} шт. железной руды, ";
						break;
					case 2:
						fractionData.SulfurOre += countItem;
						text += $"{countItem} шт. серной руды, ";
						break;
					case 3:
						fractionData.PreciousOre += countItem;
						text += $"{countItem} шт. изумруда, ";
						break;
					}
					fractionData.UpdateLabel();
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно разгрузили ресурсы на склад.", 3000);
			text = text.Remove(text.Length - 2);
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeOre, "Разгрузил на склад армии " + text + ".");
		}
		catch (Exception ex)
		{
			Manager.Log.Write("OpenFracGarageMenu Exception: " + ex.ToString());
		}
	}

	private static bool TryParseMatsAct(object? raw, out int act)
	{
		act = 0;
		if (raw == null)
		{
			return false;
		}
		try
		{
			act = Convert.ToInt32(raw);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void OpenMatsAmountInput(ExtPlayer player, bool load, int act)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		if (!player.IsInVehicle)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
			return;
		}
		string title;
		string callback;
		switch (act)
		{
		default:
			return;
		case 1:
		case 2:
			title = (load ? "Загрузить маты" : "Выгрузить маты");
			callback = (load ? "loadmats" : "unloadmats");
			player.GetSessionData().SelectData.SelectedStock = "mats";
			break;
		case 5:
			if (!MaterialSupplyRules.IsMajesticFraction(player.GetSessionData()?.OnFracStock ?? 0))
			{
				return;
			}
			title = (load ? "Загрузить технические материалы" : "Выгрузить технические материалы");
			callback = (load ? "loadmats" : "unloadmats");
			player.GetSessionData().SelectData.SelectedStock = "technical";
			break;
		case 3:
			title = (load ? "Загрузить наркоту" : "Выгрузить наркоту");
			callback = (load ? "loaddrugs" : "unloaddrugs");
			break;
		case 4:
			title = (load ? "Загрузить аптечки" : "Выгрузить аптечки");
			callback = (load ? "loadmedkits" : "unloadmedkits");
			break;
		}
		Trigger.OpenInput(player, title, LangFunc.GetText(LangType.Ru, DataName.HowMuch), 4, callback);
	}

	[CustomEvent("matsL")]
	public static void OnMatsLoadInput(ExtPlayer player, object actRaw)
	{
		if (InboundArgs.matsLArgs.TryParse(new object[1] { actRaw }, out var dto, out var _) && TryParseMatsAct(dto.A0, out var act) && act >= 1 && act <= 5)
		{
			OpenMatsAmountInput(player, load: true, act);
		}
	}

	[CustomEvent("matsU")]
	public static void OnMatsUnloadInput(ExtPlayer player, object actRaw)
	{
		if (InboundArgs.matsUArgs.TryParse(new object[1] { actRaw }, out var dto, out var _) && TryParseMatsAct(dto.A0, out var act) && act >= 1 && act <= 5)
		{
			OpenMatsAmountInput(player, load: false, act);
		}
	}

	public static void fracgarage(ExtPlayer player, string eventName, string data)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			int result = 0;
			if (!int.TryParse(data, out result))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			if (result < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (!vehicleLocalData.CanMats && !vehicleLocalData.CanDrugs && !vehicleLocalData.CanMedKits)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantMoving), 3000);
				return;
			}
			switch (eventName)
			{
			case "loadmats":
				if (vehicleLocalData.CanMats)
				{
					if (sessionData.OnFracStock != 14 && player.GetFractionId() != sessionData.OnFracStock)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в " + Manager.GetName(sessionData.OnFracStock), 3000);
					}
					else
					{
						inputStocks(player, 1, (sessionData.SelectData.SelectedStock == "technical") ? "load_technical" : "load_mats", result);
					}
				}
				break;
			case "unloadmats":
				inputStocks(player, 1, (sessionData.SelectData.SelectedStock == "technical") ? "unload_technical" : "unload_mats", result);
				break;
			case "loaddrugs":
				if (vehicleLocalData.CanDrugs)
				{
					if (player.GetFractionId() != sessionData.OnFracStock)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в " + Manager.GetName(sessionData.OnFracStock), 3000);
					}
					else
					{
						inputStocks(player, 1, "load_drugs", result);
					}
				}
				break;
			case "unloaddrugs":
				inputStocks(player, 1, "unload_drugs", result);
				break;
			case "loadmedkits":
				if (vehicleLocalData.CanMedKits || (MaterialSupplyRules.IsMajesticFraction(sessionData.OnFracStock) && vehicleLocalData.CanMats))
				{
					inputStocks(player, 1, "load_medkits", result);
				}
				break;
			case "unloadmedkits":
				inputStocks(player, 1, "unload_medkits", result);
				break;
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("fracgarage Exception: " + ex.ToString());
		}
	}

	public static void SendStockCounters(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				FractionData fractionData = player.GetFractionData();
				OrganizationData organizationData = player.GetOrganizationData();
				string inventoryOtherLocationName = sessionData.InventoryOtherLocationName;
				if (inventoryOtherLocationName != null && ((fractionData != null && inventoryOtherLocationName == $"Fraction_{fractionData.Id}") || (organizationData != null && inventoryOtherLocationName == $"Organization_{organizationData.Id}")))
				{
					WarehouseInventoryView.Refresh(player, inventoryOtherLocationName);
				}
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("SendStockCounters Exception: " + ex.ToString());
		}
	}

	public static void OpenFracStockMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					sessionData.IsOrgStockActive = false;
					NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Fraction", fractionData.Id.ToString(), 5, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"]);
				}
			}
		}
		catch (Exception ex)
		{
			Manager.Log.Write("OpenFracStockMenu Exception: " + ex.ToString());
		}
	}
}
