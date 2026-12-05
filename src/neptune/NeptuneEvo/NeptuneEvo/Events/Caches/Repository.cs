using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events.Caches;

public class Repository : Script
{
	public static class CacheCoordinates
	{
		public class CachePosition
		{
			public Vector3 Pos { get; set; } = new Vector3();

			public Vector3 Rotation { get; set; } = new Vector3();

			public string? Type { get; set; }
		}

		public static CachePosition[] MechanicalSingleCaches = new CachePosition[19]
		{
			new CachePosition
			{
				Pos = new Vector3(558.3235f, -1588.4778f, 28.269194f),
				Rotation = new Vector3(0f, 0f, -36.97255f)
			},
			new CachePosition
			{
				Pos = new Vector3(549.79034f, -1641.1748f, 28.084581f),
				Rotation = new Vector3(0f, 0f, 3.283463f)
			},
			new CachePosition
			{
				Pos = new Vector3(760.8933f, -1918.5576f, 29.192085f),
				Rotation = new Vector3(0f, 0f, -5.007239f)
			},
			new CachePosition
			{
				Pos = new Vector3(750.70154f, -1958.3456f, 29.291428f),
				Rotation = new Vector3(0f, 0f, -6.474008f)
			},
			new CachePosition
			{
				Pos = new Vector3(-121.63521f, -2658.0686f, 20.60111f),
				Rotation = new Vector3(0f, 0f, 6.15971f)
			},
			new CachePosition
			{
				Pos = new Vector3(312.3294f, -2887.548f, 6.0007167f),
				Rotation = new Vector3(0f, 0f, -0.618378f)
			},
			new CachePosition
			{
				Pos = new Vector3(1140.6792f, -2483.4524f, 33.36419f),
				Rotation = new Vector3(0f, 0f, -75.389366f)
			},
			new CachePosition
			{
				Pos = new Vector3(-395.59152f, 1135.744f, 325.7559f),
				Rotation = new Vector3(0f, 0f, 33.747635f)
			},
			new CachePosition
			{
				Pos = new Vector3(2441.0527f, 1574.431f, 32.72032f),
				Rotation = new Vector3(0f, 0f, 92.34403f)
			},
			new CachePosition
			{
				Pos = new Vector3(2455.845f, 1466.6603f, 36.203625f),
				Rotation = new Vector3(0f, 0f, 91.86275f)
			},
			new CachePosition
			{
				Pos = new Vector3(2279.063f, 1716.4569f, 68.041046f),
				Rotation = new Vector3(0f, 0f, 89.26725f)
			},
			new CachePosition
			{
				Pos = new Vector3(2130.7297f, 1958.5663f, 93.73726f),
				Rotation = new Vector3(0f, 0f, -0.4293047f)
			},
			new CachePosition
			{
				Pos = new Vector3(2108.6821f, 2324.8494f, 94.285f),
				Rotation = new Vector3(0f, 0f, 178.84346f)
			},
			new CachePosition
			{
				Pos = new Vector3(2278.1482f, 2967.4133f, 46.581123f),
				Rotation = new Vector3(0f, 0f, -0.61265427f)
			},
			new CachePosition
			{
				Pos = new Vector3(2049.4207f, 3685.3345f, 34.587933f),
				Rotation = new Vector3(0f, 0f, -61.90767f)
			},
			new CachePosition
			{
				Pos = new Vector3(-295.73587f, 6017.7793f, 31.872057f),
				Rotation = new Vector3(0f, 0f, -40.885853f)
			},
			new CachePosition
			{
				Pos = new Vector3(229.1731f, 6401.564f, 31.582111f),
				Rotation = new Vector3(0f, 0f, 29.272823f)
			},
			new CachePosition
			{
				Pos = new Vector3(1339.5094f, 6396.0566f, 33.410114f),
				Rotation = new Vector3(0f, 0f, -0.8418344f)
			},
			new CachePosition
			{
				Pos = new Vector3(2889.6545f, 1516.0955f, 24.96715f),
				Rotation = new Vector3(0f, 0f, 168.18071f)
			}
		};

		public static CachePosition[] IndustrialSingleCaches = new CachePosition[12]
		{
			new CachePosition
			{
				Pos = new Vector3(-1179.4042f, -2044.9447f, 13.926088f),
				Rotation = new Vector3(0f, 0f, -103.14917f)
			},
			new CachePosition
			{
				Pos = new Vector3(281.4932f, -2486.9878f, 6.3122654f),
				Rotation = new Vector3(0f, 0f, 1.7135577f)
			},
			new CachePosition
			{
				Pos = new Vector3(3921f / (float)Math.PI, -2563.601f, 42.71389f),
				Rotation = new Vector3(0f, 0f, 25.273584f)
			},
			new CachePosition
			{
				Pos = new Vector3(1557.3824f, -2170.3547f, 77.491844f),
				Rotation = new Vector3(0f, 0f, -52.688786f)
			},
			new CachePosition
			{
				Pos = new Vector3(1492.315f, -2085.1953f, 77.16711f),
				Rotation = new Vector3(0f, 0f, -110.414276f)
			},
			new CachePosition
			{
				Pos = new Vector3(1591.6133f, -1689.3046f, 88.09728f),
				Rotation = new Vector3(0f, 0f, -73.670494f)
			},
			new CachePosition
			{
				Pos = new Vector3(944.61584f, -1516.9797f, 30.991697f),
				Rotation = new Vector3(0f, 0f, -174.84338f)
			},
			new CachePosition
			{
				Pos = new Vector3(930.2842f, -1495.4994f, 30.65864f),
				Rotation = new Vector3(0f, 0f, -171.35405f)
			},
			new CachePosition
			{
				Pos = new Vector3(33.916042f, -665.8146f, 31.764923f),
				Rotation = new Vector3(0f, 0f, 45.85995f)
			},
			new CachePosition
			{
				Pos = new Vector3(41.93933f, -629.35376f, 31.628654f),
				Rotation = new Vector3(0f, 0f, -19.359829f)
			},
			new CachePosition
			{
				Pos = new Vector3(655.86395f, -438.71445f, 24.731495f),
				Rotation = new Vector3(0f, 0f, 94.88795f)
			},
			new CachePosition
			{
				Pos = new Vector3(109.92887f, -340.01147f, 55.49678f),
				Rotation = new Vector3(0f, 0f, -23.605446f)
			}
		};

