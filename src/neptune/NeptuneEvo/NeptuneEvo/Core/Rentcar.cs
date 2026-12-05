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
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.Supplier;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic.Orders;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Rentcar : Script
{
	private class RentBlipData
	{
		public int BlipId { get; set; }

		public string BlipName { get; set; }

		public int Color { get; set; }

		public RentBlipData(int BlipId, string BlipName, int Color)
		{
			this.BlipId = BlipId;
			this.BlipName = BlipName;
			this.Color = Color;
		}
	}

	private static readonly nLog Log = new nLog("Core.Rentcar");

	private static int _moneyAttemptSeq;

	private static Dictionary<ExtVehicle, DateTime> ParkingVehiclesCheckTime = new Dictionary<ExtVehicle, DateTime>();

	private static Color[] RentColorData = new Color[9]
	{
		new Color(0, 0, 0),
		new Color(225, 225, 225),
		new Color(230, 0, 0),
		new Color(255, 115, 0),
		new Color(240, 240, 0),
		new Color(0, 230, 0),
		new Color(0, 205, 255),
		new Color(0, 0, 230),
		new Color(190, 60, 165)
	};

	public static RentCarData[] RentCarsData = new RentCarData[114]
	{
		new RentCarData(0, "Faggio2", 15, new List<RentCarId> { RentCarId.None }),
		new RentCarData(1, "Sanchez", 25, new List<RentCarId> { RentCarId.None }),
		new RentCarData(2, "Retinue", 65, new List<RentCarId> { RentCarId.None }),
		new RentCarData(3, "Washington", 70, new List<RentCarId> { RentCarId.None }),
		new RentCarData(4, "Primo", 75, new List<RentCarId> { RentCarId.None }),
		new RentCarData(5, "Surge", 85, new List<RentCarId> { RentCarId.None }),
		new RentCarData(6, "Asea", 95, new List<RentCarId> { RentCarId.None }),
		new RentCarData(7, "Sugoi", 200, new List<RentCarId> { RentCarId.None }),
		new RentCarData(8, "rs72", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(9, "gt63s", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(10, "cayen19", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(11, "63gls", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(12, "bmwx7", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(13, "bmwm7", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(14, "viper", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(15, "models", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(16, "5series", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(17, "f150", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(18, "q8", 10000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(19, "countach", 15000, new List<RentCarId> { RentCarId.Civilian }),
		new RentCarData(20, "ff12", 30000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(21, "r820", 20000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(22, "g55", 15000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(23, "fx50s", 15000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(24, "evo10", 15000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(25, "cesc21", 10000, new List<RentCarId> { RentCarId.Cycling }),
		new RentCarData(26, "Scorcher", 25, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(27, "Manchez", 50, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(28, "Bf400", 75, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(29, "Fcr", 85, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(30, "Blazer", 90, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(31, "Verus", 100, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(32, "Patriot", 125, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(33, "Everon", 175, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(34, "Dubsta3", 250, new List<RentCarId> { RentCarId.OffRoad }),
		new RentCarData(35, "Suntrap", 150, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(36, "Seashark", 250, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(37, "Tropic", 300, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(38, "Squalo", 350, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(39, "Jetmax", 375, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(40, "Dinghy", 400, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(41, "Speeder", 500, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(42, "Toro", 550, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(43, "Longfin", 600, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(44, "Marquis", 800, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(45, "Submersible2", 1000, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(46, "Avisa", 1250, new List<RentCarId> { RentCarId.WaterBased }),
		new RentCarData(47, "Havok", 350, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(48, "Seasparrow", 400, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(49, "Seasparrow2", 400, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(50, "Buzzard2", 500, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(51, "Maverick", 550, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(52, "Frogger", 600, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(53, "Swift", 800, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(54, "Supervolito2", 1000, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(55, "Volatus", 1250, new List<RentCarId> { RentCarId.Helicopter }),
		new RentCarData(56, "Microlight", 450, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(57, "Duster", 500, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(58, "Dodo", 550, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(59, "Mammatus", 600, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(60, "Velum", 625, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(61, "Cuban800", 650, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(62, "Seabreeze", 700, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(63, "Vestra", 725, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(64, "Shamal", 900, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(65, "Nimbus", 950, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(66, "Miljet", 1000, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(67, "Luxor", 1250, new List<RentCarId> { RentCarId.Aeroplane }),
		new RentCarData(68, "Superd", 250, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(69, "Windsor2", 275, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(70, "Cognoscenti", 300, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(71, "Stretch", 350, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(72, "Patriot2", 400, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(73, "Pbus2", 450, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(74, "Romero", 750, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(75, "Hustler", 1000, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(76, "Stafford", 1250, new List<RentCarId> { RentCarId.Holiday }),
		new RentCarData(77, "Weevil", 250, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(78, "Coquette4", 300, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(79, "Paragon", 350, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(80, "Jb7002", 375, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(81, "Btype3", 500, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(82, "Zentorno", 600, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(83, "Nero2", 750, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(84, "Tyrant", 800, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(85, "Italirsx", 900, new List<RentCarId> { RentCarId.Elite }),
		new RentCarData(86, "Veto", 150, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(87, "Bifta", 175, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(88, "Sultan2", 225, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(89, "Omnis", 250, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(90, "Hotring", 300, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(91, "Comet4", 350, new List<RentCarId> { RentCarId.Rally }),
		new RentCarData(92, "taxi", 25, new List<RentCarId> { RentCarId.JobTaxi }, JobsId.Taxi),
		new RentCarData(93, "cognoscenti", 100, new List<RentCarId> { RentCarId.JobTaxi }, JobsId.Taxi),
		new RentCarData(94, "bmwm5", 800, new List<RentCarId> { RentCarId.JobTaxi }, JobsId.Taxi),
		new RentCarData(95, "mower", 0, new List<RentCarId> { RentCarId.JobLawnmower }, JobsId.Lawnmower),
		new RentCarData(96, "airbus", 10, new List<RentCarId> { RentCarId.JobBus }, JobsId.Bus),
		new RentCarData(97, "bus", 15, new List<RentCarId> { RentCarId.JobBus }, JobsId.Bus),
		new RentCarData(98, "coach", 20, new List<RentCarId> { RentCarId.JobBus }, JobsId.Bus),
		new RentCarData(99, "pounder", 0, new List<RentCarId> { RentCarId.JobTrucker }, JobsId.Trucker),
		new RentCarData(100, "benson", 0, new List<RentCarId> { RentCarId.JobTrucker }, JobsId.Trucker),
		new RentCarData(101, "rallytruck", 0, new List<RentCarId> { RentCarId.JobTrucker }, JobsId.Trucker),
		new RentCarData(102, "vclass", 0, new List<RentCarId> { RentCarId.JobSupplier }, JobsId.Supplier),
		new RentCarData(103, "stockade", 10, new List<RentCarId> { RentCarId.JobCollector }, JobsId.CashCollector),
		new RentCarData(104, "terbyte", 15, new List<RentCarId> { RentCarId.JobCollector }, JobsId.CashCollector),
		new RentCarData(105, "rallytruck", 20, new List<RentCarId> { RentCarId.JobCollector }, JobsId.CashCollector),
		new RentCarData(106, "caracara2", 10, new List<RentCarId> { RentCarId.JobMechanic }, JobsId.CarMechanic),
		new RentCarData(107, "nspeedo", 10, new List<RentCarId> { RentCarId.JobPostman }, JobsId.Postman),
		new RentCarData(108, "snowmobile", 50, new List<RentCarId> { RentCarId.SnowCity }),
		new RentCarData(109, "scorcher", 30, new List<RentCarId> { RentCarId.SnowCity }),
		new RentCarData(110, "sanchez2", 40, new List<RentCarId> { RentCarId.SnowCity }),
		new RentCarData(111, "manchez", 45, new List<RentCarId> { RentCarId.SnowCity }),
		new RentCarData(112, "verus", 60, new List<RentCarId> { RentCarId.SnowCity }),
		new RentCarData(113, "blazer", 55, new List<RentCarId> { RentCarId.SnowCity })
	};

	private static RentCarSpawn[] RentCarsSpawn = new RentCarSpawn[684]
	{
		new RentCarSpawn(1, new Vector3(-174.5694, -181.5158, 43.18488), new Vector3(-0.05705871f, -0.1541872f, 340.2171f)),
		new RentCarSpawn(1, new Vector3(-177.9232, -180.3944, 43.1904), new Vector3(-0.06142293f, -0.1456173f, 340.7091f)),
		new RentCarSpawn(1, new Vector3(-181.2611, -179.2929, 43.1919), new Vector3(0.1182507f, -0.05557432f, 340.5893f)),
		new RentCarSpawn(1, new Vector3(-184.4611, -178.2069, 43.19278), new Vector3(0.08228108f, -0.0325385f, 340.8163f)),
		new RentCarSpawn(1, new Vector3(-187.6113, -177.1798, 43.19285), new Vector3(0.1143083f, -0.04350877f, 341.3497f)),
		new RentCarSpawn(1, new Vector3(-190.9109, -176.1367, 43.19333), new Vector3(0.1034455f, -0.1197823f, 341.5069f)),
		new RentCarSpawn(1, new Vector3(-171.7888, -167.1982, 43.18843), new Vector3(0.02188119f, -0.04304371f, 340.8701f)),
		new RentCarSpawn(1, new Vector3(-185.1973, -162.5179, 43.18881), new Vector3(0.004956556f, 0.004005647f, 340.1981f)),
		new RentCarSpawn(2, new Vector3(-1035.0071, -2730.0437, 19.839046), new Vector3(-0.3448902f, 2.6917717f, -123.319756f)),
		new RentCarSpawn(2, new Vector3(-1040.7385, -2726.5486, 19.843744), new Vector3(-0.22194527f, 2.9797206f, -120.39029f)),
		new RentCarSpawn(2, new Vector3(-1047.8021, -2722.4624, 19.840067), new Vector3(-0.34462228f, 3.080028f, -121.42192f)),
		new RentCarSpawn(2, new Vector3(-1054.569, -2718.28, 19.853424), new Vector3(-0.103576995f, 2.9660633f, -120.50252f)),
		new RentCarSpawn(2, new Vector3(-1059.8497, -2715.1824, 19.839005), new Vector3(-0.29924363f, 2.9871254f, -126.51906f)),
		new RentCarSpawn(2, new Vector3(-1066.2163, -2710.3826, 19.837984), new Vector3(-0.24084412f, 3.0279324f, -130.09557f)),
		new RentCarSpawn(2, new Vector3(-1071.5918, -2705.345, 19.847557), new Vector3(-0.24427082f, 3.0254211f, -134.93184f)),
		new RentCarSpawn(2, new Vector3(-1076.2135, -2700.837, 19.83628), new Vector3(-0.30285442f, 2.827176f, -138.59412f)),
		new RentCarSpawn(2, new Vector3(-1080.5314, -2695.738, 19.837568), new Vector3(-0.17406978f, 2.513489f, -140.18939f)),
		new RentCarSpawn(2, new Vector3(-1024.322, -2736.105, 19.841833), new Vector3(-0.07929496f, 2.8447897f, -119.04811f)),
		new RentCarSpawn(2, new Vector3(-1017.35767, -2740.034, 19.84042), new Vector3(-0.20224197f, 2.7109733f, -119.62498f)),
		new RentCarSpawn(2, new Vector3(-1010.9846, -2742.8064, 19.84423), new Vector3(-0.08446341f, 2.9641042f, -111.19624f)),
		new RentCarSpawn(2, new Vector3(-1003.6918, -2745.3796, 19.849197), new Vector3(-0.15454322f, 2.8357966f, -105.96421f)),
		new RentCarSpawn(2, new Vector3(-1004.22473, -2736.0398, 19.886276), new Vector3(-0.29975533f, -2.9806705f, -109.18471f)),
		new RentCarSpawn(2, new Vector3(-1011.4571, -2732.7534, 19.876215), new Vector3(-0.084014654f, -2.9721217f, -117.90852f)),
		new RentCarSpawn(2, new Vector3(-1018.4988, -2728.6033, 19.858984), new Vector3(-0.15135422f, -2.9767087f, -119.71805f)),
		new RentCarSpawn(2, new Vector3(-1024.2942, -2725.3875, 19.864685), new Vector3(-0.28056225f, -2.958687f, -118.655174f)),
		new RentCarSpawn(2, new Vector3(-1030.059, -2722.3245, 19.875845), new Vector3(-0.15576734f, -2.9650965f, -119.77442f)),
		new RentCarSpawn(2, new Vector3(-1035.5488, -2719.0713, 19.87244), new Vector3(-0.06387988f, -2.982862f, -121.61628f)),
		new RentCarSpawn(2, new Vector3(-1041.5552, -2715.3926, 19.863047), new Vector3(-0.2522883f, -2.9678407f, -118.236496f)),
		new RentCarSpawn(2, new Vector3(-1046.3323, -2712.6782, 19.865322), new Vector3(-0.20385194f, -2.9825938f, -118.81409f)),
		new RentCarSpawn(2, new Vector3(-1051.4468, -2709.5378, 19.86207), new Vector3(-0.13743825f, -2.9477506f, -120.999886f)),
		new RentCarSpawn(2, new Vector3(-1056.3257, -2706.283, 19.862373), new Vector3(-0.14400224f, -2.9848113f, -126.33312f)),
		new RentCarSpawn(2, new Vector3(-1061.1709, -2702.335, 19.858055), new Vector3(-0.13976869f, -2.9778166f, -129.9543f)),
		new RentCarSpawn(2, new Vector3(-1065.3047, -2698.7349, 19.865181), new Vector3(-0.19782616f, -2.9082243f, -134.64221f)),
		new RentCarSpawn(2, new Vector3(-1069.162, -2694.6416, 19.863693), new Vector3(-0.18272662f, -2.975247f, -139.55328f)),
		new RentCarSpawn(2, new Vector3(-1072.5471, -2690.4783, 19.862629), new Vector3(-0.23209059f, -2.9487362f, -140.09538f)),
		new RentCarSpawn(2, new Vector3(-1076.1499, -2685.5662, 19.864689), new Vector3(-0.09305271f, -2.9747722f, -145.85365f)),
		new RentCarSpawn(2, new Vector3(-1078.973, -2681.0352, 19.862305), new Vector3(-0.020601366f, -2.9866998f, -149.49611f)),
		new RentCarSpawn(2, new Vector3(-1081.6558, -2676.131, 19.862125), new Vector3(-0.3204668f, -2.9205492f, -150.86018f)),
		new RentCarSpawn(3, new Vector3(-50.89787, -2104.142, 16.2709), new Vector3(-0.01726568f, -0.003165648f, 199.6255f)),
		new RentCarSpawn(3, new Vector3(-45.99706, -2096.494, 16.27115), new Vector3(0.051618f, -0.05478308f, 19.47269f)),
		new RentCarSpawn(3, new Vector3(-57.41492, -2106.457, 16.27176), new Vector3(-0.05241027f, 0.06955543f, 199.8726f)),
		new RentCarSpawn(3, new Vector3(-55.92258, -2099.988, 16.27176), new Vector3(0.07695632f, -0.006316445f, 19.3454f)),
		new RentCarSpawn(3, new Vector3(-59.25963, -2101.211, 16.27102), new Vector3(0.01589091f, 0.005760496f, 19.73538f)),
		new RentCarSpawn(3, new Vector3(-62.62508, -2102.37, 16.27156), new Vector3(0.06013114f, -0.09574953f, 19.39182f)),
		new RentCarSpawn(3, new Vector3(-69.12244, -2104.7, 16.27135), new Vector3(0.06034426f, -0.01935717f, 19.37039f)),
		new RentCarSpawn(3, new Vector3(-67.21611, -2109.933, 16.27152), new Vector3(-0.0583914f, -0.01969231f, 199.7879f)),
		new RentCarSpawn(4, new Vector3(-1870.1871, -353.87296, 48.820972), new Vector3(0.03433925, -0.3792338, 51.227726)),
		new RentCarSpawn(4, new Vector3(-1865.5391, -357.62314, 48.811714), new Vector3(0.10642323, -0.36502266, 51.194057)),
		new RentCarSpawn(4, new Vector3(-1859.9497, -362.15063, 48.81001), new Vector3(-0.10591185, -0.7230112, 51.150387)),
		new RentCarSpawn(4, new Vector3(-1854.031, -367.87408, 48.78867), new Vector3(0.2960477, -0.89521986, 44.22902)),
		new RentCarSpawn(5, new Vector3(-897.9762, -2338.008, 6.285205), new Vector3(0.4563178, -0.01475238, 59.53125)),
		new RentCarSpawn(5, new Vector3(-896.0508, -2335.092, 6.284833), new Vector3(0.3837851, -0.07570215, 59.5777)),
		new RentCarSpawn(5, new Vector3(-894.3827, -2332.052, 6.284529), new Vector3(0.0461585, -0.08129423, 58.94998)),
		new RentCarSpawn(5, new Vector3(-892.9431, -2328.928, 6.285657), new Vector3(0.4100015, -0.006029424, 59.83563)),
		new RentCarSpawn(5, new Vector3(-890.9929, -2326.119, 6.284601), new Vector3(0.5029823, -0.008816821, 59.24673)),
		new RentCarSpawn(5, new Vector3(-889.317, -2323.177, 6.285734), new Vector3(-0.4272468, -0.0414784, 239.4405)),
		new RentCarSpawn(5, new Vector3(-902.3571, -2327.442, 6.285857), new Vector3(0.4593074, -0.0718815, 59.3819)),
		new RentCarSpawn(5, new Vector3(-900.6923, -2324.279, 6.285465), new Vector3(-0.4276452, 0.008349739, 239.0667)),
		new RentCarSpawn(5, new Vector3(-899.0521, -2321.255, 6.284715), new Vector3(-0.4067092, 0.08733013, 239.4432)),
		new RentCarSpawn(5, new Vector3(-897.3215, -2318.225, 6.28545), new Vector3(-0.4077923, 0.0009872941, 239.7602)),
		new RentCarSpawn(6, new Vector3(-966.78455, -2103.4607, 9.082734), new Vector3(-0.18583754f, 0.012288937f, -133.2237f)),
		new RentCarSpawn(6, new Vector3(-964.8394, -2101.6716, 9.083004), new Vector3(-0.15417035f, -0.0056006f, -134.02449f)),
		new RentCarSpawn(6, new Vector3(-961.9935, -2098.9473, 9.083151), new Vector3(-0.15358f, -0.019418381f, -135.83092f)),
		new RentCarSpawn(6, new Vector3(-960.36, -2096.942, 9.083122), new Vector3(-0.19442908f, 0.0064040706f, -135.98953f)),
		new RentCarSpawn(6, new Vector3(-958.5833, -2094.7468, 9.082451), new Vector3(-0.25763014f, -0.007179089f, -135.23953f)),
		new RentCarSpawn(6, new Vector3(-956.7315, -2092.6443, 9.120626), new Vector3(-1.6190573f, -0.16659239f, -135.88176f)),
		new RentCarSpawn(6, new Vector3(-954.0946, -2091.055, 9.083368), new Vector3(-0.28081247f, 0.00011052364f, -134.59808f)),
		new RentCarSpawn(6, new Vector3(-952.62585, -2088.9595, 9.083077), new Vector3(-0.18569647f, 0.019006802f, -135.14178f)),
		new RentCarSpawn(6, new Vector3(-950.89716, -2087.1018, 9.083271), new Vector3(-0.25173345f, 0.028385948f, -132.43076f)),
		new RentCarSpawn(6, new Vector3(-948.8362, -2085.3296, 9.082894), new Vector3(-0.15455121f, -0.019383736f, -134.64647f)),
		new RentCarSpawn(6, new Vector3(-946.8149, -2083.5723, 9.083201), new Vector3(-0.18128194f, -0.0055139014f, -134.15067f)),
		new RentCarSpawn(6, new Vector3(-944.9819, -2081.2358, 9.083066), new Vector3(-0.25602305f, -0.042153355f, -136.90036f)),
		new RentCarSpawn(6, new Vector3(-943.0319, -2079.7964, 9.082853), new Vector3(-0.1588467f, -0.004185285f, -133.25415f)),
		new RentCarSpawn(6, new Vector3(-940.2116, -2078.674, 9.082641), new Vector3(-0.36047047f, 1.9743513E-06f, -135.74817f)),
		new RentCarSpawn(7, new Vector3(-680.0584, -1399.9164, 4.7836213), new Vector3(-0.18708807f, 0.019631647f, 84.25985f)),
		new RentCarSpawn(7, new Vector3(-680.31195, -1404.0137, 4.783616), new Vector3(-0.15719861f, -0.0065418277f, 85.03844f)),
		new RentCarSpawn(7, new Vector3(-680.727, -1408.1433, 4.7838826), new Vector3(-0.18861334f, -0.006276108f, 88.00655f)),
		new RentCarSpawn(7, new Vector3(-681.1316, -1412.0411, 4.7847743), new Vector3(-0.18734156f, 0.040449288f, 86.061f)),
		new RentCarSpawn(7, new Vector3(-680.99084, -1416.2977, 4.7842436), new Vector3(-0.22052631f, 0.079001956f, 83.25064f)),
		new RentCarSpawn(7, new Vector3(-681.15704, -1420.4302, 4.784012), new Vector3(-0.21479122f, 0.037402403f, 85.73513f)),
		new RentCarSpawn(7, new Vector3(-681.4277, -1424.3793, 4.784347), new Vector3(-0.20862293f, 0.04609774f, 84.89899f)),
		new RentCarSpawn(7, new Vector3(-682.0718, -1428.181, 4.7837887), new Vector3(-0.1534167f, -0.009472531f, 84.84791f)),
		new RentCarSpawn(8, new Vector3(-1319.002, 279.3514, 63.33144), new Vector3(-3.940038, 1.284945, 216.7388)),
		new RentCarSpawn(8, new Vector3(-1322.048, 276.9469, 63.14417), new Vector3(-3.79128, 0.9342517, 217.3976)),
		new RentCarSpawn(8, new Vector3(-1324.862, 274.4718, 62.95032), new Vector3(-4.34403, 1.377009, 217.6935)),
		new RentCarSpawn(8, new Vector3(-1327.994, 272.187, 62.74102), new Vector3(-4.290639, 1.231431, 218.7312)),
		new RentCarSpawn(8, new Vector3(-1330.795, 269.3916, 62.4989), new Vector3(-4.374604, 1.293092, 221.1572)),
		new RentCarSpawn(8, new Vector3(-1333.715, 266.8156, 62.26476), new Vector3(-4.638453, 1.551632, 221.1018)),
		new RentCarSpawn(8, new Vector3(-1333.715, 266.8156, 62.26476), new Vector3(-4.638453, 1.551632, 221.1018)),
		new RentCarSpawn(8, new Vector3(-1351.321, 245.3186, 59.97367), new Vector3(-5.362645, 1.536691, 9.003052)),
		new RentCarSpawn(8, new Vector3(-1347.455, 246.1217, 60.18134), new Vector3(-5.07542, 1.608242, 7.691864)),
		new RentCarSpawn(8, new Vector3(-1343.763, 246.9039, 60.37434), new Vector3(-5.085855, 1.796465, 9.3909)),
		new RentCarSpawn(8, new Vector3(-1339.83, 247.435, 60.55632), new Vector3(-4.888669, 1.466121, 7.253693)),
		new RentCarSpawn(9, new Vector3(-512.2274, 48.3715, 52.15555), new Vector3(0.3769324, 0.06426719, 84.32648)),
		new RentCarSpawn(9, new Vector3(-511.9635, 51.70662, 52.1563), new Vector3(0.5931334, 0.1350429, 83.948)),
		new RentCarSpawn(9, new Vector3(-511.8048, 55.17993, 52.15588), new Vector3(0.3865346, 0.1851488, 84.5896)),
		new RentCarSpawn(9, new Vector3(-511.2399, 58.76492, 85.27954), new Vector3(0.4060883, 0.09852947, 85.27954)),
		new RentCarSpawn(9, new Vector3(-510.7679, 62.07866, 52.1559), new Vector3(0.3325565, 0.09247382, 85.27368)),
		new RentCarSpawn(9, new Vector3(-510.7644, 65.54324, 52.15617), new Vector3(0.3875904, 0.1701448, 85.24359)),
		new RentCarSpawn(9, new Vector3(-519.9171, 66.44729, 52.16188), new Vector3(0.2810165, 0.1737145, 84.83469)),
		new RentCarSpawn(9, new Vector3(-520.3444, 63.01442, 52.15625), new Vector3(0.3766993, 0.05146263, 85.13681)),
		new RentCarSpawn(9, new Vector3(-522.2057, 56.09792, 52.15612), new Vector3(0.3802727, 0.06624217, 83.50162)),
		new RentCarSpawn(9, new Vector3(-522.3361, 52.66425, 52.15601), new Vector3(0.3874057, 0.1123808, 83.55823)),
		new RentCarSpawn(10, new Vector3(-1110.0714, -1687.2632, 3.9690647), new Vector3(1.414125, -9.993989, 123.23767)),
		new RentCarSpawn(10, new Vector3(-1110.706, -1686.3707, 3.9668412), new Vector3(1.414125, -9.993989, 123.23767)),
		new RentCarSpawn(10, new Vector3(-1111.2255, -1685.5366, 3.9628434), new Vector3(1.414125, -9.993989, 123.23767)),
		new RentCarSpawn(10, new Vector3(-1111.7163, -1684.698, 3.958074), new Vector3(1.414125, -9.993989, 123.23767)),
		new RentCarSpawn(10, new Vector3(-1113.8, -1681.3245, 3.7240539), new Vector3(1.414125, -9.993989, 123.23767)),
		new RentCarSpawn(11, new Vector3(-2033.8209, -144.04314, 26.91546), new Vector3(1.6794965, -3.8138664, 11.867685)),
		new RentCarSpawn(11, new Vector3(-2037.5754, -144.74968, 26.645937), new Vector3(1.6794965, -3.8138664, 11.867685)),
		new RentCarSpawn(11, new Vector3(-2041.4047, -146.07176, 26.258629), new Vector3(1.6794965, -3.8138664, 11.867685)),
		new RentCarSpawn(11, new Vector3(-2045.335, -146.86227, 25.958672), new Vector3(1.6794965, -3.8138664, 11.867685)),
		new RentCarSpawn(11, new Vector3(-2020.643, -140.14137, 27.943287), new Vector3(1.6794965, -3.8138664, 11.867685)),
		new RentCarSpawn(12, new Vector3(-745.3629, -1468.709, 5.656288), new Vector3(-0.036325663, 0.011740752, -39.67728)),
		new RentCarSpawn(12, new Vector3(-722.495, -1440.7362, 5.150613), new Vector3(-0.036325663, 0.011740752, -39.67728)),
		new RentCarSpawn(12, new Vector3(-745.56995, -1434.0243, 5.6562576), new Vector3(-0.036325663, 0.011740752, -39.67728)),
		new RentCarSpawn(12, new Vector3(-760.76086, -1451.5165, 5.1507726), new Vector3(-0.036325663, 0.011740752, -39.67728)),
		new RentCarSpawn(12, new Vector3(-721.09955, -1470.0712, 5.1487603), new Vector3(-0.036325663, 0.011740752, -39.67728)),
		new RentCarSpawn(13, new Vector3(-982.55176, -2974.0996, 14.366255), new Vector3(0.0, 0.0, 61.192303)),
		new RentCarSpawn(13, new Vector3(-1003.38635, -3003.5627, 14.57441), new Vector3(0.0, 0.0, 61.192303)),
		new RentCarSpawn(13, new Vector3(-951.10834, -2991.7686, 14.12587), new Vector3(0.0, 0.0, 61.192303)),
		new RentCarSpawn(13, new Vector3(-971.0648, -3022.2236, 14.377407), new Vector3(0.0, 0.0, 61.192303)),
		new RentCarSpawn(14, new Vector3(-1632.236, -1165.9996, 0.6303333), new Vector3(6.93445, -0.1506541, 132.22064)),
		new RentCarSpawn(14, new Vector3(-1628.162, -1171.5198, 0.29829717), new Vector3(6.93445, -0.1506541, 132.22064)),
		new RentCarSpawn(14, new Vector3(-1626.0686, -1178.5404, 0.23963523), new Vector3(6.93445, -0.1506541, 132.22064)),
		new RentCarSpawn(14, new Vector3(-1639.209, -1161.8162, 0.33406627), new Vector3(6.93445, -0.1506541, 132.22064)),
		new RentCarSpawn(15, new Vector3(1704.5836, 3765.2153, 34.47876), new Vector3(0.75567406, 1.393849, -43.4506)),
		new RentCarSpawn(16, new Vector3(1034.3667, -768.3401, 58.108864), new Vector3(0.05719879, 0.018552255, -123.13604)),
		new RentCarSpawn(17, new Vector3(939.675, 152.07137, 80.936646), new Vector3(0.0025635208, 0.045237403, -99.849365)),
		new RentCarSpawn(18, new Vector3(-826.78265, -1193.3262, 6.400063), new Vector3(-0.4376037f, 2.001895f, 138.14278f)),
		new RentCarSpawn(18, new Vector3(-824.1532, -1195.0543, 6.5075016), new Vector3(-0.29737774f, 1.9762976f, 140.24014f)),
		new RentCarSpawn(18, new Vector3(-821.8147, -1196.9357, 6.6084914), new Vector3(-0.27634892f, 1.957159f, 137.90468f)),
		new RentCarSpawn(18, new Vector3(-819.1543, -1198.573, 6.7035666), new Vector3(-0.1349305f, 1.2295054f, 138.12245f)),
		new RentCarSpawn(18, new Vector3(-816.83514, -1200.9265, 6.717798), new Vector3(-0.13612606f, -0.0006727468f, 139.12148f)),
		new RentCarSpawn(18, new Vector3(-814.3081, -1202.9768, 6.7176943), new Vector3(-0.17561182f, 0.023658477f, 137.52757f)),
		new RentCarSpawn(18, new Vector3(-850.52136, -1217.1761, 6.1755), new Vector3(-1.9733504f, -1.9323103f, 7.144215f)),
		new RentCarSpawn(18, new Vector3(-847.0928, -1226.4783, 6.558252), new Vector3(-2.6177173f, -0.98139507f, 23.004076f)),
		new RentCarSpawn(18, new Vector3(-845.9353, -1219.4298, 6.398318), new Vector3(-2.1843498f, -1.7342099f, 12.279392f)),
		new RentCarSpawn(18, new Vector3(-841.5564, -1229.2665, 6.717016), new Vector3(-0.22078814f, -0.0009133042f, 35.2433f)),
		new RentCarSpawn(18, new Vector3(-864.18536, -1221.6586, 5.747106), new Vector3(0.30707484f, -3.1910992f, -50.452126f)),
		new RentCarSpawn(18, new Vector3(-865.13104, -1218.9174, 5.616462), new Vector3(-0.29369447f, -3.1172073f, -47.89514f)),
		new RentCarSpawn(19, new Vector3(-179.61234, -1041.3541, 26.762169), new Vector3(-4.5002155f, -0.29902744f, 156.63757f)),
		new RentCarSpawn(19, new Vector3(-181.50706, -1039.2144, 26.8456), new Vector3(-3.807689f, -0.17779426f, 157.35907f)),
		new RentCarSpawn(19, new Vector3(-184.20886, -1037.62, 26.877623), new Vector3(-3.5660183f, -0.24250634f, 154.97162f)),
		new RentCarSpawn(19, new Vector3(-186.09709, -1035.0641, 26.97245), new Vector3(-2.7035377f, -0.038940404f, 158.0881f)),
		new RentCarSpawn(19, new Vector3(-166.94061, -1030.7665, 27.056862), new Vector3(-0.25599182f, 0.014246598f, -107.46313f)),
		new RentCarSpawn(19, new Vector3(-169.14784, -1033.2013, 27.057297), new Vector3(-0.2741784f, -0.0057778447f, -110.18743f)),
		new RentCarSpawn(20, new Vector3(666.50916, 677.23474, 129.01698), new Vector3(-0.007891121, 0.07989738, -169.08899)),
		new RentCarSpawn(21, new Vector3(224.46017, 1190.2013, 225.56647), new Vector3(0.0, 0.0587127, -76.008934)),
		new RentCarSpawn(22, new Vector3(-2298.184, 432.209, 174.57285), new Vector3(-0.0010881771, 0.02322577, 83.91831)),
		new RentCarSpawn(23, new Vector3(-1183.4648, -1493.2954, 4.1629324), new Vector3(-0.14610349f, -0.0003189378f, 124.04652f)),
		new RentCarSpawn(23, new Vector3(-1186.4042, -1489.0902, 4.1629505), new Vector3(-0.15366568f, 0.0041024354f, 125.639465f)),
		new RentCarSpawn(23, new Vector3(-1190.3787, -1483.2819, 4.162942), new Vector3(-0.14795296f, 0.0021765488f, 125.74621f)),
		new RentCarSpawn(23, new Vector3(-1193.6188, -1478.8976, 4.1627398), new Vector3(-0.15352735f, 0.00093767676f, 123.74554f)),
		new RentCarSpawn(23, new Vector3(-1196.8833, -1473.7386, 4.162882), new Vector3(-0.27527493f, 0.003930093f, 124.76767f)),
		new RentCarSpawn(23, new Vector3(-1193.0383, -1470.2803, 4.1621275), new Vector3(-0.10585874f, -0.08472132f, -52.132412f)),
		new RentCarSpawn(23, new Vector3(-1189.6095, -1475.9827, 4.1635847), new Vector3(-0.26431996f, 0.015085444f, -56.51335f)),
		new RentCarSpawn(23, new Vector3(-1186.713, -1480.4441, 4.1628294), new Vector3(-0.15340422f, -0.0059181387f, -53.207954f)),
		new RentCarSpawn(23, new Vector3(-1182.7673, -1485.8267, 4.1631374), new Vector3(-0.16027914f, 0.0037097463f, -55.410618f)),
		new RentCarSpawn(23, new Vector3(-1179.6233, -1490.496, 4.1627593), new Vector3(-0.15526387f, 0.0018925489f, -53.714222f)),
		new RentCarSpawn(51, new Vector3(393.45032, -641.4423, 28.283743), new Vector3(-0.20197567f, 0.042206887f, -87.05339f)),
		new RentCarSpawn(51, new Vector3(392.88348, -644.24225, 28.283253), new Vector3(-0.112146616f, -0.017968556f, -88.08442f)),
		new RentCarSpawn(51, new Vector3(394.01715, -647.11865, 28.283623), new Vector3(-0.15515627f, 0.012188685f, -89.84243f)),
		new RentCarSpawn(51, new Vector3(392.93503, -649.67145, 28.283932), new Vector3(-0.21145931f, 0.04019353f, -89.281685f)),
		new RentCarSpawn(51, new Vector3(392.92917, -652.2777, 28.2837), new Vector3(-0.13545589f, 3.2587843E-05f, -90.88892f)),
		new RentCarSpawn(51, new Vector3(392.49936, -654.95465, 28.28787), new Vector3(-0.31882623f, 0.006888842f, -92.24849f)),
		new RentCarSpawn(51, new Vector3(392.919, -657.664, 28.284258), new Vector3(-0.15737739f, -0.060003024f, -91.745964f)),
		new RentCarSpawn(51, new Vector3(416.71527, -633.1599, 28.283342), new Vector3(-0.26241603f, 0.01658284f, -91.399284f)),
		new RentCarSpawn(51, new Vector3(416.3598, -635.9195, 28.283344), new Vector3(-0.15366708f, -0.009388359f, -93.59574f)),
		new RentCarSpawn(51, new Vector3(416.1077, -638.4797, 28.283323), new Vector3(-0.2647441f, 0.014227078f, -90.84075f)),
		new RentCarSpawn(51, new Vector3(416.10895, -641.3089, 28.283224), new Vector3(-0.15510577f, -0.0015786078f, -89.87968f)),
		new RentCarSpawn(51, new Vector3(416.02542, -644.135, 28.283302), new Vector3(-0.26069126f, 0.011042797f, -90.34298f)),
		new RentCarSpawn(51, new Vector3(416.43478, -646.5747, 28.283636), new Vector3(-0.18242505f, -0.0011331034f, -91.069824f)),
		new RentCarSpawn(51, new Vector3(415.6903, -649.41125, 28.283266), new Vector3(-0.215839f, 0.00074722123f, -90.81206f)),
		new RentCarSpawn(51, new Vector3(416.01312, -652.15967, 28.283888), new Vector3(-0.1632421f, 0.00079276494f, -90.24566f)),
		new RentCarSpawn(51, new Vector3(416.11908, -654.76733, 28.283485), new Vector3(-0.15215647f, -9.416961E-05f, -91.01154f)),
		new RentCarSpawn(51, new Vector3(409.06192, -654.7813, 28.28349), new Vector3(-0.2683658f, -0.0008400407f, 90.98568f)),
		new RentCarSpawn(51, new Vector3(408.66318, -651.8988, 28.2836), new Vector3(-0.14869179f, 0.000829274f, 90.79783f)),
		new RentCarSpawn(51, new Vector3(408.16925, -649.3583, 28.283361), new Vector3(-0.34584475f, -0.0003747483f, 90.15529f)),
		new RentCarSpawn(51, new Vector3(408.5872, -646.7937, 28.28354), new Vector3(-0.14770485f, 0.00070563826f, 88.911064f)),
		new RentCarSpawn(51, new Vector3(408.8486, -644.05786, 28.283424), new Vector3(-0.15371671f, 0.008334299f, 89.914505f)),
		new RentCarSpawn(51, new Vector3(408.64813, -641.3442, 28.283272), new Vector3(-0.14174248f, 0.001174147f, 90.505455f)),
		new RentCarSpawn(51, new Vector3(408.6816, -638.6422, 28.283268), new Vector3(-0.27984774f, 0.0013276379f, 89.95358f)),
		new RentCarSpawn(51, new Vector3(408.59595, -635.91046, 28.283474), new Vector3(-0.18240896f, 0.0013162309f, 90.3215f)),
		new RentCarSpawn(51, new Vector3(408.37003, -633.2265, 28.283152), new Vector3(-0.17982547f, 0.011129905f, 89.8905f)),
		new RentCarSpawn(51, new Vector3(432.0346, -624.30444, 28.283316), new Vector3(-0.15277982f, 0.0049221264f, 83.919426f)),
		new RentCarSpawn(51, new Vector3(432.25903, -621.6322, 28.282705), new Vector3(-0.061923377f, 0.012137336f, 83.18015f)),
		new RentCarSpawn(51, new Vector3(431.6516, -618.70154, 28.283417), new Vector3(-0.14872566f, 0.011309297f, 83.25783f)),
		new RentCarSpawn(51, new Vector3(432.10382, -616.16644, 28.283262), new Vector3(-0.14829536f, -0.00047604542f, 84.16102f)),
		new RentCarSpawn(51, new Vector3(432.65262, -613.49554, 28.283125), new Vector3(-0.19872023f, 0.000370481f, 82.73388f)),
		new RentCarSpawn(51, new Vector3(433.0026, -610.94867, 28.283266), new Vector3(-0.18417218f, -0.005604507f, 83.50332f)),
		new RentCarSpawn(51, new Vector3(433.21625, -608.32025, 28.28318), new Vector3(-0.20117037f, 0.027278464f, 82.72879f)),
		new RentCarSpawn(51, new Vector3(433.2972, -605.56866, 28.283287), new Vector3(-0.17075509f, 0.0053801876f, 83.23343f)),
		new RentCarSpawn(51, new Vector3(433.27856, -602.85583, 28.283115), new Vector3(-0.2878418f, 0.0016110303f, 82.792816f)),
		new RentCarSpawn(24, new Vector3(581.05286, 2737.7097, 42.094994), new Vector3(0.8488338, -0.13431707, -176.13246)),
		new RentCarSpawn(25, new Vector3(2759.5288, 3451.1345, 55.994274), new Vector3(0.5461421, 0.9669539, 67.04312)),
		new RentCarSpawn(26, new Vector3(-87.695526, 6352.424, 31.5962), new Vector3(-0.0012338621, 0.011630188, -133.93575)),
		new RentCarSpawn(27, new Vector3(-3141.3203, 1117.3033, 20.808395), new Vector3(-0.121122316, 0.10135113, -80.176315)),
		new RentCarSpawn(28, new Vector3(-369.13602, -192.6861, 37.23995), new Vector3(-2.2892237, 1.984975, 114.70944)),
		new RentCarSpawn(29, new Vector3(1691.1672, 4782.2334, 42.027508), new Vector3(-0.0001255144, 0.031130577, 90.62616)),
		new RentCarSpawn(30, new Vector3(903.41455, -191.72725, 73.90797), new Vector3(-0.1983635, 0.07849807, 60.50835)),
		new RentCarSpawn(30, new Vector3(905.32355, -188.84726, 73.960304), new Vector3(-0.89015126, -2.9851696, 57.86296)),
		new RentCarSpawn(30, new Vector3(906.9461, -186.2112, 74.1386), new Vector3(-0.85559535, -3.1666944, 57.95931)),
		new RentCarSpawn(30, new Vector3(908.63745, -183.37976, 74.2662), new Vector3(0.088066116, -1.2670048, 57.708687)),
		new RentCarSpawn(30, new Vector3(914.1918, -174.0144, 74.44633), new Vector3(-0.73256415, 1.0935796, 104.06706)),
		new RentCarSpawn(30, new Vector3(916.01624, -170.65619, 74.53351), new Vector3(-3.3200667, -0.09227072, 100.563995)),
		new RentCarSpawn(30, new Vector3(918.1959, -167.15309, 74.7108), new Vector3(-4.0916758, -1.3638488, 100.39761)),
		new RentCarSpawn(30, new Vector3(920.60034, -163.47365, 74.92815), new Vector3(-2.0675988, -0.49286678, 100.183266)),
		new RentCarSpawn(31, new Vector3(-1330.758, 44.09792, 53.48625), new Vector3(1.926815, -0.7770224, 272.733)),
		new RentCarSpawn(31, new Vector3(-1331.057, 45.90104, 53.48906), new Vector3(1.926815, -0.7770224, 272.733)),
		new RentCarSpawn(31, new Vector3(-1331.293, 49.59402, 53.4978), new Vector3(0.06539849, -1.081534, 269.8514)),
		new RentCarSpawn(31, new Vector3(-1331.297, 51.49276, 53.5071), new Vector3(-1.502, -1.38771, 274.4296)),
		new RentCarSpawn(31, new Vector3(-1331.475, 53.58579, 53.53268), new Vector3(0.578413, 0.2098309, 272.2005)),
		new RentCarSpawn(32, new Vector3(-740.91455, -2047.2399, 10.256433), new Vector3(-0.3632863, -0.014865535, 135.87697)),
		new RentCarSpawn(32, new Vector3(-738.33405, -2049.5176, 10.252997), new Vector3(-0.5021531, -0.012875467, 136.36644)),
		new RentCarSpawn(32, new Vector3(-735.703, -2051.7212, 10.251757), new Vector3(-0.4695742, -0.10589752, 137.33089)),
		new RentCarSpawn(32, new Vector3(-733.5449, -2054.049, 10.247611), new Vector3(-0.4459766, 0.020720337, 135.45015)),
		new RentCarSpawn(32, new Vector3(-731.0635, -2056.7354, 10.237883), new Vector3(-0.38295752, 0.12389802, 136.30142)),
		new RentCarSpawn(32, new Vector3(-728.99664, -2059.2483, 10.227956), new Vector3(-0.2736144, -0.03870452, 135.11595)),
		new RentCarSpawn(32, new Vector3(-725.6482, -2061.1458, 10.213039), new Vector3(-0.50437164, -0.29234564, 135.03207)),
		new RentCarSpawn(32, new Vector3(-723.0966, -2063.421, 10.201506), new Vector3(-0.6118937, -0.1636861, 135.13194)),
		new RentCarSpawn(32, new Vector3(-720.632, -2066.009, 10.200917), new Vector3(-0.487648, 0.12156106, 135.38184)),
		new RentCarSpawn(33, new Vector3(1184.7494, -3237.1294, 6.600943), new Vector3(-0.33061782, 0.08220338, 89.99476)),
		new RentCarSpawn(33, new Vector3(1186.3448, -3240.3022, 6.600771), new Vector3(-0.3247134, 0.06189972, 89.90356)),
		new RentCarSpawn(33, new Vector3(1185.8268, -3242.7854, 6.60088), new Vector3(-0.33405715, 0.12973826, 90.523796)),
		new RentCarSpawn(33, new Vector3(1185.9735, -3246.0679, 6.602271), new Vector3(-0.29827687, -0.05950263, 91.22258)),
		new RentCarSpawn(84, new Vector3(126.5f, -3098.5f, 5.9f), new Vector3(0f, 0f, -94.33708f)),
		new RentCarSpawn(84, new Vector3(126.5f, -3094.5f, 5.9f), new Vector3(0f, 0f, -94.33708f)),
		new RentCarSpawn(84, new Vector3(126.5f, -3090.5f, 5.9f), new Vector3(0f, 0f, -94.33708f)),
		new RentCarSpawn(34, new Vector3(-213.11398, -920.39166, 29.317307), new Vector3(0.014900946, -4.808093, 159.51982)),
		new RentCarSpawn(34, new Vector3(-215.74416, -927.5393, 29.314566), new Vector3(0.06703513, -4.7706714, 159.49399)),
		new RentCarSpawn(34, new Vector3(-218.43347, -934.89465, 29.314665), new Vector3(0.062136844, -4.7887564, 159.57661)),
		new RentCarSpawn(35, new Vector3(1365.2136, -2084.0037, 52.21525), new Vector3(-0.2547427, -0.0074353274, 40.176163)),
		new RentCarSpawn(35, new Vector3(1368.6185, -2081.3452, 52.210545), new Vector3(0.07138082, 0.09916041, 38.745132)),
		new RentCarSpawn(35, new Vector3(1371.7855, -2078.7065, 52.21062), new Vector3(0.074164845, 0.12152589, 42.07924)),
		new RentCarSpawn(35, new Vector3(1374.666, -2076.1392, 52.2105), new Vector3(0.06594602, 0.080707476, 39.12751)),
		new RentCarSpawn(36, new Vector3(1026.7847, 2655.2761, 39.033), new Vector3(1.4389486, -10.552636, 3.4545832)),
		new RentCarSpawn(37, new Vector3(1708.8262, 3322.749, 40.63515), new Vector3(1.61088, -4.9899263, 104.962944)),
		new RentCarSpawn(38, new Vector3(1724.642, 3032.9932, 61.131077), new Vector3(-8.666602, -11.257494, 28.72162)),
		new RentCarSpawn(39, new Vector3(142.37561, 6642.599, 31.03968), new Vector3(1.6741208, -7.467835, -134.68036)),
		new RentCarSpawn(40, new Vector3(1433.9878, 6327.6343, 23.490828), new Vector3(0.41281283, -10.429041, 9.506355)),
		new RentCarSpawn(41, new Vector3(266.994, 2576.17, 44.550083), new Vector3(1.8884326, -10.119145, 94.80255)),
		new RentCarSpawn(42, new Vector3(-2171.7441, 4284.0054, 48.57687), new Vector3(-0.19050123, -9.797245, -116.29667)),
		new RentCarSpawn(43, new Vector3(2558.0513, 4638.4062, 33.555645), new Vector3(1.4744326, -12.007178, 34.060837)),
		new RentCarSpawn(44, new Vector3(2534.4753, 4112.6577, 38.917324), new Vector3(0.0, 0.0, 150.14401)),
		new RentCarSpawn(45, new Vector3(2032.994, 3177.2578, 45.239044), new Vector3(0.0, 0.0, -135.07437)),
		new RentCarSpawn(46, new Vector3(-1129.0437, 2695.0698, 18.278246), new Vector3(1.0227525, -14.280303, 132.4395)),
		new RentCarSpawn(47, new Vector3(-2653.5247, 2537.4373, 2.491056), new Vector3(3.386247, -14.864119, -169.03465)),
		new RentCarSpawn(48, new Vector3(-1831.0725, 4717.8604, 4.3654637), new Vector3(10.0039215, -14.434008, -11.664999)),
		new RentCarSpawn(49, new Vector3(1650.6614, 4822.275, 42.01151), new Vector3(0.0, 0.0, -79.82406)),
		new RentCarSpawn(50, new Vector3(3300.8755, 5421.423, 14.806988), new Vector3(-0.36866316, -15.634828, 105.4096)),
		new RentCarSpawn(52, new Vector3(1419.703, 3658.0242, 34.245663), new Vector3(0.0, 0.0, -69.4306)),
		new RentCarSpawn(53, new Vector3(839.58594, -3207.73, 5.383651), new Vector3(1.3912914, -8.619342, -177.07631)),
		new RentCarSpawn(54, new Vector3(-329.44315, -2467.455, 6.000638), new Vector3(0.0, 0.0, -131.25847)),
		new RentCarSpawn(55, new Vector3(618.7098, 2788.406, 42.219765), new Vector3(0.0, 0.0, 9.832371)),
		new RentCarSpawn(56, new Vector3(984.2602, -1405.9749, 31.138367), new Vector3(-0.0538846f, 0.1954239f, -149.69952f)),
		new RentCarSpawn(56, new Vector3(981.35236, -1408.0435, 31.128092), new Vector3(0.087187976f, 0.19490318f, -157.90634f)),
		new RentCarSpawn(56, new Vector3(988.4439, -1402.5931, 31.141579), new Vector3(-0.11569474f, 0.0042204596f, -149.16068f)),
		new RentCarSpawn(56, new Vector3(990.87274, -1401.4784, 31.141655), new Vector3(-0.24622683f, 0.0077206953f, -153.06172f)),
		new RentCarSpawn(56, new Vector3(993.3516, -1400.2317, 31.141716), new Vector3(-0.2116565f, 0.020842047f, -152.8038f)),
		new RentCarSpawn(56, new Vector3(995.5061, -1398.7777, 31.141562), new Vector3(-0.09114143f, 0.0042635542f, -149.6276f)),
		new RentCarSpawn(56, new Vector3(998.34015, -1397.8052, 31.14379), new Vector3(-0.16627052f, 0.12826863f, -153.4077f)),
		new RentCarSpawn(56, new Vector3(1001.05096, -1389.5404, 31.156763), new Vector3(0.30097976f, 0.13502178f, -63.206882f)),
		new RentCarSpawn(56, new Vector3(999.14594, -1386.9592, 31.174871), new Vector3(-0.7313507f, -0.32718512f, -61.955036f)),
		new RentCarSpawn(56, new Vector3(998.13354, -1384.5383, 31.147287), new Vector3(0.0056829494f, -0.13436966f, -64.30876f)),
		new RentCarSpawn(56, new Vector3(996.5987, -1382.2255, 31.14185), new Vector3(-0.17581743f, -0.16733775f, -61.20864f)),
		new RentCarSpawn(56, new Vector3(995.5688, -1380.0953, 31.13724), new Vector3(-0.15134378f, -0.19011824f, -62.374935f)),
		new RentCarSpawn(56, new Vector3(994.01776, -1377.479, 31.119768), new Vector3(-0.2954402f, 0.038363196f, -62.589207f)),
		new RentCarSpawn(56, new Vector3(1010.57, -1380.0074, 31.141312), new Vector3(-0.15201779f, 0.0015764389f, 91.14393f)),
		new RentCarSpawn(56, new Vector3(1010.69867, -1382.2521, 31.141375), new Vector3(-0.15045062f, 0.0023087685f, 88.899025f)),
		new RentCarSpawn(56, new Vector3(1010.6597, -1385.0775, 31.141348), new Vector3(-0.2541698f, 0.0017580579f, 89.81267f)),
		new RentCarSpawn(56, new Vector3(1010.6662, -1387.8992, 31.141026), new Vector3(-0.1579258f, 0.0012034927f, 87.29788f)),
		new RentCarSpawn(56, new Vector3(1010.3916, -1390.6509, 31.126999), new Vector3(-0.31422296f, -0.4427627f, 92.4399f)),
		new RentCarSpawn(56, new Vector3(1009.7285, -1393.1879, 31.141022), new Vector3(-0.25655082f, -0.00058126723f, 91.13655f)),
		new RentCarSpawn(56, new Vector3(1010.6154, -1395.9354, 31.141424), new Vector3(-0.15107915f, 0.015437713f, 90.21144f)),
		new RentCarSpawn(57, new Vector3(1242.2012, -333.88382, 68.86548), new Vector3(-0.15150602f, 0.008503563f, 173.81894f)),
		new RentCarSpawn(57, new Vector3(1246.0685, -334.42166, 68.866516), new Vector3(-0.19592263f, 0.0368389f, 170.55182f)),
		new RentCarSpawn(57, new Vector3(1249.788, -335.17108, 68.86573), new Vector3(-0.18674986f, 0.0007899761f, 178.09428f)),
		new RentCarSpawn(57, new Vector3(1253.5542, -335.9086, 68.86536), new Vector3(-0.27557474f, 0.0077276113f, 170.59735f)),
		new RentCarSpawn(57, new Vector3(1257.5714, -335.87848, 68.8655), new Vector3(-0.19142078f, -0.0007039462f, 169.59514f)),
		new RentCarSpawn(57, new Vector3(1266.5482, -339.35928, 68.86541), new Vector3(-0.2719133f, 0.018781064f, 108.89713f)),
		new RentCarSpawn(57, new Vector3(1267.9509, -342.9659, 68.86508), new Vector3(-0.28713048f, 0.00015474645f, 111.32869f)),
		new RentCarSpawn(57, new Vector3(1269.5157, -346.53815, 68.86475), new Vector3(-0.16222425f, -0.0021660435f, 108.98961f)),
		new RentCarSpawn(57, new Vector3(1271.1725, -350.02063, 68.86213), new Vector3(-0.19029127f, -0.02349365f, 109.76377f)),
		new RentCarSpawn(57, new Vector3(1272.5182, -354.02115, 68.858025), new Vector3(-0.28132525f, -0.06540009f, 111.48469f)),
		new RentCarSpawn(57, new Vector3(1274.115, -357.5085, 68.85543), new Vector3(-0.2964943f, -0.039725203f, 111.90142f)),
		new RentCarSpawn(57, new Vector3(1274.9183, -367.91736, 68.83787), new Vector3(-0.1536049f, -0.20092013f, 50.85535f)),
		new RentCarSpawn(57, new Vector3(1272.6891, -370.92374, 68.82146), new Vector3(-0.07404387f, -0.30754474f, 50.688877f)),
		new RentCarSpawn(57, new Vector3(1270.5162, -373.97287, 68.802216), new Vector3(-0.13249482f, -0.29086637f, 53.722023f)),
		new RentCarSpawn(57, new Vector3(1261.0369, -367.7497, 68.84571), new Vector3(-0.69570124f, 0.07188381f, -108.899536f)),
		new RentCarSpawn(57, new Vector3(1262.0443, -364.3293, 68.85009), new Vector3(-0.58764535f, 0.06565871f, -108.72681f)),
		new RentCarSpawn(58, new Vector3(77.756004, 97.27843, 78.67177), new Vector3(1.8205292, -0.8744728, 72.551704)),
		new RentCarSpawn(58, new Vector3(72.28352, 91.40295, 78.63006), new Vector3(1.7040081, -1.7160801, 71.26995)),
		new RentCarSpawn(59, new Vector3(-1221.38, -180.897, 38.95842), new Vector3(-0.16610005f, -0.0039629233f, 120.43021f)),
		new RentCarSpawn(59, new Vector3(-1218.744, -185.35559, 38.95893), new Vector3(-0.25408277f, 0.0062963725f, 105.98771f)),
		new RentCarSpawn(59, new Vector3(-1219.6727, -190.38803, 38.95838), new Vector3(-0.24887642f, 0.009956916f, 93.96669f)),
		new RentCarSpawn(59, new Vector3(-1221.5237, -195.71573, 38.959248), new Vector3(-0.21238038f, -0.047340564f, 69.46047f)),
		new RentCarSpawn(59, new Vector3(-1223.7389, -199.99388, 38.95824), new Vector3(-0.1843842f, 0.025739478f, 60.90743f)),
		new RentCarSpawn(59, new Vector3(-1225.6393, -203.7774, 38.964127), new Vector3(-0.016086109f, 0.49515384f, 65.119484f)),
		new RentCarSpawn(60, new Vector3(-1273.1786, 251.85188, 63.319622), new Vector3(2.5147302f, -1.5522742f, -3.8081205f)),
		new RentCarSpawn(60, new Vector3(-1277.125, 251.2812, 63.175175), new Vector3(3.3408427f, -1.324746f, -2.9729106f)),
		new RentCarSpawn(60, new Vector3(-1280.761, 251.61224, 63.114357), new Vector3(3.5752654f, -1.2947863f, 0.46959785f)),
		new RentCarSpawn(60, new Vector3(-1284.655, 252.22125, 63.06245), new Vector3(3.7067382f, -1.8181794f, -1.7753268f)),
		new RentCarSpawn(60, new Vector3(-1288.783, 251.43996, 62.85986), new Vector3(3.625337f, -2.1014767f, -1.080631f)),
		new RentCarSpawn(60, new Vector3(-1293.0664, 251.07338, 62.665573), new Vector3(3.7810063f, -2.368809f, 0.009141279f)),
		new RentCarSpawn(60, new Vector3(-1297.0233, 250.8894, 62.492714), new Vector3(3.806617f, -2.5341468f, 0.9627067f)),
		new RentCarSpawn(60, new Vector3(-1301.0184, 250.73499, 62.30842), new Vector3(3.742616f, -2.6753151f, 1.5205617f)),
		new RentCarSpawn(60, new Vector3(-1304.907, 250.75883, 62.146618), new Vector3(3.5810385f, -2.6701274f, 2.936991f)),
		new RentCarSpawn(60, new Vector3(-1308.6483, 249.89664, 61.939728), new Vector3(3.424989f, -2.223572f, 3.4651294f)),
		new RentCarSpawn(60, new Vector3(-1312.6747, 250.40585, 61.8379), new Vector3(3.2918873f, -2.5279896f, 8.408501f)),
		new RentCarSpawn(60, new Vector3(-1316.57, 249.40352, 61.656254), new Vector3(3.4576283f, -2.0832224f, 7.1719627f)),
		new RentCarSpawn(60, new Vector3(-1320.5306, 248.70071, 61.494198), new Vector3(3.557316f, -2.4871914f, 7.432227f)),
		new RentCarSpawn(60, new Vector3(-1324.5266, 248.66287, 61.36243), new Vector3(3.8101606f, -2.5781584f, 10.917828f)),
		new RentCarSpawn(60, new Vector3(-1328.313, 247.85837, 61.184063), new Vector3(4.01163f, -2.4442647f, 5.962717f)),
		new RentCarSpawn(60, new Vector3(-1332.0922, 247.53816, 61.033394), new Vector3(4.3024287f, -2.5425394f, 7.353406f)),
		new RentCarSpawn(60, new Vector3(-1335.655, 246.22325, 60.792145), new Vector3(4.304392f, -2.672548f, 8.061133f)),
		new RentCarSpawn(60, new Vector3(-1339.7195, 246.1631, 60.650753), new Vector3(4.756544f, -2.4480033f, 6.3385196f)),
		new RentCarSpawn(60, new Vector3(-1343.4062, 245.85588, 60.49706), new Vector3(4.759026f, -2.9075181f, 9.7859335f)),
		new RentCarSpawn(60, new Vector3(-1346.9358, 244.93962, 60.29233), new Vector3(5.1039524f, -2.461305f, 6.6289787f)),
		new RentCarSpawn(60, new Vector3(-1350.9626, 243.99944, 60.063984), new Vector3(5.17604f, -2.5482404f, 5.3907847f)),
		new RentCarSpawn(61, new Vector3(-2347.691, 3435.4895, 28.729162), new Vector3(-7.3660207, 1.7780894, 139.44058)),
		new RentCarSpawn(61, new Vector3(-2350.7917, 3437.5107, 28.548496), new Vector3(-10.955082, 1.3881285, 134.61066)),
		new RentCarSpawn(62, new Vector3(-2185.2058, -368.94476, 12.853725), new Vector3(0.4414154f, 0.18873665f, 166.49715f)),
		new RentCarSpawn(62, new Vector3(-2182.389, -369.45068, 12.861708), new Vector3(0.4593606f, 0.26968917f, 166.07196f)),
		new RentCarSpawn(62, new Vector3(-2179.2495, -369.45212, 12.863204), new Vector3(0.5909338f, 0.29316035f, 165.12276f)),
		new RentCarSpawn(62, new Vector3(-2172.5552, -371.14133, 12.865427), new Vector3(0.57960063f, -0.28319934f, 167.35522f)),
		new RentCarSpawn(62, new Vector3(-2169.5576, -372.13303, 12.851569), new Vector3(0.64840376f, -0.31318504f, 165.0314f)),
		new RentCarSpawn(62, new Vector3(-2166.4502, -372.70285, 12.832132), new Vector3(0.8859552f, -0.24459517f, 167.69662f)),
		new RentCarSpawn(62, new Vector3(-2164.7869, -380.35767, 12.959657), new Vector3(-0.23842612f, 0.8165577f, 81.70493f)),
		new RentCarSpawn(62, new Vector3(-2164.6064, -383.3651, 13.000955), new Vector3(-0.30056077f, 0.78211045f, 79.30955f)),
		new RentCarSpawn(62, new Vector3(-2164.9453, -386.18152, 13.040368), new Vector3(-0.33959028f, 0.87347364f, 77.71428f)),
		new RentCarSpawn(62, new Vector3(-2165.2468, -389.29288, 13.083888), new Vector3(-0.23199995f, 0.82276285f, 80.68635f)),
		new RentCarSpawn(62, new Vector3(-2166.161, -392.13312, 13.124406), new Vector3(-0.2119922f, 0.8181676f, 77.76072f)),
		new RentCarSpawn(62, new Vector3(-2166.7114, -395.09055, 13.141831), new Vector3(-0.27544346f, 0.31820923f, 79.81239f)),
		new RentCarSpawn(62, new Vector3(-2166.9253, -398.3526, 13.159805), new Vector3(-0.2467224f, 0.30389544f, 80.638985f)),
		new RentCarSpawn(62, new Vector3(-2167.0679, -401.4692, 13.172106), new Vector3(-0.2607481f, 0.062273808f, 81.859146f)),
		new RentCarSpawn(62, new Vector3(-2161.068, -402.28482, 13.1760845), new Vector3(-0.17404784f, -0.11978871f, -98.675476f)),
		new RentCarSpawn(62, new Vector3(-2160.2664, -399.3251, 13.163623), new Vector3(-0.17924336f, -0.28343713f, -96.770355f)),
		new RentCarSpawn(62, new Vector3(-2159.7988, -396.3638, 13.1495285), new Vector3(-0.14965028f, -0.28254813f, -97.95269f)),
		new RentCarSpawn(62, new Vector3(-2159.659, -393.4253, 13.129843), new Vector3(-0.107195266f, -0.6467908f, -99.383095f)),
		new RentCarSpawn(62, new Vector3(-2159.5452, -390.1906, 13.092327), new Vector3(-0.16069874f, -0.7049334f, -97.41188f)),
		new RentCarSpawn(62, new Vector3(-2159.3186, -387.12054, 13.051551), new Vector3(-0.073209465f, -0.78561765f, -97.01656f)),
		new RentCarSpawn(62, new Vector3(-2159.0913, -383.95407, 13.011421), new Vector3(-0.06775876f, -0.62752247f, -98.20255f)),
		new RentCarSpawn(62, new Vector3(-2158.678, -381.3005, 12.977525), new Vector3(0.0150822075f, -0.74596053f, -98.321365f)),
		new RentCarSpawn(62, new Vector3(-2150.96, -375.78394, 12.896109), new Vector3(0.57670474f, 0.31040838f, 164.7805f)),
		new RentCarSpawn(62, new Vector3(-2148.234, -376.8867, 12.915792), new Vector3(0.5483862f, 0.29479465f, 169.44649f)),
		new RentCarSpawn(62, new Vector3(-2145.3638, -377.97556, 12.946364), new Vector3(0.25491485f, 0.55827713f, 164.53151f)),
		new RentCarSpawn(62, new Vector3(-2142.682, -378.56476, 12.966592), new Vector3(0.213111f, 0.22100857f, 163.13245f)),
		new RentCarSpawn(62, new Vector3(-2139.339, -379.44333, 12.976289), new Vector3(0.31183866f, 0.13204782f, 169.28596f)),
		new RentCarSpawn(62, new Vector3(-2136.5908, -379.99756, 12.97065), new Vector3(0.15288343f, -0.7830578f, 167.52103f)),
		new RentCarSpawn(66, new Vector3(-3142.341, 1115.5417, 20.486368), new Vector3(-0.30452645f, -0.010002958f, -114.7747f)),
		new RentCarSpawn(66, new Vector3(-3143.865, 1112.0035, 20.486862), new Vector3(-0.2916411f, -0.004082579f, -115.461334f)),
		new RentCarSpawn(66, new Vector3(-3145.5608, 1108.6056, 20.488138), new Vector3(-0.31752196f, -0.00012733234f, -113.76531f)),
		new RentCarSpawn(66, new Vector3(-3147.0615, 1105.1882, 20.488714), new Vector3(-0.32245874f, -0.015344477f, -114.10932f)),
		new RentCarSpawn(66, new Vector3(-3148.2493, 1101.4036, 20.488375), new Vector3(-0.25357825f, -0.009971996f, -113.81558f)),
		new RentCarSpawn(66, new Vector3(-3150.067, 1098.0447, 20.489672), new Vector3(-0.2837759f, 0.02880522f, -113.38882f)),
		new RentCarSpawn(66, new Vector3(-3151.4553, 1094.6003, 20.489405), new Vector3(-0.32679126f, -0.06677833f, -115.9501f)),
		new RentCarSpawn(66, new Vector3(-3153.0188, 1090.9742, 20.490372), new Vector3(-0.29261425f, 0.106895335f, -113.10132f)),
		new RentCarSpawn(66, new Vector3(-3154.8354, 1087.5702, 20.489819), new Vector3(-0.28967926f, 0.015492322f, -116.719894f)),
		new RentCarSpawn(66, new Vector3(-3157.8752, 1083.0785, 20.482964), new Vector3(-0.22663137f, 0.114760555f, -113.51018f)),
		new RentCarSpawn(66, new Vector3(-3159.3127, 1079.541, 20.476236), new Vector3(-0.21150866f, 0.08676015f, -111.38574f)),
		new RentCarSpawn(66, new Vector3(-3160.905, 1076.3132, 20.471443), new Vector3(-0.2821442f, 0.14484002f, -110.85392f)),
		new RentCarSpawn(66, new Vector3(-3162.2126, 1072.5476, 20.465746), new Vector3(-0.2752158f, 0.12562473f, -113.4441f)),
		new RentCarSpawn(66, new Vector3(-3163.8171, 1069.1973, 20.462755), new Vector3(-0.22082141f, 0.0778713f, -111.621895f)),
		new RentCarSpawn(66, new Vector3(-3165.1665, 1065.7112, 20.458975), new Vector3(-0.16658956f, 0.057242826f, -112.762436f)),
		new RentCarSpawn(66, new Vector3(-3140.0212, 1074.9237, 20.38376), new Vector3(0.37992492f, -0.27743194f, 81.06418f)),
		new RentCarSpawn(66, new Vector3(-3139.672, 1078.8099, 20.408833), new Vector3(0.29240328f, -0.4596882f, 82.74601f)),
		new RentCarSpawn(66, new Vector3(-3138.6985, 1082.6475, 20.435806), new Vector3(0.28223652f, -0.42420727f, 82.39344f)),
		new RentCarSpawn(66, new Vector3(-3137.9731, 1086.9147, 20.443697), new Vector3(0.22721568f, 0.25061586f, 80.75235f)),
		new RentCarSpawn(66, new Vector3(-3137.1555, 1090.6901, 20.423134), new Vector3(0.14237846f, 0.3303646f, 78.59979f)),
		new RentCarSpawn(66, new Vector3(-3136.853, 1094.5541, 20.408098), new Vector3(0.62085557f, 0.07062576f, 81.88923f)),
		new RentCarSpawn(66, new Vector3(-3136.1057, 1098.5769, 20.406971), new Vector3(0.94983506f, -0.074651726f, 81.316154f)),
		new RentCarSpawn(66, new Vector3(-3136.1423, 1102.5388, 20.423197), new Vector3(0.90268f, -0.10111889f, 83.71345f)),
		new RentCarSpawn(67, new Vector3(-1512.5591, 1480.7838, 116.48685), new Vector3(7.927584f, -0.33833244f, -127.7952f)),
		new RentCarSpawn(67, new Vector3(-1513.0111, 1484.2902, 116.18886), new Vector3(6.6779385f, -0.34504786f, -122.13106f)),
		new RentCarSpawn(67, new Vector3(-1513.6213, 1487.7332, 115.97066), new Vector3(4.39255f, 0.19911091f, -120.86432f)),
		new RentCarSpawn(67, new Vector3(-1513.9684, 1491.0952, 115.74009), new Vector3(4.330583f, -2.049646f, -123.88622f)),
		new RentCarSpawn(67, new Vector3(-1514.2375, 1494.0955, 115.47037), new Vector3(5.295882f, -3.0044806f, -125.16488f)),
		new RentCarSpawn(67, new Vector3(-1513.3665, 1497.5983, 115.165115), new Vector3(5.1302276f, -3.9495516f, -123.28354f)),
		new RentCarSpawn(67, new Vector3(-1502.6564, 1498.5579, 115.39112), new Vector3(5.6610675f, 1.9738665f, -137.3039f)),
		new RentCarSpawn(67, new Vector3(-1501.6151, 1501.2572, 115.36496), new Vector3(4.069284f, 2.2955856f, -140.99765f)),
		new RentCarSpawn(67, new Vector3(-1500.4733, 1506.0044, 115.25961), new Vector3(3.5391169f, 0.85125554f, -142.33537f)),
		new RentCarSpawn(67, new Vector3(-1500.2346, 1509.8046, 115.14277), new Vector3(1.0632789f, -0.09450221f, -145.3948f)),
		new RentCarSpawn(67, new Vector3(-1499.0505, 1512.1147, 115.087), new Vector3(-0.19629079f, -1.5433655f, -142.84746f)),
		new RentCarSpawn(67, new Vector3(-1498.6763, 1516.0413, 115.01772), new Vector3(-0.70820457f, -2.6143582f, -144.24606f)),
		new RentCarSpawn(68, new Vector3(-1140.4844, 2670.217, 17.877037), new Vector3(-0.20388024f, 0.00032804243f, -140.4355f)),
		new RentCarSpawn(68, new Vector3(-1142.676, 2668.7156, 17.877047), new Vector3(-0.2800596f, 0.0016116048f, -139.96329f)),
		new RentCarSpawn(68, new Vector3(-1144.8816, 2667.299, 17.87694), new Vector3(-0.23698908f, 0.01965106f, -138.20819f)),
		new RentCarSpawn(68, new Vector3(-1146.528, 2665.2566, 17.877079), new Vector3(-0.15913859f, -0.024673624f, -141.43474f)),
		new RentCarSpawn(68, new Vector3(-1152.705, 2670.549, 17.877182), new Vector3(-0.15193532f, 0.0011368196f, 41.59529f)),
		new RentCarSpawn(68, new Vector3(-1151.0415, 2672.0815, 17.877317), new Vector3(-0.15099876f, -0.02019269f, 41.56309f)),
		new RentCarSpawn(68, new Vector3(-1149.3843, 2673.2107, 17.877224), new Vector3(-0.1539437f, -0.0034065428f, 40.04979f)),
		new RentCarSpawn(68, new Vector3(-1147.9248, 2674.868, 17.87706), new Vector3(-0.28183967f, 0.0018394819f, 38.20589f)),
		new RentCarSpawn(68, new Vector3(-1145.7798, 2676.2495, 17.877094), new Vector3(-0.15446419f, -0.0009120904f, 41.352806f)),
		new RentCarSpawn(68, new Vector3(-1152.5955, 2680.015, 17.876966), new Vector3(-0.18325855f, 0.03480139f, -136.50565f)),
		new RentCarSpawn(68, new Vector3(-1154.7825, 2677.6724, 17.877512), new Vector3(-0.2310734f, 0.028138546f, -138.82227f)),
		new RentCarSpawn(68, new Vector3(-1157.3154, 2676.0542, 17.876915), new Vector3(-0.15720378f, 0.00069318415f, -140.04048f)),
		new RentCarSpawn(68, new Vector3(-1159.7725, 2673.8225, 17.877636), new Vector3(-0.2744712f, 0.020399591f, -139.68938f)),
		new RentCarSpawn(68, new Vector3(-1162.3392, 2671.431, 17.877317), new Vector3(-0.29017025f, -0.0018036767f, -143.55821f)),
		new RentCarSpawn(69, new Vector3(-2205.5579, 4248.036, 47.404507), new Vector3(-4.352117f, 0.27136695f, 35.43979f)),
		new RentCarSpawn(69, new Vector3(-2207.9565, 4245.8765, 47.427586), new Vector3(-3.791282f, -0.40229744f, 36.735966f)),
		new RentCarSpawn(69, new Vector3(-2210.2878, 4243.6587, 47.42125), new Vector3(-3.318651f, -0.66009444f, 35.740326f)),
		new RentCarSpawn(69, new Vector3(-2212.6204, 4241.768, 47.35629), new Vector3(-2.575551f, -3.2538939f, 33.96448f)),
		new RentCarSpawn(69, new Vector3(-2214.3496, 4239.0083, 47.274387), new Vector3(-3.2891207f, -1.4013655f, 38.777794f)),
		new RentCarSpawn(69, new Vector3(-2216.7732, 4237.2764, 47.157417), new Vector3(-3.4594073f, -2.7638016f, 37.871197f)),
		new RentCarSpawn(69, new Vector3(-2218.5547, 4234.1235, 47.07683), new Vector3(-3.2966402f, -2.5509934f, 39.625072f)),
		new RentCarSpawn(69, new Vector3(-2220.0686, 4231.649, 47.01977), new Vector3(-3.718366f, -2.0859652f, 39.428432f)),
		new RentCarSpawn(69, new Vector3(-2223.091, 4229.9453, 46.882763), new Vector3(-3.5495937f, -1.6473312f, 36.80957f)),
		new RentCarSpawn(70, new Vector3(-796.6221, 5415.458, 34.020596), new Vector3(-0.63102025f, -6.684936f, 25.494993f)),
		new RentCarSpawn(70, new Vector3(-798.86273, 5414.4204, 33.84066), new Vector3(-0.27513233f, -2.279418f, 32.28165f)),
		new RentCarSpawn(70, new Vector3(-801.5573, 5414.0244, 33.754986), new Vector3(1.536013f, -2.6770785f, 33.875652f)),
		new RentCarSpawn(70, new Vector3(-804.02423, 5411.7695, 33.631668), new Vector3(-0.034964915f, -0.23180178f, 43.979187f)),
		new RentCarSpawn(70, new Vector3(-806.8243, 5410.0796, 33.776524), new Vector3(-1.438035f, 4.344266f, 37.4532f)),
		new RentCarSpawn(70, new Vector3(-809.4144, 5408.8545, 33.926662), new Vector3(-0.21825507f, 2.8318017f, 56.272636f)),
		new RentCarSpawn(70, new Vector3(-803.3874, 5401.739, 34.036392), new Vector3(-0.8528316f, 1.3022941f, 24.068644f)),
		new RentCarSpawn(70, new Vector3(-800.02966, 5403.9634, 33.882324), new Vector3(-2.3537328f, 3.1217396f, 30.03327f)),
		new RentCarSpawn(70, new Vector3(-797.60645, 5404.903, 33.822205), new Vector3(-1.6405725f, 0.030798865f, 24.643322f)),
		new RentCarSpawn(71, new Vector3(-694.12933, 5817.489, 17.100414), new Vector3(-0.68156177f, -0.15226208f, 62.89442f)),
		new RentCarSpawn(71, new Vector3(-695.69116, 5814.351, 17.095976), new Vector3(-0.81959444f, -0.0027212962f, 62.921715f)),
		new RentCarSpawn(71, new Vector3(-696.73694, 5811.1465, 17.11226), new Vector3(-0.3121302f, 0.077266894f, 61.44515f)),
		new RentCarSpawn(71, new Vector3(-677.1232, 5826.7515, 17.114649), new Vector3(-0.15500435f, 0.01447975f, 138.99454f)),
		new RentCarSpawn(71, new Vector3(-679.9455, 5829.2383, 17.11436), new Vector3(-0.15147135f, 0.0038926678f, 134.36737f)),
		new RentCarSpawn(71, new Vector3(-682.63715, 5831.86, 17.114677), new Vector3(-0.1489409f, 0.013641106f, 133.28685f)),
		new RentCarSpawn(71, new Vector3(-685.32306, 5834.3193, 17.11454), new Vector3(-0.19315152f, 0.025280837f, 129.68811f)),
		new RentCarSpawn(72, new Vector3(-179.58522, 6439.702, 31.271101), new Vector3(-1.231006f, 0.19458005f, 45.232037f)),
		new RentCarSpawn(72, new Vector3(-177.0033, 6441.8047, 31.277788), new Vector3(-0.8474793f, -0.023171706f, 44.787643f)),
		new RentCarSpawn(72, new Vector3(-174.81992, 6444.283, 31.273312), new Vector3(-1.013949f, 0.017525146f, 46.707302f)),
		new RentCarSpawn(72, new Vector3(-172.5755, 6446.7065, 31.272314), new Vector3(-1.0413392f, 0.019895263f, 47.227383f)),
		new RentCarSpawn(72, new Vector3(-169.95193, 6448.792, 31.283323), new Vector3(-0.66352975f, -0.113510855f, 46.880787f)),
		new RentCarSpawn(72, new Vector3(-167.8989, 6451.2437, 31.283165), new Vector3(-0.6463728f, 0.04694998f, 48.326454f)),
		new RentCarSpawn(72, new Vector3(-165.04788, 6453.431, 31.27378), new Vector3(-0.28559524f, 0.9264561f, 45.443798f)),
		new RentCarSpawn(73, new Vector3(1960.66, 4659.0347, 40.541485), new Vector3(0.111837864f, -1.7984227f, -112.109245f)),
		new RentCarSpawn(73, new Vector3(1952.9718, 4662.641, 40.493397), new Vector3(0.4325028f, -0.107285544f, -116.28086f)),
		new RentCarSpawn(73, new Vector3(1944.8577, 4666.9727, 40.392365), new Vector3(0.5610788f, 0.8728477f, -117.57488f)),
		new RentCarSpawn(73, new Vector3(1942.1353, 4644.269, 40.416363), new Vector3(0.33339542f, 0.16666612f, -123.47005f)),
		new RentCarSpawn(73, new Vector3(1937.597, 4644.408, 40.366943), new Vector3(0.87771565f, 1.276106f, -136.97458f)),
		new RentCarSpawn(73, new Vector3(1944.9199, 4626.379, 40.255665), new Vector3(0.14842144f, -1.1657388f, -12.45667f)),
		new RentCarSpawn(73, new Vector3(1939.7695, 4627.8784, 40.175926), new Vector3(0.42431048f, 0.64887077f, -29.427193f)),
		new RentCarSpawn(73, new Vector3(1953.227, 4653.44, 40.481487), new Vector3(0.6039295f, 2.6247509f, -116.37606f)),
		new RentCarSpawn(73, new Vector3(1951.8384, 4650.128, 40.422672), new Vector3(1.7524016f, -0.28483915f, -116.88237f)),
		new RentCarSpawn(74, new Vector3(2488.1306, 4623.852, 35.154274), new Vector3(-2.7172883f, 3.1055467f, 4.419356f)),
		new RentCarSpawn(74, new Vector3(2485.7747, 4621.572, 35.41404), new Vector3(-2.82035f, 4.426654f, 16.244274f)),
		new RentCarSpawn(74, new Vector3(2483.4988, 4616.953, 35.716125), new Vector3(-0.7080645f, 1.4793401f, 9.95499f)),
		new RentCarSpawn(74, new Vector3(2479.8372, 4613.0854, 36.12061), new Vector3(-4.0354204f, 9.839226f, 16.615738f)),
		new RentCarSpawn(74, new Vector3(2491.568, 4627.869, 34.697098), new Vector3(-3.7108612f, 6.085664f, 11.376313f)),
		new RentCarSpawn(75, new Vector3(1854.3706, 2578.853, 45.455204), new Vector3(-0.18868214f, 0.02696761f, -89.2781f)),
		new RentCarSpawn(75, new Vector3(1854.4111, 2575.1084, 45.455795), new Vector3(-0.12457366f, -0.0001592583f, -91.271034f)),
		new RentCarSpawn(75, new Vector3(1854.7498, 2571.2888, 45.455513), new Vector3(-0.22741285f, 0.0122274915f, -92.60187f)),
		new RentCarSpawn(75, new Vector3(1854.8739, 2567.8757, 45.45576), new Vector3(-0.21367806f, 0.06189121f, -89.35808f)),
		new RentCarSpawn(75, new Vector3(1854.4884, 2564.0117, 45.456112), new Vector3(-0.21966967f, 0.09458008f, -89.21535f)),
		new RentCarSpawn(75, new Vector3(1854.4055, 2560.1943, 45.45626), new Vector3(-0.19908091f, 0.08025292f, -91.90177f)),
		new RentCarSpawn(75, new Vector3(1853.9965, 2556.6814, 45.45564), new Vector3(-0.1561335f, 0.008005193f, -90.47115f)),
		new RentCarSpawn(75, new Vector3(1854.3816, 2552.9622, 45.45575), new Vector3(-0.14714463f, 0.006984957f, -90.246864f)),
		new RentCarSpawn(75, new Vector3(1854.1442, 2549.1714, 45.455593), new Vector3(-0.14890078f, 0.00049573893f, -88.19354f)),
		new RentCarSpawn(75, new Vector3(1854.216, 2545.6626, 45.455414), new Vector3(-0.16231126f, 0.0062808106f, -87.15543f)),
		new RentCarSpawn(75, new Vector3(1853.9314, 2541.7732, 45.45568), new Vector3(-0.15312809f, -0.017563911f, -89.28071f)),
		new RentCarSpawn(75, new Vector3(1870.147, 2535.916, 45.455666), new Vector3(-0.16443007f, 0.0074608456f, 89.034966f)),
		new RentCarSpawn(75, new Vector3(1869.7322, 2539.3801, 45.4562), new Vector3(-0.19121641f, -0.072119825f, 89.37802f)),
		new RentCarSpawn(75, new Vector3(1869.3181, 2543.0469, 45.751564), new Vector3(-0.1368479f, 0.003951259f, 85.069f)),
		new RentCarSpawn(75, new Vector3(1869.8688, 2546.5774, 45.749126), new Vector3(-0.04353969f, -0.03034081f, 88.79614f)),
		new RentCarSpawn(75, new Vector3(1869.6748, 2553.407, 45.750057), new Vector3(-0.06896515f, 0.030342024f, 88.55379f)),
		new RentCarSpawn(75, new Vector3(1869.3726, 2557.0002, 45.749245), new Vector3(-0.07183987f, 0.00057844305f, 87.5512f)),
		new RentCarSpawn(75, new Vector3(1870.675, 2560.2954, 45.74905), new Vector3(-0.06069147f, 0.011810156f, 88.46902f)),
		new RentCarSpawn(75, new Vector3(1870.6364, 2564.006, 45.749664), new Vector3(-0.05151022f, -0.016664114f, 88.22225f)),
		new RentCarSpawn(75, new Vector3(1870.8866, 2567.3567, 45.749153), new Vector3(-0.06823138f, 0.01048014f, 87.74814f)),
		new RentCarSpawn(75, new Vector3(1870.5956, 2570.8906, 45.749382), new Vector3(-0.06939853f, -5.5023887E-05f, 88.77265f)),
		new RentCarSpawn(75, new Vector3(1870.3856, 2574.1853, 45.74917), new Vector3(-0.07973522f, 0.022986632f, 87.20541f)),
		new RentCarSpawn(75, new Vector3(1870.5479, 2577.9885, 45.74967), new Vector3(-0.053118903f, 0.022700943f, 87.64403f)),
		new RentCarSpawn(75, new Vector3(1870.4817, 2581.4194, 45.749065), new Vector3(-0.060558137f, 0.00016360058f, 87.442314f)),
		new RentCarSpawn(75, new Vector3(1870.4231, 2588.459, 45.74878), new Vector3(-0.027594818f, 0.00097439945f, 89.135765f)),
		new RentCarSpawn(75, new Vector3(1870.9125, 2591.9792, 45.74855), new Vector3(-0.06449794f, 0.050399225f, 88.127525f)),
		new RentCarSpawn(75, new Vector3(1870.8624, 2595.3845, 45.750156), new Vector3(-0.065243f, 0.021051217f, 88.12671f)),
		new RentCarSpawn(75, new Vector3(1870.4806, 2615.0818, 45.748795), new Vector3(-0.027284164f, 0.0056116753f, 88.207825f)),
		new RentCarSpawn(75, new Vector3(1870.3074, 2618.5193, 45.74841), new Vector3(-0.057297412f, 7.404655E-05f, 90.259995f)),
		new RentCarSpawn(75, new Vector3(1870.1964, 2622.2002, 45.74893), new Vector3(-0.031116879f, -0.019317359f, 87.22127f)),
		new RentCarSpawn(75, new Vector3(1869.7506, 2625.633, 45.749973), new Vector3(-0.06484665f, -0.014273658f, 90.42246f)),
		new RentCarSpawn(75, new Vector3(1870.1641, 2629.058, 45.749382), new Vector3(-0.059869234f, -0.02139848f, 88.794685f)),
		new RentCarSpawn(75, new Vector3(1869.9221, 2636.1208, 45.749058), new Vector3(-0.07685313f, 0.00022554834f, 90.11439f)),
		new RentCarSpawn(75, new Vector3(1869.8037, 2639.589, 45.750412), new Vector3(-0.0687458f, -0.0009310753f, 89.30984f)),
		new RentCarSpawn(75, new Vector3(1870.3196, 2643.1057, 45.748184), new Vector3(-0.028062819f, 0.0004841036f, 89.22871f)),
		new RentCarSpawn(75, new Vector3(1870.3433, 2646.6477, 45.749), new Vector3(-0.026667776f, 0.0005078566f, 88.05728f)),
		new RentCarSpawn(75, new Vector3(1870.3716, 2650.048, 45.752254), new Vector3(-0.21502256f, 0.030361107f, 92.680145f)),
		new RentCarSpawn(75, new Vector3(1870.0494, 2653.6187, 45.74893), new Vector3(-0.06687573f, 0.0013448389f, 90.39033f)),
		new RentCarSpawn(75, new Vector3(1870.6694, 2657.0415, 45.750576), new Vector3(-0.11115506f, 0.061465822f, 89.88095f)),
		new RentCarSpawn(75, new Vector3(1870.6984, 2660.5757, 45.75126), new Vector3(-0.21172678f, 0.010952655f, 90.052284f)),
		new RentCarSpawn(75, new Vector3(1870.3413, 2667.5027, 45.74922), new Vector3(-0.056907047f, -0.00034183907f, 89.51799f)),
		new RentCarSpawn(75, new Vector3(1870.2831, 2670.9795, 45.748886), new Vector3(-0.11725963f, 0.015079784f, 90.76627f)),
		new RentCarSpawn(75, new Vector3(1870.2975, 2674.7134, 45.74915), new Vector3(-0.04919991f, -0.016328327f, 89.038124f)),
		new RentCarSpawn(75, new Vector3(1875.8318, 2674.5212, 45.7489), new Vector3(-0.028974865f, -0.015347398f, -91.19955f)),
		new RentCarSpawn(75, new Vector3(1876.1455, 2671.0083, 45.750607), new Vector3(-0.10189454f, 0.024680039f, -92.81695f)),
		new RentCarSpawn(75, new Vector3(1875.517, 2667.678, 45.751667), new Vector3(-0.06120147f, 3.002433E-05f, -88.42557f)),
		new RentCarSpawn(75, new Vector3(1875.6713, 2660.4622, 45.748997), new Vector3(-0.06832588f, -0.025726251f, -91.77298f)),
		new RentCarSpawn(75, new Vector3(1876.0236, 2657.0908, 45.74906), new Vector3(-0.049464937f, -0.014142309f, -88.98662f)),
		new RentCarSpawn(75, new Vector3(1875.527, 2653.6091, 45.753975), new Vector3(-0.18197975f, -0.008290621f, -91.4229f)),
		new RentCarSpawn(75, new Vector3(1876.0417, 2650.2417, 45.748196), new Vector3(-0.05855779f, -0.0045313463f, -88.816444f)),
		new RentCarSpawn(75, new Vector3(1875.6863, 2646.543, 45.750565), new Vector3(-0.08355196f, 0.025072759f, -91.911224f)),
		new RentCarSpawn(75, new Vector3(1875.9332, 2643.082, 45.753197), new Vector3(-0.18310094f, -0.0047397623f, -92.66737f)),
		new RentCarSpawn(75, new Vector3(1875.9896, 2639.659, 45.74954), new Vector3(-0.06733104f, 6.8301466E-05f, -91.416275f)),
		new RentCarSpawn(75, new Vector3(1875.4647, 2636.2031, 45.751842), new Vector3(-0.21596709f, -0.025491677f, -91.140045f)),
		new RentCarSpawn(75, new Vector3(1875.7422, 2629.2175, 45.749744), new Vector3(-0.052816108f, 4.0713952E-05f, -90.26664f)),
		new RentCarSpawn(75, new Vector3(1875.8761, 2625.5737, 45.74934), new Vector3(-0.054936174f, 0.015594553f, -90.59218f)),
		new RentCarSpawn(75, new Vector3(1875.8792, 2622.2952, 45.749058), new Vector3(-0.025888054f, -0.0062872665f, -89.17362f)),
		new RentCarSpawn(75, new Vector3(1876.1206, 2618.5454, 45.7491), new Vector3(-0.07425753f, -8.315099E-05f, -91.38543f)),
		new RentCarSpawn(75, new Vector3(1876.1982, 2615.1245, 45.751446), new Vector3(-0.11500956f, 0.021134248f, -90.25585f)),
		new RentCarSpawn(75, new Vector3(1875.8588, 2595.1755, 45.754333), new Vector3(-0.1915955f, 0.0132501125f, -89.3995f)),
		new RentCarSpawn(75, new Vector3(1876.046, 2591.8413, 45.74932), new Vector3(-0.074829884f, -0.007445501f, -91.39499f)),
		new RentCarSpawn(75, new Vector3(1875.9564, 2588.4697, 45.74949), new Vector3(-0.06355751f, 0.013759249f, -91.267715f)),
		new RentCarSpawn(75, new Vector3(1875.8674, 2581.3118, 45.746914), new Vector3(-0.20534267f, 0.13788556f, -91.70405f)),
		new RentCarSpawn(75, new Vector3(1875.7858, 2578.0027, 45.74849), new Vector3(-0.035827674f, 0.0046836147f, -91.26344f)),
		new RentCarSpawn(75, new Vector3(1875.9506, 2574.2495, 45.74922), new Vector3(-0.062356688f, 0.00023205565f, -91.9921f)),
		new RentCarSpawn(75, new Vector3(1875.9657, 2570.8384, 45.748684), new Vector3(-0.04799354f, 0.014399218f, -91.45206f)),
		new RentCarSpawn(75, new Vector3(1875.9496, 2567.299, 45.748814), new Vector3(-0.04615507f, -0.00029028716f, -92.588234f)),
		new RentCarSpawn(75, new Vector3(1875.7747, 2563.7612, 45.75031), new Vector3(-0.080163024f, 0.027816942f, -92.12783f)),
		new RentCarSpawn(75, new Vector3(1875.5691, 2560.389, 45.752296), new Vector3(-0.20921753f, 0.018550502f, -89.033615f)),
		new RentCarSpawn(75, new Vector3(1875.9865, 2556.9717, 45.74981), new Vector3(-0.05806407f, -0.007189158f, -90.388214f)),
		new RentCarSpawn(75, new Vector3(1875.4689, 2553.4846, 45.752636), new Vector3(-0.21357746f, 0.00711438f, -90.76976f)),
		new RentCarSpawn(75, new Vector3(1875.4563, 2546.4963, 45.749184), new Vector3(-0.06934708f, 0.0035095073f, -90.10397f)),
		new RentCarSpawn(75, new Vector3(1875.8445, 2542.9824, 45.75082), new Vector3(-0.07224512f, 0.008920008f, -89.82063f)),
		new RentCarSpawn(75, new Vector3(1875.6193, 2539.4175, 45.749493), new Vector3(-0.067261614f, 0.001267108f, -89.90578f)),
		new RentCarSpawn(75, new Vector3(1875.6274, 2535.9392, 45.74922), new Vector3(-0.062522545f, 0.020743709f, -90.303856f)),
		new RentCarSpawn(76, new Vector3(2550.4375, 2613.3655, 38.023205), new Vector3(-0.10640121f, -0.06155292f, 20.723728f)),
		new RentCarSpawn(76, new Vector3(2547.5173, 2612.693, 38.02239), new Vector3(-0.11344199f, 0.11379597f, 18.969141f)),
		new RentCarSpawn(76, new Vector3(2544.3782, 2611.5566, 38.02322), new Vector3(-0.07584342f, 0.016601995f, 20.87245f)),
		new RentCarSpawn(76, new Vector3(2541.654, 2610.4028, 38.021214), new Vector3(-0.056622487f, 0.0010332074f, 23.16256f)),
		new RentCarSpawn(77, new Vector3(2676.2778, 1600.0704, 24.574715), new Vector3(-0.062102266f, -0.06812422f, -92.107666f)),
		new RentCarSpawn(77, new Vector3(2675.6877, 1603.7727, 24.573452), new Vector3(-0.12361808f, 0.07455469f, -89.76915f)),
		new RentCarSpawn(77, new Vector3(2676.0122, 1607.5369, 24.573336), new Vector3(-0.037687495f, 0.04668184f, -89.06398f)),
		new RentCarSpawn(77, new Vector3(2675.6187, 1611.1501, 24.577824), new Vector3(-0.05845564f, 0.09495214f, -89.071304f)),
		new RentCarSpawn(77, new Vector3(2675.6638, 1615.1272, 24.575897), new Vector3(-0.14151588f, -0.04904495f, -89.70618f)),
		new RentCarSpawn(77, new Vector3(2675.6472, 1618.1855, 24.572834), new Vector3(-0.20532611f, -0.07796388f, -89.609085f)),
		new RentCarSpawn(77, new Vector3(2676.109, 1622.6139, 24.563425), new Vector3(-0.35339734f, -0.08065456f, -89.10674f)),
		new RentCarSpawn(77, new Vector3(2675.7185, 1626.069, 24.56031), new Vector3(-0.13395293f, -0.031633917f, -89.904045f)),
		new RentCarSpawn(77, new Vector3(2675.485, 1629.634, 24.560429), new Vector3(-0.031154338f, 0.07100339f, -94.34797f)),
		new RentCarSpawn(77, new Vector3(2659.995, 1660.3646, 24.565683), new Vector3(-0.06242067f, -0.012728652f, -88.091805f)),
		new RentCarSpawn(77, new Vector3(2659.4756, 1663.7466, 24.567486), new Vector3(-0.12408895f, 0.033737794f, -87.50684f)),
		new RentCarSpawn(77, new Vector3(2659.6982, 1667.5239, 24.56582), new Vector3(-0.15879075f, 0.0026068694f, -90.12799f)),
		new RentCarSpawn(77, new Vector3(2658.8157, 1671.2594, 24.567684), new Vector3(-0.13777158f, -0.00029434467f, -90.00112f)),
		new RentCarSpawn(77, new Vector3(2658.9036, 1674.9744, 24.565044), new Vector3(-0.06062599f, 0.010113049f, -87.6282f)),
		new RentCarSpawn(77, new Vector3(2658.4673, 1678.6022, 24.566555), new Vector3(-0.08284349f, -0.0014757508f, -91.73478f)),
		new RentCarSpawn(77, new Vector3(2658.5532, 1682.3401, 24.565266), new Vector3(-0.06692919f, 0.03597438f, -91.49251f)),
		new RentCarSpawn(77, new Vector3(2658.244, 1686.2664, 24.56474), new Vector3(-0.036211412f, -0.0006530937f, -88.498955f)),
		new RentCarSpawn(77, new Vector3(2658.8909, 1690.0138, 24.567465), new Vector3(-0.08202988f, 0.025162881f, -88.0159f)),
		new RentCarSpawn(77, new Vector3(2658.5002, 1693.2667, 24.5642), new Vector3(-0.049362395f, 0.0069903964f, -89.41762f)),
		new RentCarSpawn(77, new Vector3(2658.3838, 1697.1954, 24.564604), new Vector3(-0.06753871f, -0.00827404f, -88.914825f)),
		new RentCarSpawn(77, new Vector3(2658.779, 1700.6053, 24.565079), new Vector3(-0.040608622f, -0.00028798025f, -92.27447f)),
		new RentCarSpawn(77, new Vector3(2658.6155, 1704.4203, 24.56453), new Vector3(-0.030241614f, 0.009164338f, -89.39797f)),
		new RentCarSpawn(77, new Vector3(2658.0715, 1708.0813, 24.564405), new Vector3(-0.061788563f, 0.0043922854f, -87.58316f)),
		new RentCarSpawn(77, new Vector3(2658.362, 1711.8245, 24.567654), new Vector3(-0.06687823f, 0.022229554f, -87.92703f)),
		new RentCarSpawn(77, new Vector3(2658.3079, 1715.523, 24.564915), new Vector3(-0.039817534f, 0.004369474f, -89.48449f)),
		new RentCarSpawn(77, new Vector3(2658.241, 1719.2723, 24.564234), new Vector3(-0.048552588f, -0.0008787153f, -86.286705f)),
		new RentCarSpawn(77, new Vector3(2674.5793, 1718.8699, 24.566446), new Vector3(-0.13809088f, -0.0063182297f, 91.80253f)),
		new RentCarSpawn(77, new Vector3(2674.5356, 1715.6329, 24.565344), new Vector3(-0.074404605f, 0.00019021492f, 90.55657f)),
		new RentCarSpawn(77, new Vector3(2675.304, 1711.9419, 24.567045), new Vector3(-0.1524154f, -0.061753664f, 90.05756f)),
		new RentCarSpawn(77, new Vector3(2675.2957, 1708.2513, 24.56635), new Vector3(-0.09741528f, 0.124296226f, 89.42929f)),
		new RentCarSpawn(77, new Vector3(2675.1194, 1704.6804, 24.56523), new Vector3(-0.032469008f, 0.008623383f, 88.18813f)),
		new RentCarSpawn(77, new Vector3(2675.23, 1700.7941, 24.564783), new Vector3(-0.07064864f, 0.039655868f, 89.330635f)),
		new RentCarSpawn(77, new Vector3(2674.58, 1697.0588, 24.564743), new Vector3(-0.05220348f, 0.0027379803f, 90.583496f)),
		new RentCarSpawn(77, new Vector3(2674.248, 1693.5588, 24.568823), new Vector3(-0.09543458f, 0.017010573f, 89.32161f)),
		new RentCarSpawn(77, new Vector3(2675.1348, 1689.8524, 24.564665), new Vector3(-0.06283248f, 0.008125417f, 89.3969f)),
		new RentCarSpawn(77, new Vector3(2674.2615, 1686.2317, 24.565144), new Vector3(-0.07201739f, -0.00026023877f, 88.72947f)),
		new RentCarSpawn(77, new Vector3(2674.475, 1682.407, 24.56493), new Vector3(-0.07435741f, 0.00094951055f, 91.28184f)),
		new RentCarSpawn(77, new Vector3(2674.8376, 1678.7477, 24.564304), new Vector3(-0.042672534f, -0.0033969197f, 90.23788f)),
		new RentCarSpawn(77, new Vector3(2674.0227, 1663.7244, 24.564613), new Vector3(-0.06251166f, 0.0019141542f, 92.374374f)),
		new RentCarSpawn(77, new Vector3(2674.5483, 1660.179, 24.567684), new Vector3(-0.063560106f, 0.056608677f, 90.42709f)),
		new RentCarSpawn(78, new Vector3(2588.2168, 450.58356, 108.53302), new Vector3(-0.060637835f, -0.021396868f, 89.23112f)),
		new RentCarSpawn(78, new Vector3(2588.5798, 448.01395, 108.53559), new Vector3(-0.06285737f, 0.013507755f, 89.46828f)),
		new RentCarSpawn(78, new Vector3(2588.1458, 445.2389, 108.533714), new Vector3(-0.05534405f, 0.040282555f, 90.449814f)),
		new RentCarSpawn(78, new Vector3(2583.6082, 438.64487, 108.53243), new Vector3(-0.032098316f, -0.018188994f, -1.7429895f)),
		new RentCarSpawn(78, new Vector3(2580.0422, 439.0677, 108.532906), new Vector3(-0.04752945f, -0.00084748765f, -2.1385126f)),
		new RentCarSpawn(78, new Vector3(2576.184, 438.86215, 108.53474), new Vector3(-0.03940209f, 0.037871618f, 1.929827f)),
		new RentCarSpawn(78, new Vector3(2575.7214, 428.29318, 108.53236), new Vector3(-0.010942229f, -0.03356416f, 178.56569f)),
		new RentCarSpawn(78, new Vector3(2579.0874, 427.645, 108.53412), new Vector3(-0.07911347f, 0.034420818f, 178.44417f)),
		new RentCarSpawn(78, new Vector3(2583.1938, 427.9849, 108.53307), new Vector3(-0.05151705f, -0.011666522f, 179.84624f)),
		new RentCarSpawn(78, new Vector3(2589.5269, 421.49017, 108.53484), new Vector3(-0.0746248f, 0.04094773f, 120.25113f)),
		new RentCarSpawn(78, new Vector3(2589.8108, 418.41083, 108.532974), new Vector3(-0.039976317f, -0.01787346f, 135.82875f)),
		new RentCarSpawn(78, new Vector3(2590.0647, 415.3085, 108.53376), new Vector3(-0.073019795f, -0.0015706666f, 142.12808f)),
		new RentCarSpawn(78, new Vector3(2590.0315, 411.8145, 108.533325), new Vector3(-0.14310065f, -0.012083851f, 150.66357f)),
		new RentCarSpawn(78, new Vector3(2590.5098, 409.0628, 108.5333), new Vector3(-0.12126212f, 0.016792998f, 160.45168f)),
		new RentCarSpawn(79, new Vector3(308.01495, -2553.4321, 5.7857533), new Vector3(-0.31847116f, -0.33911604f, -155.35034f)),
		new RentCarSpawn(79, new Vector3(305.2621, -2555.052, 5.778915), new Vector3(-0.06573854f, -0.005621854f, -158.65376f)),
		new RentCarSpawn(79, new Vector3(302.68512, -2555.7524, 5.7783318), new Vector3(-0.085909344f, 0.0338958f, -156.21657f)),
		new RentCarSpawn(79, new Vector3(300.25378, -2557.5132, 5.7791805), new Vector3(-0.07072531f, -0.024904495f, -156.80176f)),
		new RentCarSpawn(79, new Vector3(297.5373, -2558.0684, 5.7807093), new Vector3(-0.096071504f, 0.46295083f, -157.49055f)),
		new RentCarSpawn(79, new Vector3(295.58258, -2559.418, 5.780683), new Vector3(-0.0606208f, 0.030248296f, -153.05171f)),
		new RentCarSpawn(79, new Vector3(292.89188, -2560.578, 5.7785234), new Vector3(-0.061191134f, 0.0683427f, -155.00449f)),
		new RentCarSpawn(79, new Vector3(290.27158, -2561.798, 5.7785463), new Vector3(-0.02162754f, 0.014418387f, -159.56944f)),
		new RentCarSpawn(79, new Vector3(287.92117, -2563.2673, 5.781262), new Vector3(-0.09087614f, 0.033917468f, -152.61894f)),
		new RentCarSpawn(79, new Vector3(285.85968, -2565.0344, 5.7790384), new Vector3(-0.14321575f, 0.048825458f, -159.46184f)),
		new RentCarSpawn(79, new Vector3(283.07504, -2564.9453, 5.7789884), new Vector3(-0.05591912f, -0.01872068f, -158.2242f)),
		new RentCarSpawn(79, new Vector3(280.57608, -2566.3682, 5.7789164), new Vector3(-0.07199821f, 0.00021760383f, -158.15405f)),
		new RentCarSpawn(79, new Vector3(277.91306, -2567.5142, 5.7787414), new Vector3(-0.06654361f, -0.018562624f, -157.23404f)),
		new RentCarSpawn(79, new Vector3(275.75803, -2568.4436, 5.7788925), new Vector3(-0.07155429f, -0.01828052f, -156.52985f)),
		new RentCarSpawn(79, new Vector3(273.28244, -2569.7576, 5.778134), new Vector3(-0.08596218f, -0.016006444f, -158.76466f)),
		new RentCarSpawn(79, new Vector3(270.79617, -2570.3003, 5.7795835), new Vector3(-0.144314f, -0.009353507f, -155.71713f)),
		new RentCarSpawn(79, new Vector3(268.36322, -2571.4211, 5.7785745), new Vector3(-0.08477116f, -0.017736694f, -156.45056f)),
		new RentCarSpawn(79, new Vector3(265.77444, -2572.4949, 5.778878), new Vector3(-0.061382405f, -0.03289275f, -156.55121f)),
		new RentCarSpawn(79, new Vector3(263.2049, -2573.5151, 5.778791), new Vector3(-0.06275016f, -0.01869312f, -156.85553f)),
		new RentCarSpawn(79, new Vector3(261.29794, -2575.2673, 5.7811294), new Vector3(-0.123726256f, -0.0032103583f, -155.39444f)),
		new RentCarSpawn(79, new Vector3(258.39062, -2575.8901, 5.7813587), new Vector3(-0.12284922f, -0.016083267f, -158.67691f)),
		new RentCarSpawn(79, new Vector3(255.85657, -2576.925, 5.7788606), new Vector3(-0.0703858f, -0.018528543f, -158.95018f)),
		new RentCarSpawn(79, new Vector3(253.66069, -2572.4807, 5.7778583), new Vector3(-0.04990501f, -0.024633788f, 25.654772f)),
		new RentCarSpawn(79, new Vector3(256.6594, -2571.807, 5.778812), new Vector3(-0.07208648f, -0.022057647f, 24.480698f)),
		new RentCarSpawn(79, new Vector3(258.76193, -2570.1824, 5.7807236), new Vector3(-0.16581786f, -0.016832292f, 23.9641f)),
		new RentCarSpawn(79, new Vector3(261.19675, -2569.0625, 5.7783337), new Vector3(-0.08336282f, -0.019972576f, 23.852816f)),
		new RentCarSpawn(79, new Vector3(263.8175, -2568.289, 5.7779794), new Vector3(-0.043428935f, -0.037269767f, 23.601475f)),
		new RentCarSpawn(79, new Vector3(266.29712, -2567.0164, 5.7780204), new Vector3(-0.056697123f, -0.018539932f, 22.219147f)),
		new RentCarSpawn(79, new Vector3(269.0044, -2566.2375, 5.7788267), new Vector3(-0.08851058f, 0.027310425f, 22.227398f)),
		new RentCarSpawn(79, new Vector3(271.15802, -2565.0745, 5.778526), new Vector3(-0.08806051f, -0.006007879f, 24.35723f)),
		new RentCarSpawn(79, new Vector3(273.75778, -2563.7925, 5.777868), new Vector3(-0.04356811f, -0.03448527f, 20.639965f)),
		new RentCarSpawn(79, new Vector3(275.94223, -2562.764, 5.7787056), new Vector3(-0.07175367f, -0.045880068f, 19.281422f)),
		new RentCarSpawn(79, new Vector3(278.7247, -2561.6177, 5.7787814), new Vector3(-0.0710484f, -0.03575796f, 21.939388f)),
		new RentCarSpawn(79, new Vector3(281.00888, -2560.5408, 5.7788615), new Vector3(-0.06701999f, -0.01825591f, 24.662346f)),
		new RentCarSpawn(79, new Vector3(283.84888, -2559.7505, 5.779086), new Vector3(-0.08482535f, -0.018838609f, 24.019123f)),
		new RentCarSpawn(79, new Vector3(285.71152, -2558.1726, 5.7779136), new Vector3(-0.047311332f, -0.021141414f, 24.940619f)),
		new RentCarSpawn(79, new Vector3(288.34296, -2557.1255, 5.7785687), new Vector3(-0.0741327f, -0.018588195f, 24.99713f)),
		new RentCarSpawn(79, new Vector3(291.05988, -2556.624, 5.779108), new Vector3(-0.06706072f, -0.0071839388f, 24.358961f)),
		new RentCarSpawn(79, new Vector3(293.03342, -2554.8206, 5.7778296), new Vector3(-0.053991742f, -0.03975073f, 26.592808f)),
		new RentCarSpawn(79, new Vector3(295.83035, -2554.0518, 5.777896), new Vector3(-0.05297676f, -0.018824507f, 22.92548f)),
		new RentCarSpawn(79, new Vector3(297.9988, -2552.6433, 5.7779613), new Vector3(-0.049923673f, -0.022791367f, 23.35829f)),
		new RentCarSpawn(79, new Vector3(300.47357, -2551.573, 5.778655), new Vector3(-0.11155614f, 0.06403433f, 20.317074f)),
		new RentCarSpawn(79, new Vector3(303.27634, -2550.6304, 5.7775598), new Vector3(-0.056735963f, -0.014948207f, 22.174246f)),
		new RentCarSpawn(79, new Vector3(305.7046, -2549.043, 5.7787213), new Vector3(-0.06927439f, -0.0136788f, 24.94265f)),
		new RentCarSpawn(80, new Vector3(799.8439, -3020.0142, 5.890576), new Vector3(-2.2243707f, -1.2802646f, 161.39104f)),
		new RentCarSpawn(80, new Vector3(803.43713, -3019.9917, 5.9345055), new Vector3(-1.2530534f, -0.0024811195f, 156.50287f)),
		new RentCarSpawn(80, new Vector3(807.359, -3019.979, 5.930165), new Vector3(-1.1112311f, -0.7760877f, 158.9101f)),
		new RentCarSpawn(80, new Vector3(811.3058, -3020.3486, 5.920195), new Vector3(-1.2147563f, -0.40415362f, 158.97813f)),
		new RentCarSpawn(80, new Vector3(815.1888, -3020.2087, 5.941894), new Vector3(-1.3633245f, 0.256506f, 159.83786f)),
		new RentCarSpawn(63, new Vector3(5355.6387f, -5173.278f, 82.498116f), new Vector3(2.4485686f, -4.125353f, -177.28088f)),
		new RentCarSpawn(63, new Vector3(5352.982f, -5173.5107f, 82.56883f), new Vector3(-0.2592868f, -0.6399517f, 177.0342f)),
		new RentCarSpawn(63, new Vector3(5350.067f, -5173.1025f, 82.571945f), new Vector3(-0.44646296f, 0.11580414f, -179.57265f)),
		new RentCarSpawn(63, new Vector3(5347.332f, -5172.611f, 82.57196f), new Vector3(-0.59249514f, -0.8523281f, -178.18262f)),
		new RentCarSpawn(63, new Vector3(5344.88f, -5172.076f, 82.57456f), new Vector3(-0.53703207f, 0.86056507f, -178.40158f)),
		new RentCarSpawn(63, new Vector3(5342.4375f, -5170.78f, 82.59324f), new Vector3(-0.63729244f, -0.030362867f, -176.54195f)),
		new RentCarSpawn(63, new Vector3(5340.3257f, -5170.9526f, 82.58698f), new Vector3(0.24320011f, 0.21362679f, 179.47728f)),
		new RentCarSpawn(64, new Vector3(3532.4f, -4718.889f, 112.92812f), new Vector3(-1.2589974f, -1.0715342f, -159.97922f)),
		new RentCarSpawn(64, new Vector3(3530.1846f, -4720.902f, 112.899284f), new Vector3(4.441959f, 4.135642f, -152.47182f)),
		new RentCarSpawn(64, new Vector3(3528.6016f, -4724.6167f, 112.903465f), new Vector3(-4.363426f, 3.046113f, -158.29834f)),
		new RentCarSpawn(65, new Vector3(3322.365f, -4928.676f, 111.2698f), new Vector3(2.3085897f, -0.14333284f, -100.16462f)),
		new RentCarSpawn(65, new Vector3(3322.0178f, -4932.197f, 111.282974f), new Vector3(2.1496594f, -0.12088855f, -97.97637f)),
		new RentCarSpawn(65, new Vector3(3321.8079f, -4935.1343f, 111.291145f), new Vector3(1.946385f, -0.42483348f, -97.690994f)),
		new RentCarSpawn(65, new Vector3(3321.152f, -4937.701f, 111.293846f), new Vector3(2.3327856f, -0.29379115f, -96.06704f)),
		new RentCarSpawn(65, new Vector3(3320.528f, -4940.197f, 111.31658f), new Vector3(3.8907948f, -1.4166125f, -97.113304f)),
		new RentCarSpawn(65, new Vector3(3319.8606f, -4942.655f, 111.34547f), new Vector3(5.7172523f, -1.7637782f, -95.48149f)),
		new RentCarSpawn(65, new Vector3(3319.381f, -4945.0566f, 111.38743f), new Vector3(6.513654f, -1.7587104f, -93.94378f)),
		new RentCarSpawn(65, new Vector3(3319.5674f, -4947.888f, 111.5234f), new Vector3(6.732167f, -2.5983407f, -92.01941f)),
		new RentCarSpawn(81, new Vector3(706.1916, 597.0089, 128.69412), new Vector3(-0.14484286, -0.022551604, -19.81634)),
		new RentCarSpawn(81, new Vector3(702.8373, 597.83344, 128.6947), new Vector3(-0.2606127, 0.03776387, -21.243351)),
		new RentCarSpawn(81, new Vector3(699.4108, 598.85583, 128.69473), new Vector3(-0.14897488, 0.009988847, -19.802816)),
		new RentCarSpawn(81, new Vector3(696.07697, 599.9639, 128.69447), new Vector3(-0.24935922, -0.017381439, -19.25462)),
		new RentCarSpawn(81, new Vector3(684.5663, 604.4938, 128.69476), new Vector3(-0.20065893, -0.0067703915, -20.855143)),
		new RentCarSpawn(81, new Vector3(681.31665, 605.75256, 128.6945), new Vector3(-0.17159997, 0.012855119, -19.395403)),
		new RentCarSpawn(81, new Vector3(678.0404, 606.9859, 128.69421), new Vector3(-0.15177721, 0.00044384884, -19.865135)),
		new RentCarSpawn(81, new Vector3(674.822, 608.02954, 128.69464), new Vector3(-0.18831365, 0.03660406, -20.589634)),
		new RentCarSpawn(81, new Vector3(671.4198, 609.0447, 128.69446), new Vector3(-0.15943915, 0.023114784, -18.90216)),
		new RentCarSpawn(81, new Vector3(668.2831, 610.73285, 128.69482), new Vector3(-0.1763255, 0.059584573, -22.154331)),
		new RentCarSpawn(81, new Vector3(672.0681, 622.9698, 128.69414), new Vector3(-0.2825431, 0.0005685798, 158.41086)),
		new RentCarSpawn(81, new Vector3(675.4235, 621.6151, 128.69434), new Vector3(-0.31795028, -0.001966427, 161.57718)),
		new RentCarSpawn(81, new Vector3(678.7481, 621.2043, 128.6942), new Vector3(-0.1464204, 0.0001937399, 160.84943)),
		new RentCarSpawn(81, new Vector3(699.78455, 613.2329, 128.69493), new Vector3(-0.27649587, 0.013222493, 160.5318)),
		new RentCarSpawn(81, new Vector3(703.2585, 612.0607, 128.69475), new Vector3(-0.15419503, 0.00010454391, 161.89563)),
		new RentCarSpawn(81, new Vector3(706.54535, 611.18713, 128.69478), new Vector3(-0.15710214, 0.015964545, 161.60178)),
		new RentCarSpawn(81, new Vector3(709.8495, 609.95557, 128.69543), new Vector3(-0.28179783, 0.23232895, 161.85785)),
		new RentCarSpawn(81, new Vector3(713.1561, 608.88544, 128.69502), new Vector3(-0.1815982, 0.07589695, 160.6717)),
		new RentCarSpawn(82, new Vector3(583.20184, 2721.393, 41.993523), new Vector3(0.22931641, 0.005683062, 3.5383499)),
		new RentCarSpawn(82, new Vector3(581.2353, 2720.4526, 41.992195), new Vector3(0.35568774, -0.00035893504, 4.7336383)),
		new RentCarSpawn(82, new Vector3(579.16626, 2720.2207, 41.990383), new Vector3(0.25320104, -0.00038304747, 4.73476)),
		new RentCarSpawn(82, new Vector3(576.9362, 2720.1152, 41.99182), new Vector3(0.167905, 0.00041903104, 3.4968402)),
		new RentCarSpawn(82, new Vector3(575.14307, 2719.8315, 41.991943), new Vector3(0.27013344, 0.08132736, 4.095404)),
		new RentCarSpawn(82, new Vector3(572.8189, 2719.3987, 41.99029), new Vector3(0.2861586, 0.03153985, 6.496792)),
		new RentCarSpawn(82, new Vector3(570.65326, 2719.0476, 41.99228), new Vector3(0.33367634, 0.0016259049, 3.9358587)),
		new RentCarSpawn(82, new Vector3(568.40594, 2719.2822, 41.99063), new Vector3(0.24944004, 6.3366E-06, 1.9752564)),
		new RentCarSpawn(82, new Vector3(566.07166, 2719.2449, 41.989967), new Vector3(0.25454786, 0.0009987784, 3.457402)),
		new RentCarSpawn(82, new Vector3(563.616, 2719.277, 41.990784), new Vector3(0.2684424, -0.005521655, 4.931998)),
		new RentCarSpawn(82, new Vector3(561.38135, 2718.9746, 41.99025), new Vector3(0.26953092, -0.010082159, 3.9242718)),
		new RentCarSpawn(82, new Vector3(559.4575, 2718.7275, 41.990128), new Vector3(0.27081376, 0.00056750595, 5.52672)),
		new RentCarSpawn(82, new Vector3(556.64594, 2718.3982, 41.991714), new Vector3(0.36862084, -0.0002625637, 3.4581356)),
		new RentCarSpawn(83, new Vector3(1542.591, 3780.7793, 33.981304), new Vector3(0.2317486, 0.05651357, -153.60722)),
		new RentCarSpawn(83, new Vector3(1546.1042, 3782.7595, 33.991493), new Vector3(0.21645632, 0.18018752, -151.27327)),
		new RentCarSpawn(83, new Vector3(1549.584, 3784.4814, 34.003353), new Vector3(0.19986269, 0.19486177, -154.01912)),
		new RentCarSpawn(83, new Vector3(1553.4534, 3786.5417, 34.014194), new Vector3(0.21599321, 0.16716634, -151.25406)),
		new RentCarSpawn(83, new Vector3(1556.8385, 3789.0881, 34.02788), new Vector3(0.18280518, 0.16350715, -153.27899)),
		new RentCarSpawn(83, new Vector3(1516.6973, 3763.3347, 33.96042), new Vector3(0.23873615, 0.17032921, -164.58694)),
		new RentCarSpawn(83, new Vector3(1511.2368, 3762.1262, 33.93835), new Vector3(0.11273391, 0.2127577, -166.62758)),
		new RentCarSpawn(83, new Vector3(1523.0784, 3767.9902, 33.979546), new Vector3(0.26493055, 0.12144809, -136.73141))
	};

	public static RentZoneData[] RentPedsData = new RentZoneData[44]
	{
		new RentZoneData(2, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1031.8076, -2734.6602, 20.16927), 105.212654f, RentCarId.Civilian),
		new RentZoneData(6, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-940.3826, -2115.7192, 9.448952), 45.120842f, RentCarId.Civilian),
		new RentZoneData(7, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-697.3668, -1400.1105, 5.150263), -131.6309f, RentCarId.Civilian),
		new RentZoneData(12, "s_m_m_pilot_01", "Аренда вертолетов", new Vector3(-736.5372, -1458.0835, 5.00052), 0f, RentCarId.Helicopter),
		new RentZoneData(13, "s_m_m_pilot_01", "Аренда самолётов", new Vector3(-993.7938, -2947.3257, 13.957196), 0f, RentCarId.Aeroplane),
		new RentZoneData(14, "s_m_y_uscg_01", "Аренда лодок", new Vector3(-1606.993, -1127.9418, 2.1554325), 0f, RentCarId.WaterBased),
		new RentZoneData(18, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-837.3206, -1221.183, 6.9347677), -131.71684f, RentCarId.Civilian),
		new RentZoneData(19, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-173.83882, -1038.1786, 27.285383), -10.15813f, RentCarId.Civilian),
		new RentZoneData(23, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1182.9933, -1508.7635, 4.3796687), -59.163204f, RentCarId.Civilian),
		new RentZoneData(30, "a_m_y_genstreet_01", "Таксист", new Vector3(894.8599, -179.40369, 74.70026), -106.67286f, RentCarId.JobTaxi),
		new RentZoneData(31, "a_m_y_genstreet_01", "Газонокосильщик", new Vector3(-1330.482, 42.12986, 53.48915), 0f, RentCarId.JobLawnmower),
		new RentZoneData(32, "a_m_y_genstreet_01", "Водитель автобуса", new Vector3(-768.72754, -2063.6992, 9.015171), -45.549725f, RentCarId.JobBus),
		new RentZoneData(33, "a_m_y_genstreet_01", "Дальнобойщик", new Vector3(1197.256, -3253.5676, 7.0951877), 87.73745f, RentCarId.JobTrucker),
		new RentZoneData(84, "a_m_y_genstreet_01", "Поставщик", new Vector3(120.78116f, -3092.7048f, 6.009814f), -94.33708f, RentCarId.JobSupplier),
		new RentZoneData(34, "a_m_y_genstreet_01", "Инкассатор", new Vector3(-232.18896, -913.6522, 32.3108), -65.55168f, RentCarId.JobCollector),
		new RentZoneData(35, "a_m_y_genstreet_01", "Автомеханик", new Vector3(1381.9012, -2079.4734, 51.998535), 26.012691f, RentCarId.JobMechanic),
		new RentZoneData(51, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(414.29822, -621.1077, 28.701998), -177.18105f, RentCarId.Civilian),
		new RentZoneData(56, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(980.0201, -1397.1006, 31.68536), -160.40485f, RentCarId.Civilian),
		new RentZoneData(57, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(1239.4945, -331.36945, 69.0821), 142.46635f, RentCarId.Civilian),
		new RentZoneData(58, "a_m_y_genstreet_01", "Почтальон", new Vector3(52.357464, 108.79494, 79.146866), -167.09698f, RentCarId.JobPostman),
		new RentZoneData(59, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1234.501, -183.95921, 39.25565), -33.59782f, RentCarId.Civilian),
		new RentZoneData(60, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1311.4424, 270.98868, 63.639927), -50.425602f, RentCarId.Civilian),
		new RentZoneData(62, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-2190.1567, -386.86215, 13.345603), -36.720448f, RentCarId.Civilian),
		new RentZoneData(66, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-3131.3005, 1122.1161, 20.625452), 30.613548f, RentCarId.Civilian),
		new RentZoneData(67, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1502.8898, 1508.7443, 115.28898), -107.26301f, RentCarId.Civilian),
		new RentZoneData(68, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-1128.4052, 2697.4243, 18.800406), 132.2448f, RentCarId.Civilian),
		new RentZoneData(69, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-2202.4993, 4283.947, 48.55975), 63.879463f, RentCarId.Civilian),
		new RentZoneData(70, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-818.63385, 5421.8735, 34.135593), -144.40213f, RentCarId.Civilian),
		new RentZoneData(71, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-691.4655, 5813.056, 17.330946), 66.29164f, RentCarId.Civilian),
		new RentZoneData(72, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(-172.85915, 6438.6616, 31.922256), 55.52576f, RentCarId.Civilian),
		new RentZoneData(73, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(1959.6132, 4652.623, 40.755917), -150.61299f, RentCarId.Civilian),
		new RentZoneData(74, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(2485.2266, 4610.937, 35.991497), 4.486669f, RentCarId.Civilian),
		new RentZoneData(75, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(1852.0485, 2582.0781, 45.67235), -88.02881f, RentCarId.Civilian),
		new RentZoneData(76, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(2560.125, 2595.7876, 38.087635), -64.83549f, RentCarId.Civilian),
		new RentZoneData(77, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(2670.726, 1597.3357, 24.500683), -74.231995f, RentCarId.Civilian),
		new RentZoneData(78, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(2575.2104, 463.19656, 108.61516), 178.62f, RentCarId.Civilian),
		new RentZoneData(79, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(297.88766, -2535.6387, 5.715226), -161.75702f, RentCarId.Civilian),
		new RentZoneData(80, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(795.355, -3016.1514, 6.020936), 154.40681f, RentCarId.Civilian),
		new RentZoneData(81, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(689.43726, 599.5249, 129.04703), -21.78344f, RentCarId.Civilian),
		new RentZoneData(82, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(585.85284, 2718.7295, 42.060246), 6.904556f, RentCarId.Civilian),
		new RentZoneData(83, "a_m_y_genstreet_01", "Аренда Транспорта", new Vector3(1538.5643, 3766.6528, 34.07113), 32.41837f, RentCarId.Civilian),
		new RentZoneData(63, "ig_bankman", "Аренда Транспорта", new Vector3(5360.855f, -5180.8057f, 82.76299f), 87.29627f, RentCarId.SnowCity),
		new RentZoneData(64, "ig_bankman", "Аренда Транспорта", new Vector3(3533.7349f, -4715.504f, 113.29505f), -133.8196f, RentCarId.SnowCity),
		new RentZoneData(65, "ig_bankman", "Аренда Транспорта", new Vector3(3323.7292f, -4923.914f, 111.59285f), 176.13338f, RentCarId.SnowCity)
	};

	private static IReadOnlyDictionary<RentCarId, RentBlipData> RentBlipsData = new Dictionary<RentCarId, RentBlipData>
	{
		{
			RentCarId.Civilian,
			new RentBlipData(811, "Аренда Транспорта", 4)
		},
		{
			RentCarId.Cycling,
			new RentBlipData(811, "Аренда велосипедов", 4)
		},
		{
			RentCarId.OffRoad,
			new RentBlipData(811, "Аренда офф-роад машин", 4)
		},
		{
			RentCarId.WaterBased,
			new RentBlipData(811, "Аренда лодок", 4)
		},
		{
			RentCarId.Helicopter,
			new RentBlipData(811, "Аренда вертолетов", 4)
		},
		{
			RentCarId.Aeroplane,
			new RentBlipData(811, "Аренда самолётов", 4)
		},
		{
			RentCarId.SnowCity,
			new RentBlipData(811, "Аренда транспорта", 4)
		},
		{
			RentCarId.JobTaxi,
			new RentBlipData(351, "Таксопарк", 2)
		},
		{
			RentCarId.JobLawnmower,
			new RentBlipData(351, "Газонокосильщик", 2)
		},
		{
			RentCarId.JobBus,
			new RentBlipData(351, "Водитель Автобуса", 2)
		},
		{
			RentCarId.JobTrucker,
			new RentBlipData(351, "Дальнобойщик", 2)
		},
		{
			RentCarId.JobCollector,
			new RentBlipData(351, "Инкассаторы", 2)
		},
		{
			RentCarId.JobMechanic,
			new RentBlipData(351, "Механики", 2)
		},
		{
			RentCarId.JobPostman,
			new RentBlipData(351, "Почтальон", 2)
		},
		{
			RentCarId.JobSupplier,
			new RentBlipData(351, "Поставщик", 2)
		}
	};

	private static Dictionary<int, int> PedsToRentCarId = new Dictionary<int, int>();

	private static Dictionary<int, int> RentCarsSpawnCount = new Dictionary<int, int>();

	public static ParkingZoneData[] ParkingPedsData = new ParkingZoneData[13]
	{
		new ParkingZoneData(1, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(1193.2429, -1360.9528, 35.209923), -5.3280935f, new SpawnPositionData[30]
		{
			new SpawnPositionData(new Vector3(1201.8635, -1353.3503, 35.304066), new Vector3(-0.16270345, 0.012241004, -94.04846)),
			new SpawnPositionData(new Vector3(1203.4783, -1350.3649, 35.303833), new Vector3(-0.07664225, 0.0003119213, -93.40294)),
			new SpawnPositionData(new Vector3(1203.4033, -1347.1555, 35.30563), new Vector3(-0.10736083, -0.025783554, -94.840645)),
			new SpawnPositionData(new Vector3(1203.6769, -1344.1649, 35.305546), new Vector3(-0.09468156, -0.04942137, -93.95327)),
			new SpawnPositionData(new Vector3(1204.1053, -1340.8561, 35.304195), new Vector3(-0.070400916, 0.0003120997, -94.27481)),
			new SpawnPositionData(new Vector3(1204.1401, -1337.4033, 35.304466), new Vector3(-0.13001671, -7.973363E-05, -95.9161)),
			new SpawnPositionData(new Vector3(1203.9762, -1334.1952, 35.305138), new Vector3(-0.1111813, 0.01965595, -94.63629)),
			new SpawnPositionData(new Vector3(1204.0334, -1330.7584, 35.303745), new Vector3(-0.06944326, -0.0038839742, -96.87451)),
			new SpawnPositionData(new Vector3(1203.9772, -1327.5542, 35.303116), new Vector3(-0.058731012, 0.0040687257, -96.04269)),
			new SpawnPositionData(new Vector3(1204.5569, -1324.4612, 35.305305), new Vector3(-0.15029956, -0.009354059, -96.71398)),
			new SpawnPositionData(new Vector3(1205.03, -1321.5071, 35.304085), new Vector3(-0.05978197, 0.00015797144, -94.336716)),
			new SpawnPositionData(new Vector3(1206.3711, -1318.4645, 35.304047), new Vector3(-0.045665313, 0.00065484963, -96.13873)),
			new SpawnPositionData(new Vector3(1206.4861, -1315.1766, 35.308205), new Vector3(-0.0188821, 0.008334099, -92.72232)),
			new SpawnPositionData(new Vector3(1206.4396, -1312.0022, 35.304077), new Vector3(-0.09735373, 0.06898186, -92.34773)),
			new SpawnPositionData(new Vector3(1206.8579, -1308.8456, 35.304447), new Vector3(-0.055033002, 0.022109753, -91.55939)),
			new SpawnPositionData(new Vector3(1199.3403, -1307.842, 35.294407), new Vector3(-0.2813377, 0.027299969, 84.72253)),
			new SpawnPositionData(new Vector3(1199.0878, -1311.385, 35.292824), new Vector3(-0.2805161, 0.0007716761, 86.21288)),
			new SpawnPositionData(new Vector3(1199.1625, -1314.0118, 35.295677), new Vector3(-0.31694233, 0.025805246, 86.16241)),
			new SpawnPositionData(new Vector3(1199.9424, -1317.4631, 35.29674), new Vector3(-0.20626678, 0.034191497, 86.24095)),
			new SpawnPositionData(new Vector3(1198.5421, -1320.7958, 35.293293), new Vector3(-0.20577809, 0.016768003, 85.250206)),
			new SpawnPositionData(new Vector3(1197.9893, -1323.9221, 35.29307), new Vector3(-0.27881908, 0.00073397683, 85.97204)),
			new SpawnPositionData(new Vector3(1198.1268, -1327.0955, 35.293648), new Vector3(-0.2294364, -0.013768891, 84.051575)),
			new SpawnPositionData(new Vector3(1198.3407, -1330.4655, 35.29589), new Vector3(-0.34624076, -0.005234021, 84.259544)),
			new SpawnPositionData(new Vector3(1197.4414, -1333.6316, 35.29388), new Vector3(-0.20549358, -0.0015004099, 85.37701)),
			new SpawnPositionData(new Vector3(1197.8107, -1336.5182, 35.2955), new Vector3(-0.18073842, 0.005647275, 84.92575)),
			new SpawnPositionData(new Vector3(1196.8262, -1340.1635, 35.29334), new Vector3(-0.26357216, -0.019465843, 83.46817)),
			new SpawnPositionData(new Vector3(1196.5369, -1343.2094, 35.293106), new Vector3(-0.26249012, -0.008393079, 86.064575)),
			new SpawnPositionData(new Vector3(1195.9984, -1346.43, 35.292652), new Vector3(-0.20462349, 0.015756706, 87.09211)),
			new SpawnPositionData(new Vector3(1196.0676, -1349.5872, 35.293053), new Vector3(-0.20649071, 0.0036428673, 84.635864)),
			new SpawnPositionData(new Vector3(1195.8694, -1352.8147, 35.296), new Vector3(-0.22272734, 0.025228553, 84.9534))
		}),
		new ParkingZoneData(2, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-205.43718, -1995.6963, 27.620396), 178.17308f, new SpawnPositionData[20]
		{
			new SpawnPositionData(new Vector3(-192.5737, -1982.6376, 27.403753), new Vector3(-0.28250572, 0.013423189, 95.60725)),
			new SpawnPositionData(new Vector3(-192.15436, -1978.8486, 27.403536), new Vector3(-0.17895177, 0.017756572, 95.87305)),
			new SpawnPositionData(new Vector3(-192.70781, -1975.218, 27.404406), new Vector3(-0.12880595, 0.00736372, 98.10959)),
			new SpawnPositionData(new Vector3(-193.90613, -1971.2362, 27.403656), new Vector3(-0.14134906, 0.0013841068, 99.33777)),
			new SpawnPositionData(new Vector3(-194.67862, -1967.5283, 27.40385), new Vector3(-0.15196729, 0.00388501, 100.99532)),
			new SpawnPositionData(new Vector3(-195.29953, -1963.7694, 27.403625), new Vector3(-0.2606441, 0.014423745, 102.78958)),
			new SpawnPositionData(new Vector3(-195.88802, -1959.9744, 27.403557), new Vector3(-0.26365733, 0.017716434, 105.14766)),
			new SpawnPositionData(new Vector3(-197.16519, -1956.6538, 27.403917), new Vector3(-0.21715455, 0.08421885, 106.747986)),
			new SpawnPositionData(new Vector3(-198.39636, -1952.5052, 27.403679), new Vector3(-0.28497246, -0.0056657735, 107.20038)),
			new SpawnPositionData(new Vector3(-199.7827, -1949.3748, 27.404167), new Vector3(-0.18587539, 0.008885753, 110.895256)),
			new SpawnPositionData(new Vector3(-192.94171, -1946.9338, 27.404202), new Vector3(-0.17903312, 0.025018958, -67.62574)),
			new SpawnPositionData(new Vector3(-192.21799, -1950.0686, 27.403957), new Vector3(-0.23058885, 0.02488704, -72.930405)),
			new SpawnPositionData(new Vector3(-191.01425, -1954.2108, 27.403875), new Vector3(-0.27394658, -0.02189895, -75.01857)),
			new SpawnPositionData(new Vector3(-190.04095, -1957.9921, 27.404179), new Vector3(-0.20523943, -0.0002515097, -75.35853)),
			new SpawnPositionData(new Vector3(-188.61226, -1961.9777, 27.404003), new Vector3(-0.21709433, -0.020372523, -78.13648)),
			new SpawnPositionData(new Vector3(-187.70334, -1966.0487, 27.403917), new Vector3(-0.13464782, 0.001727756, -81.48662)),
			new SpawnPositionData(new Vector3(-187.33093, -1970.1886, 27.403893), new Vector3(-0.15264674, 0.005702734, -83.97917)),
			new SpawnPositionData(new Vector3(-186.46628, -1973.9103, 27.40366), new Vector3(-0.14429581, -0.0034676886, -84.627716)),
			new SpawnPositionData(new Vector3(-186.08025, -1978.3306, 27.404236), new Vector3(-0.24791102, 0.003683953, -87.372826)),
			new SpawnPositionData(new Vector3(-185.68504, -1982.567, 27.404182), new Vector3(-0.13045609, -0.004241605, -88.22109))
		}),
		new ParkingZoneData(3, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(102.64327, -1074.0542, 29.192377), -110.872635f, new SpawnPositionData[24]
		{
			new SpawnPositionData(new Vector3(104.5987, -1078.3752, 28.975424), new Vector3(-0.18129833, 0.011837246, -17.666986)),
			new SpawnPositionData(new Vector3(107.65941, -1079.6162, 28.975573), new Vector3(-0.24572314, 0.11811324, -20.655396)),
			new SpawnPositionData(new Vector3(111.167404, -1081.0997, 28.976606), new Vector3(-0.16667497, 0.0016081627, -19.689693)),
			new SpawnPositionData(new Vector3(117.58443, -1081.0133, 28.975523), new Vector3(-0.16183718, -0.009689912, -1.9461963)),
			new SpawnPositionData(new Vector3(121.37357, -1081.3912, 28.976387), new Vector3(-0.2396575, 0.056753572, -0.3765278)),
			new SpawnPositionData(new Vector3(124.862465, -1081.6161, 28.976393), new Vector3(-0.19266684, 0.0127666695, -0.019412799)),
			new SpawnPositionData(new Vector3(128.5601, -1081.1556, 28.980669), new Vector3(-0.019874675, -0.3941989, 1.4865391)),
			new SpawnPositionData(new Vector3(132.35158, -1080.6985, 28.976658), new Vector3(-0.28583804, 0.03208616, 0.9672273)),
			new SpawnPositionData(new Vector3(136.13586, -1081.8617, 28.977121), new Vector3(-0.1770507, 0.0028427346, -0.56163764)),
			new SpawnPositionData(new Vector3(139.68475, -1081.6848, 28.976528), new Vector3(-0.16511375, 0.010525794, 0.478868)),
			new SpawnPositionData(new Vector3(143.43333, -1081.6923, 28.975735), new Vector3(-0.15005703, 0.008664635, -1.0337962)),
			new SpawnPositionData(new Vector3(147.06407, -1081.6086, 28.975456), new Vector3(-0.14856558, 0.00058096705, -0.36450395)),
			new SpawnPositionData(new Vector3(150.99165, -1081.4065, 28.980062), new Vector3(-0.09900827, 0.4384426, -0.15543926)),
			new SpawnPositionData(new Vector3(154.54634, -1081.705, 28.975775), new Vector3(-0.144285, 0.015163355, 0.072763816)),
			new SpawnPositionData(new Vector3(158.28256, -1082.0529, 28.976152), new Vector3(-0.17048776, 0.029120017, 0.6731454)),
			new SpawnPositionData(new Vector3(161.90033, -1082.1926, 28.975658), new Vector3(-0.2593767, -0.027487408, 0.36813056)),
			new SpawnPositionData(new Vector3(170.23755, -1080.3243, 28.976408), new Vector3(-0.2100228, 0.009728853, -0.15777361)),
			new SpawnPositionData(new Vector3(138.80922, -1069.9075, 28.975584), new Vector3(-0.27837056, -0.010225829, 1.2612041)),
			new SpawnPositionData(new Vector3(135.80304, -1069.6392, 28.975054), new Vector3(-0.30019444, 0.012520408, 1.8600649)),
			new SpawnPositionData(new Vector3(132.35072, -1070.0743, 28.976192), new Vector3(-0.26415354, -0.020261956, 0.57241905)),
			new SpawnPositionData(new Vector3(128.7659, -1070.435, 28.9757), new Vector3(-0.13845435, -0.00026220293, -0.72541827)),
			new SpawnPositionData(new Vector3(125.698265, -1070.3519, 28.976467), new Vector3(-0.23160812, -0.034473028, -2.2956455)),
			new SpawnPositionData(new Vector3(122.35262, -1070.5989, 28.975258), new Vector3(-0.27572468, -0.00038298493, -1.6170237)),
			new SpawnPositionData(new Vector3(119.51486, -1069.797, 28.9765), new Vector3(-0.28061214, -0.00095754035, -1.5974171))
		}),
		new ParkingZoneData(4, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-348.99875, -876.3145, 31.07143), -174.76317f, new SpawnPositionData[17]
		{
			new SpawnPositionData(new Vector3(-343.95206, -875.7921, 30.854973), new Vector3(-0.22268914, 0.02262836, 165.16498)),
			new SpawnPositionData(new Vector3(-340.2706, -876.27814, 30.854511), new Vector3(-0.23980494, 0.014306444, 166.72879)),
			new SpawnPositionData(new Vector3(-336.48312, -876.97314, 30.855326), new Vector3(-0.22364493, 0.07028056, 167.71187)),
			new SpawnPositionData(new Vector3(-333.1833, -878.23645, 30.855377), new Vector3(-0.30700368, 0.0075192633, 166.6452)),
			new SpawnPositionData(new Vector3(-329.50113, -878.8343, 30.856884), new Vector3(-0.19795139, -0.012971684, 166.99017)),
			new SpawnPositionData(new Vector3(-325.75943, -879.70337, 30.85644), new Vector3(-0.2577887, 0.10373418, 168.43991)),
			new SpawnPositionData(new Vector3(-322.18765, -880.0965, 30.857433), new Vector3(-0.23417969, 0.030725578, 165.69244)),
			new SpawnPositionData(new Vector3(-318.46005, -881.3015, 30.862377), new Vector3(-0.2082722, 0.06328111, 168.49698)),
			new SpawnPositionData(new Vector3(-314.96185, -881.62335, 30.86391), new Vector3(-0.14406687, -0.0032180294, 166.74072)),
			new SpawnPositionData(new Vector3(-311.02335, -882.80225, 30.864496), new Vector3(-0.011471463, -0.120653816, 165.45383)),
			new SpawnPositionData(new Vector3(-307.66074, -883.6441, 30.864288), new Vector3(-0.24268475, 0.19208008, 169.05461)),
			new SpawnPositionData(new Vector3(-304.15735, -884.4257, 30.864834), new Vector3(-0.2474837, 0.26419973, 166.82635)),
			new SpawnPositionData(new Vector3(-300.4827, -885.3602, 30.86438), new Vector3(-0.18027142, 0.0075406553, 169.39523)),
			new SpawnPositionData(new Vector3(-296.77216, -885.96735, 30.864094), new Vector3(-0.22624211, -0.058412068, 169.26048)),
			new SpawnPositionData(new Vector3(-293.1381, -886.9438, 30.864115), new Vector3(-0.1483078, 0.02910686, 169.33015)),
			new SpawnPositionData(new Vector3(-289.6147, -887.4904, 30.86404), new Vector3(-0.2676526, 0.012912175, 168.5491)),
			new SpawnPositionData(new Vector3(-286.2177, -887.8927, 30.864378), new Vector3(-0.12059735, 0.05449817, 168.34047))
		}),
		new ParkingZoneData(5, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(597.75183, 89.8648, 92.836044), -109.22825f, new SpawnPositionData[12]
		{
			new SpawnPositionData(new Vector3(608.56354, 104.05907, 92.59991), new Vector3(0.630091, 0.11166111, 70.14599)),
			new SpawnPositionData(new Vector3(609.2264, 107.45177, 92.64862), new Vector3(0.44044244, -1.6162776, 72.30955)),
			new SpawnPositionData(new Vector3(610.9143, 111.27778, 92.71), new Vector3(2.2091348, -0.8807057, 70.603874)),
			new SpawnPositionData(new Vector3(611.9692, 115.10349, 92.7235), new Vector3(2.1645615, 0.10029504, 69.88796)),
			new SpawnPositionData(new Vector3(613.40924, 118.80194, 92.71751), new Vector3(2.1980147, 0.114906944, 71.25638)),
			new SpawnPositionData(new Vector3(614.49805, 122.7, 92.7183), new Vector3(1.6737207, -0.03157687, 72.70841)),
			new SpawnPositionData(new Vector3(624.1342, 119.468155, 92.41133), new Vector3(-1.9188429, 0.1901565, -109.10897)),
			new SpawnPositionData(new Vector3(622.08795, 115.65975, 92.431076), new Vector3(-2.0586884, -0.1604646, -108.90893)),
			new SpawnPositionData(new Vector3(620.6575, 111.79783, 92.449356), new Vector3(-1.7717712, -0.21966794, -109.57719)),
			new SpawnPositionData(new Vector3(620.2359, 108.11659, 92.41495), new Vector3(-1.900017, 0.85032946, -107.86758)),
			new SpawnPositionData(new Vector3(618.49805, 104.368065, 92.37543), new Vector3(-2.2166605, 1.0426333, -106.954155)),
			new SpawnPositionData(new Vector3(617.3356, 100.62977, 92.334854), new Vector3(-3.446416, -0.12477057, -109.3926))
		}),
		new ParkingZoneData(6, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(920.954, -19.74067, 78.76403), 147.70894f, new SpawnPositionData[64]
		{
			new SpawnPositionData(new Vector3(871.47833, -8.769129, 78.54739), new Vector3(-0.2876796, 0.00048087453, -122.74073)),
			new SpawnPositionData(new Vector3(869.8824, -11.875634, 78.54731), new Vector3(-0.15387975, 0.008456982, -122.708305)),
			new SpawnPositionData(new Vector3(867.80695, -14.308445, 78.54753), new Vector3(-0.14237961, 0.0040639485, -122.490555)),
			new SpawnPositionData(new Vector3(865.93494, -17.32895, 78.547356), new Vector3(-0.16545577, 0.020171823, -121.877014)),
			new SpawnPositionData(new Vector3(864.7359, -21.115978, 78.54769), new Vector3(-0.16878219, -0.018810632, -122.50546)),
			new SpawnPositionData(new Vector3(862.7122, -23.380373, 78.547516), new Vector3(-0.29646027, -6.5793916E-05, -120.0832)),
			new SpawnPositionData(new Vector3(860.82935, -26.369913, 78.547356), new Vector3(-0.14705202, 0.0019355445, -121.080215)),
			new SpawnPositionData(new Vector3(859.4159, -29.410429, 78.54751), new Vector3(-0.14386806, 0.0010446121, -121.13639)),
			new SpawnPositionData(new Vector3(857.2419, -32.461395, 78.54736), new Vector3(-0.14926423, 0.004640365, -121.62103)),
			new SpawnPositionData(new Vector3(855.48016, -35.067455, 78.54797), new Vector3(-0.18928032, 0.008795303, -120.41321)),
			new SpawnPositionData(new Vector3(853.6279, -38.249214, 78.54687), new Vector3(-0.023175703, -0.0011234718, -121.16307)),
			new SpawnPositionData(new Vector3(852.14233, -41.722187, 78.54732), new Vector3(-0.28632057, -0.0008063758, -122.6956)),
			new SpawnPositionData(new Vector3(868.339, -55.637375, 78.548225), new Vector3(-0.18074435, -0.06682246, -120.50931)),
			new SpawnPositionData(new Vector3(869.53656, -52.744495, 78.547874), new Vector3(-0.20074233, 0.044744864, -122.42586)),
			new SpawnPositionData(new Vector3(871.49884, -49.58528, 78.54754), new Vector3(-0.22110483, 0.11302639, -121.402275)),
			new SpawnPositionData(new Vector3(872.7326, -46.282497, 78.54719), new Vector3(-0.1500082, 0.00025908026, -123.8734)),
			new SpawnPositionData(new Vector3(875.22864, -43.876015, 78.54781), new Vector3(-0.19852115, -0.0015192635, -119.96952)),
			new SpawnPositionData(new Vector3(876.8417, -40.621376, 78.54751), new Vector3(-0.21517983, 0.05160298, -121.18988)),
			new SpawnPositionData(new Vector3(879.01324, -37.88661, 78.547844), new Vector3(-0.2106239, 0.02721764, -120.57108)),
			new SpawnPositionData(new Vector3(880.6332, -35.237846, 78.54726), new Vector3(-0.14922626, 0.016077183, -123.72831)),
			new SpawnPositionData(new Vector3(882.21985, -31.933748, 78.547386), new Vector3(-0.27208403, 0.004923471, -122.709366)),
			new SpawnPositionData(new Vector3(883.65796, -28.859304, 78.547485), new Vector3(-0.21640588, 0.07896149, -124.128235)),
			new SpawnPositionData(new Vector3(885.8789, -25.905489, 78.54715), new Vector3(-0.14787205, -0.0004018805, -121.04833)),
			new SpawnPositionData(new Vector3(887.48145, -23.030916, 78.54765), new Vector3(-0.13628767, 0.0008426812, -122.43149)),
			new SpawnPositionData(new Vector3(889.39325, -20.22275, 78.5479), new Vector3(-0.22065371, 0.04563924, -122.58397)),
			new SpawnPositionData(new Vector3(900.90875, -27.216425, 78.547905), new Vector3(-0.22187637, 0.046255592, 58.991543)),
			new SpawnPositionData(new Vector3(898.9344, -29.797815, 78.54742), new Vector3(-0.28779325, 0.00444608, 59.61115)),
			new SpawnPositionData(new Vector3(897.581, -33.005466, 78.54823), new Vector3(-0.22414377, 0.09749749, 57.986248)),
			new SpawnPositionData(new Vector3(896.16583, -36.04873, 78.54742), new Vector3(-0.1638192, 0.049757045, 57.04713)),
			new SpawnPositionData(new Vector3(893.77014, -38.85515, 78.547935), new Vector3(-0.1811859, -0.009387046, 58.22413)),
			new SpawnPositionData(new Vector3(891.57764, -41.585083, 78.54757), new Vector3(-0.14733353, 0.021753965, 56.651524)),
			new SpawnPositionData(new Vector3(889.94147, -44.480686, 78.5472), new Vector3(-0.006678825, -0.012088787, 58.93119)),
			new SpawnPositionData(new Vector3(887.98804, -47.159935, 78.54747), new Vector3(-0.1388024, -8.5657484E-05, 56.710136)),
			new SpawnPositionData(new Vector3(886.54596, -50.519314, 78.54768), new Vector3(-0.23239157, 0.015471341, 58.31275)),
			new SpawnPositionData(new Vector3(884.4727, -53.532406, 78.5477), new Vector3(-0.27600354, -0.013033496, 58.948807)),
			new SpawnPositionData(new Vector3(882.9058, -56.29768, 78.54738), new Vector3(-0.14189051, 0.00079251535, 56.555695)),
			new SpawnPositionData(new Vector3(880.33185, -58.72007, 78.547516), new Vector3(-0.11359412, 0.00052858255, 54.287216)),
			new SpawnPositionData(new Vector3(878.866, -61.739586, 78.54753), new Vector3(-0.18505241, 0.036427274, 58.63619)),
			new SpawnPositionData(new Vector3(886.17554, -66.117905, 78.547646), new Vector3(-0.19996066, 0.008571999, -123.844696)),
			new SpawnPositionData(new Vector3(887.99976, -64.15538, 78.54882), new Vector3(-0.18041217, -0.0008122185, -122.82302)),
			new SpawnPositionData(new Vector3(889.71796, -60.942955, 78.54765), new Vector3(-0.21162607, 0.04193323, -120.15108)),
			new SpawnPositionData(new Vector3(891.7914, -58.22786, 78.54834), new Vector3(-0.19407499, -0.021960922, -122.81965)),
			new SpawnPositionData(new Vector3(893.34955, -54.728226, 78.54781), new Vector3(-0.21567938, 0.057808258, -123.6115)),
			new SpawnPositionData(new Vector3(895.37714, -52.31792, 78.54716), new Vector3(-0.14776547, -0.0011315434, -124.195564)),
			new SpawnPositionData(new Vector3(896.84265, -49.02461, 78.54583), new Vector3(-0.0340122, 0.00025995236, -123.49667)),
			new SpawnPositionData(new Vector3(898.88226, -46.20339, 78.54752), new Vector3(-0.2139486, -0.041202366, -119.85925)),
			new SpawnPositionData(new Vector3(900.8969, -43.523815, 78.54796), new Vector3(-0.21681456, -0.035449903, -119.56556)),
			new SpawnPositionData(new Vector3(902.89606, -40.830574, 78.54724), new Vector3(-0.22933722, 0.01171366, -120.91363)),
			new SpawnPositionData(new Vector3(903.88574, -37.217327, 78.54714), new Vector3(-0.11455572, -0.007431178, -121.14404)),
			new SpawnPositionData(new Vector3(906.53326, -34.764484, 78.54837), new Vector3(-0.195995, 0.09175695, -121.07455)),
			new SpawnPositionData(new Vector3(908.07135, -31.766193, 78.54752), new Vector3(-0.14777647, -0.007546291, -120.24595)),
			new SpawnPositionData(new Vector3(919.50085, -38.60225, 78.54778), new Vector3(-0.18049663, 0.0026243855, 56.49178)),
			new SpawnPositionData(new Vector3(918.0772, -41.568478, 78.5483), new Vector3(-0.05175016, 0.037269633, 58.712708)),
			new SpawnPositionData(new Vector3(915.6117, -44.37063, 78.5474), new Vector3(-0.28911838, 0.002781874, 56.938213)),
			new SpawnPositionData(new Vector3(913.6789, -47.49941, 78.54833), new Vector3(-0.20145053, 0.00854666, 58.781876)),
			new SpawnPositionData(new Vector3(912.0651, -50.47368, 78.54761), new Vector3(-0.1414943, 0.014150369, 59.466118)),
			new SpawnPositionData(new Vector3(910.25476, -53.34753, 78.547775), new Vector3(-0.22575335, -0.019600138, 58.007126)),
			new SpawnPositionData(new Vector3(908.20776, -56.067387, 78.54778), new Vector3(-0.13355666, -0.0050402256, 59.079857)),
			new SpawnPositionData(new Vector3(906.4952, -58.975647, 78.54816), new Vector3(-0.18744124, -0.035069264, 57.247894)),
			new SpawnPositionData(new Vector3(904.9067, -61.988747, 78.548134), new Vector3(-0.19395289, 0.026205836, 57.558376)),
			new SpawnPositionData(new Vector3(903.12177, -64.919914, 78.54811), new Vector3(-0.14736333, 0.004218168, 57.37248)),
			new SpawnPositionData(new Vector3(901.31274, -67.94173, 78.54731), new Vector3(-0.28569794, 0.00011133742, 59.41112)),
			new SpawnPositionData(new Vector3(899.62427, -70.8196, 78.54776), new Vector3(-0.1000286, 0.027637104, 58.56165)),
			new SpawnPositionData(new Vector3(897.53534, -73.76678, 78.548065), new Vector3(-0.18630734, 0.063683465, 60.227486))
		}),
		new ParkingZoneData(7, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-353.42853, -125.525925, 39.430626), 72.85198f, new SpawnPositionData[14]
		{
			new SpawnPositionData(new Vector3(-364.76083, -109.95172, 38.48033), new Vector3(-0.17824967, 0.0031740835, 163.1259)),
			new SpawnPositionData(new Vector3(-367.78375, -108.86574, 38.463337), new Vector3(-0.14201605, -0.058984797, 161.3222)),
			new SpawnPositionData(new Vector3(-373.16772, -107.0826, 38.466217), new Vector3(-0.19260661, 0.043351263, 161.1985)),
			new SpawnPositionData(new Vector3(-375.84766, -105.66577, 38.470795), new Vector3(-0.013806795, -0.29971343, 161.81139)),
			new SpawnPositionData(new Vector3(-392.478, -118.90954, 38.384148), new Vector3(-0.5222139, 0.08322168, -59.28626)),
			new SpawnPositionData(new Vector3(-390.6134, -121.91022, 38.4637), new Vector3(-0.22957239, -0.51408166, -63.87091)),
			new SpawnPositionData(new Vector3(-388.7779, -124.729774, 38.468475), new Vector3(-0.14495718, 0.056817405, -64.476364)),
			new SpawnPositionData(new Vector3(-387.401, -127.8847, 38.465736), new Vector3(-0.16526, 0.012352131, -64.61332)),
			new SpawnPositionData(new Vector3(-385.98, -131.02455, 38.46801), new Vector3(-0.14147626, -0.049502537, -59.17442)),
			new SpawnPositionData(new Vector3(-384.12756, -134.4148, 38.468742), new Vector3(-0.122636296, 0.011367837, -61.611156)),
			new SpawnPositionData(new Vector3(-381.9941, -137.19481, 38.468628), new Vector3(-0.24593306, 0.0055386885, -61.298443)),
			new SpawnPositionData(new Vector3(-380.3948, -140.33003, 38.4685), new Vector3(-0.22151442, 0.009785494, -61.043045)),
			new SpawnPositionData(new Vector3(-378.848, -143.51662, 38.468037), new Vector3(-0.14915934, 0.020949315, -61.308914)),
			new SpawnPositionData(new Vector3(-376.83267, -146.44005, 38.468296), new Vector3(-0.1709133, 0.0474111, -63.347733))
		}),
		new ParkingZoneData(8, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-2028.8751, -466.90887, 11.420526), -125.51171f, new SpawnPositionData[33]
		{
			new SpawnPositionData(new Vector3(-2064.4575, -453.25024, 11.435969), new Vector3(3.1355839, 0.2528396, 138.89764)),
			new SpawnPositionData(new Vector3(-2062.177, -455.65396, 11.458517), new Vector3(3.0090165, -0.21647866, 143.2283)),
			new SpawnPositionData(new Vector3(-2059.644, -457.7761, 11.454764), new Vector3(3.004364, 0.006687076, 139.5183)),
			new SpawnPositionData(new Vector3(-2057.0405, -459.58624, 11.436392), new Vector3(2.8863645, -0.22402862, 143.86853)),
			new SpawnPositionData(new Vector3(-2049.26, -465.23877, 11.397492), new Vector3(3.1016426, 0.07774786, 139.26291)),
			new SpawnPositionData(new Vector3(-2046.701, -467.56067, 11.401481), new Vector3(3.1659193, -0.08179888, 139.56995)),
			new SpawnPositionData(new Vector3(-2044.7482, -469.54547, 11.411779), new Vector3(3.378974, -0.19063184, 141.59966)),
			new SpawnPositionData(new Vector3(-2042.5204, -471.66498, 11.412867), new Vector3(3.487443, -0.31648853, 140.98492)),
			new SpawnPositionData(new Vector3(-2039.835, -473.58743, 11.389446), new Vector3(3.4151995, 0.09361661, 140.45491)),
			new SpawnPositionData(new Vector3(-2033.0985, -479.34937, 11.450957), new Vector3(2.4590383, 0.3170323, 139.44975)),
			new SpawnPositionData(new Vector3(-2030.8921, -481.59207, 11.474582), new Vector3(2.4884229, -0.0059823953, 140.8295)),
			new SpawnPositionData(new Vector3(-2028.7166, -483.29172, 11.470789), new Vector3(2.521909, 0.012559757, 141.94638)),
			new SpawnPositionData(new Vector3(-2026.3407, -485.41168, 11.479446), new Vector3(2.4971697, -0.040490538, 142.56477)),
			new SpawnPositionData(new Vector3(-2023.7975, -487.19757, 11.47074), new Vector3(2.6465597, -0.010674093, 141.62668)),
			new SpawnPositionData(new Vector3(-2017.4619, -492.63843, 11.474044), new Vector3(2.5823004, -0.30164593, 143.95059)),
			new SpawnPositionData(new Vector3(-2015.1091, -494.43817, 11.4635515), new Vector3(2.5734434, -0.27196506, 144.0174)),
			new SpawnPositionData(new Vector3(-2012.7992, -496.62137, 11.458583), new Vector3(2.6534927, -0.8251087, 140.96484)),
			new SpawnPositionData(new Vector3(-2005.2948, -487.34015, 11.201016), new Vector3(-1.214852, 0.03270278, 141.03107)),
			new SpawnPositionData(new Vector3(-2007.8635, -485.97263, 11.1885605), new Vector3(-1.307596, 0.03654338, 141.297)),
			new SpawnPositionData(new Vector3(-2009.6268, -483.49127, 11.201531), new Vector3(-1.2869203, 0.036242317, 141.97444)),
			new SpawnPositionData(new Vector3(-2012.2821, -481.2336, 11.200798), new Vector3(-1.3087971, 0.0015515201, 139.1976)),
			new SpawnPositionData(new Vector3(-2014.4249, -479.47238, 11.200613), new Vector3(-1.2794429, -0.020278828, 139.50586)),
			new SpawnPositionData(new Vector3(-2016.2244, -477.52682, 11.205805), new Vector3(-1.2281439, -0.002603903, 141.17598)),
			new SpawnPositionData(new Vector3(-2019.1012, -475.677, 11.198614), new Vector3(-1.2900697, -0.017358601, 139.40825)),
			new SpawnPositionData(new Vector3(-2021.6962, -473.73346, 11.193194), new Vector3(-1.2715234, 0.009394072, 138.9177)),
			new SpawnPositionData(new Vector3(-2024.1042, -472.00833, 11.189383), new Vector3(-1.3010602, 0.022085633, 141.42252)),
			new SpawnPositionData(new Vector3(-2037.5868, -461.47977, 11.177861), new Vector3(0.7372771, 0.0129884025, -40.87121)),
			new SpawnPositionData(new Vector3(-2039.7765, -459.14258, 11.184535), new Vector3(0.79658854, 0.05978876, -40.511368)),
			new SpawnPositionData(new Vector3(-2042.4706, -457.06686, 11.183726), new Vector3(0.8154195, -0.009695213, -38.644817)),
			new SpawnPositionData(new Vector3(-2044.1711, -455.2655, 11.188253), new Vector3(0.7658274, 0.0059970124, -41.254585)),
			new SpawnPositionData(new Vector3(-2047.0549, -453.48825, 11.178209), new Vector3(0.7404401, -0.01692515, -39.23868)),
			new SpawnPositionData(new Vector3(-2049.6006, -451.77252, 11.172143), new Vector3(0.7325954, -0.008974468, -39.926647)),
			new SpawnPositionData(new Vector3(-2051.8044, -449.4592, 11.17785), new Vector3(0.7429425, -0.014697576, -39.588116))
		}),
		new ParkingZoneData(9, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-2242.026, 3324.951, 32.998943), -33.96452f, new SpawnPositionData[11]
		{
			new SpawnPositionData(new Vector3(-2228.7046, 3326.8179, 32.82768), new Vector3(-0.36821347, -0.29014722, 90.719376)),
			new SpawnPositionData(new Vector3(-2228.9255, 3330.2285, 32.847416), new Vector3(-0.32519457, -0.3253804, 89.66851)),
			new SpawnPositionData(new Vector3(-2228.6375, 3333.3772, 32.865326), new Vector3(-0.36238053, -0.18014808, 91.64931)),
			new SpawnPositionData(new Vector3(-2229.1484, 3336.7449, 32.883263), new Vector3(-0.3451946, -0.36922646, 90.32485)),
			new SpawnPositionData(new Vector3(-2228.9502, 3340.3682, 32.904552), new Vector3(-0.30048984, -0.34311852, 90.932915)),
			new SpawnPositionData(new Vector3(-2228.4575, 3343.8047, 32.926155), new Vector3(-0.2881849, -0.34694412, 89.76868)),
			new SpawnPositionData(new Vector3(-2228.5203, 3347.1223, 32.94587), new Vector3(-0.28933874, -0.40217367, 92.34242)),
			new SpawnPositionData(new Vector3(-2241.1091, 3339.4458, 32.849194), new Vector3(0.38723713, 0.27492565, -125.031044)),
			new SpawnPositionData(new Vector3(-2242.9043, 3336.683, 32.834953), new Vector3(0.099596605, 0.2736039, -122.90261)),
			new SpawnPositionData(new Vector3(-2244.9353, 3333.7974, 32.81782), new Vector3(-0.078508236, 0.2748997, -121.71782)),
			new SpawnPositionData(new Vector3(-2246.771, 3330.7297, 32.797432), new Vector3(-0.1673103, 0.37233174, -118.192154))
		}),
		new ParkingZoneData(10, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-223.67322, 6211.079, 31.490177), -137.62976f, new SpawnPositionData[10]
		{
			new SpawnPositionData(new Vector3(-208.22774, 6220.0986, 31.274904), new Vector3(-0.16175736, 0.0060000354, -136.1271)),
			new SpawnPositionData(new Vector3(-205.83171, 6222.596, 31.2744), new Vector3(-0.13970329, -0.022106303, -136.05684)),
			new SpawnPositionData(new Vector3(-203.52875, 6225.3223, 31.273907), new Vector3(-0.27278957, -0.026338717, -137.38437)),
			new SpawnPositionData(new Vector3(-201.08179, 6227.3955, 31.277285), new Vector3(-0.2192746, 0.23945206, -137.16771)),
			new SpawnPositionData(new Vector3(-198.91803, 6229.923, 31.284777), new Vector3(-0.2633932, -0.010955434, -137.83495)),
			new SpawnPositionData(new Vector3(-238.44348, 6195.9404, 31.566), new Vector3(-0.07619728, 0.0025208597, 136.7059)),
			new SpawnPositionData(new Vector3(-240.50203, 6198.8916, 31.565794), new Vector3(-0.024765525, -0.008644411, 134.14433)),
			new SpawnPositionData(new Vector3(-242.62056, 6201.4614, 31.567286), new Vector3(-0.0978211, 0.0034287414, 135.35208)),
			new SpawnPositionData(new Vector3(-244.93845, 6203.9624, 31.567608), new Vector3(-0.07622251, 0.006232166, 134.40463)),
			new SpawnPositionData(new Vector3(-247.70116, 6206.3037, 31.566263), new Vector3(-0.09820572, 0.0690527, 134.29314))
		}),
		new ParkingZoneData(11, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(1740.3281, 3709.963, 34.17433), 20.5123f, new SpawnPositionData[6]
		{
			new SpawnPositionData(new Vector3(1738.6602, 3720.7979, 33.80126), new Vector3(-1.0092245, 0.47464904, 21.207478)),
			new SpawnPositionData(new Vector3(1735.9897, 3719.1091, 33.832882), new Vector3(-1.0301617, 0.42458728, 20.645798)),
			new SpawnPositionData(new Vector3(1726.6348, 3716.2737, 33.93672), new Vector3(-0.78872305, 0.35624188, 24.918589)),
			new SpawnPositionData(new Vector3(1723.4501, 3714.757, 33.970585), new Vector3(-1.0863637, 0.6647276, 21.164255)),
			new SpawnPositionData(new Vector3(1750.2083, 3712.5745, 34.211517), new Vector3(-1.1041327, -0.67982787, 23.754236)),
			new SpawnPositionData(new Vector3(1744.8937, 3721.557, 34.068287), new Vector3(-0.8961178, 0.53988403, 46.42918))
		}),
		new ParkingZoneData(12, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(-2300.5576, 415.1641, 174.46658), 179.58257f, new SpawnPositionData[20]
		{
			new SpawnPositionData(new Vector3(-2296.188, 415.7657, 174.25206), new Vector3(-0.1752794, 0.027336849, 163.14438)),
			new SpawnPositionData(new Vector3(-2292.852, 414.74738, 174.25046), new Vector3(-0.1950184, 0.04137417, 154.01892)),
			new SpawnPositionData(new Vector3(-2289.2456, 412.7851, 174.25032), new Vector3(-0.2224092, 0.028520096, 143.48793)),
			new SpawnPositionData(new Vector3(-2286.0803, 410.52914, 174.25009), new Vector3(-0.18783373, -0.008020415, 134.66327)),
			new SpawnPositionData(new Vector3(-2283.7, 407.6443, 174.2501), new Vector3(-0.13824022, -0.00188706, 125.572845)),
			new SpawnPositionData(new Vector3(-2281.7935, 404.1626, 174.2507), new Vector3(-0.19194521, 0.03159922, 118.24801)),
			new SpawnPositionData(new Vector3(-2299.3257, 430.07587, 174.54677), new Vector3(-0.121429645, 0.0019375593, 52.093254)),
			new SpawnPositionData(new Vector3(-2298.1636, 433.18927, 174.54323), new Vector3(-0.039368216, -0.0057776216, 38.04522)),
			new SpawnPositionData(new Vector3(-2297.5518, 437.16736, 174.54562), new Vector3(-0.20990925, -0.50287306, 32.623463)),
			new SpawnPositionData(new Vector3(-2297.3901, 441.05713, 174.54425), new Vector3(-0.052941095, 7.708974E-06, 30.839405)),
			new SpawnPositionData(new Vector3(-2297.3928, 444.6348, 174.54567), new Vector3(-0.09857964, 0.0027960422, 32.760357)),
			new SpawnPositionData(new Vector3(-2297.029, 447.51654, 174.5459), new Vector3(-0.10261485, 0.0067969984, 35.09909)),
			new SpawnPositionData(new Vector3(-2296.4885, 450.9702, 174.54317), new Vector3(-0.033127964, 0.008444457, 34.302654)),
			new SpawnPositionData(new Vector3(-2315.618, 431.56323, 174.54478), new Vector3(-0.13526833, -0.0027372858, -48.71592)),
			new SpawnPositionData(new Vector3(-2316.2002, 434.60083, 174.54309), new Vector3(-0.049978685, 0.00047266702, -45.11279)),
			new SpawnPositionData(new Vector3(-2315.9192, 438.3268, 174.54713), new Vector3(-0.09007081, 0.0370376, -37.837086)),
			new SpawnPositionData(new Vector3(-2315.2117, 442.49728, 174.54294), new Vector3(-0.07196625, -0.0073838667, -43.457745)),
			new SpawnPositionData(new Vector3(-2314.32, 446.83383, 174.5434), new Vector3(-0.02024163, -0.0046478813, -44.417168)),
			new SpawnPositionData(new Vector3(-2314.2505, 450.10168, 174.54308), new Vector3(-0.053552013, 0.0011068803, -42.64898)),
			new SpawnPositionData(new Vector3(-2313.6287, 454.27155, 174.54402), new Vector3(-0.13757935, 0.008607242, -40.95985))
		}),
		new ParkingZoneData(13, "a_m_y_beachvesp_02", LangFunc.GetText("Парковщик"), new Vector3(2577.3047, -296.89227, 93.08152), -178.17226f, new SpawnPositionData[28]
		{
			new SpawnPositionData(new Vector3(2551.3777, -286.9662, 92.776596), new Vector3(-0.23222905, 0.0009598282, -15.896749)),
			new SpawnPositionData(new Vector3(2548.341, -286.28778, 92.77485), new Vector3(-0.14537612, -0.0023792603, -18.243015)),
			new SpawnPositionData(new Vector3(2544.7178, -286.86295, 92.774956), new Vector3(-0.227567, 0.012785695, -13.439134)),
			new SpawnPositionData(new Vector3(2541.921, -286.07263, 92.77472), new Vector3(-0.28418514, 0.0031452281, -15.824445)),
			new SpawnPositionData(new Vector3(2538.409, -287.00244, 92.77466), new Vector3(-0.26251245, 0.016817404, -14.327921)),
			new SpawnPositionData(new Vector3(2535.6936, -286.24158, 92.77477), new Vector3(-0.16629206, 0.016159004, -19.570047)),
			new SpawnPositionData(new Vector3(2532.2124, -287.5009, 92.77465), new Vector3(-0.14742965, -0.010777487, -17.700544)),
			new SpawnPositionData(new Vector3(2529.0918, -287.39172, 92.774994), new Vector3(-0.1729138, -0.01611955, -18.464918)),
			new SpawnPositionData(new Vector3(2526.939, -293.576, 92.77479), new Vector3(-0.28898227, 0.004446213, 159.13425)),
			new SpawnPositionData(new Vector3(2530.264, -293.1561, 92.77579), new Vector3(-0.23674369, 0.050295778, 162.98517)),
			new SpawnPositionData(new Vector3(2533.5432, -292.61734, 92.775246), new Vector3(-0.20378523, 0.020909473, 161.56688)),
			new SpawnPositionData(new Vector3(2536.529, -293.21024, 92.775185), new Vector3(-0.19798632, 0.036822498, 161.49728)),
			new SpawnPositionData(new Vector3(2539.6174, -293.68762, 92.77572), new Vector3(-0.13143037, 0.057977483, 158.80821)),
			new SpawnPositionData(new Vector3(2543.2388, -293.50046, 92.774956), new Vector3(-0.18246397, 0.010803303, 165.02313)),
			new SpawnPositionData(new Vector3(2546.287, -293.0301, 92.77456), new Vector3(-0.1554005, -0.004060283, 161.85161)),
			new SpawnPositionData(new Vector3(2549.7456, -293.5296, 92.7756), new Vector3(-0.1662446, 0.06327236, 165.6168)),
			new SpawnPositionData(new Vector3(2544.6418, -273.8043, 92.77556), new Vector3(-0.18270294, 0.021061081, -158.86841)),
			new SpawnPositionData(new Vector3(2541.7, -273.9199, 92.77512), new Vector3(-0.11824508, 0.0034238826, -164.77872)),
			new SpawnPositionData(new Vector3(2538.067, -273.90247, 92.77594), new Vector3(-0.15192978, -0.0033339625, -164.05692)),
			new SpawnPositionData(new Vector3(2535.1177, -273.77097, 92.77468), new Vector3(-0.14959301, 0.00031836753, -157.10933)),
			new SpawnPositionData(new Vector3(2532.0889, -273.8467, 92.77516), new Vector3(-0.19188182, 0.03432626, -160.52654)),
			new SpawnPositionData(new Vector3(2528.9832, -273.3884, 92.775505), new Vector3(-0.19053845, 0.050470866, -159.9282)),
			new SpawnPositionData(new Vector3(2526.8066, -267.48346, 92.775), new Vector3(-0.19341141, -0.0043889047, 19.297123)),
			new SpawnPositionData(new Vector3(2529.7964, -267.7139, 92.7748), new Vector3(-0.30420268, 0.024160476, 20.291712)),
			new SpawnPositionData(new Vector3(2532.7249, -267.51328, 92.77496), new Vector3(-0.24531205, 0.02550406, 20.979773)),
			new SpawnPositionData(new Vector3(2536.6511, -267.6542, 92.7748), new Vector3(-0.2906629, -0.0012540667, 14.020235)),
			new SpawnPositionData(new Vector3(2539.8022, -268.20126, 92.7754), new Vector3(-0.17195356, 0.01587028, 20.841902)),
			new SpawnPositionData(new Vector3(2542.7742, -268.15286, 92.77476), new Vector3(-0.24737424, 0.08571981, 19.939981))
		})
	};

	public const float ParkingSpawnZOffset = 0.3f;

	public const float ParkingSlotCollectRadius = 2.5f;

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void Event_OnPlayerEnterVehicle(ExtPlayer player, Vehicle vehicle, sbyte seatid)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (seatid == 0 && vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Rent && (sessionData.RentData == null || !(sessionData.RentData.Vehicle == extVehicle)) && vehicleLocalData.WorkDriver != characterData.UUID)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyRented), 3000);
					VehicleManager.WarpPlayerOutOfVehicle(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerEnterVehicle Exception: " + ex.ToString());
		}
	}

	public static ExtPlayer? Event_vehicleDeath(ExtVehicle vehicle, string prefix = "уничтожен")
	{
		try
		{
			if (vehicle == null)
			{
				return null;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return null;
			}
			if (vehicleLocalData.Access == VehicleAccess.Work && vehicleLocalData.WorkId == JobsId.Trucker)
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleLocalData.WorkDriver);
				if (playerByUUID != null)
				{
					Truckers.ClearRoute(playerByUUID);
					SessionData sessionData = playerByUUID.GetSessionData();
					if (sessionData?.RentData != null)
					{
						sessionData.RentData = null;
					}
					if (prefix != string.Empty)
					{
						Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Рабочая фура уничтожена. Груз возвращён на склад.", 4000);
					}
				}
				return playerByUUID;
			}
			if (vehicleLocalData.Access == VehicleAccess.Rent)
			{
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(vehicleLocalData.WorkDriver);
				if (playerByUUID2 == null)
				{
					return null;
				}
				SessionData sessionData2 = playerByUUID2.GetSessionData();
				if (sessionData2 == null)
				{
					return null;
				}
				if (playerByUUID2.GetCharacterData() == null)
				{
					return null;
				}
				if (sessionData2.RentData != null)
				{
					sessionData2.RentData = null;
					if (prefix != string.Empty)
					{
						Notify.Send(playerByUUID2, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RentCarWas, prefix), 3000);
					}
					return playerByUUID2;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_vehicleDeath Exception: " + ex.ToString());
		}
		return null;
	}

	[ServerEvent(Event.ResourceStart)]
	public void Init()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Rentcar.Init", () =>
		{
			Init();
		}))
		{
			return;
		}
		try
		{
			int num = 0;
			RentZoneData[] rentPedsData = RentPedsData;
			foreach (RentZoneData rentZoneData in rentPedsData)
			{
				if (!RentBlipsData.ContainsKey(rentZoneData.Index))
				{
					continue;
				}
				RentBlipData rentBlipData = RentBlipsData[rentZoneData.Index];
				if (rentZoneData.Index == RentCarId.SnowCity)
				{
					NAPI.Blip.CreateBlip(rentBlipData.BlipId, rentZoneData.Position, 0.95f, (byte)rentBlipData.Color, rentBlipData.BlipName, byte.MaxValue, 0f, shortRange: true, 0, 66u);
					ExtPed extPed = NeptuneEvo.PedSystem.Repository.CreateQuest(rentZoneData.Skin, rentZoneData.Position, rentZoneData.Heading, 66u, "npc_arenda", ColShapeEnums.RentCar, "~y~NPC~w~ " + rentZoneData.Title, isBlipVisible: false);
					if (!PedsToRentCarId.ContainsKey(extPed.Value))
					{
						PedsToRentCarId.Add(extPed.Value, num);
					}
				}
				else
				{
					Main.CreateBlip(new Main.BlipData(rentBlipData.BlipId, rentBlipData.BlipName, rentZoneData.Position, rentBlipData.Color, shortRange1: true, 0.95f));
					ExtPed extPed2 = NeptuneEvo.PedSystem.Repository.CreateQuest(rentZoneData.Skin, rentZoneData.Position, rentZoneData.Heading, 0u, null, ColShapeEnums.RentCar, "~y~NPC~w~ " + rentZoneData.Title);
					if (!PedsToRentCarId.ContainsKey(extPed2.Value))
					{
						PedsToRentCarId.Add(extPed2.Value, num);
					}
				}
				num++;
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartWork Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.RentCar, false, false)]
	public static void OnRentMenu(ExtPlayer player, int Index)
	{
		try
		{
			if (!player.IsCharacterData() || !PedsToRentCarId.ContainsKey(Index))
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("RentCar"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			switch (RentPedsData[PedsToRentCarId[Index]].Index)
			{
			case RentCarId.JobTrucker:
				Truckers.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobSupplier:
				NeptuneEvo.Jobs.Supplier.Repository.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobTaxi:
				Taxi.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobBus:
				Bus.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobLawnmower:
				Lawnmower.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobCollector:
				Collector.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobMechanic:
				AutoMechanic.OpenNpcMenu(player, Index);
				break;
			case RentCarId.JobPostman:
				Gopostal.OpenNpcMenu(player, Index);
				break;
			default:
				OpenRentMenuByPed(player, Index);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnRentMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenRentMenuByPed(ExtPlayer player, int pedIndex)
	{
		if (!player.IsCharacterData() || !PedsToRentCarId.ContainsKey(pedIndex))
		{
			return;
		}
		RentCarId index = RentPedsData[PedsToRentCarId[pedIndex]].Index;
		List<RentCarRow> list = new List<RentCarRow>();
		RentCarData[] rentCarsData = RentCarsData;
		foreach (RentCarData rentCarData in rentCarsData)
		{
			if (rentCarData.CarsId.Contains(index))
			{
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(rentCarData.Model);
				list.Add(new RentCarRow
				{
					Id = rentCarData.Id,
					Model = rentCarData.Model,
					Category = ((vehInfoData == null) ? "" : ((object)(int)vehInfoData.salon)),
					Price = rentCarData.Price,
					IsJob = (rentCarData.Job != JobsId.None)
				});
			}
		}
		ClientEvents.client_rentcar_open(player, EventJson.Of(list));
	}

	[CustomEvent("server.rentcar.buy")]
	public static async Task RentCarToInterface(ExtPlayer player, int carId, int colorId, int hour, int paymentType)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RentCarToInterface(live, carId, colorId, hour, paymentType);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1341) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_rentcar_buyArgs.TryParse(new object[4] { carId, colorId, hour, paymentType }, out var dto, out var _))
			{
				return;
			}
			carId = Convert.ToInt32(dto.A0);
			colorId = Convert.ToInt32(dto.A1);
			hour = Convert.ToInt32(dto.A2);
			paymentType = Convert.ToInt32(dto.A3);
			try
			{
				if (player == null || !EconomyActionCooldown.TryAcquire(player.Value, 1000))
				{
					return;
				}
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
				if (await Trigger.RunOnMainThreadAsync(() => player.IsInVehicle, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1380))
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText(LangType.Ru, DataName.CantRentAuto), ServerTime.NowMsk);
					return;
				}
				if (sessionData.RentData != null)
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText(LangType.Ru, DataName.AlreadyRent), ServerTime.NowMsk);
					return;
				}
				RentCarData rentCarsData = Array.Find(RentCarsData, (RentCarData r) => r.Id == carId);
				if (rentCarsData == null || colorId < 0 || colorId >= RentColorData.Length || hour < 1 || hour > 8 || (paymentType != 0 && paymentType != 1))
				{
					return;
				}
				int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.RentCar);
				if (dataToEnum == -99 || !PedsToRentCarId.ContainsKey(dataToEnum))
				{
					return;
				}
				RentCarId index = RentPedsData[PedsToRentCarId[dataToEnum]].Index;
				if (!rentCarsData.CarsId.Contains(index))
				{
					return;
				}
				int rentCarSpawn = GetRentCarSpawn(RentPedsData[PedsToRentCarId[dataToEnum]].ZoneId);
				if (rentCarSpawn == -1)
				{
					return;
				}
				RentCarSpawn rentCarsSpawn = RentCarsSpawn[rentCarSpawn];
				switch (rentCarsData.Job)
				{
				case JobsId.Taxi:
				{
					if (!characterData.Licenses[1])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicB), 10000);
						return;
					}
					if (characterData.WorkID != 3)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(3) ? (((int, float))Main.GetPlayerJobLevelBonus(3, characterData.JobSkills[3])) : (0, 1f));
					if ((tuple.Item1 <= 1 && rentCarsData.Model != "taxi") || (tuple.Item1 >= 2 && tuple.Item1 <= 4 && rentCarsData.Model != "cognoscenti" && rentCarsData.Model != "bmwm5"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleNotAvaible, rentCarsData.Model, tuple.Item1), 8000);
						return;
					}
					break;
				}
				case JobsId.Trucker:
					if (!characterData.Licenses[2])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicC), 10000);
						return;
					}
					if (characterData.WorkID != 6)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					break;
				case JobsId.Supplier:
					if (characterData.WorkID != 9)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					break;
				case JobsId.Bus:
				{
					if (!characterData.Licenses[2])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicC), 10000);
						return;
					}
					if (characterData.WorkID != 4)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(4) ? (((int, float))Main.GetPlayerJobLevelBonus(4, characterData.JobSkills[4])) : (0, 1f));
					if ((tuple.Item1 <= 2 && rentCarsData.Model != "airbus") || (tuple.Item1 >= 3 && tuple.Item1 <= 4 && rentCarsData.Model != "airbus" && rentCarsData.Model != "bus"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleNotAvaible, rentCarsData.Model, tuple.Item1), 8000);
						return;
					}
					break;
				}
				case JobsId.CashCollector:
				{
					if (!characterData.Licenses[2])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicC), 10000);
						return;
					}
					if (characterData.WorkID != 7)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(7) ? (((int, float))Main.GetPlayerJobLevelBonus(7, characterData.JobSkills[7])) : (0, 1f));
					if ((tuple.Item1 <= 2 && rentCarsData.Model != "stockade") || (tuple.Item1 >= 3 && tuple.Item1 <= 4 && rentCarsData.Model != "stockade" && rentCarsData.Model != "terbyte"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleNotAvaible, rentCarsData.Model, tuple.Item1), 8000);
						return;
					}
					break;
				}
				case JobsId.Lawnmower:
					if (characterData.WorkID != 5)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					break;
				case JobsId.Postman:
				case JobsId.CarMechanic:
					if (!characterData.Licenses[1])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicB), 10000);
						return;
					}
					if (rentCarsData.Job != (JobsId)characterData.WorkID)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
						return;
					}
					break;
				}
				if (rentCarsData.Job != JobsId.None && WorkManager.BlockCivilianWorkIfOnDuty(player))
				{
					return;
				}
				int price = ((rentCarsData.Price > 0) ? GetRentCarCash((int)NeptuneEvo.Premium.Repository.GetTier(player), characterData.LVL, rentCarsData.Price * hour) : 0);
				if (paymentType == 1)
				{
					if (characterData.Bank == 0 || !Bank.AccountExists(characterData.Bank))
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, "У вас нет банковского счета для оплаты картой", ServerTime.NowMsk);
						return;
					}
					if (Bank.GetBalance(characterData.Bank) < price)
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, "Недостаточно средств на банковском счёте", ServerTime.NowMsk);
						return;
					}
				}
				else if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
				{
					return;
				}
				string rentOp = null;
				uint vehicleDimension = 0u;
				if (RentPedsData[PedsToRentCarId[dataToEnum]].Index == RentCarId.SnowCity)
				{
					vehicleDimension = 66u;
				}
				var (vehicleCreate, number) = await Trigger.RunOnMainThreadAsync(() =>
				{
					string text = $"RCAR{player.Value}";
					ExtVehicle extVehicle = null;
					switch (rentCarsData.Job)
					{
					case JobsId.None:
						text = VehicleManager.GenerateNumber(VehicleAccess.Rent, "RCAR");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, vehicleDimension, 9999, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Rent);
						break;
					case JobsId.Lawnmower:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "LAWN-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Lawnmower);
						break;
					case JobsId.Taxi:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "TAXI-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Taxi);
						break;
					case JobsId.Bus:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "BUS-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Bus);
						break;
					case JobsId.Trucker:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "TRUCK-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Trucker);
						break;
					case JobsId.Supplier:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "SUP-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Supplier);
						break;
					case JobsId.CashCollector:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "CLR-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.CashCollector);
						break;
					case JobsId.CarMechanic:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "MECH-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 1, 1, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.CarMechanic);
						break;
					case JobsId.Postman:
						text = VehicleManager.GenerateNumber(VehicleAccess.Work, "POST-");
						extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(rentCarsData.Model), rentCarsSpawn.Position, rentCarsSpawn.Rotation.Z, 111, 111, text, byte.MaxValue, locked: false, engine: false, 0u, 9999, characterData.UUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Work, -1, -1, JobsId.Postman);
						break;
					}
					if (extVehicle != null)
					{
						extVehicle.CustomPrimaryColor = RentColorData[colorId];
						extVehicle.CustomSecondaryColor = RentColorData[colorId];
					}
					return (veh: extVehicle, num: text);
				}, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1555);
				if (vehicleCreate == null)
				{
					return;
				}
				if (price > 0 && paymentType == 1)
				{
					int bankId = characterData.Bank;
					ExtVehicle createdVehicle = vehicleCreate;
					string rentNumber = number;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						bool ok = await BankTransferStore.TryDebitAsync(bankId, price, player).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ok)
							{
								VehicleStreaming.DeleteVehicle(createdVehicle);
								NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, "Ошибка при списании средств", ServerTime.NowMsk);
							}
							else
							{
								CompleteRentCarBind(player, sessionData, characterData, rentCarsData, createdVehicle, rentNumber, hour, price, paymentType, null, colorId, vehicleDimension);
							}
						}, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1620).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1616) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				if (price > 0)
				{
					rentOp = EconomyOperationKeys.ForAttempt("rentcar", "rent_cash", characterData.UUID, $"{rentCarsData.Model}:{price}:{hour}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, rentOp, "rentcar", "rent_cash", price, "rentCarCash")))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							VehicleStreaming.DeleteVehicle(vehicleCreate);
						}, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1647);
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, "Ошибка при списании средств", ServerTime.NowMsk);
						return;
					}
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					CompleteRentCarBind(player, sessionData, characterData, rentCarsData, vehicleCreate, number, hour, price, paymentType, rentOp, colorId, vehicleDimension);
				}, "RentCarToInterface", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1653);
			}
			catch (Exception ex)
			{
				Log.Write("RentCar Exception: " + ex.ToString());
			}
		}
	}

	private static void CompleteRentCarBind(ExtPlayer player, SessionData sessionData, CharacterData characterData, RentCarData rentCarsData, ExtVehicle vehicleCreate, string number, int hour, int price, int paymentType, string? rentOp, int colorId, uint vehicleDimension)
	{
		if (price > 0)
		{
			GameLog.Money((paymentType == 1) ? $"bank({characterData.Bank})" : $"player({characterData.UUID})", "server", price, (paymentType == 1) ? "rentCarCard" : "rentCarCash");
		}
		sessionData.RentData = new RentData(rentCarsData.Price, DateTime.Now.AddMinutes(60 * hour), vehicleCreate, rentCarsData.Model, number, rentCarsData.Job != JobsId.None);
		VehicleLocalData vehicleLocalData = vehicleCreate.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			sessionData.RentData = null;
			VehicleStreaming.DeleteVehicle(vehicleCreate);
			if (price <= 0)
			{
				return;
			}
			if (paymentType == 1)
			{
				int bankId = characterData.Bank;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await BankTransferStore.TryCreditAsync(bankId, price, player).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CompleteRentCarBind", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1696) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Rentcar SetDefaultTask admit rejected");
				}
			}
			else if (!string.IsNullOrEmpty(rentOp))
			{
				EconomyMoneyDebit.EnqueueRefund(rentOp, "rentcar", characterData.UUID, price, "rentCarRefund");
			}
			return;
		}
		vehicleLocalData.WorkDriver = characterData.UUID;
		vehicleLocalData.RentCarPrice = sessionData.RentData.Price;
		vehicleLocalData.RentCarTime = sessionData.RentData.Date;
		vehicleLocalData.RentCarModel = sessionData.RentData.Model ?? "";
		switch (rentCarsData.Job)
		{
		case JobsId.Lawnmower:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			Lawnmower.StartWork(player);
			break;
		case JobsId.Postman:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			ApplyPostmanRentMods(vehicleCreate, rentCarsData.Model);
			break;
		case JobsId.Taxi:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			NeptuneEvo.Players.Phone.Taxi.Orders.Repository.StartWork(player);
			break;
		case JobsId.Bus:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			Bus.StartWork(player);
			break;
		case JobsId.CarMechanic:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			NeptuneEvo.Players.Phone.Mechanic.Orders.Repository.StartWork(player);
			break;
		case JobsId.Trucker:
			if (rentCarsData.Model == "pounder")
			{
				vehicleCreate.SetMod(11, 3);
				vehicleCreate.SetMod(18, 0);
				vehicleCreate.SetMod(13, 2);
			}
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			Truckers.StartWork(player);
			break;
		case JobsId.Supplier:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			NeptuneEvo.Jobs.Supplier.Repository.StartWork(player);
			break;
		case JobsId.CashCollector:
			NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, vehicleCreate);
			Collector.StartWork(player);
			break;
		}
		vehicleCreate.CustomPrimaryColor = RentColorData[colorId];
		vehicleCreate.CustomSecondaryColor = RentColorData[colorId];
		TeleportDetectMonitor.ArmServerTeleport(player);
		if (vehicleDimension != 0)
		{
			TeleportDetectMonitor.ChangeDimensionArmed(player, vehicleDimension);
		}
		ClientEvents.client_rentcar_point(player, vehicleCreate.Value);
		NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText(LangType.Ru, DataName.SuccRentVehJob, rentCarsData.Model), ServerTime.NowMsk);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 26);
	}

	public static void OnPlayerSpawn(ExtPlayer player)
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
		ExtVehicle extVehicle = (from v in Entities.Vehicles.All.OfType<ExtVehicle>()
			select new
			{
				Vehicle = v,
				Data = v.VehicleLocalData
			} into x
			where x.Data != null && (x.Data.Access == VehicleAccess.Rent || x.Data.Access == VehicleAccess.Work) && x.Data.IsOwnerExit && x.Data.WorkDriver == characterData.UUID
			select x.Vehicle).FirstOrDefault();
		if (extVehicle == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			vehicleLocalData.IsOwnerExit = false;
			sessionData.RentData = new RentData(vehicleLocalData.RentCarPrice, vehicleLocalData.RentCarTime, extVehicle, vehicleLocalData.RentCarModel ?? string.Empty, vehicleLocalData.NumberPlate, vehicleLocalData.WorkId != JobsId.None);
			player.GetAccountData();
			switch (vehicleLocalData.WorkId)
			{
			case JobsId.Lawnmower:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				Lawnmower.StartWork(player);
				break;
			case JobsId.Postman:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				break;
			case JobsId.Taxi:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				NeptuneEvo.Players.Phone.Taxi.Orders.Repository.StartWork(player);
				break;
			case JobsId.Bus:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				Bus.StartWork(player);
				break;
			case JobsId.CarMechanic:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				NeptuneEvo.Players.Phone.Mechanic.Orders.Repository.StartWork(player);
				break;
			case JobsId.Trucker:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				Truckers.StartWork(player);
				break;
			case JobsId.Supplier:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				NeptuneEvo.Jobs.Supplier.Repository.StartWork(player);
				break;
			case JobsId.CashCollector:
				NeptuneEvo.Jobs.Repository.OnPlayerExitVehicle(player, extVehicle);
				Collector.StartWork(player);
				break;
			}
		}
	}

	private static void ApplyPostmanRentMods(ExtVehicle vehicle, string model)
	{
		if (!(vehicle == null) && !(model != "nspeedo"))
		{
			vehicle.SetMod(48, 1);
		}
	}

	public static int GetRentCarCash(int premiumTier, int level, int Price)
	{
		switch (premiumTier)
		{
		case 1:
			Price = Convert.ToInt32((double)Price * 0.9);
			break;
		case 2:
			Price = Convert.ToInt32((double)Price * 0.85);
			break;
		case 3:
			Price = Convert.ToInt32((double)Price * 0.8);
			break;
		case 4:
			Price = Convert.ToInt32((double)Price * 0.75);
			break;
		}
		return GetRentCarCashToLevel(level, Price);
	}

	public static int GetRentCarCashToLevel(int level, int Price)
	{
		Price = ((level <= 2) ? Convert.ToInt32((double)Price * 1.0) : ((level <= 4) ? Convert.ToInt32((double)Price * 1.5) : ((level <= 6) ? Convert.ToInt32((double)Price * 2.0) : ((level <= 9) ? Convert.ToInt32((double)Price * 4.5) : ((level > 19) ? Convert.ToInt32((double)Price * 8.0) : Convert.ToInt32((double)Price * 6.0))))));
		return Price;
	}

	private static int GetRentCarSpawn(int ZoneId)
	{
		int num = -1;
		int num2 = -1;
		int num3 = -1;
		if (RentCarsSpawnCount.ContainsKey(ZoneId))
		{
			num2 = RentCarsSpawnCount[ZoneId];
		}
		int num4 = 0;
		RentCarSpawn[] rentCarsSpawn = RentCarsSpawn;
		foreach (RentCarSpawn rentCarSpawn in rentCarsSpawn)
		{
			if (num == -1 && rentCarSpawn.ZoneId == ZoneId)
			{
				num = num4;
			}
			if (rentCarSpawn.ZoneId == ZoneId && num4 > num2)
			{
				num3 = num4;
				break;
			}
			num4++;
		}
		if (num3 == -1)
		{
			num3 = num;
			if (!RentCarsSpawnCount.ContainsKey(ZoneId))
			{
				RentCarsSpawnCount.Add(ZoneId, num);
			}
			else
			{
				RentCarsSpawnCount[ZoneId] = num;
			}
		}
		else if (num3 != -1)
		{
			if (!RentCarsSpawnCount.ContainsKey(ZoneId))
			{
				RentCarsSpawnCount.Add(ZoneId, num3);
			}
			else
			{
				RentCarsSpawnCount[ZoneId] = num3;
			}
		}
		else if (num2 != -1)
		{
			if (!RentCarsSpawnCount.ContainsKey(ZoneId))
			{
				RentCarsSpawnCount.Add(ZoneId, num2);
			}
			else
			{
				RentCarsSpawnCount[ZoneId] = num2;
			}
			num3 = num2;
		}
		return num3;
	}

	public static void OnReturnVehicle(ExtPlayer player, bool msg = false)
	{
		Trigger.SetMainTask(() =>
		{
			OnReturnVehicleTask(player, msg);
		}, "OnReturnVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 1921);
	}

	private static void OnReturnVehicleTask(ExtPlayer player, bool msg = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.RentData != null)
			{
				ExtVehicle vehicle = sessionData.RentData.Vehicle;
				if (vehicle != null)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
				sessionData.RentData = null;
				if (msg)
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText(LangType.Ru, DataName.CancelledRent), ServerTime.NowMsk);
				}
				if (sessionData.WorkData.OnWork)
				{
					NeptuneEvo.Jobs.Repository.JobEnd(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnReturnVehicle Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.rentcar.func")]
	private static void OnRentCarFunc(ExtPlayer player, string listItem)
	{
		if (!InboundArgs.server_rentcar_funcArgs.TryParse(new object[1] { listItem }, out var dto, out var _))
		{
			return;
		}
		listItem = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || sessionData.RentData == null)
			{
				return;
			}
			RentData rentData = sessionData.RentData;
			switch (listItem)
			{
			case "gpstrack":
				if (!(rentData.Vehicle == null))
				{
					ClientEvents.createWaypoint(player, rentData.Vehicle.Position.X, rentData.Vehicle.Position.Y);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MarkSelected), 3000);
				}
				break;
			case "datetime":
			{
				int rentCarCash = GetRentCarCash((int)NeptuneEvo.Premium.Repository.GetTier(player), characterData.LVL, rentData.Price);
				Trigger.OpenConfirmDialog(player, "RENTCARI_DATETIME", LangFunc.GetText(LangType.Ru, DataName.RentExpandConfirm, ServerTime.FormatPlayer(rentData.Date), Wallet.Format(rentCarCash)));
				break;
			}
			case "stoprent":
				Trigger.OpenConfirmDialog(player, "RENTCARI_STOPRENT", LangFunc.GetText(LangType.Ru, DataName.RentCancelConfirm, ServerTime.FormatPlayer(rentData.Date)));
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_selectedrentcarss Exception: " + ex.ToString());
		}
	}

	public static void MarkParkingSpawn(ExtVehicle? vehicle, Vector3 spawnPosition)
	{
		VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			vehicleLocalData.ParkingSpawnPosition = spawnPosition;
		}
	}

	private static bool IsAtMarkedParkingSpawn(ExtVehicle vehicle, VehicleLocalData data)
	{
		if (data?.ParkingSpawnPosition == null)
		{
			return false;
		}
		return Vector3.Distance(vehicle.Position, data.ParkingSpawnPosition) <= 2.5f;
	}

	public static ParkingZoneData? GetClosestParkingBot(Vector3 playerPosition)
	{
		ParkingZoneData result = null;
		float num = float.MaxValue;
		ParkingZoneData[] parkingPedsData = ParkingPedsData;
		foreach (ParkingZoneData parkingZoneData in parkingPedsData)
		{
			float num2 = Vector3.Distance(playerPosition, parkingZoneData.Position);
			if (num2 < num)
			{
				num = num2;
				result = parkingZoneData;
			}
		}
		return result;
	}

	public static SpawnPositionData? TakeNextSpawnPosition(ParkingZoneData zone)
	{
		if (zone?.SpawnPositions == null || zone.SpawnPositions.Length == 0)
		{
			return null;
		}
		if (zone.CurrentSpawnIndex < 0 || zone.CurrentSpawnIndex >= zone.SpawnPositions.Length)
		{
			zone.CurrentSpawnIndex = 0;
		}
		SpawnPositionData result = zone.SpawnPositions[zone.CurrentSpawnIndex];
		zone.CurrentSpawnIndex++;
		if (zone.CurrentSpawnIndex >= zone.SpawnPositions.Length)
		{
			zone.CurrentSpawnIndex = 0;
		}
		return result;
	}

	public static Vector3 GetParkingSpawnPosition(SpawnPositionData spawnData)
	{
		if (spawnData == null)
		{
			return new Vector3();
		}
		return new Vector3(spawnData.Position.X, spawnData.Position.Y, spawnData.Position.Z + 0.3f);
	}

	[ServerEvent(Event.ResourceStart)]
	public void InitParking()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Rentcar.InitParking", () =>
		{
			InitParking();
		}))
		{
			return;
		}
		try
		{
			ParkingZoneData[] parkingPedsData = ParkingPedsData;
			foreach (ParkingZoneData parkingZoneData in parkingPedsData)
			{
				NeptuneEvo.PedSystem.Repository.CreateQuest(parkingZoneData.Skin, parkingZoneData.Position, parkingZoneData.Heading, 0u, null, ColShapeEnums.Parking, "~y~NPC~w~ " + parkingZoneData.Title);
				CreateParkingBlip(parkingZoneData.Position, parkingZoneData.Title);
			}
			Timers.Start("ParkingVehiclesRespawn", 60000, () =>
			{
				CheckParkingVehiclesRespawn();
			}, isnapitask: true);
		}
		catch (Exception arg)
		{
			Log.Write($"InitParking Exception: {arg}");
		}
	}

	public static void CheckParkingVehiclesRespawn()
	{
		try
		{
			List<ExtVehicle> list = (from v in Entities.Vehicles.All
				select ExtVehicle.FromVehicle(v) into v
				where v != null && v.Exists
				select v).Cast<ExtVehicle>().ToList();
			List<ExtVehicle> list2 = new List<ExtVehicle>();
			foreach (ExtVehicle vehicle in list)
			{
				try
				{
					VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
					if (vehicleLocalData == null || (vehicleLocalData.Access != VehicleAccess.Personal && vehicleLocalData.Access != VehicleAccess.Rent && vehicleLocalData.Access != VehicleAccess.Organization))
					{
						continue;
					}
					if (NAPI.Vehicle.GetVehicleDriver(vehicle) != null || vehicleLocalData.Occupants.Count > 0)
					{
						if (ParkingVehiclesCheckTime.ContainsKey(vehicle))
						{
							ParkingVehiclesCheckTime.Remove(vehicle);
						}
					}
					else if (!IsAtMarkedParkingSpawn(vehicle, vehicleLocalData))
					{
						if (ParkingVehiclesCheckTime.ContainsKey(vehicle))
						{
							ParkingVehiclesCheckTime.Remove(vehicle);
						}
					}
					else if (!ParkingVehiclesCheckTime.ContainsKey(vehicle))
					{
						ParkingVehiclesCheckTime[vehicle] = DateTime.Now;
					}
					else
					{
						if (!((DateTime.Now - ParkingVehiclesCheckTime[vehicle]).TotalMinutes >= 2.0))
						{
							continue;
						}
						if (vehicleLocalData.Access == VehicleAccess.Personal)
						{
							NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
							if (vehicleData == null)
							{
								continue;
							}
							House house;
							if (vehicleData.HomeId > 0)
							{
								house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
							}
							else
							{
								house = ((vehicleData.OwnerUuid > 0) ? HouseManager.GetOwnedHouses(vehicleData.OwnerUuid).FirstOrDefault() : null);
							}
							if (house == null)
							{
								continue;
							}
							Garage garage = GarageManager.Garages[house.GarageID];
							if (garage == null)
							{
								continue;
							}
							if (NAPI.Vehicle.GetVehicleDriver(vehicle) != null || vehicleLocalData.Occupants.Count > 0)
							{
								if (ParkingVehiclesCheckTime.ContainsKey(vehicle))
								{
									ParkingVehiclesCheckTime.Remove(vehicle);
								}
								continue;
							}
							vehicleData.Fuel = vehicleLocalData.Petrol;
							VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
							if (vehicleLocalStateData != null)
							{
								vehicleData.Dirt = vehicleLocalStateData.Dirt;
							}
							string number = vehicle.NumberPlate;
							Trigger.SetMainTask(() =>
							{
								if (garage.Type != -1 && garage.Type != 6)
								{
									garage.SendVehicleIntoGarage(number);
								}
								else
								{
									garage.DeleteCar(number);
									garage.GetVehicleFromGarage(number);
								}
							}, "CheckParkingVehiclesRespawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 2526);
							list2.Add(vehicle);
						}
						else if (vehicleLocalData.Access == VehicleAccess.Rent)
						{
							SessionData sessionData = Main.GetPlayerByUUID(vehicleLocalData.WorkDriver)?.GetSessionData();
							if (sessionData?.RentData != null && sessionData.RentData.Vehicle == vehicle)
							{
								sessionData.RentData = null;
							}
							VehicleStreaming.DeleteVehicle(vehicle);
							list2.Add(vehicle);
						}
						else
						{
							if (vehicleLocalData.Access != VehicleAccess.Organization)
							{
								continue;
							}
							if (NAPI.Vehicle.GetVehicleDriver(vehicle) != null || vehicleLocalData.Occupants.Count > 0)
							{
								if (ParkingVehiclesCheckTime.ContainsKey(vehicle))
								{
									ParkingVehiclesCheckTime.Remove(vehicle);
								}
								continue;
							}
							if (Ticket.IsVehicleTickets(vehicleLocalData.NumberPlate, VehicleTicketType.Organization))
							{
								if (ParkingVehiclesCheckTime.ContainsKey(vehicle))
								{
									ParkingVehiclesCheckTime.Remove(vehicle);
								}
								continue;
							}
							int orgId = vehicleLocalData.Fraction;
							OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
							if (organizationData == null)
							{
								continue;
							}
							int petrol = vehicleLocalData.Petrol;
							float dirt = 0f;
							VehicleLocalStateData vehicleLocalStateData2 = vehicle.GetVehicleLocalStateData();
							if (vehicleLocalStateData2 != null)
							{
								dirt = vehicleLocalStateData2.Dirt;
							}
							string number2 = vehicle.NumberPlate;
							Trigger.SetMainTask(() =>
							{
								if (organizationData.Vehicles.TryGetValue(number2, out OrganizationVehicleData value))
								{
									if (value.garageId < 0 || value.garageId >= 15)
									{
										Log.Write($"Rentcar Exception: Invalid garageId {value.garageId} for vehicle {number2}");
									}
									else
									{
										VehicleStreaming.DeleteVehicle(vehicle);
										ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(value.model), NeptuneEvo.Organizations.Manager.GaragePositions[value.garageId], NeptuneEvo.Organizations.Manager.GarageRotations[value.garageId], 0, 0, number2, byte.MaxValue, locked: true, engine: false, (uint)(NeptuneEvo.Organizations.Manager.DefaultDimension + orgId), fr: orgId, minrank: value.rank, petrol: petrol, workdriv: -1, cm: false, cd: false, cmk: false, by: "NONE", acc: VehicleAccess.OrganizationGarage, numb: -1, work: JobsId.None, dirt: dirt);
										if (extVehicle != null && value.customization != null)
										{
											VehicleManager.OrgApplyCustomization(extVehicle, value.customization);
										}
									}
								}
							}, "CheckParkingVehiclesRespawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Rentcar.cs", 2582);
							list2.Add(vehicle);
						}
						continue;
					}
				}
				catch (Exception arg)
				{
					Log.Write($"CheckParkingVehiclesRespawn vehicle loop Exception: {arg}");
				}
			}
			foreach (ExtVehicle item in list2)
			{
				if (ParkingVehiclesCheckTime.ContainsKey(item))
				{
					ParkingVehiclesCheckTime.Remove(item);
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"CheckParkingVehiclesRespawn Exception: {arg2}");
		}
	}

	public static void CreateParkingBlip(Vector3 position, string name)
	{
		int color = 4;
		bool shortRange = true;
		float scale = 1f;
		Main.CreateBlip(new Main.BlipData(402, name, position, color, shortRange, scale));
	}

	[Interaction(ColShapeEnums.Parking, false, false)]
	public static void OnParkingMenu(ExtPlayer player, int Index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				VehicleManager.OpenSellCarMenu1(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnParkingMenu Exception: " + ex.ToString());
		}
	}

	public static void TeleportRentCarToPlayer(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!VehicleManager.RentCarCooldowns.TryGetValue(characterData.UUID, out VehicleManager.RentCarCooldown value))
			{
				value = new VehicleManager.RentCarCooldown();
				VehicleManager.RentCarCooldowns[characterData.UUID] = value;
			}
			if (value.LastCallTime != DateTime.MinValue && (DateTime.Now - value.LastCallTime).TotalMinutes >= 3.0)
			{
				value.CallCount = 0;
				value.LastCallTime = DateTime.Now;
			}
			if (value.CallCount >= 3)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Вы уже вызвали 3 машины. Подождите, чтобы вызвать снова."), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.RentData == null)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("У вас нет арендованной машины"), ServerTime.NowMsk);
				return;
			}
			ExtVehicle vehicle = sessionData.RentData.Vehicle;
			if (vehicle == null || !vehicle.Exists)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("В машине кто-то находится"), ServerTime.NowMsk);
				return;
			}
			ParkingZoneData closestParkingBot = GetClosestParkingBot(player.Position);
			if (closestParkingBot == null)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("Не удалось найти ближайшего бота"), ServerTime.NowMsk);
				return;
			}
			if (Vector3.Distance(player.Position, closestParkingBot.Position) > 10f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Вы должны находиться в радиусе 10 метров от парковки для вызова транспорта"), 3000);
				return;
			}
			if (closestParkingBot.SpawnPositions.Length == 0)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("Нет доступных позиций для спавна"), ServerTime.NowMsk);
				return;
			}
			SpawnPositionData spawnPositionData = TakeNextSpawnPosition(closestParkingBot);
			if (spawnPositionData == null)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("Нет доступных позиций для спавна"), ServerTime.NowMsk);
				return;
			}
			Vector3 parkingSpawnPosition = GetParkingSpawnPosition(spawnPositionData);
			Vector3 rotation = spawnPositionData.Rotation;
			VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(vehicle);
			vehicle.Position = parkingSpawnPosition;
			vehicle.Rotation = rotation;
			VehicleSlapperDetectMonitor.AfterServerMovedVehicle(vehicle);
			MarkParkingSpawn(vehicle, parkingSpawnPosition);
			value.CallCount++;
			if (value.LastCallTime == DateTime.MinValue)
			{
				value.LastCallTime = DateTime.Now;
			}
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали на парковку"), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("TeleportRentCarToPlayer Exception: " + ex.ToString());
		}
	}
}
