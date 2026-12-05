using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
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

internal class Bus : Script
{
	internal class BusCheck
	{
		public Vector3 Pos { get; }

		public bool IsStop { get; }

		public BusCheck(Vector3 pos, bool isStop = false)
		{
			Pos = pos;
			IsStop = isStop;
		}
	}

	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("Jobs.Bus");

	private const string DataRentPed = "BUS_RENT_PED";

	private static List<string> BusWaysNames = new List<string> { "[Городской 1] EMS - Old City Hall - Market - Driving School - NEWS - LSPD", "[Городской 2] EMS - Old City Hall - Market - Driving School - NEWS - LSPD", "[Городской 3] EMS - Old City Hall - Market - Driving School - NEWS - LSPD" };

	private static List<List<BusCheck>> BusWays = new List<List<BusCheck>>
	{
		new List<BusCheck>
		{
			new BusCheck(new Vector3(463.78735, -674.06415, 27.818863)),
			new BusCheck(new Vector3(353.81128, -673.3719, 29.834314)),
			new BusCheck(new Vector3(308.50708, -764.00635, 29.754377), isStop: true),
			new BusCheck(new Vector3(298.45306, -812.08545, 29.841228)),
			new BusCheck(new Vector3(241.48691, -832.1899, 30.405945)),
			new BusCheck(new Vector3(214.81517, -733.6068, 34.60165)),
			new BusCheck(new Vector3(274.30054, -586.10626, 43.644268), isStop: true),
			new BusCheck(new Vector3(313.15225, -485.85574, 43.750698)),
			new BusCheck(new Vector3(451.86758, -351.58432, 47.82203)),
			new BusCheck(new Vector3(522.57794, -205.16173, 52.396324)),
			new BusCheck(new Vector3(575.04987, -89.98442, 69.04095)),
			new BusCheck(new Vector3(694.20636, -2.577138, 84.63317)),
			new BusCheck(new Vector3(769.78326, 106.87052, 79.26235)),
			new BusCheck(new Vector3(761.2202, 176.63538, 82.423584), isStop: true),
			new BusCheck(new Vector3(614.37085, 232.57607, 102.10711)),
			new BusCheck(new Vector3(436.92944, 293.80518, 103.45449)),
			new BusCheck(new Vector3(267.4122, 341.5739, 105.97788)),
			new BusCheck(new Vector3(89.18705, 336.86612, 112.95764)),
			new BusCheck(new Vector3(19.09471, 233.38876, 109.88524)),
			new BusCheck(new Vector3(-35.34923, 83.759674, 75.335236)),
			new BusCheck(new Vector3(-70.66857, -54.56637, 61.304157)),
			new BusCheck(new Vector3(-115.73929, -84.75978, 57.15646)),
			new BusCheck(new Vector3(-251.53116, -56.768105, 50.025047)),
			new BusCheck(new Vector3(-319.9071, -177.89638, 39.713936)),
			new BusCheck(new Vector3(-517.8612, -269.98218, 35.961834), isStop: true),
			new BusCheck(new Vector3(-637.0907, -340.11807, 35.28972)),
			new BusCheck(new Vector3(-745.4498, -326.02478, 36.69483)),
			new BusCheck(new Vector3(-968.3309, -216.46997, 38.240185)),
			new BusCheck(new Vector3(-1287.9657, -53.025146, 47.223648), isStop: true),
			new BusCheck(new Vector3(-1477.9679, -99.27132, 51.35809)),
			new BusCheck(new Vector3(-1607.1597, -212.67621, 55.260513)),
			new BusCheck(new Vector3(-1679.347, -341.61438, 49.420418)),
			new BusCheck(new Vector3(-1770.7251, -441.78616, 42.275208)),
			new BusCheck(new Vector3(-1882.2374, -380.65005, 48.945312), isStop: true),
			new BusCheck(new Vector3(-1929.1748, -315.1801, 45.75602)),
			new BusCheck(new Vector3(-1919.2212, -213.98195, 36.42688)),
			new BusCheck(new Vector3(-2077.2607, -181.1639, 23.561241)),
			new BusCheck(new Vector3(-2165.0835, -313.60608, 13.513528)),
			new BusCheck(new Vector3(-2116.118, -377.2931, 13.309739)),
			new BusCheck(new Vector3(-1886.9792, -559.1868, 12.175919)),
			new BusCheck(new Vector3(-1731.1263, -700.6112, 10.700001), isStop: true),
			new BusCheck(new Vector3(-1636.2358, -763.39386, 10.722627)),
			new BusCheck(new Vector3(-1447.6786, -841.2925, 16.146486)),
			new BusCheck(new Vector3(-1290.3981, -900.5671, 11.873873)),
			new BusCheck(new Vector3(-1154.48, -832.8742, 14.824876)),
			new BusCheck(new Vector3(-1033.4685, -806.7502, 17.812508)),
			new BusCheck(new Vector3(-857.21796, -971.69055, 15.455125)),
			new BusCheck(new Vector3(-754.7794, -1160.3079, 11.13419)),
			new BusCheck(new Vector3(-688.2619, -1249.8187, 11.083057), isStop: true),
			new BusCheck(new Vector3(-648.5486, -1293.1781, 11.160974)),
			new BusCheck(new Vector3(-544.2863, -1165.2975, 19.551844)),
			new BusCheck(new Vector3(-521.17126, -937.24036, 24.423046), isStop: true),
			new BusCheck(new Vector3(-457.6673, -845.75977, 31.06772)),
			new BusCheck(new Vector3(-252.32465, -881.33875, 31.207403), isStop: true),
			new BusCheck(new Vector3(-126.848404, -919.5824, 29.803246)),
			new BusCheck(new Vector3(1.3415923, -967.2384, 29.886044)),
			new BusCheck(new Vector3(354.1879, -1060.4279, 29.867931), isStop: true),
			new BusCheck(new Vector3(402.01562, -998.7102, 29.867247)),
			new BusCheck(new Vector3(454.75784, -958.1483, 28.884958)),
			new BusCheck(new Vector3(503.65225, -890.3943, 26.0824)),
			new BusCheck(new Vector3(507.85663, -750.52423, 25.299847))
		},
		new List<BusCheck>
		{
			new BusCheck(new Vector3(463.78735, -674.06415, 27.818863)),
			new BusCheck(new Vector3(353.81128, -673.3719, 29.834314)),
			new BusCheck(new Vector3(308.50708, -764.00635, 29.754377), isStop: true),
			new BusCheck(new Vector3(298.45306, -812.08545, 29.841228)),
			new BusCheck(new Vector3(241.48691, -832.1899, 30.405945)),
			new BusCheck(new Vector3(214.81517, -733.6068, 34.60165)),
			new BusCheck(new Vector3(274.30054, -586.10626, 43.644268), isStop: true),
			new BusCheck(new Vector3(313.15225, -485.85574, 43.750698)),
			new BusCheck(new Vector3(451.86758, -351.58432, 47.82203)),
			new BusCheck(new Vector3(522.57794, -205.16173, 52.396324)),
			new BusCheck(new Vector3(575.04987, -89.98442, 69.04095)),
			new BusCheck(new Vector3(694.20636, -2.577138, 84.63317)),
			new BusCheck(new Vector3(769.78326, 106.87052, 79.26235)),
			new BusCheck(new Vector3(761.2202, 176.63538, 82.423584), isStop: true),
			new BusCheck(new Vector3(614.37085, 232.57607, 102.10711)),
			new BusCheck(new Vector3(436.92944, 293.80518, 103.45449)),
			new BusCheck(new Vector3(267.4122, 341.5739, 105.97788)),
			new BusCheck(new Vector3(89.18705, 336.86612, 112.95764)),
			new BusCheck(new Vector3(19.09471, 233.38876, 109.88524)),
			new BusCheck(new Vector3(-35.34923, 83.759674, 75.335236)),
			new BusCheck(new Vector3(-70.66857, -54.56637, 61.304157)),
			new BusCheck(new Vector3(-115.73929, -84.75978, 57.15646)),
			new BusCheck(new Vector3(-251.53116, -56.768105, 50.025047)),
			new BusCheck(new Vector3(-319.9071, -177.89638, 39.713936)),
			new BusCheck(new Vector3(-517.8612, -269.98218, 35.961834), isStop: true),
			new BusCheck(new Vector3(-637.0907, -340.11807, 35.28972)),
			new BusCheck(new Vector3(-745.4498, -326.02478, 36.69483)),
			new BusCheck(new Vector3(-968.3309, -216.46997, 38.240185)),
			new BusCheck(new Vector3(-1287.9657, -53.025146, 47.223648), isStop: true),
			new BusCheck(new Vector3(-1477.9679, -99.27132, 51.35809)),
			new BusCheck(new Vector3(-1607.1597, -212.67621, 55.260513)),
			new BusCheck(new Vector3(-1679.347, -341.61438, 49.420418)),
			new BusCheck(new Vector3(-1770.7251, -441.78616, 42.275208)),
			new BusCheck(new Vector3(-1882.2374, -380.65005, 48.945312), isStop: true),
			new BusCheck(new Vector3(-1929.1748, -315.1801, 45.75602)),
			new BusCheck(new Vector3(-1919.2212, -213.98195, 36.42688)),
			new BusCheck(new Vector3(-2077.2607, -181.1639, 23.561241)),
			new BusCheck(new Vector3(-2165.0835, -313.60608, 13.513528)),
			new BusCheck(new Vector3(-2116.118, -377.2931, 13.309739)),
			new BusCheck(new Vector3(-1886.9792, -559.1868, 12.175919)),
			new BusCheck(new Vector3(-1731.1263, -700.6112, 10.700001), isStop: true),
			new BusCheck(new Vector3(-1636.2358, -763.39386, 10.722627)),
			new BusCheck(new Vector3(-1447.6786, -841.2925, 16.146486)),
			new BusCheck(new Vector3(-1290.3981, -900.5671, 11.873873)),
			new BusCheck(new Vector3(-1154.48, -832.8742, 14.824876)),
			new BusCheck(new Vector3(-1033.4685, -806.7502, 17.812508)),
			new BusCheck(new Vector3(-857.21796, -971.69055, 15.455125)),
			new BusCheck(new Vector3(-754.7794, -1160.3079, 11.13419)),
			new BusCheck(new Vector3(-688.2619, -1249.8187, 11.083057), isStop: true),
			new BusCheck(new Vector3(-648.5486, -1293.1781, 11.160974)),
			new BusCheck(new Vector3(-544.2863, -1165.2975, 19.551844)),
			new BusCheck(new Vector3(-521.17126, -937.24036, 24.423046), isStop: true),
			new BusCheck(new Vector3(-457.6673, -845.75977, 31.06772)),
			new BusCheck(new Vector3(-252.32465, -881.33875, 31.207403), isStop: true),
			new BusCheck(new Vector3(-126.848404, -919.5824, 29.803246)),
			new BusCheck(new Vector3(1.3415923, -967.2384, 29.886044)),
			new BusCheck(new Vector3(354.1879, -1060.4279, 29.867931), isStop: true),
			new BusCheck(new Vector3(402.01562, -998.7102, 29.867247)),
			new BusCheck(new Vector3(454.75784, -958.1483, 28.884958)),
			new BusCheck(new Vector3(503.65225, -890.3943, 26.0824)),
			new BusCheck(new Vector3(507.85663, -750.52423, 25.299847))
		},
		new List<BusCheck>
		{
			new BusCheck(new Vector3(463.78735, -674.06415, 27.818863)),
			new BusCheck(new Vector3(353.81128, -673.3719, 29.834314)),
			new BusCheck(new Vector3(308.50708, -764.00635, 29.754377), isStop: true),
			new BusCheck(new Vector3(298.45306, -812.08545, 29.841228)),
			new BusCheck(new Vector3(241.48691, -832.1899, 30.405945)),
			new BusCheck(new Vector3(214.81517, -733.6068, 34.60165)),
			new BusCheck(new Vector3(274.30054, -586.10626, 43.644268), isStop: true),
			new BusCheck(new Vector3(313.15225, -485.85574, 43.750698)),
			new BusCheck(new Vector3(451.86758, -351.58432, 47.82203)),
			new BusCheck(new Vector3(522.57794, -205.16173, 52.396324)),
			new BusCheck(new Vector3(575.04987, -89.98442, 69.04095)),
			new BusCheck(new Vector3(694.20636, -2.577138, 84.63317)),
			new BusCheck(new Vector3(769.78326, 106.87052, 79.26235)),
			new BusCheck(new Vector3(761.2202, 176.63538, 82.423584), isStop: true),
			new BusCheck(new Vector3(614.37085, 232.57607, 102.10711)),
			new BusCheck(new Vector3(436.92944, 293.80518, 103.45449)),
			new BusCheck(new Vector3(267.4122, 341.5739, 105.97788)),
			new BusCheck(new Vector3(89.18705, 336.86612, 112.95764)),
			new BusCheck(new Vector3(19.09471, 233.38876, 109.88524)),
			new BusCheck(new Vector3(-35.34923, 83.759674, 75.335236)),
			new BusCheck(new Vector3(-70.66857, -54.56637, 61.304157)),
			new BusCheck(new Vector3(-115.73929, -84.75978, 57.15646)),
			new BusCheck(new Vector3(-251.53116, -56.768105, 50.025047)),
			new BusCheck(new Vector3(-319.9071, -177.89638, 39.713936)),
			new BusCheck(new Vector3(-517.8612, -269.98218, 35.961834), isStop: true),
			new BusCheck(new Vector3(-637.0907, -340.11807, 35.28972)),
			new BusCheck(new Vector3(-745.4498, -326.02478, 36.69483)),
			new BusCheck(new Vector3(-968.3309, -216.46997, 38.240185)),
			new BusCheck(new Vector3(-1287.9657, -53.025146, 47.223648), isStop: true),
			new BusCheck(new Vector3(-1477.9679, -99.27132, 51.35809)),
			new BusCheck(new Vector3(-1607.1597, -212.67621, 55.260513)),
			new BusCheck(new Vector3(-1679.347, -341.61438, 49.420418)),
			new BusCheck(new Vector3(-1770.7251, -441.78616, 42.275208)),
			new BusCheck(new Vector3(-1882.2374, -380.65005, 48.945312), isStop: true),
			new BusCheck(new Vector3(-1929.1748, -315.1801, 45.75602)),
			new BusCheck(new Vector3(-1919.2212, -213.98195, 36.42688)),
			new BusCheck(new Vector3(-2077.2607, -181.1639, 23.561241)),
			new BusCheck(new Vector3(-2165.0835, -313.60608, 13.513528)),
			new BusCheck(new Vector3(-2116.118, -377.2931, 13.309739)),
			new BusCheck(new Vector3(-1886.9792, -559.1868, 12.175919)),
			new BusCheck(new Vector3(-1731.1263, -700.6112, 10.700001), isStop: true),
			new BusCheck(new Vector3(-1636.2358, -763.39386, 10.722627)),
			new BusCheck(new Vector3(-1447.6786, -841.2925, 16.146486)),
			new BusCheck(new Vector3(-1290.3981, -900.5671, 11.873873)),
			new BusCheck(new Vector3(-1154.48, -832.8742, 14.824876)),
			new BusCheck(new Vector3(-1033.4685, -806.7502, 17.812508)),
			new BusCheck(new Vector3(-857.21796, -971.69055, 15.455125)),
			new BusCheck(new Vector3(-754.7794, -1160.3079, 11.13419)),
			new BusCheck(new Vector3(-688.2619, -1249.8187, 11.083057), isStop: true),
			new BusCheck(new Vector3(-648.5486, -1293.1781, 11.160974)),
			new BusCheck(new Vector3(-544.2863, -1165.2975, 19.551844)),
			new BusCheck(new Vector3(-521.17126, -937.24036, 24.423046), isStop: true),
			new BusCheck(new Vector3(-457.6673, -845.75977, 31.06772)),
			new BusCheck(new Vector3(-252.32465, -881.33875, 31.207403), isStop: true),
			new BusCheck(new Vector3(-126.848404, -919.5824, 29.803246)),
			new BusCheck(new Vector3(1.3415923, -967.2384, 29.886044)),
			new BusCheck(new Vector3(354.1879, -1060.4279, 29.867931), isStop: true),
			new BusCheck(new Vector3(402.01562, -998.7102, 29.867247)),
			new BusCheck(new Vector3(454.75784, -958.1483, 28.884958)),
			new BusCheck(new Vector3(503.65225, -890.3943, 26.0824)),
			new BusCheck(new Vector3(507.85663, -750.52423, 25.299847))
		}
	};

