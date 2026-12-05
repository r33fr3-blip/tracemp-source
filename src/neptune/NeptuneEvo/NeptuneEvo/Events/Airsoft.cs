using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class Airsoft : Script
{
	private static readonly nLog Log = new nLog("Events.Airsoft");

	private static int _winGen;

	private static int DefaultDimension = 2000;

	private static Dictionary<int, LobbyData> LobbyList = new Dictionary<int, LobbyData>();

	public static Dictionary<int, PlayerData> AirsoftPlayerData = new Dictionary<int, PlayerData>();

	private static List<ExtPlayer> PlayersInLobbyMenu = new List<ExtPlayer>();

	public const int AirsoftRespawnDelayMs = 1000;

	private static readonly Vector3 AirsoftExitPosition = new Vector3(-264.86273, -2018.8616, 30.140831);

	private static readonly ConcurrentDictionary<int, DateTime> SuppressWorldDeathUntil = new ConcurrentDictionary<int, DateTime>();

	private static List<(Vector3, byte)> MainMapsInfo = new List<(Vector3, byte)>
	{
		(new Vector3(1665f, -12f, 174f), 100),
		(new Vector3(1103.8628, 76.44998, 80.89033), 110),
		(new Vector3(750.90564, 1285.04, 360.2965), 100),
		(new Vector3(-431.7317, 1101.462, 340.4656), 60),
		(new Vector3(-281.8681, -731.6278, 123.99747), 25),
		(new Vector3(-693.9976, 5809.271, 17.331884), 70),
		(new Vector3(-534.30994, -1680.9027, 19.133696), 126),
		(new Vector3(299.92087, 2858.2896, 44.402386), 52),
		(new Vector3(-545.09607, 5330.007, 77.14061), 100),
		(new Vector3(2746.8489, 1519.9171, 24.500717), 210),
		(new Vector3(332.6054, -2056.4226, 27.062943), 62),
		(new Vector3(382.29034, -1835.405, 28.098986), 62),
		(new Vector3(-1277.4741, -3391.2532, 13.940117), 50),
		(new Vector3(372.2665, -1673.3447, 45.17422), 40),
		(new Vector3(-1098.8193, 4916.284, 215.76006), 75),
		(new Vector3(1693.1051, 2604.5403, 45.564854), 200),
		(new Vector3(1033.4791, 2348.4124, 47.706356), 190)
	};

	private static Dictionary<int, MapSpawnData> MapSpawns = new Dictionary<int, MapSpawnData>
	{
		[0] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(1658.636, -78.4977, 172.0675),
					new Vector3(1659.426, -79.80431, 172.0705),
					new Vector3(1660.139, -80.96345, 172.0287),
					new Vector3(1660.732, -81.92539, 171.9713),
					new Vector3(1661.434, -83.07571, 171.8733)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(1659.428, 47.95008, 172.2861),
					new Vector3(1657.821, 48.8716, 172.3457),
					new Vector3(1656.366, 49.79003, 172.35),
					new Vector3(1654.956, 50.64669, 172.3357),
					new Vector3(1653.523, 51.61367, 172.305)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(1666.102, -9.457706, 166.5582),
				new Vector3(1664.673, 1.395329, 166.118),
				new Vector3(1663.016, -27.51617, 173.7747),
				new Vector3(1657.58, -56.45653, 167.1683),
				new Vector3(1662.726, -66.63761, 178.6643),
				new Vector3(1658.279, 32.92284, 179.8762),
				new Vector3(1663.529, 35.82963, 171.6807),
				new Vector3(1667.394, -28.58631, 173.7747),
				new Vector3(1652.829, 29.61711, 172.8806),
				new Vector3(1635.391, -82.08132, 168.4442)
			}
		},
		[1] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(1161.5743, 157.66281, 80.89255),
					new Vector3(1165.3507, 151.5204, 80.89004),
					new Vector3(1154.3582, 158.3516, 80.865036),
					new Vector3(1148.903, 160.01735, 80.82878),
					new Vector3(1150.7394, 159.21942, 80.86349)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(1048.4023, 6.725812, 80.890526),
					new Vector3(1052.0883, 4.631864, 80.86017),
					new Vector3(1055.7745, 2.7529876, 80.86859),
					new Vector3(1042.2897, 9.4974575, 80.88516),
					new Vector3(1045.1577, 16.758682, 80.98129)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(1045.1843, 16.743467, 81.03054),
				new Vector3(1059.6597, 33.53331, 80.91723),
				new Vector3(1083.6838, 53.052834, 80.888176),
				new Vector3(1099.5177, 56.421204, 80.86223),
				new Vector3(1123.075, 65.622734, 80.87781),
				new Vector3(1088.408, 102.36342, 81.879684),
				new Vector3(1088.2871, 92.35007, 82.818954),
				new Vector3(1083.0111, 62.51984, 80.87297),
				new Vector3(1117.6268, 122.14422, 80.72259),
				new Vector3(1147.3411, 122.282036, 81.873634)
			}
		},
		[2] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(787.32544, 1278.7244, 360.29675),
					new Vector3(784.3018, 1281.0427, 360.29675),
					new Vector3(784.93805, 1292.2521, 360.29675),
					new Vector3(784.1233, 1297.648, 360.29675),
					new Vector3(794.6719, 1279.1412, 360.29675)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(714.8777, 1293.9065, 360.29584),
					new Vector3(720.0172, 1296.5592, 360.29584),
					new Vector3(720.0142, 1298.8542, 360.29584),
					new Vector3(720.87726, 1290.3125, 360.28217),
					new Vector3(714.69244, 1295.3906, 360.29858)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(699.77594, 1285.7661, 360.29578),
				new Vector3(727.4884, 1280.4703, 360.27124),
				new Vector3(738.9125, 1294.586, 360.22952),
				new Vector3(749.8661, 1305.2965, 360.26987),
				new Vector3(773.7903, 1301.5635, 360.27832),
				new Vector3(786.9482, 1294.3328, 360.28522),
				new Vector3(785.35297, 1280.0895, 360.27637),
				new Vector3(773.82446, 1271.4601, 359.3613),
				new Vector3(747.9243, 1259.5543, 360.27255),
				new Vector3(748.4385, 1275.8284, 360.2885)
			}
		},
		[3] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-386.5515, 1082.893, 324.6272),
					new Vector3(-386.087, 1084.35, 324.6935),
					new Vector3(-385.7624, 1085.431, 324.7668),
					new Vector3(-385.4299, 1086.547, 324.8336),
					new Vector3(-385.0197, 1087.852, 324.8899)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-477.2993, 1116.418, 325.8541),
					new Vector3(-477.6686, 1115.33, 325.8541),
					new Vector3(-477.8988, 1114.3, 325.8541),
					new Vector3(-478.1629, 1113.265, 325.8541),
					new Vector3(-478.5483, 1112.142, 325.8541)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-469.1129, 1111.722, 330.0475),
				new Vector3(-471.2209, 1131.914, 325.8823),
				new Vector3(-429.0442, 1112.393, 327.6823),
				new Vector3(-394.2029, 1084.596, 327.0302),
				new Vector3(-437.0843, 1059.543, 327.6837),
				new Vector3(-461.239, 1081.314, 323.8473),
				new Vector3(-435.7644, 1113.301, 332.5475),
				new Vector3(-394.8021, 1091.174, 330.052),
				new Vector3(-451.079, 1084.894, 332.5208),
				new Vector3(-423.0949, 1075.282, 332.521)
			}
		},
		[4] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-292.674, -718.317, 123.9976)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-272.2224, -743.1636, 123.9976)
				}
			},
			FreeForAllSpawns = new List<Vector3>()
		},
		[5] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-676.59625, 5859.6304, 16.796423),
					new Vector3(-664.17535, 5851.5425, 17.953878),
					new Vector3(-659.8129, 5848.38, 18.63073),
					new Vector3(-654.91016, 5843.676, 19.512486),
					new Vector3(-668.557, 5855.3794, 17.423422)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-718.62366, 5758.066, 17.937656),
					new Vector3(-710.37286, 5753.7915, 18.184124),
					new Vector3(-705.79266, 5751.291, 18.247435),
					new Vector3(-700.34906, 5748.516, 18.24305),
					new Vector3(-693.55707, 5745.14, 18.088093)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-685.4304, 5814.89, 17.515251),
				new Vector3(-667.4107, 5837.7354, 17.33113),
				new Vector3(-663.419, 5809.9956, 17.51828),
				new Vector3(-677.76215, 5798.1313, 17.330944),
				new Vector3(-672.45953, 5765.8403, 18.032883),
				new Vector3(-694.5105, 5747.647, 18.024246),
				new Vector3(-711.5002, 5770.552, 17.45391),
				new Vector3(-684.36505, 5787.22, 17.33097),
				new Vector3(-647.3315, 5776.4604, 24.878618),
				new Vector3(-722.98834, 5832.7334, 18.494806)
			}
		},
		[6] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-606.8977f, -1668.9785f, 19.886139f),
					new Vector3(-605.4803f, -1670.4001f, 19.822725f),
					new Vector3(-603.8275f, -1671.8274f, 19.668821f),
					new Vector3(-604.45703f, -1673.9177f, 19.690199f),
					new Vector3(-605.74225f, -1675.8762f, 19.693419f),
					new Vector3(-607.3323f, -1675.2565f, 19.7964f),
					new Vector3(-608.1054f, -1673.3792f, 19.88065f),
					new Vector3(-609.49286f, -1671.5485f, 19.885376f),
					new Vector3(-610.2119f, -1669.1056f, 19.888084f),
					new Vector3(-600.7095f, -1674.1909f, 19.530304f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-424.11237f, -1694.219f, 19.029064f),
					new Vector3(-426.17264f, -1693.6593f, 19.029064f),
					new Vector3(-427.86682f, -1693.1091f, 19.029064f),
					new Vector3(-429.70236f, -1692.472f, 19.029064f),
					new Vector3(-427.75806f, -1688.2505f, 19.029064f),
					new Vector3(-426.1318f, -1689.1246f, 19.029064f),
					new Vector3(-424.51172f, -1690.172f, 19.029064f),
					new Vector3(-422.86545f, -1691.2997f, 19.029064f),
					new Vector3(-422.7901f, -1685.1233f, 19.029087f),
					new Vector3(-421.35956f, -1686.3284f, 19.029087f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-547.77716f, -1641.8885f, 18.988184f),
				new Vector3(-567.76575f, -1647.4717f, 19.235231f),
				new Vector3(-609.53955f, -1671.9401f, 19.884977f),
				new Vector3(-597.87555f, -1658.335f, 19.788273f),
				new Vector3(-519.82745f, -1677.347f, 19.319695f),
				new Vector3(-549.1537f, -1717.9218f, 18.859959f),
				new Vector3(-567.81714f, -1685.2493f, 19.239676f),
				new Vector3(-483.0832f, -1761.7355f, 18.735489f),
				new Vector3(-452.3169f, -1735.6006f, 16.763283f),
				new Vector3(-450.5907f, -1725.6143f, 18.689137f),
				new Vector3(-413.27048f, -1681.2261f, 19.029064f),
				new Vector3(-425.34915f, -1670.8989f, 19.029087f),
				new Vector3(-436.81876f, -1668.5531f, 19.291077f),
				new Vector3(-470.8496f, -1667.5405f, 18.852724f),
				new Vector3(-481.97366f, -1674.4803f, 19.383434f),
				new Vector3(-492.59863f, -1674.3894f, 19.591219f),
				new Vector3(-486.18835f, -1690.0618f, 19.47152f),
				new Vector3(-492.1869f, -1699.0863f, 19.376982f),
				new Vector3(-505.05563f, -1696.8584f, 19.26475f),
				new Vector3(-537.7337f, -1689.7529f, 19.576368f),
				new Vector3(-544.523f, -1656.1359f, 19.356491f),
				new Vector3(-463.6034f, -1736.0203f, 19.801144f),
				new Vector3(-451.12286f, -1715.8346f, 18.720865f),
				new Vector3(-474.45425f, -1671.0858f, 18.536915f),
				new Vector3(-510.85428f, -1651.6405f, 18.994762f),
				new Vector3(-423.08478f, -1707.0618f, 19.255651f)
			}
		},
		[7] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(281.36432f, 2885.6023f, 43.607597f),
					new Vector3(284.34897f, 2890.173f, 43.604115f),
					new Vector3(290.15674f, 2892.8164f, 43.606216f),
					new Vector3(297.6189f, 2893.419f, 43.607445f),
					new Vector3(304.88474f, 2891.9592f, 43.583054f),
					new Vector3(310.68307f, 2892.746f, 43.49099f),
					new Vector3(312.062f, 2886.3516f, 43.403507f),
					new Vector3(293.62204f, 2884.6125f, 43.61583f),
					new Vector3(313.19708f, 2885.2573f, 43.402237f),
					new Vector3(320.35602f, 2872.8606f, 43.454338f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(313.83508f, 2821.6785f, 43.43643f),
					new Vector3(304.19833f, 2821.8677f, 43.436035f),
					new Vector3(289.15915f, 2820.7368f, 43.431637f),
					new Vector3(287.44452f, 2827.7324f, 43.435963f),
					new Vector3(270.78183f, 2835.4172f, 43.498974f),
					new Vector3(278.6431f, 2834.6104f, 43.52941f),
					new Vector3(304.66028f, 2848.013f, 43.574455f),
					new Vector3(297.6952f, 2820.2417f, 43.43604f),
					new Vector3(286.503f, 2837.5308f, 43.574257f),
					new Vector3(274.39096f, 2825.8308f, 43.591045f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(332.0433f, 2873.231f, 43.45023f),
				new Vector3(314.85944f, 2822.697f, 43.43634f),
				new Vector3(341.88574f, 2852.6135f, 43.43259f),
				new Vector3(326.5319f, 2859.5308f, 43.43608f),
				new Vector3(308.1352f, 2877.8455f, 43.50688f),
				new Vector3(264.50638f, 2872.4744f, 43.61058f),
				new Vector3(289.55026f, 2863.796f, 43.642372f),
				new Vector3(274.94067f, 2861.7095f, 43.651123f),
				new Vector3(309.31396f, 2888.0132f, 43.408398f),
				new Vector3(318.5256f, 2875.4177f, 43.447926f),
				new Vector3(326.1341f, 2840.8484f, 43.436028f),
				new Vector3(314.44452f, 2823.1038f, 43.436363f),
				new Vector3(345.8061f, 2851.3708f, 43.4539f),
				new Vector3(330.23538f, 2877.9563f, 43.45341f),
				new Vector3(268.17953f, 2860.4036f, 43.645184f),
				new Vector3(311.9595f, 2882.7314f, 43.43926f),
				new Vector3(298.82327f, 2863.1807f, 43.66963f),
				new Vector3(281.52155f, 2825.8452f, 43.411293f),
				new Vector3(306.64865f, 2846.0618f, 43.499916f),
				new Vector3(333.8494f, 2851.0044f, 43.43603f),
				new Vector3(271.85507f, 2847.3616f, 43.596565f),
				new Vector3(320.63077f, 2854.3428f, 43.603912f),
				new Vector3(288.37384f, 2820.3389f, 43.408894f),
				new Vector3(297.029f, 2821.88f, 43.436047f),
				new Vector3(290.1452f, 2871.7332f, 43.642372f)
			}
		},
		[8] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-571.5832f, 5253.607f, 70.46813f),
					new Vector3(-576.2067f, 5263.6294f, 70.46701f),
					new Vector3(-584.18286f, 5273.3184f, 70.468475f),
					new Vector3(-543.9613f, 5253.904f, 74.429405f),
					new Vector3(-511.73944f, 5241.531f, 80.304f),
					new Vector3(-515.4185f, 5267.9736f, 80.48712f),
					new Vector3(-530.77185f, 5277.0024f, 74.17413f),
					new Vector3(-548.7373f, 5277.685f, 74.04326f),
					new Vector3(-602.72687f, 5307.885f, 70.280235f),
					new Vector3(-569.2198f, 5272.949f, 70.25469f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-529.43176f, 5375.131f, 70.41742f),
					new Vector3(-536.4688f, 5376.834f, 70.43259f),
					new Vector3(-545.15393f, 5379.022f, 70.583466f),
					new Vector3(-576.501f, 5372.2183f, 70.24476f),
					new Vector3(-596.8402f, 5362.7207f, 70.49474f),
					new Vector3(-583.64886f, 5354.327f, 70.26134f),
					new Vector3(-474.79745f, 5357.106f, 80.740974f),
					new Vector3(-488.17242f, 5343.2095f, 82.60919f),
					new Vector3(-491.82703f, 5309.139f, 80.63133f),
					new Vector3(-532.1422f, 5360.0444f, 75.311615f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-577.5981f, 5326.728f, 70.260925f),
				new Vector3(-535.5861f, 5375.268f, 70.48843f),
				new Vector3(-593.9402f, 5287.238f, 70.2144f),
				new Vector3(-548.91266f, 5258.9155f, 73.44915f),
				new Vector3(-509.78946f, 5240.2554f, 80.30353f),
				new Vector3(-509.2622f, 5270.2075f, 80.605064f),
				new Vector3(-528.22894f, 5291.1055f, 74.18087f),
				new Vector3(-597.4292f, 5350.327f, 70.43452f),
				new Vector3(-579.15753f, 5372.834f, 70.38636f),
				new Vector3(-548.81726f, 5384.816f, 70.17213f),
				new Vector3(-529.91187f, 5375.079f, 70.39093f),
				new Vector3(-559.7916f, 5347.5146f, 70.595085f),
				new Vector3(-566.9976f, 5339.0303f, 70.2144f),
				new Vector3(-585.9402f, 5334.476f, 70.21451f),
				new Vector3(-590.6222f, 5365.5923f, 70.3754f),
				new Vector3(-575.10175f, 5373.3394f, 70.23969f),
				new Vector3(-570.50946f, 5267.1406f, 70.2698f),
				new Vector3(-512.5852f, 5242.2153f, 80.30215f),
				new Vector3(-501.29324f, 5281.4727f, 80.618904f),
				new Vector3(-598.1001f, 5284.873f, 70.239685f),
				new Vector3(-603.63715f, 5309.5557f, 70.34243f),
				new Vector3(-604.4569f, 5330.956f, 70.48767f),
				new Vector3(-567.723f, 5272.15f, 70.24307f)
			}
		},
		[9] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(2798.079f, 1589.1483f, 24.500648f),
					new Vector3(2789.1204f, 1590.4518f, 24.500668f),
					new Vector3(2776.527f, 1592.4928f, 24.500664f),
					new Vector3(2769.3235f, 1595.0529f, 24.500671f),
					new Vector3(2763.213f, 1597.2367f, 24.501472f),
					new Vector3(2748.7292f, 1598.4313f, 24.501448f),
					new Vector3(2734.1448f, 1596.4008f, 24.501467f),
					new Vector3(2727.7656f, 1597.8699f, 24.501469f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(2707.3467f, 1389.7372f, 24.509289f),
					new Vector3(2712.6248f, 1389.9918f, 24.51209f),
					new Vector3(2717.097f, 1389.7734f, 24.514002f),
					new Vector3(2722.7717f, 1389.9636f, 24.51742f),
					new Vector3(2727.9778f, 1389.4197f, 24.505613f),
					new Vector3(2733.61f, 1389.64f, 24.50864f),
					new Vector3(2739.3374f, 1389.1719f, 24.503067f),
					new Vector3(2744.1924f, 1389.6915f, 24.510433f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(2782.6716f, 1474.8849f, 24.537796f),
				new Vector3(2724.7737f, 1492.838f, 24.500696f),
				new Vector3(2705.3037f, 1514.4387f, 24.509617f),
				new Vector3(2733.1929f, 1598.5037f, 24.500946f),
				new Vector3(2795.9827f, 1595.1669f, 24.498083f),
				new Vector3(2762.642f, 1703.7593f, 24.665085f),
				new Vector3(2663.1165f, 1659.0392f, 24.488586f),
				new Vector3(2678.454f, 1604.329f, 24.494587f),
				new Vector3(2729.9922f, 1642.5612f, 24.574604f),
				new Vector3(2675.61f, 1452.3661f, 24.50077f),
				new Vector3(2732.7524f, 1421.9744f, 24.488815f),
				new Vector3(2826.2222f, 1528.548f, 24.567392f),
				new Vector3(2666.0986f, 1688.383f, 24.488216f),
				new Vector3(2846.4795f, 1471.8313f, 24.555372f),
				new Vector3(2668.021f, 1506.022f, 24.500772f),
				new Vector3(2730.957f, 1490.9283f, 24.500696f),
				new Vector3(2773.484f, 1562.154f, 24.500643f),
				new Vector3(2837.2134f, 1614.804f, 24.500689f),
				new Vector3(2770.3083f, 1489.7617f, 24.500547f),
				new Vector3(2870.8647f, 1545.0752f, 24.56753f),
				new Vector3(2730.803f, 1370.9789f, 24.523996f),
				new Vector3(2750.7175f, 1701.8271f, 24.696747f),
				new Vector3(2845.5435f, 1522.9425f, 24.567474f),
				new Vector3(2731.538f, 1602.5643f, 24.500946f),
				new Vector3(2663.5078f, 1589.5339f, 24.500648f),
				new Vector3(2752.1313f, 1513.9886f, 24.500525f),
				new Vector3(2730.9727f, 1464.4956f, 24.501446f),
				new Vector3(2792.818f, 1409.8284f, 24.412312f)
			}
		},
		[10] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(359.0546f, -2069.9077f, 21.391901f),
					new Vector3(351.28836f, -2078.915f, 21.26152f),
					new Vector3(342.1416f, -2086.7705f, 19.527224f),
					new Vector3(330.5269f, -2093.0835f, 18.179726f),
					new Vector3(323.20935f, -2097.5735f, 18.067726f),
					new Vector3(312.96097f, -2102.292f, 17.773733f),
					new Vector3(308.87036f, -2091.6487f, 17.592352f),
					new Vector3(305.10434f, -2082.2356f, 17.67962f),
					new Vector3(301.00674f, -2072.4248f, 17.896576f),
					new Vector3(297.801f, -2063.622f, 17.878496f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(324.96893f, -2007.47f, 22.50995f),
					new Vector3(334.56702f, -2006.2701f, 22.404703f),
					new Vector3(341.1425f, -2006.6582f, 22.619823f),
					new Vector3(370.8609f, -2055.0564f, 21.620726f),
					new Vector3(373.64087f, -2048.822f, 21.76254f),
					new Vector3(379.48148f, -2037.7673f, 22.55163f),
					new Vector3(375.35385f, -2035.322f, 22.243027f),
					new Vector3(370.0797f, -2031.1073f, 22.30045f),
					new Vector3(375.35388f, -2026.2793f, 22.438131f),
					new Vector3(339.5774f, -2000.5555f, 23.002815f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(359.0546f, -2069.9077f, 21.391901f),
				new Vector3(351.28836f, -2078.915f, 21.26152f),
				new Vector3(342.1416f, -2086.7705f, 19.527224f),
				new Vector3(330.5269f, -2093.0835f, 18.179726f),
				new Vector3(323.20935f, -2097.5735f, 18.067726f),
				new Vector3(312.96097f, -2102.292f, 17.773733f),
				new Vector3(308.87036f, -2091.6487f, 17.592352f),
				new Vector3(305.10434f, -2082.2356f, 17.67962f),
				new Vector3(301.00674f, -2072.4248f, 17.896576f),
				new Vector3(297.801f, -2063.622f, 17.878496f),
				new Vector3(294.67355f, -2057.4368f, 18.655098f),
				new Vector3(294.73117f, -2048.029f, 19.266424f),
				new Vector3(299.11667f, -2041.9702f, 19.764832f),
				new Vector3(319.47336f, -2009.8607f, 21.461998f),
				new Vector3(301.9155f, -2031.5768f, 20.073994f),
				new Vector3(340.0489f, -2001.4595f, 22.954039f),
				new Vector3(348.15332f, -2005.3872f, 22.669275f),
				new Vector3(361.94843f, -2009.2955f, 23.29343f),
				new Vector3(369.12805f, -2015.3407f, 23.165985f),
				new Vector3(375.24304f, -2021.7694f, 22.833237f),
				new Vector3(379.11957f, -2031.3079f, 22.325346f),
				new Vector3(376.54303f, -2038.2339f, 22.226456f),
				new Vector3(385.40515f, -2051.737f, 21.74623f)
			}
		},
		[11] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(354.66498f, -1882.7911f, 24.998037f),
					new Vector3(338.41833f, -1870.1771f, 27.108036f),
					new Vector3(344.36227f, -1858.6652f, 27.384678f),
					new Vector3(354.06052f, -1840.9895f, 27.950737f),
					new Vector3(372.84756f, -1860.3705f, 25.685133f),
					new Vector3(387.12152f, -1864.0734f, 26.037727f),
					new Vector3(336.5211f, -1838.5292f, 27.305843f),
					new Vector3(394.99588f, -1883.5074f, 25.669048f),
					new Vector3(328.6395f, -1831.2888f, 27.486557f),
					new Vector3(346.67062f, -1840.02f, 27.947916f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(372.37466f, -1816.2954f, 29.100554f),
					new Vector3(362.56778f, -1816.6792f, 29.02113f),
					new Vector3(398.08667f, -1834.8268f, 27.44544f),
					new Vector3(419.10544f, -1825.684f, 28.03397f),
					new Vector3(436.6246f, -1836.6973f, 27.978912f),
					new Vector3(415.52637f, -1849.4814f, 27.450998f),
					new Vector3(407.56537f, -1801.2377f, 29.006294f),
					new Vector3(365.25842f, -1804.1936f, 29.083834f),
					new Vector3(384.99225f, -1821.6453f, 29.042473f),
					new Vector3(427.2377f, -1808.9508f, 28.321363f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(372.1716f, -1838.9194f, 28.328325f),
				new Vector3(418.17932f, -1807.3792f, 28.710192f),
				new Vector3(406.30954f, -1806.3066f, 28.972906f),
				new Vector3(343.7716f, -1860.438f, 27.388834f),
				new Vector3(344.9689f, -1876.1139f, 26.275703f),
				new Vector3(350.68005f, -1880.5682f, 25.093355f),
				new Vector3(335.66272f, -1839.9554f, 27.305191f),
				new Vector3(374.28485f, -1817.6354f, 29.134138f)
			}
		},
		[12] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-1234.7888f, -3380.2463f, 13.9401455f),
					new Vector3(-1240.5942f, -3390.2651f, 13.940117f),
					new Vector3(-1255.1669f, -3407.9792f, 13.940146f),
					new Vector3(-1268.1782f, -3426.0857f, 13.940146f),
					new Vector3(-1245.5145f, -3372.3132f, 13.940157f),
					new Vector3(-1250.8069f, -3369.4114f, 13.940156f),
					new Vector3(-1255.3816f, -3366.575f, 13.940156f),
					new Vector3(-1263.6754f, -3361.9146f, 13.940146f),
					new Vector3(-1270.2922f, -3358.3218f, 13.940146f),
					new Vector3(-1275.811f, -3354.7043f, 13.9401455f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-1308.276f, -3401.4375f, 13.940147f),
					new Vector3(-1305.4362f, -3375.9968f, 13.940147f),
					new Vector3(-1298.8187f, -3362.5894f, 13.940157f),
					new Vector3(-1286.4152f, -3350.428f, 13.940146f),
					new Vector3(-1285.4626f, -3415.1921f, 13.940147f),
					new Vector3(-1290.2343f, -3412.3044f, 13.940147f),
					new Vector3(-1296.9304f, -3408.5518f, 13.940147f),
					new Vector3(-1302.5381f, -3404.6956f, 13.940147f),
					new Vector3(-1277.8256f, -3421.1155f, 13.940147f),
					new Vector3(-1284.2714f, -3417.705f, 13.940146f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-1268.0326f, -3422.7837f, 13.940146f),
				new Vector3(-1240.2314f, -3382.4563f, 13.939451f),
				new Vector3(-1291.8745f, -3351.1409f, 13.940147f),
				new Vector3(-1305.2233f, -3382.776f, 13.938234f),
				new Vector3(-1308.9606f, -3400.5618f, 13.937534f),
				new Vector3(-1263.85f, -3366.4734f, 13.940147f),
				new Vector3(-1288.9608f, -3412.0583f, 13.940146f),
				new Vector3(-1256.7627f, -3415.6516f, 13.940146f)
			}
		},
		[13] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(376.27048f, -1645.1665f, 43.04262f),
					new Vector3(398.7051f, -1663.7819f, 43.042614f),
					new Vector3(383.3905f, -1681.3629f, 43.04369f),
					new Vector3(363.774f, -1705.7844f, 43.04369f),
					new Vector3(343.76907f, -1690.5417f, 43.043686f),
					new Vector3(362.01178f, -1664.4518f, 43.04369f),
					new Vector3(351.91934f, -1690.4468f, 43.04369f),
					new Vector3(360.01013f, -1696.1321f, 43.043736f),
					new Vector3(388.4934f, -1660.2474f, 43.042618f),
					new Vector3(381.49377f, -1655.0825f, 43.042664f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(363.0666f, -1707.5723f, 48.30373f),
					new Vector3(342.92493f, -1690.0803f, 48.303726f),
					new Vector3(377.0932f, -1643.8318f, 48.30266f),
					new Vector3(395.25827f, -1664.7917f, 48.413876f),
					new Vector3(379.71872f, -1684.5242f, 48.30373f),
					new Vector3(360.90015f, -1667.6368f, 48.303288f),
					new Vector3(349.81454f, -1694.3875f, 48.303738f),
					new Vector3(355.5178f, -1699.1873f, 48.303734f),
					new Vector3(385.0919f, -1652.902f, 48.30266f),
					new Vector3(389.70502f, -1657.1835f, 48.30266f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(377.43903f, -1688.5983f, 48.30373f),
				new Vector3(359.59576f, -1672.6135f, 48.303078f),
				new Vector3(384.5138f, -1662.7949f, 48.302578f),
				new Vector3(376.46225f, -1645.2645f, 48.302658f),
				new Vector3(394.22726f, -1661.8876f, 48.30956f),
				new Vector3(363.3624f, -1706.6603f, 48.30373f),
				new Vector3(342.67572f, -1690.7572f, 48.30373f),
				new Vector3(376.1174f, -1645.0033f, 43.042614f),
				new Vector3(399.8686f, -1664.402f, 43.04262f),
				new Vector3(363.36325f, -1708.7478f, 43.04369f),
				new Vector3(342.56976f, -1691.1989f, 43.043694f),
				new Vector3(376.83633f, -1642.4253f, 43.04262f)
			}
		},
		[14] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(-1157.5503f, 4890.1055f, 215.79544f),
					new Vector3(-1159.3418f, 4900.7466f, 218.19803f),
					new Vector3(-1167.4493f, 4905.1904f, 218.59692f),
					new Vector3(-1171.0884f, 4898.736f, 216.72046f),
					new Vector3(-1156.1036f, 4901.9575f, 218.56216f),
					new Vector3(-1152.3783f, 4907.3423f, 219.8124f),
					new Vector3(-1172.9614f, 4914.3247f, 221.09004f),
					new Vector3(-1137.1823f, 4880.152f, 213.83183f),
					new Vector3(-1134.7885f, 4874.239f, 212.24992f),
					new Vector3(-1141.9713f, 4877.743f, 212.4229f),
					new Vector3(-1151.306f, 4882.01f, 213.48683f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(-1040.8176f, 4921.7236f, 207.00656f),
					new Vector3(-1041.6714f, 4918.7095f, 207.50938f),
					new Vector3(-1048.9924f, 4917.9453f, 209.51498f),
					new Vector3(-1051.2269f, 4926.18f, 209.92078f),
					new Vector3(-1054.4723f, 4936.887f, 210.43541f),
					new Vector3(-1059.3843f, 4951.0977f, 210.57553f),
					new Vector3(-1066.2635f, 4963.7676f, 210.23543f),
					new Vector3(-1070.5942f, 4966.6494f, 210.76328f),
					new Vector3(-1072.3391f, 4945.4097f, 212.95085f),
					new Vector3(-1080.2195f, 4943.0015f, 213.3162f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(-1071.6355f, 4930.8643f, 212.36061f),
				new Vector3(-1067.8895f, 4919.317f, 212.93675f),
				new Vector3(-1064.5265f, 4909.1855f, 212.30573f),
				new Vector3(-1051.444f, 4911.596f, 210.07483f),
				new Vector3(-1040.8385f, 4911.45f, 207.90765f),
				new Vector3(-1038.0696f, 4916.564f, 206.74915f),
				new Vector3(-1033.94f, 4910.016f, 207.20047f),
				new Vector3(-1052.408f, 4900.6743f, 211.23598f),
				new Vector3(-1063.7922f, 4890.9175f, 214.64484f),
				new Vector3(-1078.5437f, 4888.847f, 214.49544f),
				new Vector3(-1089.3691f, 4880.2266f, 216.14394f),
				new Vector3(-1101.7866f, 4869.375f, 215.96138f),
				new Vector3(-1111.0563f, 4877.2607f, 215.31548f),
				new Vector3(-1109.7234f, 4892.4297f, 215.76552f),
				new Vector3(-1120.5712f, 4895.765f, 216.86667f),
				new Vector3(-1118.4014f, 4882.677f, 215.5202f),
				new Vector3(-1127.5443f, 4876.2637f, 214.20815f),
				new Vector3(-1137.232f, 4883.3013f, 215.45175f),
				new Vector3(-1145.2941f, 4880.3423f, 213.29083f),
				new Vector3(-1152.3516f, 4891.1104f, 216.34174f),
				new Vector3(-1164.0587f, 4889.997f, 215.49478f),
				new Vector3(-1164.6318f, 4902.8853f, 218.19522f),
				new Vector3(-1173.5171f, 4910.0015f, 219.63574f),
				new Vector3(-1172.7133f, 4920.6104f, 222.80873f),
				new Vector3(-1166.46f, 4928.113f, 223.13562f),
				new Vector3(-1154.4424f, 4922.3486f, 221.91168f),
				new Vector3(-1137.6044f, 4915.362f, 219.92532f),
				new Vector3(-1131.7188f, 4927.6313f, 219.59914f),
				new Vector3(-1131.4048f, 4941.534f, 220.39783f),
				new Vector3(-1124.9564f, 4949.7915f, 220.2153f),
				new Vector3(-1130.8251f, 4962.66f, 221.21713f),
				new Vector3(-1144.8274f, 4965.843f, 220.87744f),
				new Vector3(-1130.8804f, 4967.704f, 220.6207f),
				new Vector3(-1118.0214f, 4955.5005f, 219.20786f),
				new Vector3(-1116.7411f, 4944.656f, 218.73994f),
				new Vector3(-1103.254f, 4961.187f, 218.45988f),
				new Vector3(-1082.4634f, 4964.907f, 213.31088f),
				new Vector3(-1068.6692f, 4967.461f, 210.26414f),
				new Vector3(-1061.8326f, 4955.557f, 210.5222f),
				new Vector3(-1053.2432f, 4941.488f, 210.1652f),
				new Vector3(-1050.6989f, 4923.594f, 209.73834f),
				new Vector3(-1084.35f, 4944.566f, 213.5043f),
				new Vector3(-1077.602f, 4943.4077f, 213.2455f),
				new Vector3(-1087.4951f, 4926.578f, 214.44887f),
				new Vector3(-1087.183f, 4912.178f, 214.65509f),
				new Vector3(-1100.516f, 4914.9253f, 215.9531f),
				new Vector3(-1106.9083f, 4929.626f, 217.97633f),
				new Vector3(-1099.7725f, 4938.445f, 218.35408f),
				new Vector3(-1091.0431f, 4948.0615f, 218.33937f),
				new Vector3(-1114.764f, 4944.643f, 218.547f),
				new Vector3(-1117.0299f, 4966.128f, 219.0347f),
				new Vector3(-1131.5386f, 4951.859f, 222.26996f),
				new Vector3(-1137.1638f, 4937.1396f, 222.26852f),
				new Vector3(-1148.763f, 4940.1787f, 222.26852f),
				new Vector3(-1054.4258f, 4916.2007f, 211.81871f),
				new Vector3(-1174.2891f, 4899.9814f, 216.0549f)
			}
		},
		[15] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(1780.2369f, 2580.38f, 45.798576f),
					new Vector3(1777.9021f, 2582.7393f, 45.79857f),
					new Vector3(1774.4469f, 2586.9116f, 45.79856f),
					new Vector3(1781.2683f, 2587.5854f, 45.79856f),
					new Vector3(1781.3357f, 2583.7222f, 45.79856f),
					new Vector3(1784.284f, 2580.8123f, 45.79856f),
					new Vector3(1784.8221f, 2577.125f, 45.79856f),
					new Vector3(1773.8035f, 2578.4434f, 45.798576f),
					new Vector3(1777.8206f, 2573.7085f, 45.798553f),
					new Vector3(1773.4822f, 2587.1694f, 45.79858f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(1623.39f, 2578.426f, 45.5649f),
					new Vector3(1621.7649f, 2577.1108f, 45.5649f),
					new Vector3(1619.3804f, 2578.18f, 45.5649f),
					new Vector3(1619.2677f, 2575.7004f, 45.564888f),
					new Vector3(1622.7787f, 2575.0334f, 45.564888f),
					new Vector3(1621.8535f, 2571.3342f, 45.564888f),
					new Vector3(1622.5397f, 2584.8035f, 45.564888f),
					new Vector3(1617.4556f, 2583.743f, 45.564896f),
					new Vector3(1617.0646f, 2587.37f, 45.564896f),
					new Vector3(1614.9552f, 2585.917f, 45.564896f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(1733.4653f, 2527.3948f, 45.564854f),
				new Vector3(1723.83f, 2535.4038f, 45.5649f),
				new Vector3(1712.1102f, 2529.5957f, 45.56486f),
				new Vector3(1702.4541f, 2538.4058f, 45.56489f),
				new Vector3(1696.24f, 2560.7756f, 45.564888f),
				new Vector3(1766.7351f, 2547.988f, 45.565025f),
				new Vector3(1749.5205f, 2508.631f, 45.564896f),
				new Vector3(1753.8804f, 2524.8118f, 45.56507f),
				new Vector3(1715.9238f, 2500.1426f, 45.56479f),
				new Vector3(1690.2914f, 2483.2612f, 45.564896f),
				new Vector3(1720.8134f, 2491.15f, 45.564854f),
				new Vector3(1665.7518f, 2489.4268f, 45.56479f),
				new Vector3(1625.7126f, 2496.4539f, 45.564854f),
				new Vector3(1664.3231f, 2531.8582f, 45.564144f),
				new Vector3(1650.1763f, 2549.9688f, 45.564766f),
				new Vector3(1608.6503f, 2521.9998f, 45.56384f),
				new Vector3(1586.534f, 2504.934f, 45.56249f),
				new Vector3(1561.6146f, 2522.2498f, 45.56486f),
				new Vector3(1621.4462f, 2575.5925f, 45.564857f),
				new Vector3(1603.0638f, 2558.7769f, 45.564846f),
				new Vector3(1638.7228f, 2592.7598f, 45.560886f),
				new Vector3(1658.8118f, 2596.0264f, 45.559555f),
				new Vector3(1631.8971f, 2616.9587f, 45.564857f),
				new Vector3(1620.6517f, 2642.866f, 45.564854f),
				new Vector3(1663.2281f, 2630.7336f, 45.563343f),
				new Vector3(1678.4318f, 2653.6897f, 45.564632f),
				new Vector3(1709.158f, 2691.2444f, 45.572086f),
				new Vector3(1720.6143f, 2621.0574f, 45.564857f),
				new Vector3(1741.7358f, 2674.392f, 45.56442f),
				new Vector3(1768.66f, 2675.5132f, 45.56486f),
				new Vector3(1777.9004f, 2647.8394f, 45.564877f),
				new Vector3(1786.2855f, 2628.729f, 45.56503f),
				new Vector3(1767.1686f, 2624.372f, 45.565033f),
				new Vector3(1583.1646f, 2612.341f, 45.56444f),
				new Vector3(1573.8474f, 2583.2778f, 45.564884f),
				new Vector3(1717.7245f, 2598.281f, 45.564697f),
				new Vector3(1754.2584f, 2615.2869f, 45.564976f),
				new Vector3(1793.6074f, 2599.046f, 45.565025f),
				new Vector3(1812.8972f, 2594.5354f, 45.761913f),
				new Vector3(1832.4633f, 2585.8896f, 45.951893f),
				new Vector3(1785.1023f, 2558.2842f, 45.798115f),
				new Vector3(1785.9591f, 2545.3833f, 45.7981f),
				new Vector3(1826.9762f, 2655.0747f, 43.40343f),
				new Vector3(1715.3755f, 2753.847f, 43.380165f),
				new Vector3(1601.1884f, 2701.4028f, 43.39228f),
				new Vector3(1549.4519f, 2608.4333f, 43.413353f),
				new Vector3(1544.3099f, 2526.7952f, 43.410667f),
				new Vector3(1616.7936f, 2426.3743f, 43.41344f),
				new Vector3(1708.3066f, 2408.1904f, 43.41327f),
				new Vector3(1795.1326f, 2450.4368f, 43.413517f),
				new Vector3(1812.6166f, 2528.0225f, 43.41391f),
				new Vector3(1824.2874f, 2646.5679f, 43.406242f)
			}
		},
		[16] = new MapSpawnData
		{
			TeamSpawns = new TeamSpawnPoints
			{
				Team1 = new List<Vector3>
				{
					new Vector3(1097.5117f, 2408.7603f, 49.34506f),
					new Vector3(1079.95f, 2406.9907f, 49.595253f),
					new Vector3(1053.6041f, 2408.3733f, 51.423107f),
					new Vector3(1044.4904f, 2421.2798f, 52.08312f),
					new Vector3(1032.0529f, 2424.335f, 49.700397f),
					new Vector3(1013.5193f, 2423.569f, 49.856113f),
					new Vector3(992.39886f, 2416.5574f, 51.112564f),
					new Vector3(971.41473f, 2409.8813f, 51.874733f),
					new Vector3(948.02576f, 2402.4045f, 51.32325f),
					new Vector3(921.8818f, 2396.497f, 51.434067f),
					new Vector3(910.30646f, 2379.4736f, 50.924896f),
					new Vector3(906.3933f, 2363.9216f, 51.502495f),
					new Vector3(1108.7612f, 2428.2476f, 51.610016f),
					new Vector3(1131.0227f, 2427.3804f, 51.727905f),
					new Vector3(1009.3112f, 2396.9478f, 51.058174f),
					new Vector3(984.686f, 2369.5806f, 51.835827f),
					new Vector3(986.4739f, 2361.0662f, 51.468918f),
					new Vector3(993.53864f, 2423.743f, 49.750633f),
					new Vector3(1084.8092f, 2407.4836f, 49.532986f),
					new Vector3(1062.1212f, 2400.2107f, 51.473217f)
				},
				Team2 = new List<Vector3>
				{
					new Vector3(1027.4539f, 2264.0325f, 44.511074f),
					new Vector3(1030.8032f, 2256.9272f, 44.32222f),
					new Vector3(1037.2601f, 2263.464f, 43.850006f),
					new Vector3(1041.3517f, 2257.5332f, 43.852818f),
					new Vector3(1047.1926f, 2264.189f, 44.186f),
					new Vector3(1050.6776f, 2257.7847f, 45.159584f),
					new Vector3(1056.512f, 2263.6223f, 44.758923f),
					new Vector3(1061.6761f, 2257.9436f, 45.626972f),
					new Vector3(1066.474f, 2262.5898f, 44.61838f),
					new Vector3(1072.658f, 2257.612f, 44.518276f),
					new Vector3(1079.7175f, 2263.2961f, 44.790703f),
					new Vector3(1081.5065f, 2256.9849f, 44.851814f),
					new Vector3(1088.1757f, 2262.832f, 44.94817f),
					new Vector3(1091.8483f, 2256.272f, 45.72687f),
					new Vector3(1086.9602f, 2250.917f, 45.279808f),
					new Vector3(1080.9734f, 2248.0454f, 45.087997f),
					new Vector3(1088.4913f, 2246.0469f, 44.7623f),
					new Vector3(1077.3744f, 2245.8916f, 44.531075f),
					new Vector3(1068.4148f, 2247.9016f, 44.84799f),
					new Vector3(1070.4413f, 2240.1458f, 44.261272f)
				}
			},
			FreeForAllSpawns = new List<Vector3>
			{
				new Vector3(1160.6498f, 2355.9058f, 57.7684f),
				new Vector3(1161.4257f, 2393.3901f, 57.843662f),
				new Vector3(1099.6515f, 2239.5896f, 47.13108f),
				new Vector3(1156.3813f, 2440.3723f, 55.812866f),
				new Vector3(1139.5292f, 2456.1006f, 53.852947f),
				new Vector3(1072.142f, 2239.5164f, 44.295013f),
				new Vector3(1121.5559f, 2417.2617f, 54.258846f),
				new Vector3(1102.8969f, 2402.2078f, 50.154762f),
				new Vector3(1053.5835f, 2423.6123f, 50.002167f),
				new Vector3(1056.0405f, 2388.0837f, 50.816254f),
				new Vector3(1066.1418f, 2241.623f, 44.177326f),
				new Vector3(1104.2957f, 2355.2173f, 47.75363f),
				new Vector3(1064.416f, 2354.4873f, 44.444218f),
				new Vector3(1041.601f, 2346.13f, 46.728973f),
				new Vector3(1052.9485f, 2244.1536f, 44.774654f),
				new Vector3(1028.7362f, 2365.293f, 48.86996f),
				new Vector3(1057.8159f, 2378.506f, 45.21133f),
				new Vector3(1087.2662f, 2374.5886f, 45.065357f),
				new Vector3(1024.8132f, 2238.7f, 44.701054f),
				new Vector3(1113.5999f, 2335.994f, 49.534775f),
				new Vector3(1015.43445f, 2254.1182f, 44.928963f),
				new Vector3(1093.1152f, 2325.5627f, 45.826935f),
				new Vector3(1010.5316f, 2326.1782f, 46.12721f),
				new Vector3(1004.69446f, 2261.1482f, 47.184704f),
				new Vector3(993.08496f, 2341.4702f, 50.907024f),
				new Vector3(997.0883f, 2266.5884f, 48.377438f),
				new Vector3(978.8272f, 2364.9011f, 51.69771f),
				new Vector3(996.79614f, 2271.9585f, 48.93643f),
				new Vector3(967.1073f, 2348.2695f, 48.762222f),
				new Vector3(1011.5849f, 2280.7236f, 49.63105f),
				new Vector3(954.9013f, 2318.3672f, 47.709084f),
				new Vector3(941.68146f, 2294.7668f, 44.66603f),
				new Vector3(975.8708f, 2275.12f, 48.709976f),
				new Vector3(1044.6039f, 2281.3386f, 49.63288f),
				new Vector3(1014.52545f, 2251.5188f, 45.173088f),
				new Vector3(1049.1357f, 2266.1807f, 44.532852f),
				new Vector3(1062.2548f, 2280.474f, 49.575752f),
				new Vector3(1100.2911f, 2241.1548f, 47.801926f),
				new Vector3(1108.39f, 2281.7405f, 49.432278f),
				new Vector3(1035.2836f, 2241.725f, 44.223053f),
				new Vector3(996.3568f, 2225.0002f, 48.722523f),
				new Vector3(1141.0399f, 2324.4883f, 50.931534f),
				new Vector3(1032.9277f, 2224.9504f, 49.138508f),
				new Vector3(1070.1346f, 2210.526f, 46.46717f),
				new Vector3(1138.8655f, 2361.1748f, 52.302597f),
				new Vector3(1089.3379f, 2231.4585f, 49.544777f),
				new Vector3(1138.5934f, 2416.3127f, 50.20344f),
				new Vector3(1119.1116f, 2230.0393f, 49.147625f),
				new Vector3(1111.5865f, 2257.695f, 49.893486f),
				new Vector3(1125.5266f, 2296.63f, 48.94093f),
				new Vector3(1093.2532f, 2333.4087f, 49.54929f),
				new Vector3(1083.1102f, 2429.6777f, 50.173916f),
				new Vector3(1125.2124f, 2366.0425f, 49.882545f),
				new Vector3(1143.7157f, 2360.9238f, 54.370956f),
				new Vector3(1037.6584f, 2358.7344f, 47.93892f),
				new Vector3(1004.5272f, 2356.678f, 51.712257f),
				new Vector3(1158.3816f, 2308.6792f, 55.97712f),
				new Vector3(996.6297f, 2388.6675f, 51.607445f),
				new Vector3(1148.2189f, 2259.6746f, 49.63227f),
				new Vector3(1105.6215f, 2235.1692f, 49.677967f),
				new Vector3(989.9985f, 2371.0732f, 51.82913f),
				new Vector3(1045.6501f, 2220.2393f, 48.531532f),
				new Vector3(985.6805f, 2340.4163f, 49.455795f),
				new Vector3(1033.2802f, 2197.5322f, 45.601185f),
				new Vector3(1108.1415f, 2196.9675f, 48.765667f),
				new Vector3(974.46625f, 2303.824f, 49.424496f),
				new Vector3(938.75415f, 2354.4607f, 47.874336f),
				new Vector3(977.78046f, 2258.0652f, 48.767548f),
				new Vector3(980.8207f, 2387.8606f, 51.299587f),
				new Vector3(1018.5398f, 2406.4233f, 54.1184f),
				new Vector3(1029.2017f, 2437.6123f, 49.55082f),
				new Vector3(1034.7277f, 2316.5317f, 44.888218f),
				new Vector3(1022.29614f, 2459.0588f, 45.19797f),
				new Vector3(1095.2999f, 2306.1487f, 45.51266f),
				new Vector3(961.0991f, 2438.0447f, 51.433235f),
				new Vector3(1043.2777f, 2302.5735f, 44.844563f),
				new Vector3(933.09076f, 2467.3628f, 50.143764f),
				new Vector3(911.7656f, 2439.8755f, 50.93257f),
				new Vector3(999.9158f, 2320.1697f, 49.562653f),
				new Vector3(881.5454f, 2409.6335f, 50.40704f),
				new Vector3(912.5185f, 2369.967f, 52.2202f),
				new Vector3(1161.025f, 2336.9985f, 57.68228f),
				new Vector3(939.81854f, 2378.7136f, 47.423023f),
				new Vector3(953.90234f, 2355.5508f, 48.686188f),
				new Vector3(1163.1709f, 2369.6199f, 57.576138f),
				new Vector3(992.43243f, 2278.686f, 49.236633f),
				new Vector3(1162.7809f, 2415.4153f, 57.779194f),
				new Vector3(999.94025f, 2381.4358f, 51.709114f),
				new Vector3(1004.4082f, 2364.8862f, 51.702316f),
				new Vector3(1051.1309f, 2336.82f, 49.625748f),
				new Vector3(1125.3387f, 2351.6355f, 49.829678f),
				new Vector3(952.74915f, 2261.5496f, 49.382717f),
				new Vector3(978.1696f, 2247.0022f, 53.53064f),
				new Vector3(1142.926f, 2469.3271f, 54.756405f),
				new Vector3(1037.4608f, 2229.48f, 49.47797f),
				new Vector3(1073.4601f, 2230.097f, 49.62288f),
				new Vector3(1028.8828f, 2438.5623f, 49.55263f),
				new Vector3(1054.801f, 2395.2107f, 53.302586f),
				new Vector3(1006.65936f, 2433.403f, 50.859936f),
				new Vector3(971.02216f, 2370.7297f, 52.530888f),
				new Vector3(989.69415f, 2415.5442f, 51.271046f),
				new Vector3(1014.4389f, 2432.5024f, 45.820374f)
			}
		}
	};

	private static AirsoftWeaponData[] WeaponModels = new AirsoftWeaponData[32]
	{
		new AirsoftWeaponData(ItemId.Revolver, 500),
		new AirsoftWeaponData(ItemId.RevolverMk2, 500),
		new AirsoftWeaponData(ItemId.NavyRevolver, 500),
		new AirsoftWeaponData(ItemId.DoubleAction, 500),
		new AirsoftWeaponData(ItemId.MarksmanPistol, 500),
		new AirsoftWeaponData(ItemId.Pistol50, 500),
		new AirsoftWeaponData(ItemId.RayPistol, 500),
		new AirsoftWeaponData(ItemId.Railgun, 500),
		new AirsoftWeaponData(ItemId.RPG, 500),
		new AirsoftWeaponData(ItemId.AssaultSMG, 500),
		new AirsoftWeaponData(ItemId.MicroSMG, 500),
		new AirsoftWeaponData(ItemId.MiniSMG, 500),
		new AirsoftWeaponData(ItemId.SMG, 500),
		new AirsoftWeaponData(ItemId.CombatPDW, 500),
		new AirsoftWeaponData(ItemId.HeavyShotgun, 500),
		new AirsoftWeaponData(ItemId.Musket, 500),
		new AirsoftWeaponData(ItemId.AssaultShotgun, 500),
		new AirsoftWeaponData(ItemId.AssaultRifle, 500),
		new AirsoftWeaponData(ItemId.AssaultRifleMk2, 500),
		new AirsoftWeaponData(ItemId.CarbineRifle, 500),
		new AirsoftWeaponData(ItemId.CarbineRifleMk2, 500),
		new AirsoftWeaponData(ItemId.SpecialCarbine, 500),
		new AirsoftWeaponData(ItemId.HeavyRifle, 500),
		new AirsoftWeaponData(ItemId.CompactRifle, 500),
		new AirsoftWeaponData(ItemId.CombatMG, 500),
		new AirsoftWeaponData(ItemId.CombatMGMk2, 500),
		new AirsoftWeaponData(ItemId.MG, 500),
		new AirsoftWeaponData(ItemId.Gusenberg, 500),
		new AirsoftWeaponData(ItemId.MarksmanRifle, 500),
		new AirsoftWeaponData(ItemId.SniperRifle, 500),
		new AirsoftWeaponData(ItemId.HeavySniper, 500),
		new AirsoftWeaponData(ItemId.HeavySniperMk2, 500)
	};

	private static AirsoftWeaponData[] GunGameWeaponModels => GangCaptureWeapons.GetGunGameWeapons();

	public static void CancelHeldForWipe(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		foreach (LobbyData value in LobbyList.Values)
		{
			if (value?.EntryHolds != null && value.EntryHolds.TryRemove(uuid, out var hold) && !(hold == Guid.Empty))
			{
				ExtPlayer player = Main.GetPlayerByUUID(uuid);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await BetEscrow.ReleaseAsync(hold, player).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelHeldForWipe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 155) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Airsoft admit rejected");
				}
			}
		}
	}

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(AirsoftPlayerData, uuid, out var _);
		}
	}

	private static bool TryGetAirsoftPlayerData(ExtPlayer player, out PlayerData data)
	{
		data = null;
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return AirsoftPlayerData.TryGetValue(playerUuid, out data);
		}
		return false;
	}

	private static bool HasAirsoftPlayerData(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return AirsoftPlayerData.ContainsKey(playerUuid);
		}
		return false;
	}

	private static int GetPlayerAirsoftTeam(ExtPlayer player)
	{
		return Main.GetSharedData(player, "PlayerAirsoftTeam", -1);
	}

	private static async Task<(bool Ok, Guid HoldId)> TryHoldLobbyEntryAsync(ExtPlayer player, int price)
	{
		if (player == null || price <= 0)
		{
			return (Ok: true, HoldId: Guid.Empty);
		}
		if (player.GetCharacterData() == null)
		{
			return (Ok: false, HoldId: Guid.Empty);
		}
		return await BetEscrow.TryHoldAsync(player, price).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool AttachLobbyHold(LobbyData lobby, int uuid, Guid holdId, ExtPlayer player)
	{
		if (lobby == null)
		{
			return false;
		}
		if (holdId == Guid.Empty)
		{
			return true;
		}
		if (lobby.EntryHolds.TryAdd(uuid, holdId))
		{
			return true;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await BetEscrow.ReleaseAsync(holdId, player).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AttachLobbyHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 221) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return false;
	}

	private static void ReleaseLobbyEntry(LobbyData lobby, ExtPlayer player)
	{
		if (lobby != null && !(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && lobby.EntryHolds.TryRemove(characterData.UUID, out var holdId) && holdId != Guid.Empty && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await BetEscrow.ReleaseAsync(holdId, player).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReleaseLobbyEntry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 238) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void ClearAirsoftEntryPending(ExtPlayer player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			sessionData.AirsoftEntryPending = false;
		}
	}

	private static bool TryClaimLobbySettle(LobbyData lobby)
	{
		if (lobby == null)
		{
			return false;
		}
		lock (lobby)
		{
			if (lobby.Settled)
			{
				return false;
			}
			lobby.Settled = true;
			lobby.SettleGen = Interlocked.Increment(ref _winGen);
			return true;
		}
	}

	private static void CreditAirsoftWin(ExtPlayer player, int lobbyId, int settleGen, int amount, string logSuffix)
	{
		if (player == null || amount <= 0 || settleGen <= 0)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uuid = characterData.UUID;
			string opKey = $"airsoft:win:{lobbyId}:{uuid}:g{settleGen}";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (!(await EconomyGrants.CreditCharacterAsync(opKey, "airsoft", "win", uuid, amount, "airsoft_win").ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write("CreditAirsoftWin rejected key=" + opKey, nLog.Type.Warn);
					}
					else
					{
						GameLog.Money("server", $"player({uuid})", amount, logSuffix);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"CreditAirsoftWin: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreditAirsoftWin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 274) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static bool BurnLobbyEntries(LobbyData lobby)
	{
		if (lobby?.EntryHolds == null)
		{
			return true;
		}
		List<Guid> list = lobby.EntryHolds.Values.Where((Guid h) => h != Guid.Empty).ToList();
		lobby.EntryHolds.Clear();
		if (list.Count == 0)
		{
			return lobby.LobbyPrice <= 0;
		}
		if (Trigger.IsOnMainThread)
		{
			bool result = true;
			{
				foreach (Guid holdId in list)
				{
					if (!DurableWorkRegistry.Enqueue($"airsoft:burn:{holdId:N}", (CancellationToken ct) => BetEscrow.BurnAsync(holdId)))
					{
						result = false;
					}
				}
				return result;
			}
		}
		return BetEscrow.TryBurnOrReleaseEach(list);
	}

	private static void RefundAllLobbyEntries(LobbyData lobby)
	{
		if (lobby?.EntryHolds != null)
		{
			List<KeyValuePair<int, Guid>> snapshot = lobby.EntryHolds.ToList();
			lobby.EntryHolds.Clear();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				foreach (KeyValuePair<int, Guid> kv in snapshot)
				{
					try
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(kv.Key);
						if (!(await BetEscrow.ReleaseAsync(kv.Value, playerByUUID).ConfigureAwait(continueOnCapturedContext: false)))
						{
							Log.Write($"RefundAllLobbyEntries failed uuid={kv.Key} hold={kv.Value}");
						}
					}
					catch
					{
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RefundAllLobbyEntries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 323) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Airsoft admit rejected");
			}
		}
	}

	public static bool IsDMPlayer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			return inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby) && LobbyList[inAirsoftLobby].LobbyMode == 6;
		}
		catch
		{
			return false;
		}
	}

	public static bool IsGunGamePlayerActive(ExtPlayer player)
	{
		try
		{
			PlayerData data;
			return player != null && TryGetAirsoftPlayerData(player, out data) && data.IsGunGamePlayer;
		}
		catch
		{
			return false;
		}
	}

	public static bool IsAirsoftCombatActive(ExtPlayer? player)
	{
		try
		{
			if (player == null)
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			if (inAirsoftLobby < 0 || !LobbyList.ContainsKey(inAirsoftLobby))
			{
				return false;
			}
			LobbyData lobbyData = LobbyList[inAirsoftLobby];
			if (lobbyData.GameStatus != 1)
			{
				return false;
			}
			int sharedData = Main.GetSharedData(player, "PlayerAirsoftTeam", -1);
			if (sharedData == 0 || sharedData == 1)
			{
				return true;
			}
			if (TryGetAirsoftPlayerData(player, out PlayerData data) && data.IsGunGamePlayer)
			{
				return true;
			}
			if (lobbyData.LobbyMode == 6)
			{
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static void RefreshCombatLevelProtection(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player?.GetCharacterData();
			if (!(player == null) && characterData != null)
			{
				bool flag = !IsAirsoftCombatActive(player) && UpdateData.IsCombatRestricted(player);
				Trigger.DamageDisable(player, flag);
				player.SetSharedData("CombatRestricted", flag);
				ClientEvents.client_combatRestricted(player, flag);
			}
		}
		catch
		{
		}
	}

	public static bool IsAirsoftMapPosition(Vector3 position)
	{
		try
		{
			foreach (MapSpawnData value in MapSpawns.Values)
			{
				foreach (Vector3 item in value.TeamSpawns.Team1)
				{
					if (position.DistanceTo(item) < 200f)
					{
						return true;
					}
				}
				foreach (Vector3 item2 in value.TeamSpawns.Team2)
				{
					if (position.DistanceTo(item2) < 200f)
					{
						return true;
					}
				}
				foreach (Vector3 freeForAllSpawn in value.FreeForAllSpawns)
				{
					if (position.DistanceTo(freeForAllSpawn) < 200f)
					{
						return true;
					}
				}
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static (int team0Count, int team1Count) GetTeamPlayersCount(int lobbyIndex)
	{
		int num = 0;
		int num2 = 0;
		if (!LobbyList.ContainsKey(lobbyIndex))
		{
			return (team0Count: 0, team1Count: 0);
		}
		foreach (ExtPlayer lobbyPlayer in LobbyList[lobbyIndex].LobbyPlayers)
		{
			if (lobbyPlayer.IsCharacterData())
			{
				switch (Main.GetSharedData(lobbyPlayer, "PlayerAirsoftTeam", -1))
				{
				case 0:
					num++;
					break;
				case 1:
					num2++;
					break;
				}
			}
		}
		return (team0Count: num, team1Count: num2);
	}

	private static Vector3? GetNextSpawnPoint(int lobbyId, int team = -1)
	{
		if (!LobbyList.ContainsKey(lobbyId))
		{
			return null;
		}
		LobbyData lobbyData = LobbyList[lobbyId];
		if (!MapSpawns.ContainsKey(lobbyData.LobbyMap))
		{
			return null;
		}
		MapSpawnData mapSpawnData = MapSpawns[lobbyData.LobbyMap];
		if (lobbyData.LobbyMode == 5 || lobbyData.LobbyMode == 6)
		{
			if (mapSpawnData.FreeForAllSpawns.Count == 0)
			{
				return null;
			}
			int index = ThreadSafeRandom.Next(0, mapSpawnData.FreeForAllSpawns.Count);
			return mapSpawnData.FreeForAllSpawns[index];
		}
		List<Vector3> list = ((team == 0) ? mapSpawnData.TeamSpawns.Team1 : mapSpawnData.TeamSpawns.Team2);
		if (list.Count == 0)
		{
			return null;
		}
		if (!lobbyData.NextSpawnIndexByMap.ContainsKey(lobbyData.LobbyMap))
		{
			lobbyData.NextSpawnIndexByMap[lobbyData.LobbyMap] = 0;
		}
		int num = lobbyData.NextSpawnIndexByMap[lobbyData.LobbyMap];
		int index2 = num % list.Count;
		num++;
		if (num >= list.Count)
		{
			num = 0;
		}
		lobbyData.NextSpawnIndexByMap[lobbyData.LobbyMap] = num;
		return list[index2];
	}

	private static Vector3? GetRandomTeamSpawnPoint(int mapId, int team)
	{
		if (!MapSpawns.ContainsKey(mapId))
		{
			return null;
		}
		MapSpawnData mapSpawnData = MapSpawns[mapId];
		List<Vector3> list = ((team == 0) ? mapSpawnData.TeamSpawns.Team1 : mapSpawnData.TeamSpawns.Team2);
		if (list.Count == 0)
		{
			return null;
		}
		return list[ThreadSafeRandom.Next(0, list.Count)];
	}

	private static bool CanDeferredAirsoftRespawn(ExtPlayer player, int lobbyId, int requiredLobbyMode)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.InAirsoftLobby != lobbyId)
			{
				return false;
			}
			if (!LobbyList.ContainsKey(lobbyId))
			{
				return false;
			}
			LobbyData lobbyData = LobbyList[lobbyId];
			if (lobbyData.GameStatus != 1)
			{
				return false;
			}
			if (!lobbyData.LobbyPlayers.Contains(player))
			{
				return false;
			}
			if (requiredLobbyMode == 5 && lobbyData.LobbyMode != 5)
			{
				return false;
			}
			if (requiredLobbyMode == 6 && lobbyData.LobbyMode != 6)
			{
				return false;
			}
			if (requiredLobbyMode == -1 && (lobbyData.LobbyMode == 5 || lobbyData.LobbyMode == 6))
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void EnsureAirsoftPlayerData(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			int playerUuid = GetPlayerUuid(player);
			if (playerUuid > 0)
			{
				AirsoftPlayerData.TryAdd(playerUuid, new PlayerData(player.Health, IsGGPlayer: false));
			}
		}
	}

	private static bool TryMarkRespawnScheduled(ExtPlayer player)
	{
		EnsureAirsoftPlayerData(player);
		if (!TryGetAirsoftPlayerData(player, out PlayerData data))
		{
			return false;
		}
		if (data.RespawnScheduled)
		{
			return false;
		}
		data.RespawnScheduled = true;
		player.SetSharedData("AirsoftWaitingRespawn", true);
		player.SetSharedData("IsDying", true);
		ClientEvents.airsoft_setWaitingRespawn(player, true);
		return true;
	}

	private static void ClearRespawnScheduled(ExtPlayer player)
	{
		if (!(player == null))
		{
			if (TryGetAirsoftPlayerData(player, out PlayerData data))
			{
				data.RespawnScheduled = false;
				data.LifeReceipt = Guid.NewGuid();
			}
			if (player.IsCharacterData())
			{
				player.SetSharedData("AirsoftWaitingRespawn", false);
				ClientEvents.airsoft_setWaitingRespawn(player, false);
			}
		}
	}

	public static bool IsAirsoftWaitingRespawn(ExtPlayer? player)
	{
		try
		{
			SessionData sessionData = player?.GetSessionData();
			if (sessionData == null || player == null)
			{
				return false;
			}
			if (sessionData.DeathData.IsDying)
			{
				return true;
			}
			PlayerData data;
			return TryGetAirsoftPlayerData(player, out data) && data.RespawnScheduled;
		}
		catch
		{
			return false;
		}
	}

	public static void ForceAirsoftClientRevive(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath))
			{
				if (sessionData.TimersData != null && sessionData.TimersData.DeathTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DeathTimer);
					sessionData.TimersData.DeathTimer = null;
				}
				sessionData.DeathData.IsDying = false;
				sessionData.DeathData.InDeath = false;
				sessionData.DeathData.IsReviving = false;
				sessionData.DeathData.TclBanIssued = false;
				sessionData.DeathData.NokHp = 100;
				characterData.IsAlive = true;
				player.SetSharedData("InDeath", false);
				player.SetSharedData("IsDying", false);
				player.SetSharedData("AirsoftWaitingRespawn", false);
				player.SetSharedData("NokHp", 100);
				ClientEvents.client_death_revive(player);
				ClientEvents.freeze(player, false);
				ClientEvents.DeathTimer(player, 0);
				Controller.SyncFromFastSlots(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceAirsoftClientRevive Exception: {arg}");
		}
	}

	private static void ScheduleArenaRespawn(ExtPlayer player, int lobbyId, int requiredLobbyMode, Action onSpawn)
	{
		if (player == null || onSpawn == null || !TryMarkRespawnScheduled(player))
		{
			return;
		}
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(1000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						if (!CanDeferredAirsoftRespawn(player2, lobbyId, requiredLobbyMode))
						{
							ClearRespawnScheduled(player2);
						}
						else
						{
							onSpawn();
							ForceAirsoftClientRevive(player2);
							ClearRespawnScheduled(player2);
							RefreshCombatLevelProtection(player2);
						}
					}
				}
				catch (Exception arg)
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player3))
					{
						ClearRespawnScheduled(player3);
					}
					Log.Write($"ScheduleArenaRespawn Exception: {arg}");
				}
			}, "ScheduleArenaRespawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 631);
		}, isnapitask: true, "ScheduleArenaRespawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 631);
	}

	private static void RestoreAppearanceAfterArena(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.UsedClothes.Clear();
				player.SetDefaultSkin();
				ClothesComponents.UpdateClothes(player, force: true);
				ClothesComponents.SyncLocalComponentClothes(player);
				ClothesComponents.BroadcastUsedClothesInRange(player);
			}
		}
	}

	private static void EjectFromVehicleIfNeeded(ExtPlayer player)
	{
		try
		{
			if (player != null && player.Exists && player.IsInVehicle)
			{
				player.WarpOutOfVehicle();
			}
		}
		catch
		{
		}
	}

	private static void SendMatchAreaLimit(ExtPlayer player, int lobbyIndex)
	{
		if (!(player == null) && player.Exists && LobbyList.ContainsKey(lobbyIndex))
		{
			int lobbyMap = LobbyList[lobbyIndex].LobbyMap;
			ClientEvents.airsoft_updateAreaLimit(player, 1, MainMapsInfo[lobbyMap].Item1.X, MainMapsInfo[lobbyMap].Item1.Y, MainMapsInfo[lobbyMap].Item1.Z, (int)MainMapsInfo[lobbyMap].Item2);
		}
	}

	private static void TeleportIntoMatch(ExtPlayer player, Vector3? spawnPos, int lobbyIndex, bool useSpawnPlayer)
	{
		if (!(spawnPos == null))
		{
			EjectFromVehicleIfNeeded(player);
			uint newDimension = (uint)(lobbyIndex + DefaultDimension);
			if (useSpawnPlayer)
			{
				TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, spawnPos, newDimension, instancedFullVoiceAndRadioReset: true);
			}
			else
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, spawnPos, newDimension, instancedFullVoiceAndRadioReset: true);
			}
			SendMatchAreaLimit(player, lobbyIndex);
			TeleportDetectMonitor.ArmServerTeleport(player);
		}
	}

	public static void FinalizeAirsoftPlayerExit(ExtPlayer player, bool teleportToExit = true)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData? sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			MarkSuppressWorldDeath(player, 4000);
			ClearRespawnScheduled(player);
			ForceAirsoftClientRevive(player);
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
			EjectFromVehicleIfNeeded(player);
			int health = 100;
			if (HasAirsoftPlayerData(player))
			{
				health = Math.Max(TryGetAirsoftPlayerData(player, out PlayerData data) ? Convert.ToInt32(data.CorrectHealth) : player.Health, 20);
			}
			AnticheatTac.SetPlayerHealth(player, health);
			AnticheatTac.SetPlayerArmor(player, 0);
			if (!teleportToExit)
			{
				return;
			}
			characterData.CurPosition = AirsoftExitPosition;
			TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, AirsoftExitPosition, 0u, instancedFullVoiceAndRadioReset: true);
			AnticheatTac.SetPlayerHealth(player, health);
			RestoreAppearanceAfterArena(player);
			int exitPlayerId = player.Value;
			int exitGen = player.SessionData?.SessionGeneration ?? 0;
			bool exitRequireGen = player.SessionData != null;
			Timers.StartOnce(250, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(exitPlayerId, exitGen, exitRequireGen, out ExtPlayer player2) && player2.IsCharacterData())
						{
							MarkSuppressWorldDeath(player2, 2500);
							ForceAirsoftClientRevive(player2);
							AnticheatTac.SetPlayerHealth(player2, health);
							RestoreAppearanceAfterArena(player2);
							ClothesComponents.BroadcastUsedClothesInRange(player2);
							ClothesComponents.SyncLocalComponentClothes(player2);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("FinalizeAirsoftPlayerExit deferred RestoreAppearanceAfterArena Exception: " + ex2.ToString());
					}
				}, "FinalizeAirsoftPlayerExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 744);
			}, isnapitask: true, "FinalizeAirsoftPlayerExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 744);
		}
		catch (Exception ex)
		{
			Log.Write("FinalizeAirsoftPlayerExit Exception: " + ex.ToString());
		}
	}

	private static void SetTeamClothes(ExtPlayer player, int team)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			bool gender = characterData.Gender;
			int drawable;
			int texture;
			int drawable2;
			int texture2;
			if (team == 0)
			{
				if (gender)
				{
					drawable = 178;
					texture = 1;
					drawable2 = 77;
					texture2 = 1;
				}
				else
				{
					drawable = 180;
					texture = 1;
					drawable2 = 79;
					texture2 = 1;
				}
			}
			else if (gender)
			{
				drawable = 178;
				texture = 2;
				drawable2 = 77;
				texture2 = 2;
			}
			else
			{
				drawable = 180;
				texture = 2;
				drawable2 = 79;
				texture2 = 2;
			}
			ClothesComponents.SetClothes(player, 11, drawable, texture);
			ClothesComponents.SetClothes(player, 4, drawable2, texture2);
			ClothesComponents.UpdateClothes(player, force: true);
			ClothesComponents.BroadcastUsedClothesInRange(player);
		}
		catch (Exception ex)
		{
			Log.Write("SetTeamClothes Exception: " + ex.ToString());
		}
	}

	public static bool IsInAirsoftMatch(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player?.GetSessionData();
			return sessionData != null && sessionData.InAirsoftLobby >= 0;
		}
		catch
		{
			return false;
		}
	}

	public static void MarkSuppressWorldDeath(ExtPlayer player, int ms = 3500)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SuppressWorldDeathUntil[player.Value] = ServerTime.NowMsk.AddMilliseconds(ms);
			}
		}
		catch
		{
		}
	}

	public static bool ShouldSuppressWorldDeath(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return false;
			}
			if (IsInAirsoftMatch(player))
			{
				return false;
			}
			if (SuppressWorldDeathUntil.TryGetValue(player.Value, out var value))
			{
				if (ServerTime.NowMsk < value)
				{
					return true;
				}
				SuppressWorldDeathUntil.TryRemove(player.Value, out var _);
			}
			if (Main.GetSharedData(player, "AirsoftWaitingRespawn", defaultValue: false))
			{
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static void ClearSuppressWorldDeath(ExtPlayer player)
	{
		if (!(player == null))
		{
			SuppressWorldDeathUntil.TryRemove(player.Value, out var _);
		}
	}

	public static void ClearDownedState(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player?.GetSessionData();
			if (sessionData != null && !(player == null))
			{
				sessionData.DeathData.InDeath = false;
				sessionData.DeathData.IsReviving = false;
				sessionData.DeathData.NokHp = 100;
				sessionData.DeathData.NokReadyAt = DateTime.MinValue;
				TimersData timersData = sessionData.TimersData;
				string text = timersData?.DeathTimer;
				if (text != null && timersData != null)
				{
					Timers.Stop(text);
					timersData.DeathTimer = null;
				}
				player.SetSharedData("InDeath", false);
				player.SetSharedData("NokHp", 100);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClearDownedState Exception: {arg}");
		}
	}

	public static void SetDyingShared(ExtPlayer player, bool dying)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData())
			{
				player.SetSharedData("IsDying", dying);
				if (!dying)
				{
					player.SetSharedData("AirsoftWaitingRespawn", false);
				}
			}
		}
		catch
		{
		}
	}

	public static void AirsoftLobbiesStartInterval()
	{
		try
		{
			if (LobbyList.Count < 1)
			{
				return;
			}
			foreach (KeyValuePair<int, LobbyData> lobby in LobbyList)
			{
				if (lobby.Value.GameStatus <= 1 && lobby.Value.GameStartSeconds > 0)
				{
					int num = ((lobby.Value.LobbyMode == 5 || lobby.Value.LobbyMode == 6) ? 2 : lobby.Value.MaxPlayers);
					if (num != lobby.Value.MaxPlayers && lobby.Value.LobbyPlayers.Count >= num)
					{
						lobby.Value.GameStartSeconds--;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AirsoftLobbiesStartInterval Exception: " + ex.ToString());
		}
	}

	[CustomEvent("UpdateServerPlayersInLobbyMenuList")]
	public static void RemoteEvent_UpdateServerPlayersInLobbyMenuList(ExtPlayer player, int state)
	{
		if (!InboundArgs.UpdateServerPlayersInLobbyMenuListArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (player.IsCharacterData())
			{
				if (state == 1 && !PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Add(player);
				}
				else if (state == 2 && PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateServerPlayersInLobbyMenuList Exception: " + ex.ToString());
		}
	}

	public static void LoadAirsoftLobbyList(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				if (!FunctionsAccess.IsWorking("LoadAirsoftLobbyList"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				}
				else if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
				}
				else if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					ClientEvents.airsoft_lobbyMenuHandler(player, 1, EventJson.Of(LobbyList.Values), "airsoft");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadAirsoftLobbyList Exception: " + ex.ToString());
		}
	}

	[CustomEvent("airsoft_createLobby_server")]
	public static void RemoteEvent_airsoft_createLobby_server(ExtPlayer player, string lobby_name, int lobby_price, string lobby_password, int lobby_mode, int lobby_weapon, int lobby_map)
	{
		if (!InboundArgs.airsoft_createLobby_serverArgs.TryParse(new object[6] { lobby_name, lobby_price, lobby_password, lobby_mode, lobby_weapon, lobby_map }, out var dto, out var _))
		{
			return;
		}
		lobby_name = dto.A0;
		lobby_price = dto.A1;
		lobby_password = dto.A2;
		lobby_mode = dto.A3;
		lobby_weapon = dto.A4;
		lobby_map = dto.A5;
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
			if (!FunctionsAccess.IsWorking("airsoft_createLobby_server"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (lobby_price < 0 || lobby_price > 10000000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная цена лобби", 3000);
				}
				else if (lobby_map == 4 && lobby_mode != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Map1x1only), 3000);
				}
				else
				{
					if (sessionData.AirsoftEntryPending)
					{
						return;
					}
					if (LobbyList.ContainsKey(player.Value))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyAlreadyCreated), 3000);
						return;
					}
					if (sessionData.InAirsoftLobby >= 0)
					{
						LeaveLobbyFunction(player);
					}
					if (characterData.Money < lobby_price)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNeedMoney, lobby_price), 3000);
						return;
					}
					int num = 2;
					switch (lobby_mode)
					{
					case 2:
						num = 4;
						break;
					case 3:
						num = 6;
						break;
					case 4:
						num = 10;
						break;
					case 5:
						num = 100;
						break;
					case 6:
						num = 100;
						break;
					}
					if (lobby_password == null || lobby_password.Length < 1)
					{
						lobby_password = "0";
					}
					string name = ((lobby_name.Length < 1) ? player.Name.Split("_")[0] : lobby_name);
					LobbyList.Add(player.Value, new LobbyData(player.Value, name, lobby_price, lobby_password, lobby_mode, lobby_weapon, lobby_map, num));
					sessionData.AirsoftEntryPending = true;
					ExtPlayer playerRef = player;
					int lobbyKey = player.Value;
					int priceRef = lobby_price;
					int modeRef = lobby_mode;
					int maxPlayersRef = num;
					int uuidRef = characterData.UUID;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						Guid holdId = Guid.Empty;
						try
						{
							(bool, Guid) tuple = await TryHoldLobbyEntryAsync(playerRef, priceRef).ConfigureAwait(continueOnCapturedContext: false);
							bool item = tuple.Item1;
							Guid item2 = tuple.Item2;
							holdId = item2;
							if (!item)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									LobbyList.Remove(lobbyKey);
									ClearAirsoftEntryPending(playerRef);
									Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNeedMoney, priceRef), 3000);
								}, "RemoteEvent_airsoft_createLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2169).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								try
								{
									if (!LobbyList.TryGetValue(lobbyKey, out LobbyData value) || value == null)
									{
										if (holdId != Guid.Empty)
										{
											Guid releaseHold = holdId;
											if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
											{
												try
												{
													await BetEscrow.ReleaseAsync(releaseHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
												}
												catch
												{
												}
											}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_airsoft_createLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2188) != TaskQueueAdmitResult.Accepted)
											{
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
											}
										}
									}
									else if (!AttachLobbyHold(value, uuidRef, holdId, playerRef))
									{
										LobbyList.Remove(lobbyKey);
										Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNeedMoney, priceRef), 3000);
									}
									else
									{
										holdId = Guid.Empty;
										GameLog.Money($"player({uuidRef})", "server", priceRef, $"createLobby({maxPlayersRef})");
										value.LobbyPlayers.Add(playerRef);
										UpdateLobbyList();
										if (modeRef == 6)
										{
											value.GameStartSeconds = 30;
										}
										else if (modeRef == 5)
										{
											value.GameStartSeconds = 60;
										}
										if (modeRef != 5 && modeRef != 6)
										{
											value.GameFinalReward = priceRef * 2;
										}
										SessionData sessionData2 = playerRef.GetSessionData();
										if (sessionData2 != null)
										{
											sessionData2.InAirsoftLobby = lobbyKey;
										}
										ClientEvents.airsoft_updateAirsoftLobbyValue(playerRef, lobbyKey);
										Notify.Send(playerRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyCreated), 3000);
										ClientEvents.airsoft_lobbyMenuHandler(playerRef, 3, EventJson.Of(new int[3]
										{
											value.LobbyPlayers.Count,
											(modeRef == 5 || modeRef == 6) ? 2 : maxPlayersRef,
											value.MaxPlayers
										}), "airsoft", value.GameStartSeconds);
									}
								}
								finally
								{
									ClearAirsoftEntryPending(playerRef);
								}
							}, "RemoteEvent_airsoft_createLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2179).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"airsoft_createLobby_server hold: {arg}");
							if (holdId != Guid.Empty)
							{
								try
								{
									await BetEscrow.ReleaseAsync(holdId, playerRef).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								LobbyList.Remove(lobbyKey);
								ClearAirsoftEntryPending(playerRef);
							}, "RemoteEvent_airsoft_createLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2249).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_airsoft_createLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2160) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Airsoft admit rejected");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("airsoft_createLobby_server Exception: " + ex.ToString());
		}
	}

	private static bool FinishAirsoftJoinAfterHold(ExtPlayer player, int index, int uuid, Guid holdId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				ReleaseOrphanHold();
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				ReleaseOrphanHold();
				return false;
			}
			if (!LobbyList.TryGetValue(index, out LobbyData value) || value == null)
			{
				ReleaseOrphanHold();
				return false;
			}
			if (value.LobbyPlayers.Count >= value.MaxPlayers)
			{
				ReleaseOrphanHold();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyFilled), 3000);
				return false;
			}
			if (!AttachLobbyHold(value, uuid, holdId, player))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ToEnterNeedMoney, value.LobbyPrice), 1500);
				return false;
			}
			holdId = Guid.Empty;
			bool flag = value.GameStatus != 0;
			bool flag2 = value.LobbyMode != 5 && value.LobbyMode != 6;
			GameLog.Money($"player({characterData.UUID})", "server", LobbyList[index].LobbyPrice, "joinLobby");
			LobbyList[index].LobbyPlayers.Add(player);
			sessionData.InAirsoftLobby = index;
			ClientEvents.airsoft_updateAirsoftLobbyValue(player, sessionData.InAirsoftLobby);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyConnected), 3000);
			if (flag)
			{
				if (LobbyList[index].LobbyMode == 5 && LobbyList[index].GameStatus == 1)
				{
					if (!player.HasSharedData("weaponLevel"))
					{
						player.SetSharedData("weaponLevel", 0);
					}
					Vector3 nextSpawnPoint = GetNextSpawnPoint(index);
					TeleportIntoMatch(player, nextSpawnPoint, index, useSpawnPlayer: true);
					AnticheatTac.SetPlayerHealth(player, 100);
					AnticheatTac.SetPlayerArmor(player, 0);
					GiveGun(player, GunGameWeaponModels[Convert.ToInt32(Main.GetSharedData(player, "weaponLevel", 0))]);
					if (!HasAirsoftPlayerData(player))
					{
						AirsoftPlayerData.TryAdd(GetPlayerUuid(player), new PlayerData(player.Health, IsGGPlayer: true));
					}
					else
					{
						if (TryGetAirsoftPlayerData(player, out PlayerData data))
						{
							data.CorrectHealth = player.Health;
						}
						if (TryGetAirsoftPlayerData(player, out PlayerData data2))
						{
							data2.IsGunGamePlayer = true;
						}
					}
					RefreshCombatLevelProtection(player);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.ItemsUseAsync(player, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAirsoftJoinAfterHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2351) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					ClientEvents.airsoft_lobbyMenuHandler(player, 2);
					ClientEvents.airsoft_updateStats_client(player, 2);
					ClientEvents.airsoft_updateStats_client(player, 3, 900);
					CreateSpawnMarkersForPlayer(player, index);
					SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
				}
				else if (LobbyList[index].LobbyMode == 6 && LobbyList[index].GameStatus == 1)
				{
					Vector3 nextSpawnPoint2 = GetNextSpawnPoint(index);
					TeleportIntoMatch(player, nextSpawnPoint2, index, useSpawnPlayer: true);
					PlayerData data3;
					if (!HasAirsoftPlayerData(player))
					{
						AirsoftPlayerData.TryAdd(GetPlayerUuid(player), new PlayerData(player.Health, IsGGPlayer: false));
					}
					else if (TryGetAirsoftPlayerData(player, out data3))
					{
						data3.CorrectHealth = player.Health;
					}
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.ItemsUseAsync(player, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAirsoftJoinAfterHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2377) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					player.SetSharedData("killsWeapon", 0);
					AnticheatTac.SetPlayerHealth(player, 100);
					AnticheatTac.SetPlayerArmor(player, 0);
					if (!LobbyList[index].GunGameTop.ContainsKey(player.Name))
					{
						LobbyList[index].GunGameTop.Add(player.Name, 0);
					}
					GiveGun(player, WeaponModels[LobbyList[index].LobbyWeapon]);
					ClientEvents.airsoft_lobbyMenuHandler(player, 2);
					ClientEvents.airsoft_updateStats_client(player, 5);
					ClientEvents.airsoft_updateStats_client(player, 3, 900);
					CreateSpawnMarkersForPlayer(player, index);
					SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
					RefreshCombatLevelProtection(player);
				}
				else if (flag2 && LobbyList[index].GameStatus == 1)
				{
					(int team0Count, int team1Count) teamPlayersCount = GetTeamPlayersCount(index);
					int item = teamPlayersCount.team0Count;
					int item2 = teamPlayersCount.team1Count;
					int num = ((item > item2) ? 1 : 0);
					player.SetSharedData("PlayerAirsoftTeam", num);
					SetTeamClothes(player, num);
					if (LobbyList[index].LobbyMap == 5)
					{
						switch (num)
						{
						case 0:
							player.setSkin(PedHash.Zombie01);
							break;
						case 1:
							player.setSkin(PedHash.Cop01SMY);
							break;
						}
					}
					else if (LobbyList[index].LobbyMap == 15)
					{
						switch (num)
						{
						case 0:
							player.setSkin(PedHash.Swat01SMY);
							break;
						case 1:
							player.setSkin(PedHash.Prisoner01SMY);
							break;
						}
					}
					Vector3 randomTeamSpawnPoint = GetRandomTeamSpawnPoint(LobbyList[index].LobbyMap, num);
					TeleportIntoMatch(player, randomTeamSpawnPoint, index, useSpawnPlayer: true);
					PlayerData data4;
					if (!HasAirsoftPlayerData(player))
					{
						AirsoftPlayerData.TryAdd(GetPlayerUuid(player), new PlayerData(player.Health, IsGGPlayer: false));
					}
					else if (TryGetAirsoftPlayerData(player, out data4))
					{
						data4.CorrectHealth = player.Health;
					}
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.ItemsUseAsync(player, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAirsoftJoinAfterHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2430) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					AnticheatTac.SetPlayerHealth(player, 100);
					AnticheatTac.SetPlayerArmor(player, 0);
					GiveGun(player, WeaponModels[LobbyList[index].LobbyWeapon]);
					ClientEvents.airsoft_lobbyMenuHandler(player, 2);
					ClientEvents.airsoft_updateStats_client(player, 1, LobbyList[index].GameScore[0], LobbyList[index].GameScore[1]);
					int num2 = 300000;
					if (LobbyList[index].LobbyMode >= 2)
					{
						num2 = 600000;
					}
					ClientEvents.airsoft_updateStats_client(player, 3, num2 / 1000);
					if (LobbyList[index].LobbyMode >= 2)
					{
						SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.MatchOk, num + 1));
					}
					else
					{
						SendTextInfoForPlayer(player, "Матч начался.");
					}
					CreateSpawnMarkersForPlayer(player, index);
					SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
					RefreshCombatLevelProtection(player);
				}
			}
			else if (LobbyList[index].LobbyMode == 5 || LobbyList[index].LobbyMode == 6)
			{
				LobbyList[index].GameFinalReward += LobbyList[index].LobbyPrice;
				if (LobbyList[index].LobbyPlayers.Count == 2)
				{
					string lobbyGameTimer = LobbyList[index].LobbyGameTimer;
					if (lobbyGameTimer != null)
					{
						Timers.Stop(lobbyGameTimer);
					}
					int interval = ((LobbyList[index].LobbyMode == 6) ? 30000 : 60000);
					if (LobbyList[index].LobbyMode == 6)
					{
						LobbyList[index].GameStartSeconds = 30;
					}
					else if (LobbyList[index].LobbyMode == 5)
					{
						LobbyList[index].GameStartSeconds = 60;
					}
					LobbyList[index].LobbyGameTimer = Timers.StartOnce($"LobbyGameTimer_{index}", interval, () =>
					{
						LobbyGameTimerFunction(index);
					}, isnapitask: true);
					foreach (ExtPlayer lobbyPlayer in LobbyList[index].LobbyPlayers)
					{
						if (lobbyPlayer.IsCharacterData())
						{
							ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer, 5, EventJson.Of(new int[3]
							{
								LobbyList[index].LobbyPlayers.Count,
								(LobbyList[index].LobbyMode == 5 || LobbyList[index].LobbyMode == 6) ? 2 : LobbyList[index].MaxPlayers,
								LobbyList[index].MaxPlayers
							}));
							DataName dataName = ((LobbyList[index].LobbyMode == 6) ? DataName.MinLobbyOkDM : DataName.MinLobbyOk);
							Notify.Send(lobbyPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, dataName), 10000);
						}
					}
				}
				foreach (ExtPlayer lobbyPlayer2 in LobbyList[index].LobbyPlayers)
				{
					if (lobbyPlayer2.IsCharacterData())
					{
						int value2;
						if (LobbyList[index].LobbyMode == 6)
						{
							value2 = 30;
						}
						else
						{
							value2 = ((LobbyList[index].LobbyMode == 5) ? 60 : LobbyList[index].GameStartSeconds);
						}
						ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer2, 3, EventJson.Of(new int[3]
						{
							LobbyList[index].LobbyPlayers.Count,
							(LobbyList[index].LobbyMode == 5 || LobbyList[index].LobbyMode == 6) ? 2 : LobbyList[index].MaxPlayers,
							LobbyList[index].MaxPlayers
						}), "airsoft", value2);
					}
				}
			}
			else if (LobbyList.ContainsKey(index) && LobbyList[index].LobbyMode != 5 && LobbyList[index].LobbyMode != 6 && LobbyList[index].LobbyPlayers.Count >= LobbyList[index].MaxPlayers)
			{
				LobbyList[index].GameStatus = 1;
				int num3 = 0;
				string lobbyGameTimer2 = LobbyList[index].LobbyGameTimer;
				if (lobbyGameTimer2 != null)
				{
					Timers.Stop(lobbyGameTimer2);
				}
				int num4 = 300000;
				if (LobbyList[index].LobbyMode >= 2)
				{
					num4 = 600000;
				}
				LobbyList[index].LobbyGameTimer = Timers.StartOnce($"LobbyGameTimer_{index}", num4, () =>
				{
					LobbyGameTimerFunction(index);
				}, isnapitask: true);
				foreach (ExtPlayer foreachPlayer in LobbyList[index].LobbyPlayers)
				{
					if (!foreachPlayer.IsCharacterData())
					{
						continue;
					}
					foreachPlayer.SetSharedData("PlayerAirsoftTeam", num3);
					SetTeamClothes(foreachPlayer, num3);
					if (LobbyList[index].LobbyMap == 5)
					{
						switch (num3)
						{
						case 0:
							foreachPlayer.setSkin(PedHash.Zombie01);
							break;
						case 1:
							foreachPlayer.setSkin(PedHash.Cop01SMY);
							break;
						}
					}
					else if (LobbyList[index].LobbyMap == 15)
					{
						switch (num3)
						{
						case 0:
							foreachPlayer.setSkin(PedHash.Swat01SMY);
							break;
						case 1:
							foreachPlayer.setSkin(PedHash.Prisoner01SMY);
							break;
						}
					}
					Vector3 randomTeamSpawnPoint2 = GetRandomTeamSpawnPoint(LobbyList[index].LobbyMap, num3);
					TeleportIntoMatch(foreachPlayer, randomTeamSpawnPoint2, index, useSpawnPlayer: false);
					PlayerData data5;
					if (!HasAirsoftPlayerData(foreachPlayer))
					{
						AirsoftPlayerData.TryAdd(GetPlayerUuid(foreachPlayer), new PlayerData(foreachPlayer.Health, IsGGPlayer: false));
					}
					else if (TryGetAirsoftPlayerData(foreachPlayer, out data5))
					{
						data5.CorrectHealth = foreachPlayer.Health;
					}
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.ItemsUseAsync(foreachPlayer, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAirsoftJoinAfterHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2544) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Airsoft admit rejected");
					}
					AnticheatTac.SetPlayerHealth(foreachPlayer, 100);
					AnticheatTac.SetPlayerArmor(foreachPlayer, 0);
					NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(foreachPlayer, persistSql: false, notifyClient: true);
					GiveGun(foreachPlayer, WeaponModels[LobbyList[index].LobbyWeapon]);
					ClientEvents.airsoft_lobbyMenuHandler(foreachPlayer, 2);
					ClientEvents.airsoft_updateStats_client(foreachPlayer, 1, 0, 0);
					ClientEvents.airsoft_updateStats_client(foreachPlayer, 3, num4 / 1000);
					if (LobbyList[index].LobbyMode >= 2)
					{
						SendTextInfoForPlayer(foreachPlayer, LangFunc.GetText(LangType.Ru, DataName.MatchOk, num3 + 1));
					}
					else
					{
						SendTextInfoForPlayer(foreachPlayer, "Матч начался.");
					}
					CreateSpawnMarkersForPlayer(foreachPlayer, index);
					SendTextInfoForPlayer(foreachPlayer, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
					RefreshCombatLevelProtection(foreachPlayer);
					num3 = ((num3 == 0) ? 1 : 0);
				}
			}
			else
			{
				foreach (ExtPlayer lobbyPlayer3 in LobbyList[index].LobbyPlayers)
				{
					if (lobbyPlayer3.IsCharacterData())
					{
						ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer3, 5, EventJson.Of(new int[3]
						{
							LobbyList[index].LobbyPlayers.Count,
							(LobbyList[index].LobbyMode == 5) ? 2 : LobbyList[index].MaxPlayers,
							LobbyList[index].MaxPlayers
						}));
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FinishAirsoftJoinAfterHold Exception: {arg}");
			return true;
		}
		return true;
		void ReleaseOrphanHold()
		{
			if (!(holdId == Guid.Empty))
			{
				Guid releaseHold = holdId;
				holdId = Guid.Empty;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await BetEscrow.ReleaseAsync(releaseHold, player).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAirsoftJoinAfterHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2274) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
	}

	[CustomEvent("airsoft_joinLobby_server")]
	public static void RemoteEvent_airsoft_joinLobby_server(ExtPlayer player, int index, string password)
	{
		if (!InboundArgs.airsoft_joinLobby_serverArgs.TryParse(new object[2] { index, password }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		password = dto.A1;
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
			if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (!LobbyList.ContainsKey(index))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNotFound), 3000);
					return;
				}
				if (sessionData.InAirsoftLobby >= 0 && sessionData.InAirsoftLobby == index)
				{
					int value;
					if (LobbyList[index].LobbyMode == 6)
					{
						value = 30;
					}
					else
					{
						value = ((LobbyList[index].LobbyMode == 5) ? 60 : LobbyList[index].GameStartSeconds);
					}
					ClientEvents.airsoft_lobbyMenuHandler(player, 3, EventJson.Of(new int[3]
					{
						LobbyList[index].LobbyPlayers.Count,
						(LobbyList[index].LobbyMode == 5 || LobbyList[index].LobbyMode == 6) ? 2 : LobbyList[index].MaxPlayers,
						LobbyList[index].MaxPlayers
					}), "airsoft", value);
					return;
				}
				if (sessionData.InAirsoftLobby >= 0)
				{
					LeaveLobbyFunction(player);
				}
				bool flag = LobbyList[index].GameStatus != 0;
				bool flag2 = LobbyList[index].LobbyPassword == null || LobbyList[index].LobbyPassword == "0" || LobbyList[index].LobbyPassword == password;
				bool flag3 = LobbyList[index].LobbyMode != 5 && LobbyList[index].LobbyMode != 6;
				if (flag)
				{
					if (!flag2)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyIncorrectPassowrd), 3000);
						return;
					}
					if (flag3)
					{
						(int team0Count, int team1Count) teamPlayersCount = GetTeamPlayersCount(index);
						int item = teamPlayersCount.team0Count;
						int item2 = teamPlayersCount.team1Count;
						int num = LobbyList[index].MaxPlayers / 2;
						if (item >= num && item2 >= num)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyFilled), 3000);
							return;
						}
					}
				}
				else if (LobbyList[index].LobbyPassword != null && LobbyList[index].LobbyPassword != password)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyIncorrectPassowrd), 3000);
					return;
				}
				if (LobbyList[index].LobbyPlayers.Count >= LobbyList[index].MaxPlayers)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyFilled), 3000);
				}
				else if (LobbyList[index].LobbyPrice < 0 || LobbyList[index].LobbyPrice > 10000000)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNotFound), 3000);
				}
				else if (!sessionData.AirsoftEntryPending)
				{
					sessionData.AirsoftEntryPending = true;
					ExtPlayer playerRef = player;
					int indexRef = index;
					int uuidRef = characterData.UUID;
					int joinPrice = LobbyList[index].LobbyPrice;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						Guid holdId = Guid.Empty;
						try
						{
							(bool, Guid) tuple = await TryHoldLobbyEntryAsync(playerRef, joinPrice).ConfigureAwait(continueOnCapturedContext: false);
							bool item3 = tuple.Item1;
							Guid item4 = tuple.Item2;
							holdId = item4;
							if (!item3)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ClearAirsoftEntryPending(playerRef);
									Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ToEnterNeedMoney, joinPrice), 1500);
								}, "RemoteEvent_airsoft_joinLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2721).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								try
								{
									FinishAirsoftJoinAfterHold(playerRef, indexRef, uuidRef, holdId);
									holdId = Guid.Empty;
								}
								finally
								{
									ClearAirsoftEntryPending(playerRef);
								}
							}, "RemoteEvent_airsoft_joinLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2730).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"airsoft_joinLobby_server hold: {arg}");
							if (holdId != Guid.Empty)
							{
								try
								{
									await BetEscrow.ReleaseAsync(holdId, playerRef).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								ClearAirsoftEntryPending(playerRef);
							}, "RemoteEvent_airsoft_joinLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2751).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_airsoft_joinLobby_server", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 2712) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("airsoft_joinLobby_server Exception: " + ex.ToString());
		}
	}

	[CustomEvent("airsoft_respawnPlayer")]
	public static void RemoteEvent_airsoft_respawnPlayer(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || IsAirsoftWaitingRespawn(player))
			{
				return;
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			if (inAirsoftLobby < 0 || !LobbyList.ContainsKey(inAirsoftLobby) || !LobbyList[inAirsoftLobby].LobbyPlayers.Contains(player))
			{
				return;
			}
			if (LobbyList[inAirsoftLobby].LobbyMode != 5 && LobbyList[inAirsoftLobby].LobbyMode != 6)
			{
				int sharedData = Main.GetSharedData(player, "PlayerAirsoftTeam", -1);
				Vector3 randomTeamSpawnPoint = GetRandomTeamSpawnPoint(LobbyList[inAirsoftLobby].LobbyMap, sharedData);
				if (randomTeamSpawnPoint == null)
				{
					return;
				}
				EjectFromVehicleIfNeeded(player);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, randomTeamSpawnPoint, UpdateData.GetPlayerDimension(player), instancedFullVoiceAndRadioReset: false);
				TeleportDetectMonitor.ArmServerTeleport(player);
				if (sharedData >= 0)
				{
					SetTeamClothes(player, sharedData);
				}
				CreateSpawnMarkersForPlayer(player, inAirsoftLobby);
			}
			else if (LobbyList[inAirsoftLobby].LobbyMode == 5)
			{
				Vector3 nextSpawnPoint = GetNextSpawnPoint(inAirsoftLobby);
				if (nextSpawnPoint == null)
				{
					return;
				}
				EjectFromVehicleIfNeeded(player);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, nextSpawnPoint, UpdateData.GetPlayerDimension(player), instancedFullVoiceAndRadioReset: false);
				TeleportDetectMonitor.ArmServerTeleport(player);
				CreateSpawnMarkersForPlayer(player, inAirsoftLobby);
			}
			else if (LobbyList[inAirsoftLobby].LobbyMode == 6)
			{
				Vector3 nextSpawnPoint2 = GetNextSpawnPoint(inAirsoftLobby);
				if (nextSpawnPoint2 == null)
				{
					return;
				}
				EjectFromVehicleIfNeeded(player);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, nextSpawnPoint2, (uint)(inAirsoftLobby + DefaultDimension), instancedFullVoiceAndRadioReset: false);
				TeleportDetectMonitor.ArmServerTeleport(player);
				AnticheatTac.SetPlayerHealth(player, 100);
				AnticheatTac.SetPlayerArmor(player, 0);
				NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
				GiveGun(player, WeaponModels[LobbyList[inAirsoftLobby].LobbyWeapon]);
				CreateSpawnMarkersForPlayer(player, inAirsoftLobby);
			}
			RefreshCombatLevelProtection(player);
		}
		catch (Exception ex)
		{
			Log.Write("airsoft_respawnPlayer Exception: " + ex.ToString());
		}
	}

	public static void DeathCheck(ExtPlayer player, ExtPlayer? killer, uint weapon, bool isHeadshot = false)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			ClearDownedState(player);
			sessionData.DeathData.IsDying = true;
			try
			{
				AnticheatTac.SetPlayerHealth(player, 0);
			}
			catch
			{
			}
			player.SetSharedData("IsDying", true);
			player.SetSharedData("AirsoftWaitingRespawn", true);
			ClientEvents.airsoft_setWaitingRespawn(player, true);
			EnsureAirsoftPlayerData(player);
			int lobbyId = sessionData.InAirsoftLobby;
			LobbyData lobbyData;
			int num;
			if (LobbyList.ContainsKey(lobbyId))
			{
				lobbyData = LobbyList[lobbyId];
				if (killer != null && killer != player && killer.IsCharacterData())
				{
					SessionData sessionData2 = killer.GetSessionData();
					if (sessionData2 != null && sessionData2.InAirsoftLobby == lobbyId && !sessionData2.DeathData.InDeath && !sessionData2.DeathData.IsDying && lobbyData.GameStatus == 1 && lobbyData.LobbyPlayers.Contains(player) && lobbyData.LobbyPlayers.Contains(killer) && player.Dimension == (uint)(lobbyId + DefaultDimension))
					{
						num = ((killer.Dimension == player.Dimension) ? 1 : 0);
						goto IL_018b;
					}
				}
				num = 0;
				goto IL_018b;
			}
			LeaveLobbyFunction(player);
			return;
			IL_018b:
			bool flag = (byte)num != 0;
			if (flag)
			{
				bool flag2 = lobbyData.LobbyMode == 5 || lobbyData.LobbyMode == 6;
				if (!flag2)
				{
					int playerAirsoftTeam = GetPlayerAirsoftTeam(player);
					bool flag3 = (uint)playerAirsoftTeam <= 1u;
					bool flag4 = flag3;
					if (flag4)
					{
						int playerAirsoftTeam2 = GetPlayerAirsoftTeam(killer);
						bool flag5 = (uint)playerAirsoftTeam2 <= 1u;
						flag4 = flag5;
					}
					flag2 = flag4 && GetPlayerAirsoftTeam(player) != GetPlayerAirsoftTeam(killer);
				}
				flag = flag2;
			}
			if (flag && NeptuneEvo.Fractions.Progress.Repository.Branch(killer.GetFractionId()) == "police" && TryGetAirsoftPlayerData(player, out PlayerData data))
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(killer, "arena_kill", 1, $"arena:{data.LifeReceipt:N}");
			}
			foreach (ExtPlayer lobbyPlayer in LobbyList[lobbyId].LobbyPlayers)
			{
				CharacterData characterData = lobbyPlayer.GetCharacterData();
				if (characterData != null && characterData.AdminLVL < 1)
				{
					Admin.SendKillLog(lobbyPlayer, killer, player, weapon, isHeadshot);
				}
			}
			if (LobbyList[lobbyId].LobbyMode == 5 && LobbyList[lobbyId].GameStatus == 1)
			{
				if (killer != null && killer.IsCharacterData() && TryGetAirsoftPlayerData(killer, out PlayerData data2) && data2.IsGunGamePlayer)
				{
					AnticheatTac.SetPlayerHealth(killer, 100);
					killer.SetSharedData("killsWeapon", Convert.ToInt32(Main.GetSharedData(killer, "killsWeapon", 0)) + 1);
					if (Convert.ToInt32(Main.GetSharedData(killer, "weaponLevel", 0)) + 1 < GunGameWeaponModels.Length)
					{
						killer.SetSharedData("weaponLevel", Convert.ToInt32(Main.GetSharedData(killer, "weaponLevel", 0)) + 1);
						GiveGun(killer, GunGameWeaponModels[Convert.ToInt32(Main.GetSharedData(killer, "weaponLevel", 0))]);
						if (LobbyList[lobbyId].GunGameTop.ContainsKey(killer.Name))
						{
							LobbyList[lobbyId].GunGameTop[killer.Name]++;
						}
						else
						{
							LobbyList[lobbyId].GunGameTop.Add(killer.Name, 1);
						}
						foreach (ExtPlayer lobbyPlayer2 in LobbyList[lobbyId].LobbyPlayers)
						{
							if (lobbyPlayer2.IsCharacterData())
							{
								ClientEvents.airsoft_updateStats_client(lobbyPlayer2, 2);
							}
						}
					}
					else
					{
						string name = killer.Name;
						string lobbyGameTimer = LobbyList[lobbyId].LobbyGameTimer;
						if (lobbyGameTimer != null)
						{
							Timers.Stop(lobbyGameTimer);
						}
						bool flag6 = TryClaimLobbySettle(LobbyList[lobbyId]);
						if (flag6 && !BurnLobbyEntries(LobbyList[lobbyId]))
						{
							Log.Write($"Airsoft GG burn failed lobby={lobbyId}", nLog.Type.Warn);
							flag6 = false;
						}
						int settleGen = (flag6 ? LobbyList[lobbyId].SettleGen : 0);
						foreach (ExtPlayer lobbyPlayer3 in LobbyList[lobbyId].LobbyPlayers)
						{
							SessionData sessionData3 = lobbyPlayer3.GetSessionData();
							if (sessionData3 != null && lobbyPlayer3.GetCharacterData() != null)
							{
								lobbyPlayer3.SetSharedData("killsWeapon", 0);
								lobbyPlayer3.SetSharedData("weaponLevel", 0);
								FinalizeAirsoftPlayerExit(lobbyPlayer3);
								sessionData3.InAirsoftLobby = -1;
								lobbyPlayer3.SetSharedData("PlayerAirsoftTeam", -1);
								ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer3, sessionData3.InAirsoftLobby);
								NeptuneEvo.BattlePass.Repository.UpdateReward(lobbyPlayer3, 0);
								if (HasAirsoftPlayerData(lobbyPlayer3) && TryGetAirsoftPlayerData(lobbyPlayer3, out PlayerData data3))
								{
									data3.IsGunGamePlayer = false;
								}
								RefreshCombatLevelProtection(lobbyPlayer3);
								ClearGun(lobbyPlayer3, restoreBodyAttachments: true);
								RestoreAppearanceAfterArena(lobbyPlayer3);
								ClientEvents.airsoft_updateAreaLimit(lobbyPlayer3, 0);
								ClientEvents.airsoft_updateStats_client(lobbyPlayer3, 0);
								if (flag6 && lobbyPlayer3.Name == name)
								{
									int num2 = Convert.ToInt32((double)LobbyList[lobbyId].GameFinalReward * 0.9);
									CreditAirsoftWin(lobbyPlayer3, lobbyId, settleGen, num2, "lobbyWin(GG)");
									SendTextInfoForPlayer(lobbyPlayer3, $"Вы выиграли этот матч и получили {num2}$");
								}
								else
								{
									SendTextInfoForPlayer(lobbyPlayer3, LangFunc.GetText(LangType.Ru, DataName.GungameWinner, name));
								}
							}
						}
						LobbyList.Remove(lobbyId);
						UpdateLobbyList();
					}
				}
				if (!LobbyList.ContainsKey(lobbyId))
				{
					return;
				}
				ScheduleArenaRespawn(player, lobbyId, 5, () =>
				{
					Vector3 nextSpawnPoint = GetNextSpawnPoint(lobbyId);
					if (!(nextSpawnPoint == null))
					{
						EjectFromVehicleIfNeeded(player);
						TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, nextSpawnPoint, (uint)(lobbyId + DefaultDimension), instancedFullVoiceAndRadioReset: true);
						TeleportDetectMonitor.ArmServerTeleport(player);
						AnticheatTac.SetPlayerHealth(player, 100);
						AnticheatTac.SetPlayerArmor(player, 0);
						NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
						GiveGun(player, GunGameWeaponModels[Convert.ToInt32(Main.GetSharedData(player, "weaponLevel", 0))]);
					}
				});
			}
			else if (LobbyList[lobbyId].LobbyMode == 6 && LobbyList[lobbyId].GameStatus == 1)
			{
				if (killer != null && killer.IsCharacterData())
				{
					SessionData sessionData4 = killer.GetSessionData();
					if (sessionData4 != null && sessionData4.InAirsoftLobby == lobbyId)
					{
						AnticheatTac.SetPlayerHealth(killer, 100);
						killer.SetSharedData("killsWeapon", Convert.ToInt32(Main.GetSharedData(killer, "killsWeapon", 0)) + 1);
						if (LobbyList[lobbyId].GunGameTop.ContainsKey(killer.Name))
						{
							LobbyList[lobbyId].GunGameTop[killer.Name]++;
						}
						else
						{
							LobbyList[lobbyId].GunGameTop.Add(killer.Name, 1);
						}
						foreach (ExtPlayer lobbyPlayer4 in LobbyList[lobbyId].LobbyPlayers)
						{
							if (lobbyPlayer4.IsCharacterData())
							{
								ClientEvents.airsoft_updateStats_client(lobbyPlayer4, 5);
							}
						}
					}
				}
				if (!LobbyList.ContainsKey(lobbyId))
				{
					return;
				}
				ScheduleArenaRespawn(player, lobbyId, 6, () =>
				{
					Vector3 nextSpawnPoint = GetNextSpawnPoint(lobbyId);
					if (!(nextSpawnPoint == null))
					{
						EjectFromVehicleIfNeeded(player);
						TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, nextSpawnPoint, (uint)(lobbyId + DefaultDimension), instancedFullVoiceAndRadioReset: true);
						TeleportDetectMonitor.ArmServerTeleport(player);
						AnticheatTac.SetPlayerHealth(player, 100);
						AnticheatTac.SetPlayerArmor(player, 0);
						NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
						GiveGun(player, WeaponModels[LobbyList[lobbyId].LobbyWeapon]);
					}
				});
			}
			else if (LobbyList[lobbyId].LobbyMode != 5 && LobbyList[lobbyId].LobbyMode != 6 && LobbyList[lobbyId].GameStatus == 1)
			{
				if (LobbyList[lobbyId].LobbyMode == 0)
				{
					if (killer != null && killer.IsCharacterData())
					{
						SessionData sessionData5 = killer.GetSessionData();
						if (sessionData5 == null)
						{
							return;
						}
						int playerAirsoftTeam3 = GetPlayerAirsoftTeam(killer);
						int playerAirsoftTeam4 = GetPlayerAirsoftTeam(player);
						if (sessionData5.InAirsoftLobby != lobbyId || playerAirsoftTeam3 == playerAirsoftTeam4)
						{
							return;
						}
						AnticheatTac.SetPlayerHealth(killer, 100);
						if (!LobbyList.ContainsKey(lobbyId))
						{
							return;
						}
						string lobbyGameTimer2 = LobbyList[lobbyId].LobbyGameTimer;
						if (lobbyGameTimer2 != null)
						{
							Timers.Stop(lobbyGameTimer2);
						}
						int num3 = -1;
						if (playerAirsoftTeam3 == 0 || playerAirsoftTeam3 == 1)
						{
							num3 = playerAirsoftTeam3;
						}
						bool flag7 = TryClaimLobbySettle(LobbyList[lobbyId]);
						if (flag7)
						{
							if (num3 == -1)
							{
								RefundAllLobbyEntries(LobbyList[lobbyId]);
							}
							else if (!BurnLobbyEntries(LobbyList[lobbyId]))
							{
								Log.Write($"Airsoft DUEL burn failed lobby={lobbyId}", nLog.Type.Warn);
								flag7 = false;
							}
						}
						int settleGen2 = (flag7 ? LobbyList[lobbyId].SettleGen : 0);
						foreach (ExtPlayer lobbyPlayer5 in LobbyList[lobbyId].LobbyPlayers)
						{
							SessionData sessionData6 = lobbyPlayer5.GetSessionData();
							if (sessionData6 != null && lobbyPlayer5.GetCharacterData() != null)
							{
								if (flag7 && num3 == GetPlayerAirsoftTeam(lobbyPlayer5))
								{
									int num4 = Convert.ToInt32((double)LobbyList[lobbyId].GameFinalReward * 0.9);
									CreditAirsoftWin(lobbyPlayer5, lobbyId, settleGen2, num4, "lobbyWin(DUEL_PVP)");
									SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.MatchWinner, num4));
								}
								else if (flag7 && num3 == -1)
								{
									SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.MatchNichya, LobbyList[lobbyId].LobbyPrice));
								}
								else if (num3 != -1)
								{
									SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.YouLose));
								}
								FinalizeAirsoftPlayerExit(lobbyPlayer5);
								sessionData6.InAirsoftLobby = -1;
								lobbyPlayer5.SetSharedData("PlayerAirsoftTeam", -1);
								ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer5, sessionData6.InAirsoftLobby);
								ClearGun(lobbyPlayer5, restoreBodyAttachments: true);
								RestoreAppearanceAfterArena(lobbyPlayer5);
								ClientEvents.airsoft_updateAreaLimit(lobbyPlayer5, 0);
								ClientEvents.airsoft_updateStats_client(lobbyPlayer5, 0);
							}
						}
						LobbyList.Remove(lobbyId);
						UpdateLobbyList();
						return;
					}
					ScheduleArenaRespawn(player, lobbyId, -1, () =>
					{
						int playerAirsoftTeam7 = GetPlayerAirsoftTeam(player);
						Vector3 randomTeamSpawnPoint = GetRandomTeamSpawnPoint(LobbyList[lobbyId].LobbyMap, playerAirsoftTeam7);
						if (!(randomTeamSpawnPoint == null))
						{
							EjectFromVehicleIfNeeded(player);
							TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, randomTeamSpawnPoint, (uint)(lobbyId + DefaultDimension), instancedFullVoiceAndRadioReset: true);
							TeleportDetectMonitor.ArmServerTeleport(player);
							if (playerAirsoftTeam7 >= 0)
							{
								SetTeamClothes(player, playerAirsoftTeam7);
							}
							AnticheatTac.SetPlayerHealth(player, 100);
							AnticheatTac.SetPlayerArmor(player, 0);
							NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
							GiveGun(player, WeaponModels[LobbyList[lobbyId].LobbyWeapon]);
						}
					});
					return;
				}
				if (killer != null && killer.IsCharacterData())
				{
					SessionData sessionData7 = killer.GetSessionData();
					if (sessionData7 != null)
					{
						int playerAirsoftTeam5 = GetPlayerAirsoftTeam(killer);
						int playerAirsoftTeam6 = GetPlayerAirsoftTeam(player);
						if (sessionData7.InAirsoftLobby == lobbyId && playerAirsoftTeam5 != playerAirsoftTeam6)
						{
							AnticheatTac.SetPlayerHealth(killer, 100);
							LobbyList[sessionData7.InAirsoftLobby].GameScore[playerAirsoftTeam5]++;
							foreach (ExtPlayer lobbyPlayer6 in LobbyList[sessionData7.InAirsoftLobby].LobbyPlayers)
							{
								if (lobbyPlayer6.IsCharacterData())
								{
									ClientEvents.airsoft_updateStats_client(lobbyPlayer6, 1, LobbyList[sessionData7.InAirsoftLobby].GameScore[0], LobbyList[sessionData7.InAirsoftLobby].GameScore[1]);
								}
							}
						}
					}
				}
				ScheduleArenaRespawn(player, lobbyId, -1, () =>
				{
					int playerAirsoftTeam7 = GetPlayerAirsoftTeam(player);
					Vector3 randomTeamSpawnPoint = GetRandomTeamSpawnPoint(LobbyList[lobbyId].LobbyMap, playerAirsoftTeam7);
					if (!(randomTeamSpawnPoint == null))
					{
						EjectFromVehicleIfNeeded(player);
						TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, randomTeamSpawnPoint, (uint)(lobbyId + DefaultDimension), instancedFullVoiceAndRadioReset: true);
						TeleportDetectMonitor.ArmServerTeleport(player);
						AnticheatTac.SetPlayerHealth(player, 100);
						AnticheatTac.SetPlayerArmor(player, 0);
						NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, persistSql: false, notifyClient: true);
						GiveGun(player, WeaponModels[LobbyList[lobbyId].LobbyWeapon]);
					}
				});
			}
			else
			{
				LeaveLobbyFunction(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeathCheck Exception: " + ex.ToString());
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (PlayersInLobbyMenu.Contains(player))
			{
				PlayersInLobbyMenu.Remove(player);
			}
			ClearSuppressWorldDeath(player);
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || sessionData.InAirsoftLobby == -1)
			{
				return;
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			if (inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby))
			{
				int num = 0;
				if ((TryGetAirsoftPlayerData(player, out PlayerData data) && data.IsGunGamePlayer) || LobbyList[inAirsoftLobby].LobbyMode == 6)
				{
					if (LobbyList[inAirsoftLobby].GunGameTop.ContainsKey(player.Name))
					{
						LobbyList[inAirsoftLobby].GunGameTop.Remove(player.Name);
					}
					num = ((LobbyList[inAirsoftLobby].LobbyMode == 6) ? 5 : 2);
				}
				LeaveLobbyFunction(player);
				if (num != 0 && LobbyList.ContainsKey(inAirsoftLobby))
				{
					foreach (ExtPlayer lobbyPlayer in LobbyList[inAirsoftLobby].LobbyPlayers)
					{
						if (lobbyPlayer.IsCharacterData())
						{
							ClientEvents.airsoft_updateStats_client(lobbyPlayer, num);
						}
					}
				}
			}
			if (!LobbyList.ContainsKey(inAirsoftLobby) || !LobbyList[inAirsoftLobby].LobbyPlayers.Contains(player))
			{
				return;
			}
			LobbyList[inAirsoftLobby].LobbyPlayers.Remove(player);
			ReleaseLobbyEntry(LobbyList[inAirsoftLobby], player);
			if (LobbyList[inAirsoftLobby].LobbyPlayers.Count == 0)
			{
				string lobbyGameTimer = LobbyList[inAirsoftLobby].LobbyGameTimer;
				if (lobbyGameTimer != null)
				{
					Timers.Stop(lobbyGameTimer);
				}
				RefundAllLobbyEntries(LobbyList[inAirsoftLobby]);
				LobbyList.Remove(inAirsoftLobby);
				UpdateLobbyList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerDisconnected (Airsoft) Exception: " + ex.ToString());
		}
		finally
		{
			ClearForPlayer(player);
		}
	}

	private static void LobbyGameTimerFunction(int index)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			string lobbyGameTimer = LobbyList[index].LobbyGameTimer;
			if (lobbyGameTimer != null)
			{
				Timers.Stop(lobbyGameTimer);
			}
			PlayerData value;
			if (LobbyList[index].LobbyMode == 5)
			{
				if (LobbyList[index].GameStatus == 0)
				{
					if (LobbyList[index].LobbyPlayers.Count < 2)
					{
						foreach (ExtPlayer lobbyPlayer in LobbyList[index].LobbyPlayers)
						{
							try
							{
								if (!lobbyPlayer.IsCharacterData())
								{
									continue;
								}
								SessionData sessionData = lobbyPlayer.GetSessionData();
								if (sessionData != null)
								{
									lobbyPlayer.SetSharedData("killsWeapon", 0);
									lobbyPlayer.SetSharedData("weaponLevel", 0);
									sessionData.InAirsoftLobby = -1;
									lobbyPlayer.SetSharedData("PlayerAirsoftTeam", -1);
									ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer, sessionData.InAirsoftLobby);
									if (HasAirsoftPlayerData(lobbyPlayer))
									{
										DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(lobbyPlayer), out value);
									}
									ClearGun(lobbyPlayer, restoreBodyAttachments: true);
									RestoreAppearanceAfterArena(lobbyPlayer);
									ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer, 2);
									ClientEvents.airsoft_updateStats_client(lobbyPlayer, 0);
									Notify.Send(lobbyPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPlayersMatch), 3000);
								}
							}
							catch (Exception ex)
							{
								Log.Write("LobbyGameTimerFunction Foreach #1 Exception: " + ex.ToString());
							}
						}
						RefundAllLobbyEntries(LobbyList[index]);
						LobbyList.Remove(index);
						UpdateLobbyList();
						return;
					}
					LobbyList[index].GameStatus = 1;
					LobbyList[index].LobbyGameTimer = Timers.StartOnce($"LobbyGameTimer_{index}", 900000, () =>
					{
						LobbyGameTimerFunction(index);
					}, isnapitask: true);
					{
						foreach (ExtPlayer foreachPlayer in LobbyList[index].LobbyPlayers)
						{
							try
							{
								if (!foreachPlayer.IsCharacterData())
								{
									continue;
								}
								foreachPlayer.SetSharedData("killsWeapon", 0);
								foreachPlayer.SetSharedData("weaponLevel", 0);
								Vector3 nextSpawnPoint = GetNextSpawnPoint(index);
								TeleportIntoMatch(foreachPlayer, nextSpawnPoint, index, useSpawnPlayer: false);
								if (!HasAirsoftPlayerData(foreachPlayer))
								{
									AirsoftPlayerData.TryAdd(GetPlayerUuid(foreachPlayer), new PlayerData(foreachPlayer.Health, IsGGPlayer: true));
								}
								else
								{
									if (TryGetAirsoftPlayerData(foreachPlayer, out PlayerData data))
									{
										data.CorrectHealth = foreachPlayer.Health;
									}
									if (TryGetAirsoftPlayerData(foreachPlayer, out PlayerData data2))
									{
										data2.IsGunGamePlayer = true;
									}
								}
								RefreshCombatLevelProtection(foreachPlayer);
								if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
								{
									await NeptuneEvo.Chars.Repository.ItemsUseAsync(foreachPlayer, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
								}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LobbyGameTimerFunction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 3336) != TaskQueueAdmitResult.Accepted)
								{
									Log.Write("Airsoft admit rejected");
								}
								AnticheatTac.SetPlayerHealth(foreachPlayer, 100);
								AnticheatTac.SetPlayerArmor(foreachPlayer, 0);
								GiveGun(foreachPlayer, GunGameWeaponModels[Main.GetSharedData(foreachPlayer, "weaponLevel", 0)]);
								ClientEvents.airsoft_lobbyMenuHandler(foreachPlayer, 2);
								ClientEvents.airsoft_updateStats_client(foreachPlayer, 2);
								ClientEvents.airsoft_updateStats_client(foreachPlayer, 3, 900);
								CreateSpawnMarkersForPlayer(foreachPlayer, index);
								SendTextInfoForPlayer(foreachPlayer, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
							}
							catch (Exception ex2)
							{
								Log.Write("LobbyGameTimerFunction Foreach #2 Exception: " + ex2.ToString());
							}
						}
						return;
					}
				}
				string text = ((LobbyList[index].GunGameTop.Count > 0) ? LobbyList[index].GunGameTop.FirstOrDefault((KeyValuePair<string, int> x) => x.Value == LobbyList[index].GunGameTop.Values.Max()).Key : null);
				bool flag = TryClaimLobbySettle(LobbyList[index]);
				if (flag)
				{
					if (text == null)
					{
						RefundAllLobbyEntries(LobbyList[index]);
					}
					else if (!BurnLobbyEntries(LobbyList[index]))
					{
						Log.Write($"Airsoft GG timer burn failed lobby={index}", nLog.Type.Warn);
						flag = false;
					}
				}
				int settleGen = (flag ? LobbyList[index].SettleGen : 0);
				foreach (ExtPlayer lobbyPlayer2 in LobbyList[index].LobbyPlayers)
				{
					try
					{
						if (lobbyPlayer2.GetCharacterData() == null)
						{
							continue;
						}
						SessionData sessionData2 = lobbyPlayer2.GetSessionData();
						if (sessionData2 != null)
						{
							lobbyPlayer2.SetSharedData("killsWeapon", 0);
							lobbyPlayer2.SetSharedData("weaponLevel", 0);
							FinalizeAirsoftPlayerExit(lobbyPlayer2);
							sessionData2.InAirsoftLobby = -1;
							lobbyPlayer2.SetSharedData("PlayerAirsoftTeam", -1);
							ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer2, sessionData2.InAirsoftLobby);
							if (HasAirsoftPlayerData(lobbyPlayer2))
							{
								DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(lobbyPlayer2), out value);
							}
							RefreshCombatLevelProtection(lobbyPlayer2);
							ClearGun(lobbyPlayer2, restoreBodyAttachments: true);
							RestoreAppearanceAfterArena(lobbyPlayer2);
							ClientEvents.airsoft_updateAreaLimit(lobbyPlayer2, 0);
							ClientEvents.airsoft_updateStats_client(lobbyPlayer2, 0);
							if (flag && lobbyPlayer2.Name == text)
							{
								int num = Convert.ToInt32((double)LobbyList[index].GameFinalReward * 0.9);
								CreditAirsoftWin(lobbyPlayer2, index, settleGen, num, "lobbyWin(GG)");
								SendTextInfoForPlayer(lobbyPlayer2, LangFunc.GetText(LangType.Ru, DataName.MatchWinner, num));
							}
							else if (flag && text == null)
							{
								SendTextInfoForPlayer(lobbyPlayer2, LangFunc.GetText(LangType.Ru, DataName.MatchNoWinner, LobbyList[index].LobbyPrice));
							}
							else if (text != null)
							{
								SendTextInfoForPlayer(lobbyPlayer2, LangFunc.GetText(LangType.Ru, DataName.GungameWinner, text));
							}
						}
					}
					catch (Exception ex3)
					{
						Log.Write("LobbyGameTimerFunction Foreach #3 Exception: " + ex3.ToString());
					}
				}
				LobbyList.Remove(index);
				UpdateLobbyList();
			}
			else if (LobbyList[index].LobbyMode == 6)
			{
				if (LobbyList[index].GameStatus == 0)
				{
					if (LobbyList[index].LobbyPlayers.Count < 2)
					{
						foreach (ExtPlayer lobbyPlayer3 in LobbyList[index].LobbyPlayers)
						{
							try
							{
								if (!lobbyPlayer3.IsCharacterData())
								{
									continue;
								}
								SessionData sessionData3 = lobbyPlayer3.GetSessionData();
								if (sessionData3 != null)
								{
									lobbyPlayer3.SetSharedData("killsWeapon", 0);
									sessionData3.InAirsoftLobby = -1;
									lobbyPlayer3.SetSharedData("PlayerAirsoftTeam", -1);
									ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer3, sessionData3.InAirsoftLobby);
									if (HasAirsoftPlayerData(lobbyPlayer3))
									{
										DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(lobbyPlayer3), out value);
									}
									ClearGun(lobbyPlayer3, restoreBodyAttachments: true);
									RestoreAppearanceAfterArena(lobbyPlayer3);
									ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer3, 2);
									ClientEvents.airsoft_updateStats_client(lobbyPlayer3, 0);
									Notify.Send(lobbyPlayer3, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPlayersMatch), 3000);
								}
							}
							catch (Exception ex4)
							{
								Log.Write("LobbyGameTimerFunction Foreach DM #1 Exception: " + ex4.ToString());
							}
						}
						RefundAllLobbyEntries(LobbyList[index]);
						LobbyList.Remove(index);
						UpdateLobbyList();
						return;
					}
					LobbyList[index].GameStatus = 1;
					LobbyList[index].LobbyGameTimer = Timers.StartOnce($"LobbyGameTimer_{index}", 900000, () =>
					{
						LobbyGameTimerFunction(index);
					}, isnapitask: true);
					{
						foreach (ExtPlayer foreachPlayer2 in LobbyList[index].LobbyPlayers)
						{
							try
							{
								if (foreachPlayer2.IsCharacterData())
								{
									Vector3 nextSpawnPoint2 = GetNextSpawnPoint(index);
									TeleportIntoMatch(foreachPlayer2, nextSpawnPoint2, index, useSpawnPlayer: false);
									PlayerData data3;
									if (!HasAirsoftPlayerData(foreachPlayer2))
									{
										AirsoftPlayerData.TryAdd(GetPlayerUuid(foreachPlayer2), new PlayerData(foreachPlayer2.Health, IsGGPlayer: false));
									}
									else if (TryGetAirsoftPlayerData(foreachPlayer2, out data3))
									{
										data3.CorrectHealth = foreachPlayer2.Health;
									}
									if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
									{
										await NeptuneEvo.Chars.Repository.ItemsUseAsync(foreachPlayer2, "accessories", 7).ConfigureAwait(continueOnCapturedContext: false);
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LobbyGameTimerFunction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 3500) != TaskQueueAdmitResult.Accepted)
									{
										Log.Write("Airsoft admit rejected");
									}
									foreachPlayer2.SetSharedData("killsWeapon", 0);
									AnticheatTac.SetPlayerHealth(foreachPlayer2, 100);
									AnticheatTac.SetPlayerArmor(foreachPlayer2, 0);
									GiveGun(foreachPlayer2, WeaponModels[LobbyList[index].LobbyWeapon]);
									ClientEvents.airsoft_lobbyMenuHandler(foreachPlayer2, 2);
									ClientEvents.airsoft_updateStats_client(foreachPlayer2, 5);
									CreateSpawnMarkersForPlayer(foreachPlayer2, index);
									ClientEvents.airsoft_updateStats_client(foreachPlayer2, 3, 900);
									SendTextInfoForPlayer(foreachPlayer2, LangFunc.GetText(LangType.Ru, DataName.MexitHelp));
									RefreshCombatLevelProtection(foreachPlayer2);
								}
							}
							catch (Exception ex5)
							{
								Log.Write("LobbyGameTimerFunction Foreach DM #2 Exception: " + ex5.ToString());
							}
						}
						return;
					}
				}
				string text2 = ((LobbyList[index].GunGameTop.Count > 0) ? LobbyList[index].GunGameTop.FirstOrDefault((KeyValuePair<string, int> x) => x.Value == LobbyList[index].GunGameTop.Values.Max()).Key : null);
				bool flag2 = TryClaimLobbySettle(LobbyList[index]);
				if (flag2)
				{
					if (text2 == null)
					{
						RefundAllLobbyEntries(LobbyList[index]);
					}
					else if (!BurnLobbyEntries(LobbyList[index]))
					{
						Log.Write($"Airsoft DM timer burn failed lobby={index}", nLog.Type.Warn);
						flag2 = false;
					}
				}
				int settleGen2 = (flag2 ? LobbyList[index].SettleGen : 0);
				foreach (ExtPlayer lobbyPlayer4 in LobbyList[index].LobbyPlayers)
				{
					try
					{
						if (lobbyPlayer4.GetCharacterData() == null)
						{
							continue;
						}
						SessionData sessionData4 = lobbyPlayer4.GetSessionData();
						if (sessionData4 != null)
						{
							lobbyPlayer4.SetSharedData("killsWeapon", 0);
							FinalizeAirsoftPlayerExit(lobbyPlayer4);
							sessionData4.InAirsoftLobby = -1;
							lobbyPlayer4.SetSharedData("PlayerAirsoftTeam", -1);
							ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer4, sessionData4.InAirsoftLobby);
							if (HasAirsoftPlayerData(lobbyPlayer4))
							{
								DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(lobbyPlayer4), out value);
							}
							ClearGun(lobbyPlayer4, restoreBodyAttachments: true);
							RestoreAppearanceAfterArena(lobbyPlayer4);
							ClientEvents.airsoft_updateAreaLimit(lobbyPlayer4, 0);
							ClientEvents.airsoft_updateStats_client(lobbyPlayer4, 0);
							if (flag2 && lobbyPlayer4.Name == text2)
							{
								int num2 = Convert.ToInt32((double)LobbyList[index].GameFinalReward * 0.9);
								CreditAirsoftWin(lobbyPlayer4, index, settleGen2, num2, "lobbyWin(DM)");
								SendTextInfoForPlayer(lobbyPlayer4, LangFunc.GetText(LangType.Ru, DataName.MatchWinner, num2));
							}
							else if (flag2 && text2 == null)
							{
								SendTextInfoForPlayer(lobbyPlayer4, LangFunc.GetText(LangType.Ru, DataName.MatchNoWinner, LobbyList[index].LobbyPrice));
							}
							else if (text2 != null)
							{
								SendTextInfoForPlayer(lobbyPlayer4, LangFunc.GetText(LangType.Ru, DataName.GungameWinner, text2));
							}
						}
					}
					catch (Exception ex6)
					{
						Log.Write("LobbyGameTimerFunction Foreach DM #3 Exception: " + ex6.ToString());
					}
				}
				LobbyList.Remove(index);
				UpdateLobbyList();
			}
			else
			{
				if (LobbyList[index].GameStatus == 0)
				{
					return;
				}
				int num3 = -1;
				if (LobbyList[index].GameScore[0] > LobbyList[index].GameScore[1])
				{
					num3 = 0;
				}
				else if (LobbyList[index].GameScore[0] < LobbyList[index].GameScore[1])
				{
					num3 = 1;
				}
				bool flag3 = TryClaimLobbySettle(LobbyList[index]);
				if (flag3)
				{
					if (num3 == -1)
					{
						RefundAllLobbyEntries(LobbyList[index]);
					}
					else if (!BurnLobbyEntries(LobbyList[index]))
					{
						Log.Write($"Airsoft team timer burn failed lobby={index}", nLog.Type.Warn);
						flag3 = false;
					}
				}
				int settleGen3 = (flag3 ? LobbyList[index].SettleGen : 0);
				foreach (ExtPlayer lobbyPlayer5 in LobbyList[index].LobbyPlayers)
				{
					try
					{
						if (lobbyPlayer5.GetCharacterData() == null)
						{
							continue;
						}
						SessionData sessionData5 = lobbyPlayer5.GetSessionData();
						if (sessionData5 == null)
						{
							continue;
						}
						if (flag3 && num3 == Main.GetSharedData(lobbyPlayer5, "PlayerAirsoftTeam", -1))
						{
							int num4 = Convert.ToInt32((double)LobbyList[index].GameFinalReward * 0.9);
							CreditAirsoftWin(lobbyPlayer5, index, settleGen3, num4, "lobbyWin(TPVP)");
							if (LobbyList[index].LobbyMode == 1)
							{
								SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.MatchWinner, num4));
							}
							else
							{
								SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.YouTeamWin, num4));
							}
						}
						else if (flag3 && num3 == -1)
						{
							SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.MatchNichya, LobbyList[index].LobbyPrice));
						}
						else if (num3 != -1)
						{
							if (LobbyList[index].LobbyMode == 1)
							{
								SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.YouLose));
							}
							else
							{
								SendTextInfoForPlayer(lobbyPlayer5, LangFunc.GetText(LangType.Ru, DataName.YouTeamLose));
							}
						}
						FinalizeAirsoftPlayerExit(lobbyPlayer5);
						sessionData5.InAirsoftLobby = -1;
						lobbyPlayer5.SetSharedData("PlayerAirsoftTeam", -1);
						ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer5, sessionData5.InAirsoftLobby);
						ClearGun(lobbyPlayer5, restoreBodyAttachments: true);
						RestoreAppearanceAfterArena(lobbyPlayer5);
						ClientEvents.airsoft_updateAreaLimit(lobbyPlayer5, 0);
						ClientEvents.airsoft_updateStats_client(lobbyPlayer5, 0);
					}
					catch (Exception ex7)
					{
						Log.Write("LobbyGameTimerFunction Foreach #4 Exception: " + ex7.ToString());
					}
				}
				LobbyList.Remove(index);
				UpdateLobbyList();
			}
		}
		catch (Exception ex8)
		{
			Log.Write("LobbyGameTimerFunction Exception: " + ex8.ToString());
		}
	}

	[Command("mexit")]
	public static void CMD_mexit(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.InAirsoftLobby >= 0)
			{
				int inAirsoftLobby = sessionData.InAirsoftLobby;
				int num = 0;
				if (inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby) && ((TryGetAirsoftPlayerData(player, out PlayerData data) && data.IsGunGamePlayer) || LobbyList[inAirsoftLobby].LobbyMode == 6))
				{
					if (LobbyList[inAirsoftLobby].GunGameTop.ContainsKey(player.Name))
					{
						LobbyList[inAirsoftLobby].GunGameTop.Remove(player.Name);
					}
					num = ((LobbyList[inAirsoftLobby].LobbyMode == 6) ? 5 : 2);
				}
				LeaveLobbyFunction(player);
				if (num == 0 || !LobbyList.ContainsKey(inAirsoftLobby))
				{
					return;
				}
				{
					foreach (ExtPlayer lobbyPlayer in LobbyList[inAirsoftLobby].LobbyPlayers)
					{
						if (lobbyPlayer.IsCharacterData())
						{
							ClientEvents.airsoft_updateStats_client(lobbyPlayer, num);
						}
					}
					return;
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorMatch), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_mexit Exception: " + ex.ToString());
		}
	}

	public static void OutLobbyZone(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				int inAirsoftLobby = sessionData.InAirsoftLobby;
				if (inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby) && Convert.ToInt32(Main.GetSharedData(player, "PlayerAirsoftTeam", -1)) != 0 && Convert.ToInt32(Main.GetSharedData(player, "PlayerAirsoftTeam", -1)) != 1 && (!HasAirsoftPlayerData(player) || (TryGetAirsoftPlayerData(player, out PlayerData data) && !data.IsGunGamePlayer && LobbyList[inAirsoftLobby].LobbyMode != 6)))
				{
					LeaveLobbyFunction(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutLobbyZone Exception: " + ex.ToString());
		}
	}

	public static void LeaveLobbyFunction(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inAirsoftLobby = sessionData.InAirsoftLobby;
			bool flag = inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby) && LobbyList[inAirsoftLobby].GameStatus == 1;
			int num4;
			if (inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby))
			{
				if (LobbyList[inAirsoftLobby].LobbyPlayers.Remove(player))
				{
					if (LobbyList[inAirsoftLobby].GameStatus == 0 || LobbyList[inAirsoftLobby].LobbyMode == 5 || LobbyList[inAirsoftLobby].LobbyMode == 6)
					{
						ReleaseLobbyEntry(LobbyList[inAirsoftLobby], player);
						GameLog.Money("server", $"player({characterData.UUID})", LobbyList[inAirsoftLobby].LobbyPrice, "lobbyDraw(TPVP)");
					}
					if (LobbyList[inAirsoftLobby].LobbyMode == 5 || LobbyList[inAirsoftLobby].LobbyMode == 6)
					{
						LobbyList[inAirsoftLobby].GameFinalReward -= LobbyList[inAirsoftLobby].LobbyPrice;
					}
					if (LobbyList[inAirsoftLobby].LobbyPlayers.Count == 0)
					{
						string lobbyGameTimer = LobbyList[inAirsoftLobby].LobbyGameTimer;
						if (lobbyGameTimer != null)
						{
							Timers.Stop(lobbyGameTimer);
						}
						RefundAllLobbyEntries(LobbyList[inAirsoftLobby]);
						LobbyList.Remove(inAirsoftLobby);
						UpdateLobbyList();
					}
					else if (LobbyList[inAirsoftLobby].GameStatus == 0)
					{
						foreach (ExtPlayer lobbyPlayer in LobbyList[inAirsoftLobby].LobbyPlayers)
						{
							if (lobbyPlayer.IsCharacterData())
							{
								ClientEvents.airsoft_lobbyMenuHandler(lobbyPlayer, 5, EventJson.Of(new int[3]
								{
									LobbyList[inAirsoftLobby].LobbyPlayers.Count,
									(LobbyList[inAirsoftLobby].LobbyMode == 5 || LobbyList[inAirsoftLobby].LobbyMode == 6) ? 2 : LobbyList[inAirsoftLobby].MaxPlayers,
									LobbyList[inAirsoftLobby].MaxPlayers
								}));
							}
						}
					}
					else if (LobbyList[inAirsoftLobby].LobbyMode != 5 && LobbyList[inAirsoftLobby].LobbyMode != 6 && LobbyList[inAirsoftLobby].GameStatus != 0)
					{
						int num = 0;
						foreach (ExtPlayer lobbyPlayer2 in LobbyList[inAirsoftLobby].LobbyPlayers)
						{
							if (lobbyPlayer2.IsCharacterData() && Main.GetSharedData(lobbyPlayer2, "PlayerAirsoftTeam", -1) == Main.GetSharedData(player, "PlayerAirsoftTeam", -1) && lobbyPlayer2 != player)
							{
								num++;
							}
						}
						if (num == 0 || LobbyList[inAirsoftLobby].LobbyMode == 0 || LobbyList[inAirsoftLobby].LobbyMode == 1)
						{
							string lobbyGameTimer2 = LobbyList[inAirsoftLobby].LobbyGameTimer;
							if (lobbyGameTimer2 != null)
							{
								Timers.Stop(lobbyGameTimer2);
							}
							int num2 = -1;
							if (Main.GetSharedData(player, "PlayerAirsoftTeam", -1) == 0)
							{
								num2 = 1;
							}
							else if (Main.GetSharedData(player, "PlayerAirsoftTeam", -1) == 1)
							{
								num2 = 0;
							}
							bool flag2 = TryClaimLobbySettle(LobbyList[inAirsoftLobby]);
							if (flag2 && !BurnLobbyEntries(LobbyList[inAirsoftLobby]))
							{
								Log.Write($"Airsoft leave-win burn failed lobby={inAirsoftLobby}", nLog.Type.Warn);
								flag2 = false;
							}
							int settleGen = (flag2 ? LobbyList[inAirsoftLobby].SettleGen : 0);
							foreach (ExtPlayer lobbyPlayer3 in LobbyList[inAirsoftLobby].LobbyPlayers)
							{
								if (lobbyPlayer3.GetCharacterData() == null || !(lobbyPlayer3 != player))
								{
									continue;
								}
								SessionData sessionData2 = lobbyPlayer3.GetSessionData();
								if (sessionData2 == null)
								{
									continue;
								}
								if (flag2 && num2 == Main.GetSharedData(lobbyPlayer3, "PlayerAirsoftTeam", -1))
								{
									int num3 = Convert.ToInt32((double)LobbyList[inAirsoftLobby].GameFinalReward * 0.9);
									CreditAirsoftWin(lobbyPlayer3, inAirsoftLobby, settleGen, num3, "lobbyWin(TPVP)");
									if (LobbyList[inAirsoftLobby].LobbyMode == 0 || LobbyList[inAirsoftLobby].LobbyMode == 1)
									{
										SendTextInfoForPlayer(lobbyPlayer3, LangFunc.GetText(LangType.Ru, DataName.MatchWinner, num3));
									}
									else
									{
										SendTextInfoForPlayer(lobbyPlayer3, LangFunc.GetText(LangType.Ru, DataName.YouTeamWin, num3));
									}
								}
								FinalizeAirsoftPlayerExit(lobbyPlayer3);
								sessionData2.InAirsoftLobby = -1;
								lobbyPlayer3.SetSharedData("PlayerAirsoftTeam", -1);
								ClientEvents.airsoft_updateAirsoftLobbyValue(lobbyPlayer3, sessionData2.InAirsoftLobby);
								ClearGun(lobbyPlayer3, restoreBodyAttachments: true);
								RestoreAppearanceAfterArena(lobbyPlayer3);
								ClientEvents.airsoft_updateAreaLimit(lobbyPlayer3, 0);
								ClientEvents.airsoft_updateStats_client(lobbyPlayer3, 0);
							}
							LobbyList.Remove(inAirsoftLobby);
							UpdateLobbyList();
						}
					}
				}
				if (Main.GetSharedData(player, "PlayerAirsoftTeam", -1) != 0 && Main.GetSharedData(player, "PlayerAirsoftTeam", -1) != 1 && (!TryGetAirsoftPlayerData(player, out PlayerData data) || !data.IsGunGamePlayer))
				{
					if (inAirsoftLobby >= 0 && LobbyList.ContainsKey(inAirsoftLobby))
					{
						num4 = ((LobbyList[inAirsoftLobby].LobbyMode == 6) ? 1 : 0);
						if (num4 != 0)
						{
							goto IL_0648;
						}
					}
					else
					{
						num4 = 0;
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeftLobby), 3000);
					goto IL_0686;
				}
				num4 = 1;
				goto IL_0648;
			}
			PlayerData value;
			if (inAirsoftLobby >= 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeftLobby), 3000);
				FinalizeAirsoftPlayerExit(player);
				RemoveSpawnMarkersForPlayer(player, inAirsoftLobby);
				RestoreAppearanceAfterArena(player);
				sessionData.InAirsoftLobby = -1;
				player.SetSharedData("killsWeapon", 0);
				player.SetSharedData("weaponLevel", 0);
				player.SetSharedData("PlayerAirsoftTeam", -1);
				sessionData.DeathData.IsDying = false;
				sessionData.DeathData.InDeath = false;
				sessionData.DeathData.IsReviving = false;
				player.SetSharedData("InDeath", false);
				player.SetSharedData("IsDying", false);
				player.SetSharedData("AirsoftWaitingRespawn", false);
				ClearGun(player, restoreBodyAttachments: true);
				ClearRespawnScheduled(player);
				if (HasAirsoftPlayerData(player))
				{
					DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(player), out value);
				}
				RefreshCombatLevelProtection(player);
				ClientEvents.airsoft_updateAreaLimit(player, 0);
				ClientEvents.airsoft_updateStats_client(player, 0);
				ClientEvents.airsoft_updateAirsoftLobbyValue(player, sessionData.InAirsoftLobby);
			}
			return;
			IL_0648:
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeftMatch), 3000);
			goto IL_0686;
			IL_0686:
			if (((uint)num4 | (flag ? 1u : 0u)) != 0)
			{
				FinalizeAirsoftPlayerExit(player);
			}
			RemoveSpawnMarkersForPlayer(player, inAirsoftLobby);
			sessionData.InAirsoftLobby = -1;
			player.SetSharedData("killsWeapon", 0);
			player.SetSharedData("weaponLevel", 0);
			player.SetSharedData("PlayerAirsoftTeam", -1);
			sessionData.DeathData.IsDying = false;
			sessionData.DeathData.InDeath = false;
			sessionData.DeathData.IsReviving = false;
			player.SetSharedData("InDeath", false);
			player.SetSharedData("IsDying", false);
			player.SetSharedData("AirsoftWaitingRespawn", false);
			ClearRespawnScheduled(player);
			if (HasAirsoftPlayerData(player))
			{
				DictionaryExtensions.TryRemove(AirsoftPlayerData, GetPlayerUuid(player), out value);
			}
			ClearGun(player, restoreBodyAttachments: true);
			RestoreAppearanceAfterArena(player);
			int lobbyExitPlayerId = player.Value;
			int lobbyExitGen = player.SessionData?.SessionGeneration ?? 0;
			bool lobbyExitRequireGen = player.SessionData != null;
			Timers.StartOnce(250, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(lobbyExitPlayerId, lobbyExitGen, lobbyExitRequireGen, out ExtPlayer player2) && player2.IsCharacterData())
						{
							RestoreAppearanceAfterArena(player2);
							ClothesComponents.BroadcastUsedClothesInRange(player2);
							ClothesComponents.SyncLocalComponentClothes(player2);
						}
					}
					catch (Exception arg)
					{
						Log.Write($"LeaveLobbyFunction deferred RestoreAppearanceAfterArena Exception: {arg}");
					}
				}, "LeaveLobbyFunction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 3913);
			}, isnapitask: true, "LeaveLobbyFunction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Airsoft.cs", 3913);
			RefreshCombatLevelProtection(player);
			ClientEvents.airsoft_updateAreaLimit(player, 0);
			ClientEvents.airsoft_updateStats_client(player, 0);
			ClientEvents.airsoft_updateAirsoftLobbyValue(player, sessionData.InAirsoftLobby);
		}
		catch (Exception ex)
		{
			Log.Write("LeaveLobbyFunction Exception: " + ex.ToString());
		}
	}

	public static void UpdateLobbyList()
	{
		try
		{
			lock (PlayersInLobbyMenu)
			{
				foreach (ExtPlayer item in PlayersInLobbyMenu)
				{
					if (item.IsCharacterData())
					{
						ClientEvents.airsoft_updateLobbyList_client(item, EventJson.Of(LobbyList), "airsoft");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateLobbyList Exception: " + ex.ToString());
		}
	}

	public static void GiveGun(ExtPlayer player, AirsoftWeaponData weaponData)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Controller.ClearAll(player);
				int hash = (int)WeaponRepository.GetHash(weaponData.weapon.ToString());
				int gen = WeaponRepository.NextWeaponEquipGen(player);
				WeaponRepository.ClientWeaponSet(player, gen, hash, weaponData.ammo, (int)weaponData.weapon, 0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GiveGun (Airsoft) Exception: " + ex.ToString());
		}
	}

	public static void ClearGun(ExtPlayer player, bool restoreBodyAttachments = false)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int gen = WeaponRepository.NextWeaponEquipGen(player);
				WeaponRepository.ClientWeaponSet(player, gen, -1569615261, 0, 0, 0);
				if (restoreBodyAttachments)
				{
					Controller.SyncFromFastSlots(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearGun (Airsoft) Exception: " + ex.ToString());
		}
	}

	public static void SendTextInfoForPlayer(ExtPlayer player, string msg)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Trigger.SendChatMessage(player, msg);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, msg, 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendTextInfoForPlayer Exception: " + ex.ToString());
		}
	}

	private static void CreateSpawnMarkersForPlayer(ExtPlayer player, int lobbyId)
	{
		try
		{
			if (Main.ServerSettings.ServerId != 0 || !player.IsCharacterData() || !LobbyList.ContainsKey(lobbyId) || !MapSpawns.ContainsKey(LobbyList[lobbyId].LobbyMap))
			{
				return;
			}
			LobbyData lobbyData = LobbyList[lobbyId];
			MapSpawnData mapSpawnData = MapSpawns[lobbyData.LobbyMap];
			uint value = (uint)(lobbyId + DefaultDimension);
			if (lobbyData.LobbyMode == 5 || lobbyData.LobbyMode == 6)
			{
				if (lobbyData.LobbyMode == 6)
				{
					int num = 0;
					{
						foreach (Vector3 freeForAllSpawn in mapSpawnData.FreeForAllSpawns)
						{
							string text = $"airsoft_spawn_{lobbyId}_{num}";
							ClientEvents.createCheckpoint(player, text.ToString(), 1, freeForAllSpawn.X, freeForAllSpawn.Y, freeForAllSpawn.Z, 1f, (int)value, 255, 0, 0);
							num++;
						}
						return;
					}
				}
				int num2 = mapSpawnData.FreeForAllSpawns.Count / 2;
				int num3 = 0;
				{
					foreach (Vector3 freeForAllSpawn2 in mapSpawnData.FreeForAllSpawns)
					{
						string text2 = $"airsoft_spawn_{lobbyId}_{num3}";
						int value2 = ((num3 < num2) ? 255 : 0);
						int value3 = 0;
						int value4 = ((num3 >= num2) ? 255 : 0);
						ClientEvents.createCheckpoint(player, text2.ToString(), 1, freeForAllSpawn2.X, freeForAllSpawn2.Y, freeForAllSpawn2.Z, 1f, (int)value, value2, value3, value4);
						num3++;
					}
					return;
				}
			}
			int num4 = 0;
			foreach (Vector3 item in mapSpawnData.TeamSpawns.Team1)
			{
				string text3 = $"airsoft_spawn_{lobbyId}_{num4}";
				ClientEvents.createCheckpoint(player, text3.ToString(), 1, item.X, item.Y, item.Z, 1f, (int)value, 255, 0, 0);
				num4++;
			}
			foreach (Vector3 item2 in mapSpawnData.TeamSpawns.Team2)
			{
				string text4 = $"airsoft_spawn_{lobbyId}_{num4}";
				ClientEvents.createCheckpoint(player, text4.ToString(), 1, item2.X, item2.Y, item2.Z, 1f, (int)value, 0, 0, 255);
				num4++;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateSpawnMarkersForPlayer Exception: " + ex.ToString());
		}
	}

	private static void RemoveSpawnMarkersForPlayer(ExtPlayer player, int lobbyId)
	{
		try
		{
			if (Main.ServerSettings.ServerId == 0 && player.IsCharacterData())
			{
				int num = 200;
				for (int i = 0; i < num; i++)
				{
					string text = $"airsoft_spawn_{lobbyId}_{i}";
					ClientEvents.deleteCheckpoint(player, text.ToString());
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveSpawnMarkersForPlayer Exception: " + ex.ToString());
		}
	}
}
