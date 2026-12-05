using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.Voice;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class CarRoom : Script
{
	private static readonly nLog Log = new nLog("Core.Carroom");

	private static int _moneyAttemptSeq;

	public static Vector3 CamPosition = new Vector3(1123.929, -639.87, 56.724);

	private static byte Step;

	private static Vector3[] TestDrivePositions = new Vector3[7]
	{
		new Vector3(972.56433, 190.15034, 80.61795),
		new Vector3(969.5283, 184.34729, 80.61813),
		new Vector3(958.94745, 173.3307, 80.618034),
		new Vector3(954.6524, 168.34235, 80.619064),
		new Vector3(951.8739, 162.38771, 80.61864),
		new Vector3(954.8739, 142.38771, 80.61864),
		new Vector3(962.8739, 152.38771, 80.61864)
	};

	private static IReadOnlyDictionary<string, Color> carColors = new Dictionary<string, Color>
	{
		{
			"Черный",
			new Color(0, 0, 0)
		},
		{
			"Белый",
			new Color(225, 225, 225)
		},
		{
			"Красный",
			new Color(230, 0, 0)
		},
		{
			"Оранжевый",
			new Color(255, 115, 0)
		},
		{
			"Желтый",
			new Color(240, 240, 0)
		},
		{
			"Зеленый",
			new Color(0, 230, 0)
		},
		{
			"Голубой",
			new Color(0, 205, 255)
		},
		{
			"Синий",
			new Color(0, 0, 230)
		},
		{
			"Фиолетовый",
			new Color(190, 60, 165)
		}
	};

	private static bool IsValidCarColor(string color)
	{
		if (!string.IsNullOrEmpty(color))
		{
			return carColors.ContainsKey(color);
		}
		return false;
	}

	public static void OpenCarromMenuGos(ExtPlayer player, List<string> Cars, bool isDonate = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			List<long> list = new List<long>();
			new List<int>();
			List<string> list2 = new List<string>();
			List<string> list3 = new List<string>();
			List<int> list4 = new List<int>();
			List<string> list5 = new List<string>();
			List<int> list6 = new List<int>();
			List<int> list7 = new List<int>();
			foreach (string Car in Cars)
			{
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(Car);
				if (vehInfoData != null)
				{
					long price = vehInfoData.price;
					if (price != 0L)
					{
						list.Add(price);
						list3.Add(Car);
						list2.Add(vehInfoData.name ?? "");
						list4.Add(vehInfoData.kg);
						list5.Add(vehInfoData.description ?? "");
						list6.Add(vehInfoData.speed);
						list7.Add(isDonate ? NeptuneEvo.ShopSupply.Repository.GetVehicleRemaining(Car) : (-1));
					}
				}
			}
			long num = (isDonate ? NeptuneEvo.ShopSupply.Repository.GetNextDeliveryUnixMsk() : 0);
			if (isDonate)
			{
				NeptuneEvo.ShopSupply.Repository.RegisterPremiumAutoshopViewer(player);
			}
			sessionData.CarroomAllowedVehicles = new HashSet<string>(list3);
			sessionData.CarroomSessionOpen = true;
			ClientEvents.openAuto(player, EventJson.Of(list2), EventJson.Of(list3), EventJson.Of(list), EventJson.Of(list4), EventJson.Of(list5), EventJson.Of(list6), isDonate ? "AutoroomGosDonateBuy" : "AutoroomGosBuy", isDonate, EventJson.Of(list7), num.ToString());
			TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
		}
		catch (Exception ex)
		{
			Log.Write("OpenCarromMenu Exception: " + ex.ToString());
		}
	}

	private static void UnlockAutoshopBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_autoshop_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("carroomBuy")]
	public static async Task RemoteEvent_carroomBuy(ExtPlayer player, string vName, string color, int id)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => RemoteEvent_carroomBuy(live, vName, color, id), default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_carroomBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 142) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.carroomBuyArgs.TryParse(new object[3] { vName, color, id }, out var _, out var _))
		{
			UnlockAutoshopBuy(player);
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
			if (characterData == null || (id != 1 && id != 2) || !IsValidCarColor(color) || !EconomyInputValidation.TryValidateCarroomSession(player, vName) || sessionData.TempBizID == -1 || !BusinessManager.BizList.ContainsKey(sessionData.TempBizID))
			{
				return;
			}
			Business biz = BusinessManager.BizList[sessionData.TempBizID];
			if (biz.Products.FirstOrDefault((Product p) => p.Name == vName) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка, транспорта такой модели нет на складе.", 3000);
				RemoteEvent_carroomCancel(player);
				return;
			}
			BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vName);
			if (vehInfoData == null)
			{
				return;
			}
			long price = vehInfoData.price;
			int priceInt = (int)((price > int.MaxValue) ? int.MaxValue : price);
			if (id == 1)
			{
				int vehiclesCarCountToPlayer = VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0);
				if (vehiclesCarCountToPlayer >= GarageManager.GetMaxOwnedVehicles(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас максимальное кол-во машин", 3000);
					RemoteEvent_carroomCancel(player);
					return;
				}
				if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
				{
					RemoteEvent_carroomCancel(player);
					return;
				}
				if (HouseManager.GetHouse(player, checkOwner: true) != null && vehiclesCarCountToPlayer >= GarageManager.GetMaxOwnedVehicles(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас максимальное кол-во машин, которое поддерживает Ваше место жительства.", 3000);
					RemoteEvent_carroomCancel(player);
					return;
				}
				if (!(await BusinessManager.TryBuyFromBizAsync(player, biz.ID, vName, 1, priceInt, "Wallet", cloth: false, () => BusinessManager.DeliverOnMain(() =>
				{
					VehicleManager.Create(player, vName, carColors[color], carColors[color], 1000, 100, "", "buyCar(" + vName, price);
					return true;
				}))))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машин этой модели больше нет на складе", 3000);
					RemoteEvent_carroomCancel(player);
					return;
				}
				biz.BuyItemBusiness(characterData.UUID, vName, priceInt);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 183);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.YouBuyCarV2, vName, Wallet.Format(price)), ServerTime.NowMsk);
			}
			else if (id == 2)
			{
				if (!player.IsOrganizationAccess(RankToAccess.OrgBuyCars))
				{
					RemoteEvent_carroomCancel(player);
					return;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return;
				}
				int officeUpgrade = organizationData.OfficeUpgrade;
				if (organizationData.Vehicles.Count >= officeUpgrade switch
				{
					1 => 10, 
					2 => 15, 
					_ => 5, 
				})
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вашей семьи уже максимальное количество транспортных средств.", 6000);
					if (officeUpgrade <= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете увеличить количество транспортных средств купив улучшение для семьи!", 6000);
					}
					RemoteEvent_carroomCancel(player);
					return;
				}
				if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
				{
					RemoteEvent_carroomCancel(player);
					return;
				}
				string vNumber = null;
				if (!(await BusinessManager.TryBuyFromBizAsync(player, biz.ID, vName, 1, priceInt, "Wallet", cloth: false, () => BusinessManager.DeliverOnMain(() =>
				{
					vNumber = Manager.CreateVehicle(organizationData.Id, vName, carColors[color]);
					return !string.IsNullOrEmpty(vNumber);
				}))))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машин этой модели больше нет на складе", 3000);
					RemoteEvent_carroomCancel(player);
					return;
				}
				biz.BuyItemBusiness(characterData.UUID, vName, priceInt);
				GameLog.Money($"player({characterData.UUID})", "server", price, "buyOrgCar(" + vName + ")");
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.YouBuyCarV, vName, vNumber, Wallet.Format(price)), ServerTime.NowMsk);
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.BuyCar, "Купил " + vName + " (" + vNumber + ")");
			}
			RemoteEvent_carroomCancel(player);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_carroomBuy Exception: " + ex.ToString());
		}
		finally
		{
			UnlockAutoshopBuy(player);
		}
	}

	[CustomEvent("AutoroomGosBuy")]
	public static void AutoroomGosBuy(ExtPlayer player, string vName, string color, int id)
	{
		if (!InboundArgs.AutoroomGosBuyArgs.TryParse(new object[3] { vName, color, id }, out var dto, out var _))
		{
			UnlockAutoshopBuy(player);
			return;
		}
		vName = dto.A0;
		color = dto.A1;
		id = dto.A2;
		OnAutoroomBuy(player, vName, color, id, isDonate: false);
	}

	[CustomEvent("AutoroomGosDonateBuy")]
	public static void DonateAutoroomBuy(ExtPlayer player, string vName, string color, int id)
	{
		if (!InboundArgs.AutoroomGosDonateBuyArgs.TryParse(new object[3] { vName, color, id }, out var dto, out var _))
		{
			UnlockAutoshopBuy(player);
			return;
		}
		vName = dto.A0;
		color = dto.A1;
		id = dto.A2;
		if (!FunctionsAccess.IsWorking("DonateAutoroomBuy"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			UnlockAutoshopBuy(player);
		}
		else
		{
			OnAutoroomBuy(player, vName, color, id, isDonate: true);
		}
	}

	private static async Task OnAutoroomBuy(ExtPlayer player, string vName, string color, int id, bool isDonate)
	{
		bool premiumStockTaken = false;
		long vehiclePrice = 0L;
		string lastBuyOp = null;
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (id != 1 && id != 2) || !IsValidCarColor(color) || !EconomyInputValidation.TryValidateCarroomSession(player, vName))
			{
				return;
			}
			BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vName);
			if (vehInfoData == null)
			{
				return;
			}
			vehiclePrice = vehInfoData.price;
			if (!isDonate && UpdateData.CanIChange(player, vehiclePrice, errortext: true) != byte.MaxValue)
			{
				RemoteEvent_carroomCancel(player);
				return;
			}
			if (isDonate && UpdateData.CanIChange(player, vehiclePrice, errortext: true) != byte.MaxValue)
			{
				RemoteEvent_carroomCancel(player);
				return;
			}
			switch (id)
			{
			case 1:
			{
				if (!AirAutoRoom.isAirCar(vName))
				{
					int vehiclesCarCountToPlayer = VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0);
					if (vehiclesCarCountToPlayer >= GarageManager.GetMaxOwnedVehicles(player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас максимальное кол-во машин", 3000);
						RemoteEvent_carroomCancel(player);
						break;
					}
					if (HouseManager.GetHouse(player, checkOwner: true) != null && vehiclesCarCountToPlayer >= GarageManager.GetMaxOwnedVehicles(player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас максимальное кол-во машин, которое поддерживает Ваше место жительства.", 3000);
						RemoteEvent_carroomCancel(player);
						break;
					}
				}
				if (isDonate && !NeptuneEvo.ShopSupply.Repository.TryDecrementVehicle(vName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ShopSupplyOutOfStock), 3000);
					RemoteEvent_carroomCancel(player);
					break;
				}
				string buyOp = EconomyOperationKeys.ForAttempt("carroom", "buy_car", characterData.UUID, vName, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, buyOp, "carroom", "buy_car", vehiclePrice, "buyCar(" + vName + ")")))
				{
					if (isDonate)
					{
						NeptuneEvo.ShopSupply.Repository.RestoreVehicleStock(vName);
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					RemoteEvent_carroomCancel(player);
					break;
				}
				lastBuyOp = buyOp;
				if (isDonate)
				{
					premiumStockTaken = true;
					GameLog.Money($"player({characterData.UUID})", "server", vehiclePrice, "buyCar_premium(" + vName + ")");
					NeptuneEvo.ShopSupply.Repository.BroadcastVehicleStockUpdate(vName, NeptuneEvo.ShopSupply.Repository.GetVehicleRemaining(vName));
				}
				else
				{
					GameLog.Money($"player({characterData.UUID})", "server", vehiclePrice, "buyCar(" + vName + ")");
				}
				Vector3 exteriorPos2 = characterData.ExteriorPos;
				characterData.ExteriorPos = new Vector3();
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exteriorPos2, 0u, instancedFullVoiceAndRadioReset: true);
				VehicleManager.Create(player, vName, carColors[color], carColors[color], 1000, 100, "", "buyCar_premium(" + vName, vehiclePrice);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.PremCarBuy, vName, Wallet.Format(vehiclePrice)), ServerTime.NowMsk);
				premiumStockTaken = false;
				break;
			}
			case 2:
			{
				if (!player.IsOrganizationAccess(RankToAccess.OrgBuyCars))
				{
					RemoteEvent_carroomCancel(player);
					break;
				}
				if (AirAutoRoom.isAirCar(vName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете купить в организацию данное т/с.", 3000);
					RemoteEvent_carroomCancel(player);
					break;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					break;
				}
				int officeUpgrade = organizationData.OfficeUpgrade;
				if (organizationData.Vehicles.Count >= officeUpgrade switch
				{
					1 => 10, 
					2 => 15, 
					_ => 5, 
				})
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В Вашей семье уже максимальное количество транспортных средств.", 6000);
					if (officeUpgrade <= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете увеличить количество транспортных средств купив улучшение для семьи!", 6000);
					}
					RemoteEvent_carroomCancel(player);
					break;
				}
				if (isDonate && !NeptuneEvo.ShopSupply.Repository.TryDecrementVehicle(vName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ShopSupplyOutOfStock), 3000);
					RemoteEvent_carroomCancel(player);
					break;
				}
				string buyOp = EconomyOperationKeys.ForAttempt("carroom", "buy_car", characterData.UUID, vName, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, buyOp, "carroom", "buy_car", vehiclePrice, "buyCar(" + vName + ")")))
				{
					if (isDonate)
					{
						NeptuneEvo.ShopSupply.Repository.RestoreVehicleStock(vName);
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					RemoteEvent_carroomCancel(player);
					break;
				}
				lastBuyOp = buyOp;
				if (isDonate)
				{
					premiumStockTaken = true;
					GameLog.Money($"player({characterData.UUID})", "server", vehiclePrice, "buyCar_premium(" + vName + ")");
					NeptuneEvo.ShopSupply.Repository.BroadcastVehicleStockUpdate(vName, NeptuneEvo.ShopSupply.Repository.GetVehicleRemaining(vName));
				}
				else
				{
					GameLog.Money($"player({characterData.UUID})", "server", vehiclePrice, "buyCarOrg(" + vName + ")");
				}
				Vector3 exteriorPos = characterData.ExteriorPos;
				characterData.ExteriorPos = new Vector3();
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exteriorPos, 0u, instancedFullVoiceAndRadioReset: true);
				string text = Manager.CreateVehicle(organizationData.Id, vName, carColors[color]);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.YouBuyCarV, vName, text, Wallet.Format(vehiclePrice)), ServerTime.NowMsk);
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.BuyCar, "Купил " + vName + " (" + text + ")");
				premiumStockTaken = false;
				break;
			}
			}
		}
		catch (Exception ex)
		{
			if (premiumStockTaken)
			{
				NeptuneEvo.ShopSupply.Repository.RestoreVehicleStock(vName);
				if (vehiclePrice > 0 && !string.IsNullOrEmpty(lastBuyOp))
				{
					int num = player.GetCharacterData()?.UUID ?? 0;
					if (num > 0)
					{
						EconomyMoneyDebit.EnqueueRefund(lastBuyOp, "carroom", num, vehiclePrice, "buyCarRefund");
					}
				}
			}
			RemoteEvent_carroomCancel(player);
			Log.Write("OnAutoroomBuy Exception: " + ex.ToString());
		}
		finally
		{
			UnlockAutoshopBuy(player);
		}
	}

	[CustomEvent("carroomCancel")]
	public static void RemoteEvent_carroomCancel(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				RemoteEvent_carroomCancel(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_carroomCancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 534) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					sessionData.TempBizID = -1;
					EconomyInputValidation.ClearCarroomSession(sessionData);
					NeptuneEvo.ShopSupply.Repository.UnregisterViewer(player);
					Vector3 exteriorPos = characterData.ExteriorPos;
					characterData.ExteriorPos = new Vector3();
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exteriorPos, 0u, instancedFullVoiceAndRadioReset: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_carroomCancel Exception: " + ex.ToString());
		}
	}

	[CustomEvent("testDrive")]
	public static async Task RemoteEvent_testDrive(ExtPlayer player, string vName, string color, byte type)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_testDrive(live, vName, color, type);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_testDrive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 574) != TaskQueueAdmitResult.Accepted)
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
			if (characterData == null || sessionData.TestDriveVehicle != null || !EconomyInputValidation.TryValidateCarroomSession(player, vName) || !IsValidCarColor(color))
			{
				return;
			}
			int correctPrice = ((type == 2) ? 300 : 100);
			if (UpdateData.CanIChange(player, correctPrice, errortext: true) != byte.MaxValue)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.SafeEntityExists(player))
					{
						RemoteEvent_carroomCancel(player);
					}
				}, "RemoteEvent_testDrive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 599);
				return;
			}
			string operationKey = EconomyOperationKeys.ForAttempt("carroom", "test_drive", characterData.UUID, type.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			bool debited = await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "carroom", "test_drive", correctPrice, "testDrive");
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Main.SafeEntityExists(player))
				{
					if (!debited)
					{
						RemoteEvent_carroomCancel(player);
					}
					else
					{
						StartTestDriveOnMain(player, sessionData, characterData, vName, color, type, correctPrice);
					}
				}
			}, "RemoteEvent_testDrive", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 611);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_testDrive Exception: " + ex.ToString());
		}
	}

	private static void StartTestDriveOnMain(ExtPlayer player, SessionData sessionData, CharacterData characterData, string vName, string color, byte type, int correctPrice)
	{
		try
		{
			if (sessionData.TestDriveVehicle != null)
			{
				return;
			}
			(Vector3, Vector3) tuple = (new Vector3(), new Vector3());
			if (AirAutoRoom.isAirCar(vName))
			{
				tuple = AirAutoRoom.GetSpawnPosition();
			}
			else
			{
				tuple.Item1 = TestDrivePositions[Step];
				tuple.Item2.Z = -99f;
				if (Step++ >= TestDrivePositions.Length - 1)
				{
					Step = 0;
				}
			}
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, tuple.Item1, 555u, instancedFullVoiceAndRadioReset: true);
			string numberPlate = VehicleManager.GenerateNumber(VehicleAccess.AutoRoom, "AUTOROOM");
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vName), tuple.Item1, tuple.Item2.Z, 1, 1, numberPlate, byte.MaxValue, locked: false, engine: true, 555u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.AutoRoom);
			if (extVehicle == null)
			{
				return;
			}
			extVehicle.CustomPrimaryColor = carColors[color];
			extVehicle.CustomSecondaryColor = carColors[color];
			if (type == 2)
			{
				extVehicle.SetMod(11, 3);
				extVehicle.SetMod(18, 0);
				extVehicle.SetMod(13, 2);
				extVehicle.SetMod(15, 3);
				extVehicle.SetMod(12, 2);
			}
			sessionData.TestDriveVehicle = extVehicle;
			ClientEvents.startTestDrive(player, extVehicle);
			int testDrivePlayerId = player.Value;
			int testDriveGeneration = sessionData.SessionGeneration;
			sessionData.TimersData.TestDriveTimer = Timers.StartOnce(120000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(testDrivePlayerId, testDriveGeneration, out ExtPlayer player2))
				{
					timer_exitVehicle(player2);
				}
			}, isnapitask: true, "StartTestDriveOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Carroom.cs", 668);
			GameLog.Money($"player({characterData.UUID})", "server", correctPrice, $"testDrive({vName}, {sessionData.TempBizID})");
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 33);
		}
		catch (Exception ex)
		{
			Log.Write("StartTestDriveOnMain Exception: " + ex.ToString());
		}
	}

	public static void timer_exitVehicle(ExtPlayer player, bool quit = false)
	{
		if (OnExitTestDrive(player) && !quit)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Время, выделенное на тест-драйв, закончилось.", 3000);
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void onPlayerExitVehicleHandler(ExtPlayer player, Vehicle vehicle)
	{
		if (!(player == null) && !(vehicle == null))
		{
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null) && extVehicle.Exists && OnExitTestDrive(player))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Тест-драйв был окончен, так как Вы покинули транспорт.", 3000);
			}
		}
	}

	public static bool OnExitTestDrive(ExtPlayer player, bool isDeath = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (sessionData.TimersData.TestDriveTimer != null)
			{
				Timers.Stop(sessionData.TimersData.TestDriveTimer);
				sessionData.TimersData.TestDriveTimer = null;
			}
			ExtVehicle testDriveVehicle = sessionData.TestDriveVehicle;
			if (testDriveVehicle != null)
			{
				VehicleStreaming.DeleteVehicle(testDriveVehicle);
				sessionData.TestDriveVehicle = null;
				Vector3 vector = characterData.ExteriorPos;
				if (vector == new Vector3() && sessionData.TempBizID != -1 && BusinessManager.BizList.ContainsKey(sessionData.TempBizID))
				{
					Business business = BusinessManager.BizList[sessionData.TempBizID];
					vector = new Vector3(business.EnterPoint.X, business.EnterPoint.Y, (double)business.EnterPoint.Z + 1.5);
				}
				characterData.ExteriorPos = new Vector3();
				if (vector != new Vector3())
				{
					if (!isDeath)
					{
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, vector, 0u, instancedFullVoiceAndRadioReset: true);
					}
					else
					{
						TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, vector, 0u, instancedFullVoiceAndRadioReset: true);
					}
				}
				else
				{
					TeleportDetectMonitor.ChangeDimensionArmed(player);
					VoiceSession.ResetFullGameplayContext(player);
				}
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerExitVehicle Exception: " + ex.ToString());
		}
		return false;
	}
}