		public static CachePosition[] ChemicalSingleCaches = new CachePosition[21]
		{
			new CachePosition
			{
				Pos = new Vector3(1263.8815f, -2570.5225f, 42.996742f),
				Rotation = new Vector3(0f, 0f, -153.58664f)
			},
			new CachePosition
			{
				Pos = new Vector3(1276.6667f, -2564.8225f, 43.59493f),
				Rotation = new Vector3(0f, 0f, 49.09717f)
			},
			new CachePosition
			{
				Pos = new Vector3(1523.0981f, -2139.4302f, 76.97391f),
				Rotation = new Vector3(0f, 0f, -1.5924039f)
			},
			new CachePosition
			{
				Pos = new Vector3(1559.1147f, -2082.8413f, 77.10811f),
				Rotation = new Vector3(0f, 0f, 65.99942f)
			},
			new CachePosition
			{
				Pos = new Vector3(1609.4719f, -1722.0518f, 88.00309f),
				Rotation = new Vector3(0f, 0f, 122.20086f)
			},
			new CachePosition
			{
				Pos = new Vector3(1573.144f, -1663.1478f, 88.21016f),
				Rotation = new Vector3(0f, 0f, 112.489204f)
			},
			new CachePosition
			{
				Pos = new Vector3(1558.745f, -1705.6509f, 88.34544f),
				Rotation = new Vector3(0f, 0f, 109.1546f)
			},
			new CachePosition
			{
				Pos = new Vector3(1700.2031f, -1733.0153f, 112.62532f),
				Rotation = new Vector3(0f, 0f, 20.735756f)
			},
			new CachePosition
			{
				Pos = new Vector3(1679.7021f, -1692.9404f, 112.53554f),
				Rotation = new Vector3(0f, 0f, -134.00867f)
			},
			new CachePosition
			{
				Pos = new Vector3(1674.6936f, -1675.0535f, 112.5314f),
				Rotation = new Vector3(0f, 0f, -23.553879f)
			},
			new CachePosition
			{
				Pos = new Vector3(1717.8392f, -1686.7809f, 112.47877f),
				Rotation = new Vector3(0f, 0f, 16.92559f)
			},
			new CachePosition
			{
				Pos = new Vector3(1745.9402f, -1683.2224f, 112.67693f),
				Rotation = new Vector3(0f, 0f, 30.023407f)
			},
			new CachePosition
			{
				Pos = new Vector3(1735.6853f, -1651.9457f, 112.6135f),
				Rotation = new Vector3(0f, 0f, 20.987858f)
			},
			new CachePosition
			{
				Pos = new Vector3(214.76599f, 2785.0771f, 45.650185f),
				Rotation = new Vector3(0f, 0f, 90.3444f)
			},
			new CachePosition
			{
				Pos = new Vector3(164.57791f, 2791.6802f, 43.809772f),
				Rotation = new Vector3(0f, 0f, 38.337017f)
			},
			new CachePosition
			{
				Pos = new Vector3(1713.7856f, 3328.1926f, 41.169464f),
				Rotation = new Vector3(0f, 0f, 38.337017f)
			},
			new CachePosition
			{
				Pos = new Vector3(1686.3014f, 3292.7761f, 41.127502f),
				Rotation = new Vector3(0f, 0f, 177.27354f)
			},
			new CachePosition
			{
				Pos = new Vector3(1366.8026f, 4313.6484f, 37.89464f),
				Rotation = new Vector3(0f, 0f, 152.60197f)
			},
			new CachePosition
			{
				Pos = new Vector3(1350.8035f, 4392.1973f, 44.493744f),
				Rotation = new Vector3(0f, 0f, -70.41036f)
			},
			new CachePosition
			{
				Pos = new Vector3(2140.0645f, 4787.996f, 40.97033f),
				Rotation = new Vector3(0f, 0f, -37.33351f)
			},
			new CachePosition
			{
				Pos = new Vector3(2935.104f, 4627.4453f, 48.721497f),
				Rotation = new Vector3(0f, 0f, 46.484474f)
			}
		};

		public static CachePosition[][] DangerousMechanicalZones = new CachePosition[3][]
		{
			new CachePosition[13]
			{
				new CachePosition
				{
					Pos = new Vector3(893.48724f, -1659.8075f, 30.183704f),
					Rotation = new Vector3(0f, 0f, 10.216255f)
				},
				new CachePosition
				{
					Pos = new Vector3(900.5178f, -1684.3386f, 47.12924f),
					Rotation = new Vector3(0f, 0f, 0.33272582f)
				},
				new CachePosition
				{
					Pos = new Vector3(919.8962f, -1685.1172f, 42.056797f),
					Rotation = new Vector3(0f, 0f, -3.0248036f)
				},
				new CachePosition
				{
					Pos = new Vector3(944.71796f, -1668.9221f, 42.0568f),
					Rotation = new Vector3(0f, 0f, -5.7119775f)
				},
				new CachePosition
				{
					Pos = new Vector3(944.05365f, -1689.7053f, 42.05685f),
					Rotation = new Vector3(0f, 0f, -1.4892681f)
				},
				new CachePosition
				{
					Pos = new Vector3(947.12823f, -1722.1206f, 30.722458f),
					Rotation = new Vector3(0f, 0f, -7.2073927f)
				},
				new CachePosition
				{
					Pos = new Vector3(875.49664f, -1718.4395f, 41.221783f),
					Rotation = new Vector3(0f, 0f, 146.53436f)
				},
				new CachePosition
				{
					Pos = new Vector3(947.3117f, -1736.905f, 41.1207f),
					Rotation = new Vector3(0f, 0f, -94.04487f)
				},
				new CachePosition
				{
					Pos = new Vector3(980.6761f, -1739.7551f, 37.638443f),
					Rotation = new Vector3(0f, 0f, -98.78323f)
				},
				new CachePosition
				{
					Pos = new Vector3(1012.21454f, -1722.781f, 52.29939f),
					Rotation = new Vector3(0f, 0f, -32.08522f)
				},
				new CachePosition
				{
					Pos = new Vector3(994.68915f, -1703.9884f, 41.138054f),
					Rotation = new Vector3(0f, 0f, -5.5228906f)
				},
				new CachePosition
				{
					Pos = new Vector3(998.2083f, -1683.786f, 41.138046f),
					Rotation = new Vector3(0f, 0f, -2.807071f)
				},
				new CachePosition
				{
					Pos = new Vector3(1007.24243f, -1660.4287f, 33.571148f),
					Rotation = new Vector3(0f, 0f, -3.5576541f)
				}
			},
			new CachePosition[13]
			{
				new CachePosition
				{
					Pos = new Vector3(2889.6545f, 1516.0941f, 24.96715f),
					Rotation = new Vector3(0f, 0f, 165.80293f)
				},
				new CachePosition
				{
					Pos = new Vector3(2858.9028f, 1453.6296f, 24.567553f),
					Rotation = new Vector3(0f, 0f, 174.83273f)
				},
				new CachePosition
				{
					Pos = new Vector3(2814.1296f, 1510.4441f, 24.728743f),
					Rotation = new Vector3(0f, 0f, -16.13408f)
				},
				new CachePosition
				{
					Pos = new Vector3(2763.4038f, 1503.7715f, 30.79179f),
					Rotation = new Vector3(0f, 0f, 42.416485f)
				},
				new CachePosition
				{
					Pos = new Vector3(2735.7944f, 1526.7131f, 24.500704f),
					Rotation = new Vector3(0f, 0f, 160.81247f)
				},
				new CachePosition
				{
					Pos = new Vector3(2705.4788f, 1531.4979f, 20.822895f),
					Rotation = new Vector3(0f, 0f, -44.615803f)
				},
				new CachePosition
				{
					Pos = new Vector3(2752.4004f, 1528.4274f, 24.98159f),
					Rotation = new Vector3(0f, 0f, -16.265848f)
				},
				new CachePosition
				{
					Pos = new Vector3(2742.9966f, 1539.4889f, 24.500704f),
					Rotation = new Vector3(0f, 0f, -15.790303f)
				},
				new CachePosition
				{
					Pos = new Vector3(2761.8132f, 1555.698f, 24.50097f),
					Rotation = new Vector3(0f, 0f, -14.844924f)
				},
				new CachePosition
				{
					Pos = new Vector3(2741.6306f, 1582.9214f, 24.495977f),
					Rotation = new Vector3(0f, 0f, 76.186615f)
				},
				new CachePosition
				{
					Pos = new Vector3(2743.882f, 1561.9265f, 32.50754f),
					Rotation = new Vector3(0f, 0f, -12.570279f)
				},
				new CachePosition
				{
					Pos = new Vector3(2762.1658f, 1563.9524f, 40.333668f),
					Rotation = new Vector3(0f, 0f, -17.864414f)
				},
				new CachePosition
				{
					Pos = new Vector3(2663.2207f, 1574.5243f, 24.500664f),
					Rotation = new Vector3(0f, 0f, -1.2486268f)
				}
			},
			new CachePosition[15]
			{
				new CachePosition
				{
					Pos = new Vector3(2329.8516f, 3079.171f, 48.116905f),
					Rotation = new Vector3(0f, 0f, 176.53444f)
				},
				new CachePosition
				{
					Pos = new Vector3(2329.594f, 3056.765f, 48.15179f),
					Rotation = new Vector3(0f, 0f, -175.84605f)
				},
				new CachePosition
				{
					Pos = new Vector3(2329.614f, 3032.9092f, 48.151165f),
					Rotation = new Vector3(0f, 0f, 7.0707207f)
				},
				new CachePosition
				{
					Pos = new Vector3(2357.13f, 3083.5547f, 48.152966f),
					Rotation = new Vector3(0f, 0f, 4.629912f)
				},
				new CachePosition
				{
					Pos = new Vector3(2380.2273f, 3100.1074f, 48.219635f),
					Rotation = new Vector3(0f, 0f, -85.61666f)
				},
				new CachePosition
				{
					Pos = new Vector3(2401.3135f, 3136.4387f, 48.1533f),
					Rotation = new Vector3(0f, 0f, -22.803308f)
				},
				new CachePosition
				{
					Pos = new Vector3(2430.2344f, 3151.0256f, 48.155125f),
					Rotation = new Vector3(0f, 0f, 3.5412889f)
				},
				new CachePosition
				{
					Pos = new Vector3(2427.515f, 3124.321f, 48.12979f),
					Rotation = new Vector3(0f, 0f, 0.9171441f)
				},
				new CachePosition
				{
					Pos = new Vector3(2422.3108f, 3092.1501f, 48.33641f),
					Rotation = new Vector3(0f, 0f, 23.188013f)
				},
				new CachePosition
				{
					Pos = new Vector3(2426.2556f, 3049.8499f, 48.157867f),
					Rotation = new Vector3(0f, 0f, -179.39839f)
				},
				new CachePosition
				{
					Pos = new Vector3(2368.662f, 3031.1958f, 50.867947f),
					Rotation = new Vector3(0f, 0f, -176.37318f)
				},
				new CachePosition
				{
					Pos = new Vector3(2399.0215f, 3054.9766f, 48.15285f),
					Rotation = new Vector3(0f, 0f, 155.26624f)
				},
				new CachePosition
				{
					Pos = new Vector3(2393.6184f, 3071.1409f, 48.16292f),
					Rotation = new Vector3(0f, 0f, -19.692144f)
				},
				new CachePosition
				{
					Pos = new Vector3(2352.7449f, 3118.9849f, 48.208706f),
					Rotation = new Vector3(0f, 0f, -149.42123f)
				},
				new CachePosition
				{
					Pos = new Vector3(2357.7f, 3145.384f, 48.208908f),
					Rotation = new Vector3(0f, 0f, -19.182217f)
				}
			}
		};

