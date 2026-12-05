using System;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class AutoMechanic : Script
{
	private static readonly nLog Log = new nLog("Jobs.AutoMechanic");

	private const string DataRentPed = "MECHANIC_RENT_PED";

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 8, "npc_automechanic", "MECHANIC_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 8, "MECHANIC_RENT_PED");
	}

	public static void mechanicRepair(ExtPlayer player, ExtPlayer target, int price)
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
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
			}
			else if (characterData.WorkID != 8 || !sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YourNotAutoMech), 3000);
			}
			else if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantRepairYourVehicle), 3000);
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				if ((sessionData.SellItemData.Buyer != null || sessionData.SellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
					return;
				}
				if (vehicleLocalData.WorkId != JobsId.CarMechanic)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
					return;
				}
				if (!target.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerMustBeInVeh), 3000);
					return;
				}
				if (player.Vehicle.Position.DistanceTo(target.Vehicle.Position) > 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
				if (price < 1000 || price > 1500)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Price5to30), 3000);
					return;
				}
				if (characterData2.Money < price)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					return;
				}
				SellItemData sellItemData = sessionData2.SellItemData;
				if ((sellItemData.Buyer != null || sellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData2))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sellItemData.Seller = player;
				sellItemData.Buyer = target;
				sellItemData.Price = price;
				sessionData.SellItemData.Seller = player;
				sessionData.SellItemData.Buyer = target;
				sessionData.SellItemData.Price = price;
				if (!Trigger.OpenConfirmDialog(target, "REPAIR_CAR", LangFunc.GetText(LangType.Ru, DataName.MechanikRepairTo, player.Value, Wallet.Format(price))))
				{
					sessionData2.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
					PlayerOfferGate.NotifyOfferBusy(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MechanikRepairFrom, target.Value, Wallet.Format(price)), 5000);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 91);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 58);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mechanicRepair Exception: " + ex.ToString());
		}
	}

	public static async Task mechanicPay(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await mechanicPay(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "mechanicPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\AutoMechanic.cs", 167) != TaskQueueAdmitResult.Accepted)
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
			long price = sessionData.SellItemData.Price;
			ExtPlayer driver = sessionData.SellItemData.Seller;
			if (driver == null)
			{
				return;
			}
			SessionData driverSessionData = driver.GetSessionData();
			if (driverSessionData == null)
			{
				return;
			}
			CharacterData driverCharacterData = driver.GetCharacterData();
			if (driverCharacterData == null)
			{
				if (driverSessionData != null)
				{
					driverSessionData.SellItemData = new SellItemData();
				}
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellerNotOnline), 3000);
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				driverSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.Item1 || tuple.Item3 == null)
			{
				driverSessionData.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			ExtVehicle repVeh = tuple.Item3;
			sessionData.WorkData.Player = null;
			driverSessionData.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			if (!(await PeerTransferStore.TryPeerCashTransferAsync(player, driver, price, "mechanic", "repair")))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			await Main.RunOnMainAsync(() =>
			{
				if (Main.SafeEntityExists(repVeh))
				{
					VehicleManager.RepairCar(repVeh);
					VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(repVeh);
					NAPI.Entity.SetEntityPosition(repVeh, repVeh.Position + new Vector3(0f, 0f, 0.5f));
					NAPI.Entity.SetEntityRotation(repVeh, new Vector3(0f, 0f, repVeh.Rotation.Z));
					VehicleSlapperDetectMonitor.AfterServerMovedVehicle(repVeh);
				}
			}, "mechanicPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\AutoMechanic.cs", 219).ConfigureAwait(continueOnCapturedContext: false);
			GameLog.Money($"player({characterData.UUID})", $"player({driverCharacterData.UUID})", price, "mechanicRepair");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RepairPayed), 3000);
			Notify.Send(driver, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerPayedRepair, player.Value), 3000);
			await Main.RunOnMainAsync(() =>
			{
				Commands.RPChat("sme", driver, LangFunc.GetText(LangType.Ru, DataName.RepairVehi));
			}, "mechanicPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\AutoMechanic.cs", 231).ConfigureAwait(continueOnCapturedContext: false);
			Zdobich.AddWorkQuestEarnings(driver, price);
			if (!(driverSessionData.WorkData.LastClientTime < DateTime.Now))
			{
				return;
			}
			if (driverCharacterData.JobSkills.ContainsKey(5))
			{
				if (driverCharacterData.JobSkills[5] < 250)
				{
					driverCharacterData.JobSkills[5]++;
				}
			}
			else
			{
				driverCharacterData.JobSkills.Add(5, 1);
			}
			driverSessionData.WorkData.LastClientTime = DateTime.Now.AddMinutes(5.0);
		}
		catch (Exception ex)
		{
			Log.Write("mechanicPay Exception: " + ex.ToString());
		}
	}

	public static async Task buyFuel(ExtPlayer player, int fuel)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => buyFuel(live, fuel), default, 0, TaskQueueWorkPolicy.ExecuteAll, "buyFuel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\AutoMechanic.cs", 257) != TaskQueueAdmitResult.Accepted)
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
			RentData rentData = sessionData.RentData;
			if (rentData == null || characterData.WorkID != 8 || !sessionData.WorkData.OnWork || !player.IsInVehicle || rentData.Vehicle != player.Vehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeMechanikAndWorkCar), 3000);
				return;
			}
			if (((ValueTuple<byte, float>)(characterData.JobSkills.ContainsKey(5) ? (((int, float))Main.GetPlayerJobLevelBonus(5, characterData.JobSkills[5])) : (0, 1f))).Item1 < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Command3lvl), 3000);
				return;
			}
			int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessAction);
			if (dataToEnum == -99 || !BusinessManager.BizList.ContainsKey(dataToEnum) || BusinessManager.BizList[dataToEnum].Type != 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeAtGas), 3000);
				return;
			}
			if (fuel <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			Business biz = BusinessManager.BizList[dataToEnum];
			int amount = PriceMath.SafeMultiply(fuel, (int)BusinessManager.GetFinalPrice(biz.Products[0]));
			if (UpdateData.CanIChange(player, amount, errortext: true) != byte.MaxValue || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.UnavaibleForThisVeh), 3000);
					return;
				}
				if (vehicleLocalData.VehLoadedFuel + fuel > 1000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FillCanFuel), 3000);
					return;
				}
				if (!(await BusinessManager.TryBuyFromBizAsync(player, biz.ID, biz.Products[0].Name, fuel, amount, "Wallet", cloth: false, () =>
				{
					vehicleLocalData.VehLoadedFuel += fuel;
					return true;
				})))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoFuelAtGasStation), 3000);
					return;
				}
				GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", amount, "mechanicBuyFuel");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFillBack, vehicleLocalData.VehLoadedFuel), 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("buyFuel Exception: " + ex.ToString());
		}
	}

	public static void mechanicFuel(ExtPlayer player, ExtPlayer target, int fuel, int pricePerLitr)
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
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (characterData.WorkID != 8 || !sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YourNotAutoMech), 3000);
			}
			else if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
			}
			else if (((ValueTuple<byte, float>)(characterData.JobSkills.ContainsKey(5) ? (((int, float))Main.GetPlayerJobLevelBonus(5, characterData.JobSkills[5])) : (0, 1f))).Item1 < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Command3lvl), 3000);
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				if (vehicleLocalData.WorkId != JobsId.CarMechanic)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkCar), 3000);
					return;
				}
				if ((sessionData.SellItemData.Buyer != null || sessionData.SellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
					return;
				}
				if (!target.IsInVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerMustBeInVeh), 3000);
					return;
				}
				if (player.Vehicle.Position.DistanceTo(target.Vehicle.Position) > 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
				if (fuel < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FillErrorLiter), 3000);
					return;
				}
				if (pricePerLitr < 1 || pricePerLitr > 10)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FillPriceError), 3000);
					return;
				}
				if (characterData2.Money < pricePerLitr * fuel)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					return;
				}
				SellItemData sellItemData = sessionData2.SellItemData;
				if ((sellItemData.Buyer != null || sellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData2))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sellItemData.Seller = player;
				sellItemData.Price = pricePerLitr;
				sellItemData.Count = fuel;
				sessionData.SellItemData.Seller = player;
				sessionData.SellItemData.Price = pricePerLitr;
				sessionData.SellItemData.Count = fuel;
				if (!Trigger.OpenConfirmDialog(target, "FUEL_CAR", LangFunc.GetText(LangType.Ru, DataName.PlayerOfferFill, player.Value, fuel, fuel * pricePerLitr)))
				{
					sessionData2.SellItemData = new SellItemData();
					sessionData.SellItemData = new SellItemData();
					PlayerOfferGate.NotifyOfferBusy(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouOfferFill, target.Value, fuel, fuel * pricePerLitr), 7000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mechanicFuel Exception: " + ex.ToString());
		}
	}

	public static async Task mechanicPayFuel(ExtPlayer player)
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
			long price = sessionData.SellItemData.Price;
			int fuel = sessionData.SellItemData.Count;
			ExtPlayer driver = sessionData.SellItemData.Seller;
			if (driver == null)
			{
				return;
			}
			SessionData sessionData2 = driver.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData driverCharacterData = driver.GetCharacterData();
			if (driverCharacterData == null)
			{
				if (sessionData2 != null)
				{
					sessionData2.SellItemData = new SellItemData();
				}
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellerNotOnline), 3000);
				return;
			}
			if (!player.IsInVehicle)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
				return;
			}
			price *= fuel;
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			if (!driver.IsInVehicle)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MechanikMustBeInJobCar), 3000);
				return;
			}
			if (driver.Vehicle == null || player.Vehicle == null)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(driver.Vehicle);
			ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists || extVehicle2 == null || !extVehicle2.Exists)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			VehicleLocalData vehicleLocalData1 = extVehicle.GetVehicleLocalData();
			VehicleLocalData vehicleLocalData2 = extVehicle2.GetVehicleLocalData();
			if (vehicleLocalData1 == null || vehicleLocalData2 == null)
			{
				return;
			}
			if (vehicleLocalData1.WorkId != JobsId.CarMechanic)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MechanikMustBeInJobCar), 3000);
				return;
			}
			sessionData.WorkData.Player = null;
			sessionData2.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			lock (vehicleLocalData1)
			{
				if (vehicleLocalData1.VehLoadedFuel < fuel)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MechanikNoFuel), 3000);
					return;
				}
				vehicleLocalData1.VehLoadedFuel -= fuel;
			}
			if (!(await PeerTransferStore.TryPeerCashTransferAsync(player, driver, price, "mechanic", "fuel")))
			{
				lock (vehicleLocalData1)
				{
					vehicleLocalData1.VehLoadedFuel += fuel;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			Zdobich.AddWorkQuestEarnings(driver, price);
			GameLog.Money($"player({characterData.UUID})", $"player({driverCharacterData.UUID})", price, "mechanicFuel");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouPayFillRepairVeh), 3000);
			Notify.Send(driver, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerPayedFillVeh, player.Value), 3000);
			Commands.RPChat("sme", driver, LangFunc.GetText(LangType.Ru, DataName.FilledVeh));
			ExtVehicle extVehicle3 = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle3 == null)
			{
				return;
			}
			int fuel2 = VehicleStreaming.SetVehiclePetrol(extVehicle3, vehicleLocalData2.Petrol + fuel);
			if (vehicleLocalData2.Access == VehicleAccess.Personal)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleLocalData2.NumberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.Fuel = fuel2;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mechanicPayFuel Exception: " + ex.ToString());
		}
	}
}