	public static Dictionary<string, Vector3> BusStations = new Dictionary<string, Vector3>
	{
		{
			"LSPD",
			new Vector3(394.8946, -990.8792, 30.60689)
		},
		{
			"Main Square",
			new Vector3(-528.8386, -328.6082, 36.34783)
		},
		{
			"FIB",
			new Vector3(-1621.519, -532.9644, 35.70459)
		},
		{
			"West Side",
			new Vector3(19.75618, -1533.853, 30.54906)
		},
		{
			"Airport",
			new Vector3(-1032.82, -2723.92, 14.99705)
		},
		{
			"Airport Hotel",
			new Vector3(-888.1733, -2186.11, 9.900888)
		},
		{
			"Driving School",
			new Vector3(-663.498, -1244.046, 11.90458)
		},
		{
			"Lawn Mower",
			new Vector3(-1354.111, -43.5153, 52.53339)
		},
		{
			"Power Station",
			new Vector3(740.4898, 100.5469, 81.29053)
		},
		{
			"Taxi",
			new Vector3(918.1192, -188.8451, 74.84467)
		},
		{
			"Truck Station",
			new Vector3(602.8403, -3018.18, 6.131153)
		},
		{
			"East Side",
			new Vector3(837.6479, -1807.675, 29.10327)
		},
		{
			"Collector",
			new Vector3(807.4769, -1195.802, 27.39124)
		},
		{
			"Mechanic",
			new Vector3(449.7962, -1249.931, 30.22602)
		},
		{
			"Chumash",
			new Vector3(-3104.435, 1097.097, 20.59407)
		},
		{
			"Paleto Bay",
			new Vector3(-151.3444, 6211.825, 31.31864)
		},
		{
			"Sandy Shores",
			new Vector3(1856.94, 3669.111, 34.11074)
		}
	};