		public static CachePosition[][] DangerousIndustrialZones = new CachePosition[4][]
		{
			new CachePosition[12]
			{
				new CachePosition
				{
					Pos = new Vector3(458.4786f, -3102.5671f, 22.18168f),
					Rotation = new Vector3(0f, 0f, -0.84755814f)
				},
				new CachePosition
				{
					Pos = new Vector3(471.8845f, -3116.9946f, 6.0700583f),
					Rotation = new Vector3(0f, 0f, -141.5087f)
				},
				new CachePosition
				{
					Pos = new Vector3(517.4602f, -3119.4563f, 6.069794f),
					Rotation = new Vector3(0f, 0f, -174.21312f)
				},
				new CachePosition
				{
					Pos = new Vector3(537.3453f, -3119.5334f, 6.069792f),
					Rotation = new Vector3(0f, 0f, -174.33344f)
				},
				new CachePosition
				{
					Pos = new Vector3(552.7187f, -3117.6165f, 6.0697956f),
					Rotation = new Vector3(0f, 0f, -179.54164f)
				},
				new CachePosition
				{
					Pos = new Vector3(566.4188f, -3106.7832f, 6.069259f),
					Rotation = new Vector3(0f, 0f, 140.81624f)
				},
				new CachePosition
				{
					Pos = new Vector3(592.5467f, -3157.4558f, 6.0692606f),
					Rotation = new Vector3(0f, 0f, 58.76297f)
				},
				new CachePosition
				{
					Pos = new Vector3(590.5572f, -3233.9565f, 6.0694785f),
					Rotation = new Vector3(0f, 0f, -178.24101f)
				},
				new CachePosition
				{
					Pos = new Vector3(593.0992f, -3267.647f, 6.069599f),
					Rotation = new Vector3(0f, 0f, -161.51065f)
				},
				new CachePosition
				{
					Pos = new Vector3(587.07074f, -3292.7913f, 6.0695596f),
					Rotation = new Vector3(0f, 0f, -172.33382f)
				},
				new CachePosition
				{
					Pos = new Vector3(481.77917f, -3268.438f, 6.069258f),
					Rotation = new Vector3(0f, 0f, -2.2398512f)
				},
				new CachePosition
				{
					Pos = new Vector3(467.3707f, -3212.72f, 7.0563226f),
					Rotation = new Vector3(0f, 0f, 3.7590218f)
				}
			},
			new CachePosition[12]
			{
				new CachePosition
				{
					Pos = new Vector3(109.93022f, -340.0198f, 55.49678f),
					Rotation = new Vector3(0f, 0f, -25.57642f)
				},
				new CachePosition
				{
					Pos = new Vector3(105.59819f, -375.2275f, 55.49683f),
					Rotation = new Vector3(0f, 0f, 166.55925f)
				},
				new CachePosition
				{
					Pos = new Vector3(77.721344f, -351.91306f, 55.508392f),
					Rotation = new Vector3(0f, 0f, 62.538754f)
				},
				new CachePosition
				{
					Pos = new Vector3(73.56752f, -338.74365f, 55.508343f),
					Rotation = new Vector3(0f, 0f, 74.47921f)
				},
				new CachePosition
				{
					Pos = new Vector3(57.632202f, -331.63852f, 55.50839f),
					Rotation = new Vector3(0f, 0f, 70.497154f)
				},
				new CachePosition
				{
					Pos = new Vector3(47.8522f, -374.62192f, 45.559223f),
					Rotation = new Vector3(0f, 0f, -87.74233f)
				},
				new CachePosition
				{
					Pos = new Vector3(53.11449f, -383.40335f, 45.500652f),
					Rotation = new Vector3(0f, 0f, 71.17323f)
				},
				new CachePosition
				{
					Pos = new Vector3(49.769207f, -385.49796f, 45.558704f),
					Rotation = new Vector3(0f, 0f, -136.01976f)
				},
				new CachePosition
				{
					Pos = new Vector3(41.817772f, -412.34073f, 45.601803f),
					Rotation = new Vector3(0f, 0f, 164.45074f)
				},
				new CachePosition
				{
					Pos = new Vector3(37.205948f, -431.92416f, 45.55894f),
					Rotation = new Vector3(0f, 0f, 159.24255f)
				},
				new CachePosition
				{
					Pos = new Vector3(21.21165f, -436.78427f, 45.55774f),
					Rotation = new Vector3(0f, 0f, -164.52441f)
				},
				new CachePosition
				{
					Pos = new Vector3(19.75539f, -402.63358f, 45.558937f),
					Rotation = new Vector3(0f, 0f, 21.366005f)
				}
			},
			new CachePosition[12]
			{
				new CachePosition
				{
					Pos = new Vector3(1137.5453f, 2087.0818f, 55.737896f),
					Rotation = new Vector3(0f, 0f, -175.81741f)
				},
				new CachePosition
				{
					Pos = new Vector3(1087.17f, 2103.7024f, 53.744904f),
					Rotation = new Vector3(0f, 0f, 61.129276f)
				},
				new CachePosition
				{
					Pos = new Vector3(1088.7974f, 2154.2625f, 54.43129f),
					Rotation = new Vector3(0f, 0f, -45.584106f)
				},
				new CachePosition
				{
					Pos = new Vector3(1067.4028f, 2228.7673f, 49.39784f),
					Rotation = new Vector3(0f, 0f, 21.280067f)
				},
				new CachePosition
				{
					Pos = new Vector3(1047.9464f, 2282.8071f, 49.701153f),
					Rotation = new Vector3(0f, 0f, 53.010475f)
				},
				new CachePosition
				{
					Pos = new Vector3(990.93176f, 2278.7407f, 49.14803f),
					Rotation = new Vector3(0f, 0f, 40.13038f)
				},
				new CachePosition
				{
					Pos = new Vector3(917.0881f, 2283.1587f, 48.80588f),
					Rotation = new Vector3(0f, 0f, 31.518822f)
				},
				new CachePosition
				{
					Pos = new Vector3(876.26556f, 2393.8254f, 53.91946f),
					Rotation = new Vector3(0f, 0f, 8.23382f)
				},
				new CachePosition
				{
					Pos = new Vector3(948.2011f, 2404.445f, 51.18333f),
					Rotation = new Vector3(0f, 0f, 21.451956f)
				},
				new CachePosition
				{
					Pos = new Vector3(1024.4584f, 2455.2656f, 49.56538f),
					Rotation = new Vector3(0f, 0f, 110.19738f)
				},
				new CachePosition
				{
					Pos = new Vector3(1007.683f, 2501.6538f, 51.397743f),
					Rotation = new Vector3(0f, 0f, -75.05132f)
				},
				new CachePosition
				{
					Pos = new Vector3(1044.6289f, 2523.7297f, 45.236626f),
					Rotation = new Vector3(0f, 0f, -64.19378f)
				}
			},
			new CachePosition[7]
			{
				new CachePosition
				{
					Pos = new Vector3(2061.293f, 3171.8945f, 45.168922f),
					Rotation = new Vector3(0f, 0f, -132.97736f)
				},
				new CachePosition
				{
					Pos = new Vector3(2069.7805f, 3192.7063f, 45.18645f),
					Rotation = new Vector3(0f, 0f, 154.46411f)
				},
				new CachePosition
				{
					Pos = new Vector3(450.2145f, 3535.878f, 33.330723f),
					Rotation = new Vector3(0f, 0f, 152.55042f)
				},
				new CachePosition
				{
					Pos = new Vector3(376.02597f, 3568.44f, 33.292225f),
					Rotation = new Vector3(0f, 0f, -75.87638f)
				},
				new CachePosition
				{
					Pos = new Vector3(1670.3514f, 4971.8804f, 42.283142f),
					Rotation = new Vector3(0f, 0f, -137.08545f)
				},
				new CachePosition
				{
					Pos = new Vector3(72.08755f, 6482.15f, 31.384125f),
					Rotation = new Vector3(0f, 0f, -175.91481f)
				},
				new CachePosition
				{
					Pos = new Vector3(17.561213f, 6532.654f, 31.376385f),
					Rotation = new Vector3(0f, 0f, -43.303738f)
				}
			}
		};

