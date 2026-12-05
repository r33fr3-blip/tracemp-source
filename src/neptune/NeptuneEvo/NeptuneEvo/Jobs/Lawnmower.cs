using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Lawnmower : Script
{
	private static readonly nLog Log = new nLog("Jobs.Lawnmower");

	private const string DataRentPed = "LAWN_RENT_PED";

	private static List<List<Vector3>> MowerWays = new List<List<Vector3>>
	{
		new List<Vector3>
		{
			new Vector3(-1311.801, 47.19352, 53.15438),
			new Vector3(-1297.115, 44.82426, 51.8745),
			new Vector3(-1289.672, 41.50377, 51.41702),
			new Vector3(-1281.616, 33.57293, 50.01316),
			new Vector3(-1271.753, 25.13823, 48.37608),
			new Vector3(-1264.546, 20.33339, 48.22725),
			new Vector3(-1251.953, 16.60849, 48.29678),
			new Vector3(-1238.87, 6.834239, 47.69267),
			new Vector3(-1220.066, -0.2359556, 47.76429),
			new Vector3(-1205.803, -10.85785, 47.54021),
			new Vector3(-1191.213, -26.15599, 46.0427),
			new Vector3(-1169.42, -32.93403, 45.1136),
			new Vector3(-1151.52, -47.59819, 44.79146),
			new Vector3(-1134.367, -57.45755, 44.24867),
			new Vector3(-1113.337, -65.23543, 44.08297),
			new Vector3(-1089.529, -65.04275, 43.71874),
			new Vector3(-1068.829, -71.01239, 44.14802),
			new Vector3(-1042.585, -66.32011, 44.12957),
			new Vector3(-1028.766, -62.31656, 44.31059),
			new Vector3(-1010.945, -54.24666, 42.86016),
			new Vector3(-1004.091, -37.87244, 45.26571),
			new Vector3(-990.7962, -28.25723, 45.11967),
			new Vector3(-987.4324, -11.62305, 46.72776),
			new Vector3(-996.9695, 6.893913, 48.91844),
			new Vector3(-1007.902, 24.14594, 50.23178),
			new Vector3(-1020.931, 45.43934, 50.92136),
			new Vector3(-1029.439, 66.24312, 51.80055),
			new Vector3(-1051.099, 96.99185, 53.38039),
			new Vector3(-1058.959, 108.3395, 54.89647),
			new Vector3(-1067.165, 125.1816, 57.015),
			new Vector3(-1076.025, 142.12, 59.05041),
			new Vector3(-1090.573, 163.7347, 61.53791),
			new Vector3(-1110.753, 173.7621, 62.98595),
			new Vector3(-1125.826, 181.9235, 63.85329),
			new Vector3(-1168.176, 178.2816, 64.00827),
			new Vector3(-1199.407, 170.2452, 63.66505),
			new Vector3(-1223.774, 171.792, 62.43406),
			new Vector3(-1258.112, 168.5394, 59.59033),
			new Vector3(-1269.38, 151.66, 58.65258),
			new Vector3(-1291.592, 144.49, 58.38726),
			new Vector3(-1293.719, 115.4129, 56.68567),
			new Vector3(-1266.897, 102.3202, 56.23266),
			new Vector3(-1247.905, 92.40211, 55.77993),
			new Vector3(-1220.986, 94.42358, 57.08755),
			new Vector3(-1198.35, 100.4512, 58.12225),
			new Vector3(-1171.731, 106.132, 58.92729),
			new Vector3(-1154.295, 113.0125, 59.21473),
			new Vector3(-1134.693, 103.8594, 58.01085),
			new Vector3(-1115.926, 84.72909, 55.9537),
			new Vector3(-1105.542, 59.41261, 53.21173),
			new Vector3(-1100.384, 37.19199, 51.35212),
			new Vector3(-1094.208, 24.42362, 50.99221),
			new Vector3(-1080.965, 13.15148, 50.65717),
			new Vector3(-1092.702, 1.099258, 50.87796),
			new Vector3(-1109.086, -11.22914, 50.53533),
			new Vector3(-1120.472, -24.12328, 48.84153),
			new Vector3(-1129.953, -46.12931, 45.39178),
			new Vector3(-1141.217, -66.69366, 43.90619),
			new Vector3(-1156.251, -66.09172, 44.83364),
			new Vector3(-1164.265, -75.3207, 45.51969),
			new Vector3(-1173.412, -81.57317, 44.9781),
			new Vector3(-1185.708, -73.71046, 44.91101),
			new Vector3(-1200.024, -62.89313, 44.89631),
			new Vector3(-1222.646, -47.62072, 45.85396),
			new Vector3(-1245.577, -36.77324, 46.27745),
			new Vector3(-1261.259, -23.22089, 47.47988),
			new Vector3(-1266.621, -8.019106, 48.37564),
			new Vector3(-1275.466, -2.052856, 48.95642),
			new Vector3(-1287.256, -10.6012, 49.94118),
			new Vector3(-1298.156, -14.02906, 49.41903),
			new Vector3(-1309.017, 4.108258, 50.99983),
			new Vector3(-1318.991, 25.81007, 53.54743),
			new Vector3(-1297.523, 51.1332, 51.67038),
			new Vector3(-1269.485, 46.31668, 49.99769),
			new Vector3(-1248.031, 37.50771, 48.87788),
			new Vector3(-1223.725, 26.63491, 47.60126),
			new Vector3(-1200.899, 8.332254, 47.56612),
			new Vector3(-1184.26, -7.549067, 47.28683),
			new Vector3(-1156.366, -4.323437, 47.77936),
			new Vector3(-1156.365, 11.39268, 49.60625),
			new Vector3(-1153.883, 31.17125, 51.20083),
			new Vector3(-1169.151, 45.62376, 52.44979),
			new Vector3(-1196.515, 61.6429, 54.02454),
			new Vector3(-1220.711, 72.92409, 53.81203),
			new Vector3(-1244.826, 73.44586, 52.69176),
			new Vector3(-1270.854, 73.22437, 53.18766),
			new Vector3(-1285.552, 74.05328, 54.72931),
			new Vector3(-1298.148, 72.72589, 54.62475),
			new Vector3(-1321.219, 69.28333, 53.55971)
		}
	};

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 5, "npc_lawnmower", "LAWN_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 5, "LAWN_RENT_PED");
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStartHandler()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Lawnmower.onResourceStartHandler", () =>
		{
			onResourceStartHandler();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < MowerWays.Count; num++)
			{
				for (int num2 = 0; num2 < MowerWays[num].Count; num2++)
				{
					CustomColShape.CreateCylinderColShape(MowerWays[num][num2], 4f, 3f, 0u, ColShapeEnums.MowerWays, num, num2);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStartHandler Exception: " + ex.ToString());
		}
	}

	public static void OnHired(ExtPlayer player)
	{
		ApplyWorkUniform(player);
	}

	public static void ApplyWorkUniform(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.Gender)
			{
				ClothesComponents.SetSpecialClothes(player, 0, 94, 9);
				ClothesComponents.SetSpecialClothes(player, 11, 82, 4);
				ClothesComponents.SetSpecialClothes(player, 4, 27, 10);
				ClothesComponents.SetSpecialClothes(player, 6, 1, 11);
			}
			else
			{
				ClothesComponents.SetSpecialClothes(player, 0, 93, 9);
				ClothesComponents.SetSpecialClothes(player, 11, 14, 9);
				ClothesComponents.SetSpecialClothes(player, 4, 16, 2);
				ClothesComponents.SetSpecialClothes(player, 6, 1, 3);
			}
			NeptuneEvo.Chars.Repository.LoadAccessories(player);
		}
	}

	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null && !WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			sessionData.WorkData.WorkWay = 0;
			sessionData.WorkData.WorkCheck = 0;
			sessionData.WorkData.OnWork = true;
			EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
			List<Vector3> list = MowerWays[0];
			ClientEvents.createCheckpoint(player, 4.ToString(), 1, (list[0] - new Vector3(0.0, 0.0, 1.12)).X, (list[0] - new Vector3(0.0, 0.0, 1.12)).Y, (list[0] - new Vector3(0.0, 0.0, 1.12)).Z, 2f, 0, 255, 0, 0, (list[1] - new Vector3(0.0, 0.0, 1.12)).X, (list[1] - new Vector3(0.0, 0.0, 1.12)).Y, (list[1] - new Vector3(0.0, 0.0, 1.12)).Z);
			ClientEvents.createWaypoint(player, list[0].X, list[0].Y);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartLawnmower), 3000);
		}
	}

	public static bool EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.WorkData.OnWork)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
			sessionData.WorkData.OnWork = false;
			ClientEvents.deleteCheckpoint(player, 4.ToString());
			return true;
		}
		return false;
	}

	[Interaction(ColShapeEnums.MowerWays, true, false)]
	public void InMowerWays(ExtPlayer player, int index, int listId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !NAPI.Player.IsPlayerInAnyVehicle(player) || player.VehicleSeat != 0)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = ExtVehicle.FromVehicle(player.Vehicle).GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Lawnmower || vehicleLocalData.WorkDriver != characterData.UUID || characterData.WorkID != 5 || !sessionData.WorkData.OnWork || sessionData.WorkData.WorkWay != index || sessionData.WorkData.WorkCheck != listId)
			{
				return;
			}
			int workWay = sessionData.WorkData.WorkWay;
			int workCheck = sessionData.WorkData.WorkCheck;
			if (MowerWays[workWay][workCheck].DistanceTo(player.Position) > 6f)
			{
				return;
			}
			int num = Convert.ToInt32((float)EconomyConfig.LawnmowerPayment * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(1) ? (((int, float))Main.GetPlayerJobLevelBonus(1, characterData.JobSkills[1])) : (0, 1f));
			if (tuple.Item1 >= 1)
			{
				num = Convert.ToInt32((float)num * tuple.Item2);
			}
			EconomyRewardTicks.CreditJobCash(player, "lawnmower", num, "lawnmower_pay");
			GameLog.Money("server", $"player({characterData.UUID})", num, "lawnCheck");
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 21);
			if (characterData.JobSkills.ContainsKey(1))
			{
				if (characterData.JobSkills[1] < 40000)
				{
					characterData.JobSkills[1]++;
				}
			}
			else
			{
				characterData.JobSkills.Add(1, 1);
			}
			Zdobich.AddWorkQuestEarnings(player, num);
			if (workCheck + 1 != MowerWays[workWay].Count)
			{
				Vector3 vector = ((workCheck + 2 != MowerWays[workWay].Count) ? MowerWays[workWay][workCheck + 2] : (MowerWays[workWay][0] - new Vector3(0.0, 0.0, 1.12)));
				ClientEvents.createCheckpoint(player, 4.ToString(), 1, (MowerWays[workWay][workCheck + 1] - new Vector3(0.0, 0.0, 1.12)).X, (MowerWays[workWay][workCheck + 1] - new Vector3(0.0, 0.0, 1.12)).Y, (MowerWays[workWay][workCheck + 1] - new Vector3(0.0, 0.0, 1.12)).Z, 2f, 0, 255, 0, 0, vector.X, vector.Y, vector.Z);
				ClientEvents.createWaypoint(player, MowerWays[workWay][workCheck + 1].X, MowerWays[workWay][workCheck + 1].Y);
				sessionData.WorkData.WorkCheck = workCheck + 1;
				return;
			}
			int num2 = 0;
			ClientEvents.createCheckpoint(player, 4.ToString(), 1, (MowerWays[num2][0] - new Vector3(0.0, 0.0, 1.12)).X, (MowerWays[num2][0] - new Vector3(0.0, 0.0, 1.12)).Y, (MowerWays[num2][0] - new Vector3(0.0, 0.0, 1.12)).Z, 2f, 0, 255, 0, 0, (MowerWays[num2][1] - new Vector3(0.0, 0.0, 1.12)).X, (MowerWays[num2][1] - new Vector3(0.0, 0.0, 1.12)).Y, (MowerWays[num2][1] - new Vector3(0.0, 0.0, 1.12)).Z);
			ClientEvents.createWaypoint(player, MowerWays[num2][0].X, MowerWays[num2][0].Y);
			sessionData.WorkData.WorkCheck = 0;
			sessionData.WorkData.WorkWay = num2;
			int num3 = 0;
			if (tuple.Item1 == 3 || tuple.Item1 == 4)
			{
				num3 = 50;
			}
			else if (tuple.Item1 >= 5)
			{
				num3 = 75;
			}
			if (num3 > 0)
			{
				EconomyRewardTicks.CreditJobCash(player, "lawnmower", num3, "lawnmower_bonus");
				GameLog.Money("server", $"player({characterData.UUID})", num, "lawnBonusWay");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusPay, num3), 3000);
				Zdobich.AddWorkQuestEarnings(player, num3);
			}
		}
		catch (Exception ex)
		{
			Log.Write("mowerCheckpointEnterWay Exception: " + ex.ToString());
		}
	}
}
