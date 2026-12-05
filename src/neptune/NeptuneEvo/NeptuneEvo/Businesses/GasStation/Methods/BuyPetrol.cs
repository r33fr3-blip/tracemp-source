using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.GasStation.Configs;
using NeptuneEvo.Businesses.VehiclePetrol;
using NeptuneEvo.Businesses.VehiclePetrol.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GasStation.Methods;

public class BuyPetrol
{
	private class Events
	{
		public const string FILL_PETROL = "client.gas-station.fill_petrol";
	}

	private static void UnlockBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_gas_station_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	public static async Task On(ExtPlayer player, string productName, int count, string paymentType)
	{
		try
		{
			if ((object)player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				UnlockBuy(player);
				return;
			}
			if (!EconomyInputValidation.IsPositiveAmount(count, 200))
			{
				UnlockBuy(player);
				return;
			}
			string modelName = "";
			ExtVehicle vehicle = await Trigger.RunOnMainThreadAsync(() =>
			{
				if ((object)player.Vehicle == null)
				{
					return (ExtVehicle)null;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !Main.SafeEntityExists(extVehicle))
				{
					return (ExtVehicle)null;
				}
				modelName = extVehicle.Model.ToString();
				return extVehicle;
			}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GasStation\\Methods\\BuyPetrol.cs", 57).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)vehicle == null)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы должны находится в транспорте", 3000);
				return;
			}
			KeyValuePair<PetrolType, PetrolTypeData> keyValuePair = Controller.Config.PetrolTypes.FirstOrDefault((KeyValuePair<PetrolType, PetrolTypeData> x) => x.Value.Name == productName);
			if (keyValuePair.Value == null)
			{
				UnlockBuy(player);
				return;
			}
			if (!NeptuneEvo.Businesses.VehiclePetrol.Controller.CanRefuel(vehicle, keyValuePair.Key, modelName))
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Данный тип топлива не подходит для вашего авто", 3000);
				return;
			}
			Business business = await BusinessManager.GetSessionBusinessAsync(player, 25f).ConfigureAwait(continueOnCapturedContext: false);
			if (business == null)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находится на заправочной станции", 3000);
				return;
			}
			Product product = business.Products.Find((Product x) => x.Name == productName);
			if (product == null)
			{
				UnlockBuy(player);
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.Petrol <= -1)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заправить этот транспорт", 3000);
				return;
			}
			if (vehicleLocalData.Petrol + count > vehicleLocalData.MaxPetrol)
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заправить такое количество топлива", 3000);
				return;
			}
			long totalCost = BusinessManager.GetFinalPrice(product) * count;
			if (paymentType != "Wallet" && paymentType != "Bank")
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный способ оплаты!", 3000);
				return;
			}
			if ((paymentType == "Wallet" && characterData.Money < totalCost) || (paymentType == "Bank" && Bank.GetBalance(characterData.Bank) < totalCost))
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств!", 3000);
				return;
			}
			int totalCostInt = (int)((totalCost > int.MaxValue) ? int.MaxValue : totalCost);
			string pay = ((paymentType == "Wallet") ? "Wallet" : "Bank");
			string plate = vehicleLocalData.NumberPlate ?? "";
			if (!(await BusinessManager.TryBuyFromBizAsync(player, business.ID, productName, count, totalCostInt, pay, cloth: false, () => BusinessManager.DeliverOnMain(() =>
			{
				int fuel = VehicleStreaming.SetVehiclePetrol(vehicle, vehicleLocalData.Petrol + count);
				VehicleStreaming.SetEngineState(vehicle, status: false);
				if (vehicleLocalData.Access == VehicleAccess.Personal)
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(plate);
					if (vehicleToNumber != null)
					{
						vehicleToNumber.Fuel = fuel;
					}
				}
				return true;
			}))))
			{
				UnlockBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На запровочной станции нет такого количества топлива!", 3000);
				return;
			}
			business.BuyItemBusiness(characterData.UUID, productName, totalCostInt);
			GameLog.Money($"player({characterData.UUID})", $"biz({business.ID})", totalCost, "buyPetrol");
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.ZapravkaSuccess, totalCost), ServerTime.NowMsk);
			if (vehicleLocalData.Access == VehicleAccess.Fraction)
			{
				player.AddTableScore(TableTaskId.Item1);
			}
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 40);
			if (count >= 20)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 19);
			}
			if (count >= 50)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 165);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Commands.RPChat("sme", player, "заправил" + (characterData.Gender ? "" : "а") + LangFunc.GetText(LangType.Ru, DataName.veh));
			}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\GasStation\\Methods\\BuyPetrol.cs", 163).ConfigureAwait(continueOnCapturedContext: false);
			ClientEvents.client_gas_station_fill_petrol(player, count);
			UnlockBuy(player);
		}
		catch (Exception arg)
		{
			UnlockBuy(player);
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "On", arg, "Controller"));
		}
	}
}