		public static CachePosition[][] DangerousChemicalZones = new CachePosition[4][]
		{
			new CachePosition[9]
			{
				new CachePosition
				{
					Pos = new Vector3(1743.4238f, -1622.268f, 112.494514f),
					Rotation = new Vector3(0f, 0f, -77.70985f)
				},
				new CachePosition
				{
					Pos = new Vector3(1762.1304f, -1570.9945f, 112.636246f),
					Rotation = new Vector3(0f, 0f, -104.90815f)
				},
				new CachePosition
				{
					Pos = new Vector3(1769.6923f, -1625.8809f, 122.08112f),
					Rotation = new Vector3(0f, 0f, 94.343636f)
				},
				new CachePosition
				{
					Pos = new Vector3(1753.8555f, -1647.5469f, 112.64107f),
					Rotation = new Vector3(0f, 0f, -141.66339f)
				},
				new CachePosition
				{
					Pos = new Vector3(1697.0352f, -1638.1743f, 112.438934f),
					Rotation = new Vector3(0f, 0f, 9.471409f)
				},
				new CachePosition
				{
					Pos = new Vector3(1680.176f, -1594.803f, 112.44262f),
					Rotation = new Vector3(0f, 0f, 5.191408f)
				},
				new CachePosition
				{
					Pos = new Vector3(1706.9268f, -1553.949f, 112.63942f),
					Rotation = new Vector3(0f, 0f, -167.14282f)
				},
				new CachePosition
				{
					Pos = new Vector3(1691.4318f, -1516.3876f, 112.957184f),
					Rotation = new Vector3(0f, 0f, -110.37417f)
				},
				new CachePosition
				{
					Pos = new Vector3(1733.0134f, -1445.9397f, 112.58442f),
					Rotation = new Vector3(0f, 0f, -122.43493f)
				}
			},
			new CachePosition[3]
			{
				new CachePosition
				{
					Pos = new Vector3(497.78452f, -527.3755f, 24.751165f),
					Rotation = new Vector3(0f, 0f, 175.98439f)
				},
				new CachePosition
				{
					Pos = new Vector3(548.0372f, -503.3023f, 24.754536f),
					Rotation = new Vector3(0f, 0f, -19.49161f)
				},
				new CachePosition
				{
					Pos = new Vector3(606.6186f, -441.48853f, 24.744926f),
					Rotation = new Vector3(0f, 0f, 126.52096f)
				}
			},
			new CachePosition[15]
			{
				new CachePosition
				{
					Pos = new Vector3(3470.9216f, 3702.967f, 33.109783f),
					Rotation = new Vector3(0f, 0f, 173.5264f)
				},
				new CachePosition
				{
					Pos = new Vector3(3464.8752f, 3664.459f, 41.335373f),
					Rotation = new Vector3(0f, 0f, -6.6745424f)
				},
				new CachePosition
				{
					Pos = new Vector3(3496.1375f, 3657.571f, 41.34029f),
					Rotation = new Vector3(0f, 0f, -4.646277f)
				},
				new CachePosition
				{
					Pos = new Vector3(3541.0552f, 3643.2258f, 41.340332f),
					Rotation = new Vector3(0f, 0f, -10.404495f)
				},
				new CachePosition
				{
					Pos = new Vector3(3550.8687f, 3630.7485f, 41.34033f),
					Rotation = new Vector3(0f, 0f, -94.073524f)
				},
				new CachePosition
				{
					Pos = new Vector3(3551.9255f, 3658.2302f, 33.87487f),
					Rotation = new Vector3(0f, 0f, -17.016432f)
				},
				new CachePosition
				{
					Pos = new Vector3(3542.929f, 3666.0159f, 33.91115f),
					Rotation = new Vector3(0f, 0f, 49.4352f)
				},
				new CachePosition
				{
					Pos = new Vector3(3551.6824f, 3686.7827f, 33.8887f),
					Rotation = new Vector3(0f, 0f, -32.870174f)
				},
				new CachePosition
				{
					Pos = new Vector3(3587.4797f, 3670.0603f, 42.54735f),
					Rotation = new Vector3(0f, 0f, -96.54297f)
				},
				new CachePosition
				{
					Pos = new Vector3(3601.5952f, 3666.549f, 42.60687f),
					Rotation = new Vector3(0f, 0f, -100.00936f)
				},
				new CachePosition
				{
					Pos = new Vector3(3611.1353f, 3605.3328f, 41.340443f),
					Rotation = new Vector3(0f, 0f, 174.7296f)
				},
				new CachePosition
				{
					Pos = new Vector3(3551.0002f, 3701.0242f, 36.64257f),
					Rotation = new Vector3(0f, 0f, -179.19786f)
				},
				new CachePosition
				{
					Pos = new Vector3(3582.815f, 3727.5605f, 36.627087f),
					Rotation = new Vector3(0f, 0f, -66.239235f)
				},
				new CachePosition
				{
					Pos = new Vector3(3606.2632f, 3733.7847f, 37.44297f),
					Rotation = new Vector3(0f, 0f, -39.189888f)
				},
				new CachePosition
				{
					Pos = new Vector3(3634.514f, 3742.4434f, 43.368553f),
					Rotation = new Vector3(0f, 0f, -28.687586f)
				}
			},
			new CachePosition[15]
			{
				new CachePosition
				{
					Pos = new Vector3(-500.70837f, 5252.6084f, 80.61018f),
					Rotation = new Vector3(0f, 0f, 61.35273f)
				},
				new CachePosition
				{
					Pos = new Vector3(-483.06592f, 5290.641f, 80.61002f),
					Rotation = new Vector3(0f, 0f, -106.352005f)
				},
				new CachePosition
				{
					Pos = new Vector3(-535.5223f, 5293.031f, 74.174416f),
					Rotation = new Vector3(0f, 0f, 74.25575f)
				},
				new CachePosition
				{
					Pos = new Vector3(-561.44794f, 5255.295f, 70.50482f),
					Rotation = new Vector3(0f, 0f, 41.877895f)
				},
				new CachePosition
				{
					Pos = new Vector3(-567.8311f, 5291.9688f, 75.37638f),
					Rotation = new Vector3(0f, 0f, -34.88698f)
				},
				new CachePosition
				{
					Pos = new Vector3(-566.6422f, 5312.7817f, 73.60004f),
					Rotation = new Vector3(0f, 0f, -22.230352f)
				},
				new CachePosition
				{
					Pos = new Vector3(-556.42346f, 5320.3564f, 73.599785f),
					Rotation = new Vector3(0f, 0f, -56.510414f)
				},
				new CachePosition
				{
					Pos = new Vector3(-504.18466f, 5318.829f, 80.23986f),
					Rotation = new Vector3(0f, 0f, -122.43493f)
				},
				new CachePosition
				{
					Pos = new Vector3(-508.99487f, 5331.9214f, 80.26281f),
					Rotation = new Vector3(0f, 0f, 52.397396f)
				},
				new CachePosition
				{
					Pos = new Vector3(-525.07227f, 5337.202f, 80.2628f),
					Rotation = new Vector3(0f, 0f, 73.82028f)
				},
				new CachePosition
				{
					Pos = new Vector3(-535.1744f, 5364.985f, 74.891846f),
					Rotation = new Vector3(0f, 0f, 19.257526f)
				},
				new CachePosition
				{
					Pos = new Vector3(-461.71085f, 5339.587f, 83.48438f),
					Rotation = new Vector3(0f, 0f, -139.2455f)
				},
				new CachePosition
				{
					Pos = new Vector3(-588.2972f, 5355.911f, 70.405396f),
					Rotation = new Vector3(0f, 0f, -64.932884f)
				},
				new CachePosition
				{
					Pos = new Vector3(-592.2813f, 5344.714f, 70.26907f),
					Rotation = new Vector3(0f, 0f, -89.68466f)
				},
				new CachePosition
				{
					Pos = new Vector3(-589.2874f, 5330.8457f, 70.36569f),
					Rotation = new Vector3(0f, 0f, 165.75708f)
				}
			}
		};
	}