	public static void OpenNpcMenu(ExtPlayer player, int pedIndex)
	{
		WorkManager.OpenRentJobNpcMenu(player, pedIndex, 4, "npc_bus", "BUS_RENT_PED");
	}

	public static void Take(ExtPlayer player, int index)
	{
		WorkManager.TakeRentJobNpc(player, index, 4, "BUS_RENT_PED");
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStartHandler()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Bus.onResourceStartHandler", () =>
		{
			onResourceStartHandler();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < BusWays.Count; num++)
			{
				for (int num2 = 0; num2 < BusWays[num].Count; num2++)
				{
					CustomColShape.CreateCylinderColShape(BusWays[num][num2].Pos, 4f, 3f, 0u, ColShapeEnums.BusWays, num, num2);
				}
			}
			foreach (KeyValuePair<string, Vector3> busStation in BusStations)
			{
				NAPI.TextLabel.CreateTextLabel("~w~Автобусная остановка\n~o~" + busStation.Key, busStation.Value, 30f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStartHandler Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.BusWays, true, false)]
	public static void InBusWays(ExtPlayer player, int Index, int ListId)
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
			if (vehicleLocalData == null)
			{
				return;
			}
			if (vehicleLocalData.WorkId != JobsId.Bus || vehicleLocalData.WorkDriver != characterData.UUID || characterData.WorkID != 4 || !sessionData.WorkData.OnWork || sessionData.WorkData.WorkWay != Index)
			{
				return;
			}
			int way = sessionData.WorkData.WorkWay;
			if (ListId != sessionData.WorkData.WorkCheck)
			{
				return;
			}
			int check = sessionData.WorkData.WorkCheck;
			if (sessionData.WorkData.BusOnStop)
			{
				return;
			}
			if (!BusWays[way][check].IsStop)
			{
				if (sessionData.WorkData.WorkCheck != check)
				{
					return;
				}
				if (check + 1 != BusWays[way].Count)
				{
					check++;
				}
				else
				{
					check = 0;
				}
				Vector3 vector = ((check + 1 != BusWays[way].Count) ? (BusWays[way][check + 1].Pos - new Vector3(0.0, 0.0, 0.12)) : (BusWays[way][0].Pos - new Vector3(0.0, 0.0, 1.12)));
				Color color = (BusWays[way][check].IsStop ? new Color(255, 255, 255) : new Color(255, 0, 0));
				ClientEvents.createCheckpoint(player, 3.ToString(), 1, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).X, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).Y, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).Z, 4f, 0, color.Red, color.Green, color.Blue, vector.X, vector.Y, vector.Z);
				ClientEvents.createWaypoint(player, BusWays[way][check].Pos.X, BusWays[way][check].Pos.Y);
				ClientEvents.createWorkBlip(player, BusWays[way][check].Pos.X, BusWays[way][check].Pos.Y, BusWays[way][check].Pos.Z);
				sessionData.WorkData.WorkCheck = check;
				int num = Convert.ToInt32((float)EconomyConfig.BuswaysPayments[way] * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
				(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(4) ? (((int, float))Main.GetPlayerJobLevelBonus(4, characterData.JobSkills[4])) : (0, 1f));
				if (tuple.Item1 >= 1)
				{
					num = Convert.ToInt32((float)num * tuple.Item2);
				}
				EconomyRewardTicks.CreditJobCash(player, "bus", num, "bus_pay");
				GameLog.Money("server", $"player({characterData.UUID})", num, "busCheck");
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 64);
				if (characterData.JobSkills.ContainsKey(4))
				{
					if (characterData.JobSkills[4] < 70000)
					{
						characterData.JobSkills[4]++;
					}
				}
				else
				{
					characterData.JobSkills.Add(4, 1);
				}
				Zdobich.AddWorkQuestEarnings(player, num);
			}
			else
			{
				if (sessionData.WorkData.WorkCheck != check)
				{
					return;
				}
				ClientEvents.deleteCheckpoint(player, 3.ToString());
				ClientEvents.deleteWorkBlip(player);
				ClientEvents.freeze(player, true);
				sessionData.WorkData.BusOnStop = true;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BusStop), 6000);
				Vector3 mypos = player.Position;
				int timerPlayerId = player.Value;
				int timerGeneration = sessionData.SessionGeneration;
				sessionData.TimersData.BusTimer = Timers.StartOnce(5000, () =>
				{
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
					{
						timer_busStop(player2, way, check, mypos);
					}
				}, isnapitask: true, "InBusWays", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Bus.cs", 723);
				{
					foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(mypos, 30f))
					{
						if (item.IsCharacterData())
						{
							Trigger.SendChatMessage(item, LangFunc.GetText(LangType.Ru, DataName.NextBus, BusWaysNames[way]));
						}
					}
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("busCheckpointEnterWay Exception: " + ex.ToString());
		}
	}

	private static void timer_busStop(ExtPlayer player, int way, int check, Vector3 mypos)
	{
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
			if (sessionData.TimersData.BusTimer != null)
			{
				Timers.Stop(sessionData.TimersData.BusTimer);
				sessionData.TimersData.BusTimer = null;
			}
			if (characterData.WorkID != 4 || !sessionData.WorkData.OnWork || sessionData.WorkData.WorkWay != way || sessionData.WorkData.WorkCheck != check || !player.IsInVehicle || player.VehicleSeat != 0 || player.Position.DistanceTo(mypos) > 8f)
			{
				sessionData.WorkData.BusOnStop = false;
				ClientEvents.freeze(player, false);
				return;
			}
			VehicleLocalData vehicleLocalData = ExtVehicle.FromVehicle(player.Vehicle)?.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.WorkId != JobsId.Bus || vehicleLocalData.WorkDriver != characterData.UUID)
			{
				sessionData.WorkData.BusOnStop = false;
				ClientEvents.freeze(player, false);
				return;
			}
			sessionData.WorkData.BusOnStop = false;
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanGoNext), 3000);
			int num = Convert.ToInt32((float)EconomyConfig.BuswaysPayments[way] * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(4) ? (((int, float))Main.GetPlayerJobLevelBonus(4, characterData.JobSkills[4])) : (0, 1f));
			if (tuple.Item1 >= 1)
			{
				num = Convert.ToInt32((float)num * tuple.Item2);
			}
			EconomyRewardTicks.CreditJobCash(player, "bus", num, "bus_pay");
			GameLog.Money("server", $"player({characterData.UUID})", num, "busCheck");
			check = ((check + 1 != BusWays[way].Count) ? (check + 1) : 0);
			Vector3 vector = ((check + 1 < BusWays[way].Count) ? (BusWays[way][check + 1].Pos - new Vector3(0.0, 0.0, 0.12)) : (BusWays[way][0].Pos - new Vector3(0.0, 0.0, 1.12)));
			Color color = (BusWays[way][check].IsStop ? new Color(255, 255, 255) : new Color(255, 0, 0));
			ClientEvents.createCheckpoint(player, 3.ToString(), 1, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).X, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).Y, (BusWays[way][check].Pos - new Vector3(0.0, 0.0, 1.12)).Z, 4f, 0, color.Red, color.Green, color.Blue, vector.X, vector.Y, vector.Z);
			ClientEvents.createWaypoint(player, BusWays[way][check].Pos.X, BusWays[way][check].Pos.Y);
			ClientEvents.createWorkBlip(player, BusWays[way][check].Pos.X, BusWays[way][check].Pos.Y, BusWays[way][check].Pos.Z);
			ClientEvents.freeze(player, false);
			sessionData.WorkData.WorkCheck = check;
			if (characterData.JobSkills.ContainsKey(4))
			{
				if (characterData.JobSkills[4] < 70000)
				{
					characterData.JobSkills[4]++;
				}
			}
			else
			{
				characterData.JobSkills.Add(4, 1);
			}
			Zdobich.AddWorkQuestEarnings(player, num);
			foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(mypos, 30f))
			{
				if (item.IsCharacterData())
				{
					Notify.Send(item, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BusStartsWay, BusWaysNames[way]), 1000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("timer_busStop Exception: " + ex.ToString());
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
			ClientEvents.deleteCheckpoint(player, 3.ToString());
			ClientEvents.deleteWorkBlip(player);
			return true;
		}
		return false;
	}

	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null || WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			return;
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int>
		{
			{ 0, 0 },
			{ 1, 0 },
			{ 2, 0 }
		};
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			SessionData sessionData2 = player2.GetSessionData();
			if (sessionData2 != null)
			{
				CharacterData characterData = player2.GetCharacterData();
				if (characterData != null && characterData.WorkID == 4 && sessionData2.WorkData.OnWork)
				{
					dictionary[sessionData2.WorkData.WorkWay]++;
				}
			}
		}
		int num = -1;
		for (int i = 0; i < dictionary.Count; i++)
		{
			if (dictionary[i] == 0)
			{
				num = i;
				break;
			}
		}
		if (num == -1)
		{
			for (int j = 0; j < dictionary.Count; j++)
			{
				if (dictionary[j] == 1)
				{
					num = j;
					break;
				}
			}
		}
		if (num == -1)
		{
			num = 0;
		}
		sessionData.WorkData.OnWork = true;
		EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
		sessionData.WorkData.WorkWay = num;
		sessionData.WorkData.WorkCheck = 0;
		ClientEvents.createCheckpoint(player, 3.ToString(), 1, (BusWays[num][0].Pos - new Vector3(0.0, 0.0, 1.12)).X, (BusWays[num][0].Pos - new Vector3(0.0, 0.0, 1.12)).Y, (BusWays[num][0].Pos - new Vector3(0.0, 0.0, 1.12)).Z, 4f, 0, 255, 0, 0, (BusWays[num][1].Pos - new Vector3(0.0, 0.0, 1.12)).X, (BusWays[num][1].Pos - new Vector3(0.0, 0.0, 1.12)).Y, (BusWays[num][1].Pos - new Vector3(0.0, 0.0, 1.12)).Z);
		ClientEvents.createWaypoint(player, BusWays[num][0].Pos.X, BusWays[num][0].Pos.Y);
		ClientEvents.createWorkBlip(player, BusWays[num][0].Pos.X, BusWays[num][0].Pos.Y, BusWays[num][0].Pos.Z);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouRentBus, BusWaysNames[num]), 10000);
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public static void OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seatId)
	{
		if (player == null || vehicle == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
		if (extVehicle == null || !extVehicle.Exists || seatId == 0 || player.GetSessionData() == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.WorkId == JobsId.Bus)
		{
			string busOp = EconomyOperationKeys.ForAttempt("job", "bus_pay", characterData.UUID, $"cost:{EconomyConfig.BusPay}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			int busUuid = characterData.UUID;
			int busPay = EconomyConfig.BusPay;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(live, busOp, "job", "bus_pay", busPay, "busPay").ConfigureAwait(continueOnCapturedContext: false)))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						VehicleManager.WarpPlayerOutOfVehicle(live);
					}, "OnPlayerEnterVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Bus.cs", 924).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BusPayed, busPay), 3000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(live, 63);
						FractionData fractionData = Manager.GetFractionData(6);
						if (fractionData != null)
						{
							lock (Manager.GetStockLock(fractionData.Id))
							{
								fractionData.Money += busPay;
							}
						}
						GameLog.Money($"player({busUuid})", "frac(6)", busPay, "busPay");
					}, "OnPlayerEnterVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Bus.cs", 932).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerEnterVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Bus.cs", 920) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
