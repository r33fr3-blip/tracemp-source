using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Gangs : Script
{
	private static readonly nLog Log = new nLog("Fractions.Gangs");

	public static Vector3[] DrugPoints = new Vector3[2]
	{
		new Vector3(-1324.9908, -239.43327, 40.63545),
		new Vector3(195.24472, 306.53012, 102.42167)
	};

	public static ExtTextLabel?[] BuyDruygsLab = new ExtTextLabel[2];

	[ServerEvent(Event.ResourceStart)]
	public void Event_OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Gangs.Event_OnResourceStart", () =>
		{
			Event_OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			BuyDruygsLab[0] = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(LangFunc.GetText(LangType.Ru, DataName.TextLabelDrugs, EconomyConfig.DrugsPrice), DrugPoints[0] + new Vector3(0.0, 0.0, 0.7), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			BuyDruygsLab[1] = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(LangFunc.GetText(LangType.Ru, DataName.TextLabelDrugs, EconomyConfig.DrugsPrice), DrugPoints[1] + new Vector3(0.0, 0.0, 0.7), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			Vector3[] drugPoints = DrugPoints;
			foreach (Vector3 vector in drugPoints)
			{
				NAPI.Marker.CreateMarker(1, vector - new Vector3(0.0, 0.0, 1.12), new Vector3(), new Vector3(), 4f, new Color(255, 0, 0), bobUpAndDown: false, 0u);
				Main.CreateBlip(new Main.BlipData(496, "Трава", vector, 25, shortRange1: true));
				CustomColShape.CreateCylinderColShape(vector - new Vector3(0.0, 0.0, 1.12), 4f, 5f, 0u, ColShapeEnums.DrugPoints);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.DrugPoints, false, false)]
	public static void OnDrugPoints(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (!vehicleLocalData.CanDrugs)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			int fractionId = player.GetFractionId();
			if (Manager.FractionTypes[fractionId] != FractionsType.Gangs && Manager.FractionTypes[fractionId] != FractionsType.Bikers)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantBuyNarco), 3000);
			}
			else if (player.IsFractionAccess(RankToAccess.BuyDrugs))
			{
				Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.BuyDrugs), LangFunc.GetText(LangType.Ru, DataName.HowMuch), 4, "buy_drugs");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDrugPoints Exception: " + ex.ToString());
		}
	}

	public static void BuyDrugs(ExtPlayer player, int amount)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (!vehicleLocalData.CanDrugs)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustInNarcoCar), 3000);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null || (Manager.FractionTypes[fractionData.Id] != FractionsType.Gangs && Manager.FractionTypes[fractionData.Id] != FractionsType.Bikers))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantBuyNarco), 3000);
			}
			else
			{
				if (!player.IsFractionAccess(RankToAccess.BuyDrugs))
				{
					return;
				}
				int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), ItemId.Drugs);
				if (countItem >= vMain.GetMaxSlots(extVehicle) * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarMaxDrugs), 3000);
					return;
				}
				if (countItem + amount > vMain.GetMaxSlots(extVehicle) * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDrugsHowMuchCan, vMain.GetMaxSlots(extVehicle) * NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Drugs].Stack), 8000);
					return;
				}
				int num = amount * EconomyConfig.DrugsPrice;
				lock (Manager.GetStockLock(fractionData.Id))
				{
					if (fractionData.Money < num)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughWarehouseGangMoney), 3000);
						return;
					}
					fractionData.Money -= num;
				}
				NeptuneEvo.Chars.Repository.AddNewItem(null, VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate), "vehicle", ItemId.Drugs, amount, "", stack: true, vMain.GetMaxSlots(extVehicle));
				GameLog.Money($"frac({fractionData.Id})", "server", num, "buyDrugs");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBoughtNarcoGrams, amount), 5000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, LangFunc.GetText(LangType.Ru, DataName.BuyNarco, amount));
			}
		}
		catch (Exception ex)
		{
			Log.Write("BuyDrugs Exception: " + ex.ToString());
		}
	}
}