	public class Cache
	{
		public ExtObject? Obj { get; set; }

		public ExtColShape? Shape { get; set; }

		public ExtColShape? DropZone { get; set; }

		public Vector3 Position { get; set; } = new Vector3();

		public string? BoxType { get; set; }

		public int Index { get; set; }

		public int Dimension { get; set; }

		public bool IsHacked { get; set; }

		public bool IsBeingHacked { get; set; }

		public bool IsDangerousZone { get; set; }

		public bool LootReady { get; set; }

		public string LootPeriod { get; set; } = "";
	}

	public static readonly List<Cache> CacheList = new List<Cache>();

	private static int CurrentEventDimension;

	private static Timer? ScheduleTimer;

	private static int GlobalCacheIndex;

	private const int SpawnBatchSize = 10;

	private const int SpawnChunkDelayMs = 75;

	private static bool _bootScheduled;

	private static bool _spawnInProgress;

	private static bool _spawnCancelRequested;

	private static List<(string BoxType, CacheCoordinates.CachePosition Position, bool IsDangerous)>? _pendingSpawns;

	private static int _pendingSpawnIndex;

	private static readonly (string Type, int Hour, int Minute, bool Reduced)[] CacheSlots = new (string, int, int, bool)[42]
	{
		("Mechanical", 1, 15, true),
		("Mechanical", 3, 15, true),
		("Mechanical", 5, 15, true),
		("Mechanical", 7, 15, true),
		("Mechanical", 9, 15, true),
		("Mechanical", 11, 15, false),
		("Mechanical", 13, 15, false),
		("Mechanical", 15, 15, false),
		("Mechanical", 17, 15, false),
		("Mechanical", 19, 15, false),
		("Mechanical", 21, 15, false),
		("Mechanical", 23, 15, false),
		("Chemical", 1, 45, true),
		("Chemical", 3, 45, true),
		("Chemical", 5, 45, true),
		("Chemical", 7, 45, true),
		("Chemical", 9, 45, true),
		("Chemical", 11, 45, false),
		("Chemical", 13, 45, false),
		("Chemical", 15, 45, false),
		("Chemical", 17, 45, false),
		("Chemical", 19, 45, false),
		("Chemical", 21, 45, false),
		("Chemical", 23, 45, false),
		("Industrial", 1, 30, true),
		("Industrial", 3, 30, true),
		("Industrial", 5, 30, true),
		("Industrial", 7, 30, true),
		("Industrial", 9, 30, true),
		("Industrial", 11, 30, false),
		("Industrial", 13, 30, false),
		("Industrial", 15, 30, false),
		("Industrial", 17, 30, false),
		("Industrial", 19, 30, false),
		("Industrial", 21, 30, false),
		("Industrial", 23, 30, false),
		("Dangerous", 10, 0, false),
		("Dangerous", 14, 0, false),
		("Dangerous", 18, 0, false),
		("Dangerous", 22, 0, false),
		("Dangerous", 2, 0, true),
		("Dangerous", 6, 0, true)
	};

	private static readonly CacheLootSet NormalLoot = new CacheLootSet
	{
		Medical = new List<CacheLootItem>
		{
			new CacheLootItem
			{
				ItemId = ItemId.Bint,
				MinCount = 2,
				MaxCount = 5
			},
			new CacheLootItem
			{
				ItemId = ItemId.HealthKit,
				MinCount = 1,
				MaxCount = 2
			},
			new CacheLootItem
			{
				ItemId = ItemId.ExpiredEpinephrine,
				MinCount = 1,
				MaxCount = 3
			},
			new CacheLootItem
			{
				ItemId = ItemId.Cocaine,
				MinCount = 2,
				MaxCount = 5
			}
		},
		Technical = new List<CacheLootItem>
		{
			new CacheLootItem
			{
				ItemId = ItemId.Lockpick,
				MinCount = 1,
				MaxCount = 1
			},
			new CacheLootItem
			{
				ItemId = ItemId.Wrench,
				MinCount = 1,
				MaxCount = 1
			},
			new CacheLootItem
			{
				ItemId = ItemId.ScrewdriverSet,
				MinCount = 1,
				MaxCount = 1
			},
			new CacheLootItem
			{
				ItemId = ItemId.Pocket,
				MinCount = 1,
				MaxCount = 1
			}
		},
		Weapon = new List<CacheLootItem>
		{
			new CacheLootItem
			{
				ItemId = ItemId.PistolAmmo,
				MinCount = 20,
				MaxCount = 40
			},
			new CacheLootItem
			{
				ItemId = ItemId.SMGAmmo,
				MinCount = 20,
				MaxCount = 40
			},
			new CacheLootItem
			{
				ItemId = ItemId.RiflesAmmo,
				MinCount = 20,
				MaxCount = 40
			},
			new CacheLootItem
			{
				ItemId = ItemId.ShotgunsAmmo,
				MinCount = 8,
				MaxCount = 16
			}
		}
	};

	private static string CacheSlotKey(string type, int hour, int minute)
	{
		return $"cache.{type}.{hour}_{minute}";
	}

	public Repository()
	{
		ScheduleTimer = new Timer(60000.0);
		ScheduleTimer.Elapsed += OnTimedEvent;
		ScheduleTimer.AutoReset = true;
		ScheduleTimer.Enabled = false;
		if (!_bootScheduled)
		{
			_bootScheduled = true;
		}
	}

	public static void BootBlocking()
	{
		InitializeAllCaches();
		if (ScheduleTimer != null)
		{
			ScheduleTimer.Enabled = true;
		}
	}

