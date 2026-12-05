using System;
using System.Data;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Fractions;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Economy : Script
{
	private static readonly nLog Log = new nLog("Core.Economy");

	public static readonly int[] DalnoboyMoney = new int[2] { 20000, 10000 };

	public static void ResetToDefault()
	{
		EconomyConfig.BusinessMinPrice = 0.95f;
		EconomyConfig.BusinessMaxPrice = 1.75f;
		EconomyConfig.DrugsPrice = 30;
		EconomyConfig.BuswaysPayments = new int[6] { 350, 350, 350, 350, 350, 350 };
		EconomyConfig.CollectorPayment = 7;
		EconomyConfig.ShaxtaPayment = 1000;
		EconomyConfig.PostalPayment = 8000;
		EconomyConfig.LawnmowerPayment = 150;
		EconomyConfig.GangCarDelivery = 90000000;
		EconomyConfig.MafAntiCheatarDelivery = 500;
		EconomyConfig.PoliceAward = 100;
		EconomyConfig.MinGunLic = 2500;
		EconomyConfig.MaxGunLic = 5000;
		EconomyConfig.MinPMLic = 1500;
		EconomyConfig.MaxPMLic = 10000;
		EconomyConfig.TicketLimit = 5000;
		EconomyConfig.MinHealLimit = 50;
		EconomyConfig.MaxHealLimit = 500;
		EconomyConfig.CaptureWin = 1000;
		EconomyConfig.BizwarWin = 1000;
		EconomyConfig.MafiaForBiz = 90;
		EconomyConfig.GangForPoint = 90;
		EconomyConfig.LicPrices = new int[6] { 200, 500, 1500, 10000, 20000, 20000 };
		EconomyConfig.HotelRent = 8;
		EconomyConfig.SMSCost = 7;
		EconomyConfig.AdSymbCost = 70;
		EconomyConfig.EvacCar = 200;
		EconomyConfig.AdEditorCost = 0.7f;
		EconomyConfig.MinDice = 100;
		EconomyConfig.MaxDice = 15000;
		EconomyConfig.BlackMarketDrill = 2000;
		EconomyConfig.BlackMarketLockPick = 200;
		EconomyConfig.BlackMarketArmyLockPick = 35000;
		EconomyConfig.BlackMarketCuffs = 200;
		EconomyConfig.BlackMarketPocket = 100;
		EconomyConfig.BlackMarketWanted = 500;
		EconomyConfig.BusPay = 3;
		EconomyConfig.BlackMarketUnCuff = 400;
		EconomyConfig.BlackMarketGunLic = 30000;
		EconomyConfig.BlackMarketMedCard = 15000;
		EconomyConfig.BlackQrFake = 8000;
	}

	public static void ApplyJobPayoutNorms()
	{
		EconomyConfig.ShaxtaPayment = 1000;
		EconomyConfig.LawnmowerPayment = 150;
		EconomyConfig.PostalPayment = 8000;
		EconomyConfig.BuswaysPayments = new int[6] { 350, 350, 350, 350, 350, 350 };
	}

	public static void Init()
	{
		using MySqlCommand command = new MySqlCommand
		{
			CommandText = "SELECT * FROM `economy`"
		};
		using DataTable dataTable = MySQL.QueryRead(command);
		if (dataTable != null)
		{
			try
			{
				DataRow row = dataTable.Rows[0];
				EconomyConfig.BusinessMinPrice = AsFloat(row, "bizMin", EconomyConfig.BusinessMinPrice);
				EconomyConfig.BusinessMaxPrice = AsFloat(row, "bizMax", EconomyConfig.BusinessMaxPrice);
				EconomyConfig.DrugsPrice = AsInt(row, "drugsPrice", EconomyConfig.DrugsPrice);
				EconomyConfig.BuswaysPayments = JsonConvert.DeserializeObject<int[]>(AsString(row, "busPrices")) ?? EconomyConfig.BuswaysPayments;
				EconomyConfig.CollectorPayment = AsInt(row, "colPay", EconomyConfig.CollectorPayment);
				EconomyConfig.ShaxtaPayment = AsInt(row, "elecPay", EconomyConfig.ShaxtaPayment);
				EconomyConfig.PostalPayment = AsInt(row, "postPay", EconomyConfig.PostalPayment);
				EconomyConfig.LawnmowerPayment = AsInt(row, "lawnPay", EconomyConfig.LawnmowerPayment);
				EconomyConfig.GangCarDelivery = AsInt(row, "gangCarDelivery", EconomyConfig.GangCarDelivery);
				EconomyConfig.MafAntiCheatarDelivery = AsInt(row, "mafCarDelivery", EconomyConfig.MafAntiCheatarDelivery);
				EconomyConfig.PoliceAward = AsInt(row, "policeAward", EconomyConfig.PoliceAward);
				EconomyConfig.MinGunLic = AsInt(row, "minGunLic", EconomyConfig.MinGunLic);
				EconomyConfig.MaxGunLic = AsInt(row, "maxGunLic", EconomyConfig.MaxGunLic);
				EconomyConfig.MinPMLic = AsInt(row, "minPMLic", EconomyConfig.MinPMLic);
				EconomyConfig.MaxPMLic = AsInt(row, "maxPMLic", EconomyConfig.MaxPMLic);
				EconomyConfig.TicketLimit = AsInt(row, "maxTicket", EconomyConfig.TicketLimit);
				EconomyConfig.MinHealLimit = AsInt(row, "minHeal", EconomyConfig.MinHealLimit);
				EconomyConfig.MaxHealLimit = AsInt(row, "maxHeal", EconomyConfig.MaxHealLimit);
				EconomyConfig.CaptureWin = AsInt(row, "captureWin", EconomyConfig.CaptureWin);
				EconomyConfig.BizwarWin = AsInt(row, "bizwarWin", EconomyConfig.BizwarWin);
				EconomyConfig.MafiaForBiz = AsInt(row, "mafiaBizAward", EconomyConfig.MafiaForBiz);
				EconomyConfig.GangForPoint = AsInt(row, "gangPointAward", EconomyConfig.GangForPoint);
				EconomyConfig.LicPrices = JsonConvert.DeserializeObject<int[]>(AsString(row, "licPrices")) ?? EconomyConfig.LicPrices;
				EconomyConfig.SMSCost = AsInt(row, "smsCost", EconomyConfig.SMSCost);
				EconomyConfig.AdSymbCost = AsInt(row, "adCost", EconomyConfig.AdSymbCost);
				EconomyConfig.EvacCar = AsInt(row, "evacCar", EconomyConfig.EvacCar);
				EconomyConfig.AdEditorCost = AsFloat(row, "adEditCost", EconomyConfig.AdEditorCost);
				EconomyConfig.MinDice = AsInt(row, "minDice", EconomyConfig.MinDice);
				EconomyConfig.MaxDice = AsInt(row, "maxDice", EconomyConfig.MaxDice);
				EconomyConfig.BlackMarketDrill = AsInt(row, "BMdrill", EconomyConfig.BlackMarketDrill);
				EconomyConfig.BlackMarketLockPick = AsInt(row, "BMlockpick", EconomyConfig.BlackMarketLockPick);
				EconomyConfig.BlackMarketArmyLockPick = AsInt(row, "BMalockpick", EconomyConfig.BlackMarketArmyLockPick);
				EconomyConfig.BlackMarketCuffs = AsInt(row, "BMcuffs", EconomyConfig.BlackMarketCuffs);
				EconomyConfig.BlackMarketPocket = AsInt(row, "BMpocket", EconomyConfig.BlackMarketPocket);
				EconomyConfig.BlackMarketWanted = AsInt(row, "BMwanted", EconomyConfig.BlackMarketWanted);
				EconomyConfig.BusPay = AsInt(row, "busPay", EconomyConfig.BusPay);
				EconomyConfig.BlackMarketUnCuff = AsInt(row, "BMuncuff", EconomyConfig.BlackMarketUnCuff);
				EconomyConfig.BlackMarketGunLic = AsInt(row, "BlackMarketGunLic", EconomyConfig.BlackMarketGunLic);
				EconomyConfig.BlackMarketMedCard = AsInt(row, "BlackMarketMedCard", EconomyConfig.BlackMarketMedCard);
				EconomyConfig.BlackQrFake = AsInt(row, "BlackQrFake", EconomyConfig.BlackQrFake);
				Manager.FractionDataMats[1].Price = $"{EconomyConfig.BlackMarketDrill}$";
				Manager.FractionDataMats[2].Price = $"{EconomyConfig.BlackMarketLockPick}$";
				Manager.FractionDataMats[3].Price = $"{EconomyConfig.BlackMarketArmyLockPick}$";
				Manager.FractionDataMats[4].Price = $"{EconomyConfig.BlackMarketCuffs}$";
				Manager.FractionDataMats[5].Price = $"{EconomyConfig.BlackMarketPocket}$";
				Manager.FractionDataMats[6].Price = $"{EconomyConfig.BlackMarketWanted}$";
				Manager.FractionDataMats[69].Price = $"{EconomyConfig.BlackMarketUnCuff}$";
				Manager.FractionDataMats[78].Price = $"{EconomyConfig.BlackMarketGunLic}$";
				Manager.FractionDataMats[79].Price = $"{EconomyConfig.BlackMarketMedCard}$";
				Manager.FractionDataMats[80].Price = $"{EconomyConfig.BlackQrFake}$";
				Log.Write("Economy loaded." + MemoryProbe.TakeStepMsSuffix(), nLog.Type.Success);
				return;
			}
			catch (Exception ex)
			{
				ResetToDefault();
				Log.Write("StartWork Exception: " + ex.ToString());
				return;
			}
		}
		ResetToDefault();
		Log.Write("DB `economy` return null result", nLog.Type.Warn);
	}

	private static string AsString(DataRow row, string column)
	{
		if (!row.Table.Columns.Contains(column))
		{
			return "";
		}
		object obj = row[column];
		string text;
		if (obj != null && obj != DBNull.Value)
		{
			text = obj.ToString();
			if (text == null)
			{
				return "";
			}
		}
		else
		{
			text = "";
		}
		return text;
	}

	private static float AsFloat(DataRow row, string column, float fallback)
	{
		if (!row.Table.Columns.Contains(column))
		{
			return fallback;
		}
		object obj = row[column];
		if (obj == null || obj == DBNull.Value)
		{
			return fallback;
		}
		return Convert.ToSingle(obj);
	}

	private static int AsInt(DataRow row, string column, int fallback)
	{
		if (!row.Table.Columns.Contains(column))
		{
			return fallback;
		}
		object obj = row[column];
		if (obj == null || obj == DBNull.Value)
		{
			return fallback;
		}
		return Convert.ToInt32(obj);
	}
}
