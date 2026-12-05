using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class AlcoFabrication : Script
{
	internal class Stock
	{
		public int Materials { get; set; }

		public Dictionary<ItemId, int> Products { get; } = Drinks.ToDictionary(((ItemId Item, int Price, int Materials) drink) => drink.Item, ((ItemId Item, int Price, int Materials) _) => 0);

		public float PriceModifier { get; set; }

		public ExtTextLabel? Label { get; set; }

		public Stock(int club, int mats, int[] legacyCounts, string? products, float price, Vector3 pos)
		{
			if (products != null)
			{
				foreach (KeyValuePair<ItemId, int> item in JsonConvert.DeserializeObject<Dictionary<ItemId, int>>(products) ?? throw new InvalidOperationException($"Invalid alcohol stock club={club}"))
				{
					if (Products.ContainsKey(item.Key))
					{
						Products[item.Key] = Math.Max(0, item.Value);
					}
				}
			}
			else
			{
				for (int num = 0; num < legacyCounts.Length; num++)
				{
					ItemId key = InventoryItemRetirement.Resolve(LegacyDrinks[club][num]);
					if (Products.ContainsKey(key))
					{
						Products[key] += Math.Max(0, legacyCounts[num]);
					}
				}
			}
			Materials = mats;
			PriceModifier = price;
			Label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel($"~w~Материалы: ~r~{mats}\n~w~Алкоголь: ~r~{Products.Values.Sum()}", pos, 30f, 0.3f, 0, default);
		}

		public void UpdateLabel()
		{
			if (Label == null)
			{
				return;
			}
			ExtTextLabel label = Label;
			string text;
			lock (this)
			{
				text = $"~w~Материалы: ~r~{Materials}\n~w~Алкоголь: ~r~{Products.Values.Sum()}";
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (label != null)
					{
						label.Text = text;
					}
				}
				catch (Exception arg)
				{
					Manager.Log.Write($"Stock.UpdateLabel Exception: {arg}");
				}
			}, "UpdateLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Fabrication.cs", 845);
		}
	}

	private static readonly nLog Log = new nLog("Fractions.Fabrication");

	private static int _moneyAttemptSeq;

	private static readonly SemaphoreSlim StockSaveGate = new SemaphoreSlim(1, 1);

	private static Dictionary<int, Vector3> EnterAlcoShop = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(-1388.761, -586.3921, 29.09945)
		},
		{
			12,
			new Vector3(-564.5512, 275.6993, 81.98249)
		},
		{
			13,
			new Vector3()
		}
	};

	private static Dictionary<int, Vector3> ExitAlcoShop = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(-1387.458, -588.3003, 29.19951)
		},
		{
			12,
			new Vector3(-564.487, 277.4747, 82.01633)
		},
		{
			13,
			new Vector3()
		}
	};

	private static Dictionary<int, string> ClubsNames = new Dictionary<int, string>
	{
		{ 10, "Клуб Bahama Mamas West" },
		{ 11, "Клуб Vanilla" },
		{ 12, "Клуб Tequilla" },
		{ 13, "Клуб Diamond" }
	};

	public static Dictionary<int, Stock> ClubsStocks = new Dictionary<int, Stock>();

	private static int MaxMats = 4000;

	private static Dictionary<int, Vector3> UnloadPoints = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(-1404.037, -633.443, 27.55337)
		},
		{
			11,
			new Vector3(141.3792, -1281.576, 28.2172)
		},
		{
			12,
			new Vector3(-562.1907, 302.23157, 83.16)
		},
		{
			13,
			new Vector3(975.3054, 7.2511, 80.5784)
		}
	};

	private static Dictionary<int, Vector3> BuyPoints = new Dictionary<int, Vector3>
	{
		{
			10,
			new Vector3(-1394.523, -602.7082, 29.19955)
		},
		{
			11,
			new Vector3(126.4378, -1282.892, 28.15849)
		},
		{
			12,
			new Vector3(-560.0757, 286.7839, 81.05637)
		},
		{
			13,
			new Vector3(945.4526, 16.871, 115.5442)
		}
	};

	private static readonly (ItemId Item, int Price, int Materials)[] Drinks = new (ItemId, int, int)[9]
	{
		(ItemId.Beer, 75, 5),
		(ItemId.RusDrink1, 75, 5),
		(ItemId.RusDrink3, 150, 10),
		(ItemId.YakDrink1, 75, 5),
		(ItemId.LcnDrink1, 75, 5),
		(ItemId.ArmDrink2, 115, 7),
		(ItemId.ArmDrink3, 150, 10),
		(ItemId.GrandClub, 150, 10),
		(ItemId.RedneckCocktail, 75, 5)
	};

	private static readonly Dictionary<int, ItemId[]> LegacyDrinks = new Dictionary<int, ItemId[]>
	{
		{
			10,
			new ItemId[3]
			{
				ItemId.LcnDrink1,
				ItemId.LcnDrink2,
				ItemId.LcnDrink3
			}
		},
		{
			11,
			new ItemId[3]
			{
				ItemId.RusDrink1,
				ItemId.RusDrink2,
				ItemId.RusDrink3
			}
		},
		{
			12,
			new ItemId[3]
			{
				ItemId.YakDrink1,
				ItemId.YakDrink2,
				ItemId.YakDrink3
			}
		},
		{
			13,
			new ItemId[3]
			{
				ItemId.ArmDrink1,
				ItemId.ArmDrink2,
				ItemId.ArmDrink3
			}
		}
	};

	public static Dictionary<ItemId, Vector3> AlcoPosOffset = new Dictionary<ItemId, Vector3>
	{
		{
			ItemId.LcnDrink1,
			new Vector3(0.15, -0.25, -0.1)
		},
		{
			ItemId.LcnDrink2,
			new Vector3(0.15, -0.25, -0.1)
		},
		{
			ItemId.LcnDrink3,
			new Vector3(0.15, -0.23, -0.1)
		},
		{
			ItemId.RusDrink1,
			new Vector3(0.15, -0.23, -0.1)
		},
		{
			ItemId.RusDrink2,
			new Vector3(0.15, -0.23, -0.1)
		},
		{
			ItemId.RusDrink3,
			new Vector3(0.15, -0.23, -0.1)
		},
		{
			ItemId.YakDrink1,
			new Vector3(0.12, -0.02, -0.03)
		},
		{
			ItemId.YakDrink2,
			new Vector3(0.15, -0.23, -0.1)
		},
		{
			ItemId.YakDrink3,
			new Vector3(0.15, 0.03, -0.06)
		},
		{
			ItemId.ArmDrink1,
			new Vector3(0.15, -0.18, -0.1)
		},
		{
			ItemId.ArmDrink2,
			new Vector3(0.15, -0.18, -0.1)
		},
		{
			ItemId.ArmDrink3,
			new Vector3(0.15, -0.18, -0.1)
		}
	};

	public static Dictionary<ItemId, Vector3> AlcoRotOffset = new Dictionary<ItemId, Vector3>
	{
		{
			ItemId.LcnDrink1,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.LcnDrink2,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.LcnDrink3,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.RusDrink1,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.RusDrink2,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.RusDrink3,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.YakDrink1,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.YakDrink2,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.YakDrink3,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.ArmDrink1,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.ArmDrink2,
			new Vector3(-80f, 0f, 0f)
		},
		{
			ItemId.ArmDrink3,
			new Vector3(-80f, 0f, 0f)
		}
	};

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.AlcoFabrication.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			if (Main.ServerSettings.IsDeleteProp)
			{
				NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_strip_door_01"), new Vector3(127.9552, -1298.503, 29.41962), 30f);
			}
			if (Main.ServerSettings.IsCreateProp)
			{
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("v_ilev_ph_gendoor006"), new Vector3(-1386.99683, -586.663208, 30.4694996), new Vector3(0.0, 0.0, 33.9277153), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("v_ilev_ph_gendoor006"), new Vector3(-1389.17236, -588.086914, 30.4694996), new Vector3(0.0, 0.0, -147.719879), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1397.15088, -598.213379, 29.3224068), new Vector3(0.0, 0.0, -18.1152821), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1397.08069, -600.813477, 29.3224068), new Vector3(0.0, 0.0, -138.115219), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1399.99353, -600.623291, 29.3224068), new Vector3(0.0, 0.0, 119.884583), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1401.09326, -601.223145, 29.3224068), new Vector3(0.0, 0.0, -24.1148987), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1399.75366, -602.2229, 29.3224068), new Vector3(0.0, 0.0, -41.9143143), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1399.51343, -604.222656, 29.3224068), new Vector3(0.0, 0.0, -94.9140701), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1401.00488, -606.364746, 29.3224068), new Vector3(0.0, 0.0, -161.913498), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1403.46729, -604.663086, 29.3224068), new Vector3(0.0, 0.0, 129.486343), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1404.37708, -603.463379, 29.3224068), new Vector3(0.0, 0.0, 124.486282), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1400.23792, -610.231201, 29.3224068), new Vector3(0.0, 0.0, 55.4857788), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1397.53857, -613.230469, 29.3224068), new Vector3(0.0, 0.0, -174.514252), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1395.72827, -611.990723, 29.3224068), new Vector3(0.0, 0.0, -104.513588), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1396.07861, -609.95874, 29.3224068), new Vector3(0.0, 0.0, -55.5132561), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1397.49976, -608.927734, 29.3224068), new Vector3(0.0, 0.0, -20.513237), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("apa_mp_h_stn_chairarm_03"), new Vector3(-1396.10718, -615.662598, 29.3224068), new Vector3(0.0, 0.0, -127.513763), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(371.9039, -990.349854, -98.0589447), new Vector3(0.0, 0.0, -89.7690125), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(376.57428, -990.049927, -96.4589691), new Vector3(0.0, 0.0, -179.769073), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(372.103912, -1004.65002, -98.0589447), new Vector3(0.0, 0.0, -89.7690048), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(377.604248, -1004.15015, -98.0589447), new Vector3(0.0, 0.0, 0.23099421), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(383.774689, -1004.15015, -98.0589447), new Vector3(0.0, 0.0, 90.2309723), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(381.704498, -992.852905, -98.0589447), new Vector3(0.0, 0.0, 90.2309647), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(388.004883, -998.751465, -98.0589447), new Vector3(0.0, 0.0, -179.769104), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(370.503998, -998.349854, -98.0589447), new Vector3(0.0, 0.0, -89.7690048), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(365.674225, -996.549805, -98.4589691), new Vector3(0.0, 0.0, -179.769073), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_huge_display_01"), new Vector3(365.594147, -998.883057, -98.4589691), new Vector3(0.0, 0.0, 0.231002808), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("lr_prop_clubstool_01"), new Vector3(376.016602, -999.739929, -100.028435), new Vector3(0.0, 0.0, 89.774147), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("lr_prop_clubstool_01"), new Vector3(375.938019, -1000.87671, -100.028435), new Vector3(0.0, 0.0, 81.4817657), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("lr_prop_clubstool_01"), new Vector3(375.919434, -1001.87073, -100.028435), new Vector3(0.0, 0.0, 109.426132), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("lr_prop_clubstool_01"), new Vector3(376.111938, -1003.08606, -100.028435), new Vector3(0.0, 0.0, 136.909775), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("lr_prop_clubstool_01"), new Vector3(375.815247, -990.539917, -99.7284622), new Vector3(0.0, 0.0, -4.8109498), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("p_yoga_mat_03_s"), new Vector3(373.065887, -999.187195, -98.9689713), new Vector3(8.40430744E-07, 89.9999466, 179.998123), byte.MaxValue, NAPI.GlobalDimension);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("hei_heist_kit_bin_01"), new Vector3(373.325378, -999.457397, -99.9999771), new Vector3(0.0, 0.0, 47.6214714), byte.MaxValue, NAPI.GlobalDimension);
			}
			Main.CreateBlip(new Main.BlipData(121, "Клуб Bahama Mamas West", new Vector3(-1388.761, -586.3921, 29.09945), 0, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(121, "Клуб Vanilla", new Vector3(141.3792, -1281.576, 28.2172), 0, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(121, "Клуб Tequilla", new Vector3(-564.5512, 275.6993, 81.98249), 0, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(136, "Кафе Stand Up", new Vector3(-439.601, 271.704, 82.015), 0, shortRange1: true));
			using (DataTable dataTable = MySQL.QueryRead("SHOW COLUMNS FROM `alcoclubs` LIKE 'drink_stock'"))
			{
				if (dataTable == null)
				{
					throw new InvalidOperationException("Alcohol stock schema query failed");
				}
				if (dataTable.Rows.Count == 0)
				{
					using MySqlCommand command = new MySqlCommand("ALTER TABLE `alcoclubs` ADD COLUMN `drink_stock` TEXT NULL");
					MySQL.ExecuteAsync(command).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
						.GetResult();
				}
			}
			using MySqlCommand command2 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `alcoclubs`"
			};
			using DataTable dataTable2 = MySQL.QueryRead(command2);
			if (dataTable2 == null || dataTable2.Rows.Count == 0)
			{
				Log.Write("DB alcoclubs return null result.", nLog.Type.Warn);
				return;
			}
			foreach (DataRow row in dataTable2.Rows)
			{
				if (row != null)
				{
					int num = Convert.ToInt32(row["id"]);
					if (LegacyDrinks.ContainsKey(num))
					{
						ClubsStocks.Add(num, new Stock(num, Convert.ToInt32(row["mats"]), new int[3]
						{
							Convert.ToInt32(row["alco1"]),
							Convert.ToInt32(row["alco2"]),
							Convert.ToInt32(row["alco3"])
						}, (row["drink_stock"] == DBNull.Value) ? null : Convert.ToString(row["drink_stock"]), (float)Convert.ToInt32(row["pricemod"]) / 100f, UnloadPoints[num] + new Vector3(0.0, 0.0, 0.8)));
					}
				}
			}
			foreach (KeyValuePair<int, Vector3> item in EnterAlcoShop)
			{
				CustomColShape.CreateCylinderColShape(item.Value, 1f, 2f, NAPI.GlobalDimension, ColShapeEnums.EnterAlcoShop, item.Key);
				NAPI.Marker.CreateMarker(1, item.Value - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				NAPI.TextLabel.CreateTextLabel("~w~Club\n\"" + ClubsNames[item.Key] + "\"", item.Value + new Vector3(0.0, 0.0, 0.5), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			}
			foreach (KeyValuePair<int, Vector3> item2 in ExitAlcoShop)
			{
				CustomColShape.CreateCylinderColShape(item2.Value, 1f, 2f, NAPI.GlobalDimension, ColShapeEnums.ExitAlcoShop, item2.Key);
				NAPI.Marker.CreateMarker(1, item2.Value - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				NAPI.TextLabel.CreateTextLabel("~w~Выход", item2.Value + new Vector3(0.0, 0.0, 0.5), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			}
			foreach (KeyValuePair<int, Vector3> unloadPoint in UnloadPoints)
			{
				CustomColShape.CreateCylinderColShape(unloadPoint.Value, 5f, 5f, NAPI.GlobalDimension, ColShapeEnums.UnloadPoints, unloadPoint.Key);
				NAPI.Marker.CreateMarker(1, unloadPoint.Value - new Vector3(0.0, 0.0, 4.5), new Vector3(), new Vector3(), 5f, new Color(255, 0, 0, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				NAPI.TextLabel.CreateTextLabel("~w~Разгрузить материалы", unloadPoint.Value + new Vector3(0.0, 0.0, 0.5), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			}
			foreach (KeyValuePair<int, Vector3> buyPoint in BuyPoints)
			{
				CustomColShape.CreateCylinderColShape(buyPoint.Value, 1.5f, 2f, NAPI.GlobalDimension, ColShapeEnums.BuyPoints, buyPoint.Key);
				NAPI.Marker.CreateMarker(1, buyPoint.Value - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
				NAPI.TextLabel.CreateTextLabel("~w~Купить алкоголь", buyPoint.Value + new Vector3(0.0, 0.0, 0.5), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.EnterAlcoShop, false, false)]
	public static void OnEnterAlcoShop(ExtPlayer player, int index)
	{
		try
		{
			if (player.GetFractionId() != index)
			{
				switch (index)
				{
				case 10:
					if (!Main.DoorsControl.ContainsKey("lcn_0") || Main.DoorsControl["lcn_0"])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
						return;
					}
					break;
				case 12:
					if (!Main.DoorsControl.ContainsKey("yk_2") || Main.DoorsControl["yk_2"])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
						return;
					}
					break;
				}
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(player, ExitAlcoShop[index] + new Vector3(0.0, 0.0, 1.2));
		}
		catch (Exception ex)
		{
			Log.Write("OnEnterAlcoShop Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ExitAlcoShop, false, false)]
	public static void OnExitAlcoShop(ExtPlayer player, int index)
	{
		try
		{
			if (player.GetFractionId() != index)
			{
				switch (index)
				{
				case 10:
					if (!Main.DoorsControl.ContainsKey("lcn_0") || Main.DoorsControl["lcn_0"])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
						return;
					}
					break;
				case 12:
					if (!Main.DoorsControl.ContainsKey("yk_2") || Main.DoorsControl["yk_2"])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
						return;
					}
					break;
				}
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(player, EnterAlcoShop[index] + new Vector3(0.0, 0.0, 1.2));
		}
		catch (Exception ex)
		{
			Log.Write("OnExitAlcoShop Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.UnloadPoints, false, false)]
	public static void OnUnloadPoints(ExtPlayer player, int index)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (fractionMemberData.Id != index)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubNotInFraction, Manager.GetName(index)), 3000);
			}
			else if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
			}
			else if (!(player.Vehicle == null))
			{
				int countItem = NeptuneEvo.Chars.Repository.getCountItem(VehicleManager.GetVehicleToInventory(player.Vehicle.NumberPlate), ItemId.Material);
				if (countItem == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarNoMats), 3000);
					return;
				}
				if (ClubsStocks[index].Materials >= MaxMats)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseFilled), 3000);
					return;
				}
				NeptuneEvo.Chars.Repository.Remove(null, VehicleManager.GetVehicleToInventory(player.Vehicle.NumberPlate), "vehicle", ItemId.Material, countItem);
				ClubsStocks[index].Materials += countItem;
				ClubsStocks[index].UpdateLabel();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FromCarToClubWarehouse), 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.FtableLoadedFromCarToClubWarehouse, countItem));
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnUnloadPoints Exception: " + ex.ToString());
		}
	}

	public static void SpankResistTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			SpankResistData spankResistData = sessionData.SpankResistData;
			if (spankResistData.Time-- <= 0)
			{
				if (sessionData.TimersData.SpankResistTimer != null)
				{
					Timers.Stop(sessionData.TimersData.SpankResistTimer);
				}
				sessionData.TimersData.SpankResistTimer = null;
				spankResistData.Time = 0;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResistTimer Exception: " + ex.ToString());
		}
	}

	public static void ApplyDamageResistBuff(ExtPlayer player, int percent, int seconds)
	{
		try
		{
			if (!GangCaptureRules.CanUseResistItem(player))
			{
				GangCaptureRules.NotifyResistBlocked(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				DamageResistBuffData damageResistBuff = sessionData.DamageResistBuff;
				damageResistBuff.Percent = percent;
				damageResistBuff.TimeLeft = seconds;
				if (sessionData.TimersData.DamageResistTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DamageResistTimer);
				}
				sessionData.TimersData.DamageResistTimer = Timers.Start(1000, () =>
				{
					DamageResistTimer(player);
				}, isnapitask: true, "ApplyDamageResistBuff", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Fabrication.cs", 480);
				DamageResistHelper.SyncClient(player, percent);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyDamageResistBuff Exception: {arg}");
		}
	}

	public static void DamageResistTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			DamageResistBuffData damageResistBuff = sessionData.DamageResistBuff;
			if (damageResistBuff.TimeLeft-- <= 0)
			{
				damageResistBuff.TimeLeft = 0;
				damageResistBuff.Percent = 0;
				if (sessionData.TimersData.DamageResistTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DamageResistTimer);
					sessionData.TimersData.DamageResistTimer = null;
				}
				DamageResistHelper.ClearClient(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DamageResistTimer Exception: {arg}");
		}
	}

	public static void AlkoResistTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			AlkoResistData alkoResistData = sessionData.AlkoResistData;
			if (alkoResistData.Time-- <= 0)
			{
				if (sessionData.TimersData.AlkoResistTimer != null)
				{
					Timers.Stop(sessionData.TimersData.AlkoResistTimer);
				}
				sessionData.TimersData.AlkoResistTimer = null;
				alkoResistData.Time = 0;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResistTimer Exception: " + ex.ToString());
		}
	}

	public static async Task SaveAlco()
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		await StockSaveGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			var array = await Trigger.RunOnMainThreadAsync(() => ClubsStocks.Select((KeyValuePair<int, Stock> keyValuePair) =>
			{
				lock (keyValuePair.Value)
				{
					return new
					{
						Id = keyValuePair.Key,
						Products = JsonConvert.SerializeObject(keyValuePair.Value.Products),
						PriceModifier = Convert.ToInt32(keyValuePair.Value.PriceModifier * 100f),
						Materials = keyValuePair.Value.Materials
					};
				}
			}).ToArray(), cancellationToken, "SaveAlco", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Fabrication.cs", 540).ConfigureAwait(continueOnCapturedContext: false);
			List<Exception> failures = new List<Exception>();
			var array2 = array;
			foreach (var entry in array2)
			{
				cancellationToken.ThrowIfCancellationRequested();
				try
				{
					using MySqlCommand command = new MySqlCommand("UPDATE `alcoclubs` SET `drink_stock`=@products,`pricemod`=@price,`mats`=@mats WHERE `id`=@id");
					command.Parameters.AddWithValue("@products", entry.Products);
					command.Parameters.AddWithValue("@price", entry.PriceModifier);
					command.Parameters.AddWithValue("@mats", entry.Materials);
					command.Parameters.AddWithValue("@id", entry.Id);
					await MySQL.ExecuteAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception ex2)
				{
					Log.Write($"SaveAlco Foreach Exception id={entry.Id}: {ex2}");
					failures.Add(ex2);
				}
			}
			if (failures.Count > 0)
			{
				throw new AggregateException("Alcohol stock persistence failed", failures);
			}
			Log.Write("Alco has been saved to DB", nLog.Type.Success);
		}
		finally
		{
			StockSaveGate.Release();
		}
	}

	[Interaction(ColShapeEnums.BuyPoints, false, false)]
	public static void OnBuyPoints(ExtPlayer player, int club)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			bool value = false;
			if (fractionMemberData != null)
			{
				FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null)
				{
					value = fractionData.Id == club && fractionMemberData.Rank >= fractionData.LeaderRank() - 1;
				}
			}
			if (!ClubsStocks.TryGetValue(club, out Stock stock))
			{
				return;
			}
			string a;
			lock (stock)
			{
				a = JsonConvert.SerializeObject(new
				{
					materials = stock.Materials,
					unlimited = true,
					drinks = Drinks.Select(((ItemId Item, int Price, int Materials) drink, int index) => new
					{
						index = index,
						itemId = (int)drink.Item,
						name = NeptuneEvo.Chars.Repository.ItemsInfo[drink.Item].Name,
						price = Convert.ToInt32((float)drink.Price * stock.PriceModifier)
					}).ToArray()
				});
			}
			ClientEvents.openAlco(player, club, a, value);
		}
		catch (Exception ex)
		{
			Log.Write("OpenBuyAlcoholMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("menu_alco")]
	public static async Task RemoteEvent_alcoMenu(ExtPlayer player, int action, int index, int count = 1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_alcoMenu(live, action, index, count);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_alcoMenu", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Fabrication.cs", 627) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				ClientEvents.client_club_result(player);
			}
			return;
		}
		if (!InboundArgs.menu_alcoArgs.TryParse(new object[3] { action, index, count }, out var dto, out var _))
		{
			ClientEvents.client_club_result(player);
			return;
		}
		action = dto.A0;
		index = dto.A1;
		count = dto.A2;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int fractionId = CustomColShape.GetDataToEnum(player, ColShapeEnums.BuyPoints);
			if (fractionId == -99)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionId);
			if (fractionData == null || action == 1 || !EconomyInputValidation.IsValidIndex(index, Drinks.Length) || !ClubsStocks.ContainsKey(fractionId))
			{
				return;
			}
			ItemId invItem = Drinks[index].Item;
			if (action != 3 && (InventoryItemRetirement.IsRemoved(invItem) || InventoryItemRetirement.Resolve(invItem) != invItem))
			{
				return;
			}
			switch (action)
			{
			case 0:
			case 4:
			{
				if (!EconomyInputValidation.IsPositiveAmount(count, 100))
				{
					break;
				}
				int price;
				string alcoOp;
				lock (ClubsStocks[fractionId])
				{
					if (NeptuneEvo.Chars.Repository.isFreeSlots(player, invItem, count) != 0)
					{
						break;
					}
					price = checked(Convert.ToInt32((float)Drinks[index].Price * ClubsStocks[fractionId].PriceModifier) * count);
					if (price <= 0 || (action == 0 && UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue))
					{
						break;
					}
					alcoOp = EconomyOperationKeys.ForAttempt("fraction", "buy_alco", characterData.UUID, $"{fractionId}:{index}:{count}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				}
				if (!((action != 4) ? (await EconomyMoneyDebit.TryDebitCharacterAsync(player, alcoOp, "fraction", "buy_alco", price, "buyAlco").ConfigureAwait(continueOnCapturedContext: false)) : (await EconomyGrants.CreditBankAsync(alcoOp, "fraction", "buy_alco", characterData.Bank, -price, "buyAlco", null, requireFunds: true).ConfigureAwait(continueOnCapturedContext: false))))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				bool delivered = false;
				try
				{
					(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", invItem, count).ConfigureAwait(continueOnCapturedContext: false);
					delivered = tuple.Item1 >= 0 && tuple.Item2 == 0;
					if (!delivered)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					lock (Manager.GetStockLock(fractionData.Id))
					{
						fractionData.Money += price;
					}
					GameLog.Money((action == 4) ? $"bank({characterData.Bank})" : $"player({characterData.UUID})", $"frac({fractionId})", price, "buyAlco");
				}
				finally
				{
					if (!delivered && action == 4)
					{
						string refundKey = "refund:" + alcoOp;
						EconomyGrants.ScheduleCharacterCredit(refundKey, async (CancellationToken ct) =>
						{
							using (SqlExecutionScope.Enter(ct))
							{
								return await EconomyGrants.CreditBankAsync(refundKey, "fraction", "refund", characterData.Bank, price, "buyAlcoRefund").ConfigureAwait(continueOnCapturedContext: false);
							}
						}, new DurableWorkOptions
						{
							OwnerUuid = characterData.UUID,
							MaxAttempts = int.MaxValue
						});
					}
					else if (!delivered)
					{
						EconomyMoneyDebit.EnqueueRefund(alcoOp, "fraction", characterData.UUID, price, "buyAlcoRefund");
					}
				}
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 37);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили {NeptuneEvo.Chars.Repository.ItemsInfo[invItem].Name} x{count}", 3000);
				break;
			}
			case 2:
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null || fractionMemberData.Id != fractionId || fractionMemberData.Rank < fractionData.LeaderRank() - 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
					break;
				}
				Stock stock = ClubsStocks[fractionId];
				int num = 0;
				int num2 = 0;
				lock (stock)
				{
					int num3 = stock.Products[invItem];
					if (num3 >= 80)
					{
						num = 1;
					}
					else if (stock.Materials < Drinks[index].Materials)
					{
						num = 2;
					}
					else
					{
						stock.Materials -= Drinks[index].Materials;
						stock.Products[invItem]++;
						num2 = num3 + 1;
					}
				}
				if (num != 0)
				{
					string msg = ((num == 1) ? ("На складе максимум " + NeptuneEvo.Chars.Repository.ItemsInfo[invItem].Name) : "На складе недостаточно материалов");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
				}
				else
				{
					stock.UpdateLabel();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы скрафтили {NeptuneEvo.Chars.Repository.ItemsInfo[invItem].Name}. На складе {num2}шт", 3000);
				}
				break;
			}
			case 3:
				Trigger.OpenInput(player, "Установить цену", "Введите цену для алкоголя в процентах", 3, "club_setprice");
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_alcoMenu Exception: " + ex.ToString());
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось купить напиток, попробуйте ещё раз", 3000);
		}
		finally
		{
			ClientEvents.client_club_result(player);
		}
	}

	public static void SetAlcoholPrice(ExtPlayer player, int price)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (!player.IsFractionLeader() || !ClubsStocks.ContainsKey(fractionId))
			{
				return;
			}
			if (price < 50 || price > 150)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Установите цену от 50% до 150%", 3000);
				return;
			}
			lock (ClubsStocks[fractionId])
			{
				ClubsStocks[fractionId].PriceModifier = (float)price / 100f;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы изменили цену алкогольной продукции до {price}%", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("SetAlcoholPrice Exception: " + ex.ToString());
		}
	}
}