	private static void OnTimedEvent(object source, ElapsedEventArgs e)
	{
		if (WorldBootGate.ShouldPauseBackgroundWorkers)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			if (!WorldBootGate.ShouldPauseBackgroundWorkers)
			{
				CheckAndUpdateCacheContents();
			}
		}, "OnTimedEvent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 138);
	}

	private static void CheckAndUpdateCacheContents()
	{
		(string, int, int, bool)[] cacheSlots = CacheSlots;
		for (int i = 0; i < cacheSlots.Length; i++)
		{
			(string, int, int, bool) tuple = cacheSlots[i];
			if (Schedule.DueDaily(CacheSlotKey(tuple.Item1, tuple.Item2, tuple.Item3), tuple.Item2, tuple.Item3))
			{
				UpdateCacheContentsByType(tuple.Item1, tuple.Item4, notify: true, ServerTime.NowMsk.Date.AddHours(tuple.Item2).AddMinutes(tuple.Item3));
			}
		}
	}

	private static void UpdateCacheContentsByType(string cacheType, bool reducedDrop = false, bool notify = true, DateTime? scheduledAt = null)
	{
		try
		{
			List<Cache> list = CacheList.Where((Cache c) => (!c.IsDangerousZone && c.BoxType == cacheType) || (cacheType == "Dangerous" && (c.BoxType == "Mechanical" || c.BoxType == "Industrial" || c.BoxType == "Chemical") && c.IsDangerousZone)).ToList();
			if (list.Count == 0)
			{
				return;
			}
			foreach (Cache item2 in list)
			{
				item2.IsHacked = false;
				item2.IsBeingHacked = false;
				item2.LootReady = false;
				item2.LootPeriod = (scheduledAt ?? ServerTime.NowMsk).ToString("yyyyMMddHHmm");
			}
			List<(int Index, string BoxType, bool IsDangerousZone, Cache Cache, string Period)> lootJobs = list.Select((Cache c) => (Index: c.Index, BoxType: c.BoxType, IsDangerousZone: c.IsDangerousZone, Cache: c, Period: c.LootPeriod)).ToList();
			int cacheCount = lootJobs.Count;
			bool notifyChat = notify;
			Trigger.SetTask(async () =>
			{
				try
				{
					await FillLoot().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, "UpdateCacheContentsByType", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 230);
			async Task FillLoot()
			{
				foreach (var job in lootJobs)
				{
					string bag = $"Tayniki_{job.Index}";
					string item = job.BoxType;
					if (item != null)
					{
						DateTime dateTime = scheduledAt ?? ServerTime.NowMsk;
						await WorldEventLoot.SeedAsync($"caches:v2:{dateTime:yyyyMMddHHmm}:{job.Index}", bag, "Tayniki", BuildLoot(item, job.IsDangerousZone, reducedDrop), NeptuneEvo.Chars.Repository.InventoryMaxSlots["Tayniki"], () => Trigger.RunOnMainThreadAsync(() => CacheList.Contains(job.Cache) && job.Cache.LootPeriod == job.Period, "UpdateCacheContentsByType", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 192)).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Cache cache = CacheList.FirstOrDefault((Cache cache2) => cache2.Index == job.Index);
							if (cache == job.Cache && cache.LootPeriod == job.Period)
							{
								cache.LootReady = true;
							}
						}, "UpdateCacheContentsByType", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 193).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				if (notifyChat)
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							SendCacheSpritesToAllPlayers();
							string arg = cacheType switch
							{
								"Mechanical" => "механической", 
								"Industrial" => "промышленной", 
								"Chemical" => "химической", 
								"Dangerous" => "опасных", 
								_ => cacheType.ToLower(), 
							};
							string arg2 = ((cacheType == "Dangerous") ? "зонах" : "зоне");
							string text = $"Тайники в {arg} {arg2} обновлены! Доступно {cacheCount} тайников.";
							NAPI.Chat.SendChatMessageToAll("~o~[ТАЙНИКИ] " + text);
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
						}
					}, "UpdateCacheContentsByType", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 202);
				}
				Console.WriteLine($"[Tainiki] Updated contents for {cacheCount} {cacheType} caches");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void FillCachesFromLastSlots()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		foreach (IGrouping<string, (string, int, int, bool)> item in from s in CacheSlots
			group s by s.Type)
		{
			(string, int, int, bool)? tuple = null;
			DateTime dateTime = DateTime.MinValue;
			foreach (var item2 in item)
			{
				DateTime dateTime2 = nowMsk.Date.AddHours(item2.Item2).AddMinutes(item2.Item3);
				if (dateTime2 > nowMsk)
				{
					dateTime2 = dateTime2.AddDays(-1.0);
				}
				if (!(dateTime2 > nowMsk) && !(dateTime2 <= dateTime))
				{
					dateTime = dateTime2;
					tuple = item2;
				}
			}
			if (tuple.HasValue)
			{
				(string, int, int, bool) value = tuple.Value;
				UpdateCacheContentsByType(value.Item1, value.Item4, notify: false, dateTime);
				Schedule.Remember(CacheSlotKey(value.Item1, value.Item2, value.Item3), dateTime);
			}
		}
	}

	[Command("starttainiki")]
	public static void StartTainiki(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "starttainiki"))
			{
				return;
			}
			Console.WriteLine("Starting Tainiki by " + player.Name);
			if (_spawnInProgress)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Тайники уже создаются...", 3000);
				return;
			}
			InitializeAllCaches();
			if (_spawnInProgress)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Тайники создаются...", 3000);
			}
			else if (CacheList.Count > 0)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Тайники активированы!", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось активировать тайники", 3000);
			}
			Console.WriteLine($"Tainiki activated at {DateTime.Now}");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in StartTainiki: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: " + ex.Message, 3000);
		}
	}

	[Command("cleartainiki")]
	public static void ClearTainiki(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "cleartainiki"))
			{
				Console.WriteLine("Clearing Tainiki by " + player.Name);
				ClearCaches();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Тайники очищены!", 3000);
				Console.WriteLine($"Tainiki cleared at {DateTime.Now}");
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in ClearTainiki: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: " + ex.Message, 3000);
		}
	}

	public static void InitializeAllCaches()
	{
		try
		{
			if (_spawnInProgress)
			{
				Console.WriteLine("[Tainiki] Cache spawn already in progress");
				return;
			}
			if (CacheList.Count > 0)
			{
				Console.WriteLine("[Tainiki] Caches already initialized");
				return;
			}
			CurrentEventDimension = 0;
			GlobalCacheIndex = 0;
			_spawnCancelRequested = false;
			List<(string, CacheCoordinates.CachePosition, bool)> list = new List<(string, CacheCoordinates.CachePosition, bool)>();
			AppendSingleSpawnJobs(list, "Mechanical", CacheCoordinates.MechanicalSingleCaches);
			AppendSingleSpawnJobs(list, "Industrial", CacheCoordinates.IndustrialSingleCaches);
			AppendSingleSpawnJobs(list, "Chemical", CacheCoordinates.ChemicalSingleCaches);
			AppendDangerousSpawnJobs(list, "Mechanical", CacheCoordinates.DangerousMechanicalZones);
			AppendDangerousSpawnJobs(list, "Industrial", CacheCoordinates.DangerousIndustrialZones);
			AppendDangerousSpawnJobs(list, "Chemical", CacheCoordinates.DangerousChemicalZones);
			_pendingSpawns = list;
			_pendingSpawnIndex = 0;
			_spawnInProgress = true;
			if (WorldBootGate.IsBlockingBoot)
			{
				while (_spawnInProgress && _pendingSpawns != null && _pendingSpawnIndex < _pendingSpawns.Count)
				{
					ProcessSpawnChunk();
				}
			}
			else
			{
				ProcessSpawnChunk();
			}
		}
		catch (Exception e)
		{
			_spawnInProgress = false;
			_pendingSpawns = null;
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void AppendSingleSpawnJobs(List<(string BoxType, CacheCoordinates.CachePosition Position, bool IsDangerous)> pending, string boxType, CacheCoordinates.CachePosition[] positions)
	{
		foreach (CacheCoordinates.CachePosition item in positions)
		{
			pending.Add((boxType, item, false));
		}
	}

	private static void AppendDangerousSpawnJobs(List<(string BoxType, CacheCoordinates.CachePosition Position, bool IsDangerous)> pending, string boxType, CacheCoordinates.CachePosition[][] zones)
	{
		foreach (CacheCoordinates.CachePosition[] array in zones)
		{
			foreach (CacheCoordinates.CachePosition item in array)
			{
				pending.Add((boxType, item, true));
			}
		}
	}

	private static void ProcessSpawnChunk()
	{
		try
		{
			if (_spawnCancelRequested)
			{
				_pendingSpawns = null;
				_pendingSpawnIndex = 0;
				_spawnInProgress = false;
				_spawnCancelRequested = false;
				return;
			}
			List<(string, CacheCoordinates.CachePosition, bool)> pendingSpawns = _pendingSpawns;
			if (pendingSpawns == null)
			{
				_spawnInProgress = false;
				return;
			}
			int num = Math.Min(_pendingSpawnIndex + 10, pendingSpawns.Count);
			for (int i = _pendingSpawnIndex; i < num; i++)
			{
				(string, CacheCoordinates.CachePosition, bool) tuple = pendingSpawns[i];
				SpawnOneCache(tuple.Item1, tuple.Item2, tuple.Item3);
			}
			_pendingSpawnIndex = num;
			if (_pendingSpawnIndex < pendingSpawns.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(75, () =>
					{
						Trigger.SetMainTask(ProcessSpawnChunk, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 426);
					}, isnapitask: true, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 426);
				}
			}
			else
			{
				_pendingSpawns = null;
				_pendingSpawnIndex = 0;
				_spawnInProgress = false;
				FillCachesFromLastSlots();
				Console.WriteLine($"[Tainiki] Initialized {CacheList.Count} caches total");
				SendCacheSpritesToAllPlayers();
			}
		}
		catch (Exception e)
		{
			_pendingSpawns = null;
			_pendingSpawnIndex = 0;
			_spawnInProgress = false;
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OnPlayerSpawn(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && CanAccessCachesMap(characterData) && CacheList.Count != 0)
				{
					ClientEvents.createCacheSprites(player, BuildCacheSpritesJson());
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static string BuildCacheSpritesJson()
	{
		return JsonConvert.SerializeObject(CacheList.Where((Cache c) => c.Obj != null && c.Obj.Exists).Select((Cache c) =>
		{
			ExtObject obj = c.Obj;
			Vector3 vector = ((obj != null) ? obj.Position : new Vector3());
			return new
			{
				x = vector.X,
				y = vector.Y,
				z = vector.Z,
				isHacked = c.IsHacked
			};
		}).ToList());
	}

	private static Vector3 GetCacheMapPosition(Cache cache)
	{
		if (cache != null)
		{
			return cache.Position;
		}
		return new Vector3();
	}

	private static bool CanAccessCachesMap(CharacterData characterData)
	{
		if (characterData.AdminLVL > 0 && characterData.AdminLVL < 9)
		{
			return false;
		}
		if (characterData.AdminLVL == 0 && characterData.LVL < 3)
		{
			return false;
		}
		return true;
	}

	[CustomEvent("server.caches.requestMap")]
	public static void RequestCachesMap(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!CanAccessCachesMap(characterData))
			{
				if (characterData.AdminLVL > 0 && characterData.AdminLVL < 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Доступ к тайникам имеют только администраторы 9 уровня и выше", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Карта тайников доступна с 3-го уровня", 3000);
				}
				ClientEvents.client_caches_mapData(player, "[]", false);
				return;
			}
			List<ClientcachesMapDataA0Item> value = CacheList.Select((Cache c) =>
			{
				Vector3 cacheMapPosition = GetCacheMapPosition(c);
				return new ClientcachesMapDataA0Item
				{
					i = c.Index,
					x = cacheMapPosition.X,
					y = cacheMapPosition.Y,
					t = c.BoxType,
					d = c.IsDangerousZone
				};
			}).ToList();
			ClientEvents.client_caches_mapData(player, EventJson.Of(value), true);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void SendCacheSpritesToAllPlayers()
	{
		try
		{
			if (CacheList.Count == 0)
			{
				return;
			}
			string a = BuildCacheSpritesJson();
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!(player == null) && player.Exists)
				{
					CharacterData characterData = player.GetCharacterData();
					if (characterData != null && CanAccessCachesMap(characterData))
					{
						ClientEvents.createCacheSprites(player, a);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void SpawnOneCache(string boxType, CacheCoordinates.CachePosition position, bool isDangerousZone)
	{
		GlobalCacheIndex++;
		int globalCacheIndex = GlobalCacheIndex;
		Cache cache = new Cache
		{
			Obj = new ExtObject(NAPI.Object.CreateObject(GetCacheObjectHash(boxType), new Vector3(position.Pos.X, position.Pos.Y, position.Pos.Z - 0.9f), position.Rotation, byte.MaxValue, (uint)CurrentEventDimension).Handle),
			Shape = CustomColShape.CreateCylinderColShape(position.Pos, 4f, 5f, (uint)CurrentEventDimension, ColShapeEnums.CachesOpen, globalCacheIndex),
			Position = position.Pos,
			BoxType = boxType,
			Index = globalCacheIndex,
			Dimension = CurrentEventDimension,
			IsDangerousZone = isDangerousZone
		};
		cache.Shape.SetData("BoxType", boxType);
		cache.Shape.SetData("Index", globalCacheIndex);
		cache.DropZone = CustomColShape.CreateCylinderColShape(position.Pos, 50f, 5f, (uint)CurrentEventDimension, ColShapeEnums.None, 0);
		CacheList.Add(cache);
	}

	private static uint GetCacheObjectHash(string boxType)
	{
		return boxType switch
		{
			"Chemical" => NAPI.Util.GetHashKey("ex_prop_crate_med_sc"), 
			"Industrial" => NAPI.Util.GetHashKey("imp_prop_impexp_boxwood_01"), 
			"Mechanical" => NAPI.Util.GetHashKey("prop_box_ammo03a"), 
			_ => NAPI.Util.GetHashKey("imp_prop_impexp_boxwood_01"), 
		};
	}

	public static void ClearCaches()
	{
		try
		{
			CancelSpawnPipeline();
			List<string> locationNames = CacheList.Select((Cache c) => $"Tayniki_{c.Index}").ToList();
			Trigger.SetTask(() =>
			{
				foreach (string item in locationNames)
				{
					try
					{
						NeptuneEvo.Chars.Repository.RemoveAll(item);
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}
			}, "ClearCaches", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 607);
			foreach (Cache cache in CacheList)
			{
				KeyClamp.ClearKeyClamp(ColShapeEnums.CachesOpen, cache.Index);
				if (cache.Obj != null && cache.Obj.Exists)
				{
					cache.Obj.Delete();
				}
				if (cache.Shape != null && cache.Shape.Exists)
				{
					cache.Shape.Delete();
				}
				if (cache.DropZone != null && cache.DropZone.Exists)
				{
					cache.DropZone.Delete();
				}
			}
			CacheList.Clear();
			GlobalCacheIndex = 0;
			ClientEvents.clearCacheSpritesForAll();
			ClientEvents.remove_blip_cachesForAll();
			ClientEvents.deleteTaynikisBlipForAll();
			ClientEvents.client_tayniki_removeForAll();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void CancelSpawnPipeline()
	{
		_spawnCancelRequested = true;
		_pendingSpawns = null;
		_pendingSpawnIndex = 0;
		_spawnInProgress = false;
	}

	[Interaction(ColShapeEnums.CachesOpen, true, false)]
	public void EnterCachesZone(ExtPlayer player, int index)
	{
	}

	[Interaction(ColShapeEnums.CachesOpen, false, false)]
	public void OpenCaches(ExtPlayer player, int index)
	{
		if (player.GetSessionData() == null || !player.Exists)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.AdminLVL > 0 && characterData.AdminLVL < 9)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Доступ к тайникам имеют только администраторы 9 уровня и выше", 3000);
			return;
		}
		if (characterData.AdminLVL == 0 && characterData.LVL < 3)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Открывать тайники можно с 3-го уровня", 3000);
			return;
		}
		Cache cache = CacheList.FirstOrDefault((Cache c) => c.Index == index);
		if (cache != null)
		{
			if (cache.IsHacked)
			{
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Tayniki", index.ToString(), 15, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Tayniki"]);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 159);
			}
			else if (cache.IsBeingHacked)
			{
				Trigger.SendChatMessage(player, LangFunc.GetText("Данный ящик уже взламывают"));
			}
			else if (!cache.LootReady)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Содержимое тайника ещё не готово.", 3000);
			}
			else
			{
				StartHacking(player, cache, index);
			}
		}
	}

	private void StartHacking(ExtPlayer player, Cache cache, int index)
	{
		if (!player.IsCharacterData() || !player.Exists)
		{
			return;
		}
		if (cache.IsHacked || cache.IsBeingHacked)
		{
			if (cache.IsHacked)
			{
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Tayniki", index.ToString(), 15, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Tayniki"]);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 159);
			}
			else
			{
				Trigger.SendChatMessage(player, LangFunc.GetText("Данный ящик уже взламывают"));
			}
			return;
		}
		cache.IsBeingHacked = true;
		Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 49);
		Commands.RPChat("sme", player, LangFunc.GetText("открывает ящик"));
		ClientEvents.fullblockMove(player, true);
		ClientEvents.freeze(player, true);
		ClientEvents.cache_showProgressBar(player, 10);
		_ = player.Name;
		string lootPeriod = cache.LootPeriod;
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(10000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (!Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2) || !player2.IsCharacterData())
				{
					if (CacheList.Contains(cache) && cache.LootPeriod == lootPeriod)
					{
						cache.IsBeingHacked = false;
					}
				}
				else
				{
					Cache cache2 = CacheList.FirstOrDefault((Cache c) => c.Index == index);
					if (cache2 != cache || cache2 == null || cache2.LootPeriod != lootPeriod)
					{
						ClientEvents.fullblockMove(player2, false);
						ClientEvents.freeze(player2, false);
						ClientEvents.cache_hideProgressBar(player2);
						Trigger.StopAnimation(player2);
					}
					else
					{
						cache2.IsHacked = true;
						cache2.IsBeingHacked = false;
						ExtObject obj = cache2.Obj;
						if (!(obj == null) && obj.Exists)
						{
							Vector3 position = obj.Position;
							foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
							{
								if (!(player3 == null) && player3.Exists)
								{
									CharacterData? characterData = player3.GetCharacterData();
									if (characterData == null || characterData.LVL >= 3)
									{
										ClientEvents.updateCacheSprite(player3, position.X, position.Y, position.Z, true);
									}
								}
							}
							ClientEvents.fullblockMove(player2, false);
							ClientEvents.freeze(player2, false);
							ClientEvents.cache_hideProgressBar(player2);
							NeptuneEvo.Chars.Repository.LoadOtherItemsData(player2, "Tayniki", index.ToString(), 15, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Tayniki"]);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 159);
							Trigger.StopAnimation(player2);
						}
					}
				}
			}, "StartHacking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 747);
		}, isnapitask: true, "StartHacking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 747);
	}

	public static bool ShouldCloseTaynikiOnExit(string? openLocationName, int exitIndex, DateTime now, DateTime graceUntil)
	{
		if (openLocationName == null || openLocationName != $"Tayniki_{exitIndex}")
		{
			return false;
		}
		if (now < graceUntil)
		{
			return false;
		}
		return true;
	}

	[Interaction(ColShapeEnums.CachesOpen, false, true)]
	public void ExitCachesZone(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && ShouldCloseTaynikiOnExit(sessionData.InventoryOtherLocationName, index, DateTime.Now, sessionData.TaynikiInventoryGraceUntil))
		{
			NeptuneEvo.Chars.Repository.OtherClose(player);
			ClientEvents.client_inventory_InitOtherData(player, 0);
		}
	}

	private static List<InventoryDomainService.WarehouseGrantLine> BuildLoot(string boxType, bool dangerous, bool reduced)
	{
		List<CacheLootItem>? source;
		if (boxType == "Chemical")
		{
			source = NormalLoot.Medical;
		}
		else
		{
			source = ((boxType == "Industrial") ? NormalLoot.Technical : NormalLoot.Weapon);
		}
		CacheLootItem[] array = source.OrderBy((CacheLootItem _) => ThreadSafeRandom.Next()).Take(ThreadSafeRandom.Next((!dangerous) ? 1 : 2, dangerous ? 4 : 3)).ToArray();
		List<InventoryDomainService.WarehouseGrantLine> loot = new List<InventoryDomainService.WarehouseGrantLine>();
		CacheLootItem[] array2 = array;
		foreach (CacheLootItem cacheLootItem in array2)
		{
			int num2 = ThreadSafeRandom.Next(cacheLootItem.MinCount, cacheLootItem.MaxCount + 1);
			if (dangerous && cacheLootItem.MaxCount > 1)
			{
				num2 *= 2;
			}
			if (reduced && num2 > 1)
			{
				num2 = Math.Max(1, num2 / 2);
			}
			Add(cacheLootItem.ItemId, num2);
		}
		if (boxType == "Mechanical")
		{
			if (ThreadSafeRandom.Next(100) < (dangerous ? 20 : 5))
			{
				Weapon((!dangerous) ? new ItemId[3]
				{
					ItemId.Revolver,
					ItemId.MicroSMG,
					ItemId.SawnOffShotgun
				} : new ItemId[3]
				{
					ItemId.AssaultRifleMk2,
					ItemId.TacticalRifle,
					ItemId.HeavyShotgun
				}, dangerous ? 30 : 20, dangerous ? 70 : 50);
			}
			if (dangerous && ThreadSafeRandom.Next(100) < 15)
			{
				ItemId[] array3 = new ItemId[5]
				{
					ItemId.cClip,
					ItemId.cGrip,
					ItemId.cSuppressor,
					ItemId.cScope,
					ItemId.cFlashlight
				};
				Add(array3[ThreadSafeRandom.Next(array3.Length)]);
			}
			if (dangerous && ThreadSafeRandom.Next(100) < 10)
			{
				Add(ItemId.BodyArmorLightCriminal, 1, BodyArmorSerial.Cache(50, 50));
			}
		}
		else if (boxType == "Industrial" && ThreadSafeRandom.Next(100) < (dangerous ? 15 : 2))
		{
			ItemId[] array4 = ((!dangerous) ? new ItemId[1] { ItemId.WireCutters } : new ItemId[3]
			{
				ItemId.WireCutters,
				ItemId.EcuProgrammer,
				ItemId.AngleGrinder
			});
			Add(array4[ThreadSafeRandom.Next(array4.Length)]);
		}
		else if ((boxType == "Chemical") & dangerous)
		{
			if (ThreadSafeRandom.Next(100) < 10)
			{
				Add(ItemId.ExpiredDefibrillator, 1, MedicalItemService.GetInitialDefibrillatorCharges(ItemId.ExpiredDefibrillator).ToString());
			}
			if (ThreadSafeRandom.Next(100) < 5)
			{
				Add(ItemId.self_reanimation);
			}
		}
		return loot;
		void Add(ItemId item, int count = 1, string data = "")
		{
			loot.Add(new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = item,
				Count = count,
				Data = data
			});
		}
		void Weapon(ItemId[] weapons, int min, int max)
		{
			ItemId itemId = weapons[ThreadSafeRandom.Next(weapons.Length)];
			int valueOrDefault = CustomDamage.WeaponsHP.GetValueOrDefault(itemId, 100);
			Add(itemId, 1, $"CACHE{Guid.NewGuid():N}_{Math.Max(1, valueOrDefault * ThreadSafeRandom.Next(min, max + 1) / 100)}");
		}
	}

	public static bool CreateCacheLoot(Cache cache)
	{
		try
		{
			if (cache == null || cache.Obj == null || !cache.Obj.Exists)
			{
				return false;
			}
			string locationName = $"Tayniki_{cache.Index}";
			string boxType = cache.BoxType;
			if (boxType == null)
			{
				return false;
			}
			bool isDangerous = cache.IsDangerousZone;
			int index = cache.Index;
			Trigger.SetTask(async () =>
			{
				try
				{
					await WorldEventLoot.SeedAsync($"caches:admin:{Guid.NewGuid():N}", locationName, "Tayniki", BuildLoot(boxType, isDangerous, reduced: false), NeptuneEvo.Chars.Repository.InventoryMaxSlots["Tayniki"]).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						Cache cache2 = CacheList.FirstOrDefault((Cache c) => c.Index == index);
						if (cache2 != null)
						{
							cache2.IsHacked = false;
							cache2.IsBeingHacked = false;
							cache2.LootReady = true;
							SendCacheSpritesToAllPlayers();
						}
					}, "CreateCacheLoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 879);
				}
				catch (Exception ex2)
				{
					Console.WriteLine("Error in CreateCacheLoot: " + ex2.Message);
				}
			}, "CreateCacheLoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Caches\\Controller.cs", 873);
			return true;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in CreateCacheLoot: " + ex.Message);
			return false;
		}
	}

	public static Cache GetCacheByIndex(int index)
	{
		return CacheList.FirstOrDefault((Cache c) => c.Index == index);
	}

	public static bool IsPlayerNearAnyCache(ExtPlayer player, float radius)
	{
		if (player == null || !player.Exists)
		{
			return false;
		}
		Vector3 position = player.Position;
		int dimension = (int)player.Dimension;
		foreach (Cache cache in CacheList)
		{
			if (!(cache.Obj == null) && cache.Obj.Exists && cache.Dimension == dimension && position.DistanceTo(cache.Obj.Position) <= radius)
			{
				return true;
			}
		}
		return false;
	}
}
