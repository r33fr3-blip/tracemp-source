using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Jobs.Fishing.Classes;
using NeptuneEvo.Jobs.Fishing.Store;
using NeptuneEvo.Jobs.Fishing.Store.Classes;

namespace NeptuneEvo.Jobs.Fishing.Data;

public class Config
{
	public const int SellLimitPerFish = 1500;

	public const int SellWindowHours = 12;

	public static readonly Dictionary<ItemId, RodData> RODS_DATA = new Dictionary<ItemId, RodData>
	{
		{
			ItemId.Rod,
			new RodData(1.0, 15, 60)
		},
		{
			ItemId.RodUpgraded,
			new RodData(0.5, 10, 45)
		},
		{
			ItemId.RodMk2,
			new RodData(0.25, 5, 30)
		}
	};

	public static List<FishItemData> FISH_ITEMS_DATA = new List<FishItemData>
	{
		new FishItemData(ItemId.Sterlad, 0, 50, 650000, 650000),
		new FishItemData(ItemId.Losos, 0, 50, 950000, 950000),
		new FishItemData(ItemId.Osetr, 0, 50, 1200000, 1200000),
		new FishItemData(ItemId.BlackAmur, 0, 50, 1500000, 1500000),
		new FishItemData(ItemId.Skat, 0, 40, 2000000, 2000000),
		new FishItemData(ItemId.Tunec, 0, 38, 2200000, 2200000),
		new FishItemData(ItemId.Malma, 0, 35, 2500000, 2500000),
		new FishItemData(ItemId.Fugu, 0, 30, 3000000, 3000000, new List<ItemId> { ItemId.RodMk2 })
	};

	public static readonly List<FishSpot> SPOTS_DATA = new List<FishSpot>
	{
		new FishSpot("Зона рыбалки", 50f, new Vector3(-1858.7178, -1241.8573, 8.615783), new List<SpotPosition>
		{
			new SpotPosition(-1849.4424f, -1251.1088f, 7.495778f, 140f, 10f),
			new SpotPosition(-1830.3875f, -1267.0994f, 7.4982624f, 140f, 10f),
			new SpotPosition(-1840.2538f, -1258.8212f, 7.4957886f, 140f, 10f),
			new SpotPosition(-1856.7246f, -1244.9999f, 7.4957905f, 140f, 10f),
			new SpotPosition(-1862.9568f, -1239.7794f, 7.4964943f, 140f, 10f),
			new SpotPosition(-1861.9534f, -1233.2709f, 7.4957886f, 140f, 10f),
			new SpotPosition(-4956f / (float)Math.E, -1266.721f, 7.4982834f, 140f, 10f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Osetr
		}),
		new FishSpot("Зона рыбалки", 600f, new Vector3(1164.3871, 3955.7603, 30.678583), new List<SpotPosition>
		{
			new SpotPosition(1164.3871f, 3955.7603f, 30.678583f, 140f, 100f),
			new SpotPosition(1644.0227f, 4163.5444f, 30.800299f, 140f, 100f),
			new SpotPosition(2030.1279f, 4291.861f, 31.193203f, 140f, 100f),
			new SpotPosition(579.75287f, 3918.1309f, 31.47704f, 140f, 100f),
			new SpotPosition(153.17334f, 4059.195f, 31.211226f, 140f, 100f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Losos,
			ItemId.Tunec
		}),
		new FishSpot("Зона рыбалки", 50f, new Vector3(-3428.3438, 968.1135, 8.346685), new List<SpotPosition>
		{
			new SpotPosition(-3428.3728f, 977.5574f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3174f, 975.5813f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.4053f, 973.5774f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3894f, 971.5653f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.4026f, 969.5649f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.4324f, 967.6427f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.4429f, 965.59174f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3037f, 963.61127f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3926f, 961.71027f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3042f, 959.6657f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3079f, 957.70685f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3054f, 955.59375f, 8.346692f, 93f, 10f),
			new SpotPosition(-3428.3435f, 953.67706f, 8.346692f, 93f, 10f)
		}, new List<ItemId>
		{
			ItemId.Losos,
			ItemId.BlackAmur,
			ItemId.Tunec,
			ItemId.Malma,
			ItemId.Fugu
		}),
		new FishSpot("Зона рыбалки", 20f, new Vector3(-192.40752, 789.36206, 198.10754), new List<SpotPosition>
		{
			new SpotPosition(-192.77943f, 790.0845f, 198.10757f, 93f, 20f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Osetr,
			ItemId.Malma
		}),
		new FishSpot("Зона рыбалки", 10f, new Vector3(-1548.5968, 4343.311, 1.4836367), new List<SpotPosition>
		{
			new SpotPosition(-1548.5968f, 4343.311f, 1.4836367f, 93f, 10f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Losos,
			ItemId.Tunec
		}),
		new FishSpot("Зона рыбалки", 10f, new Vector3(-1431.2411, 4318.6855, 1.1660756), new List<SpotPosition>
		{
			new SpotPosition(-1431.2411f, 4318.6855f, 1.1660756f, 93f, 10f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Losos,
			ItemId.Tunec
		}),
		new FishSpot("Зона рыбалки", 50f, new Vector3(-277.9763, 6638.35, 7.551846), new List<SpotPosition>
		{
			new SpotPosition(-277.9763f, 6638.35f, 7.551846f, 93f, 5f),
			new SpotPosition(-275.5613f, 6640.785f, 7.5526886f, 93f, 5f),
			new SpotPosition(-273.6339f, 6642.592f, 7.3942165f, 93f, 5f),
			new SpotPosition(-271.0382f, 6645.1035f, 7.3919325f, 93f, 5f),
			new SpotPosition(-281.81104f, 6634.5938f, 7.5199566f, 93f, 5f),
			new SpotPosition(-283.76434f, 6632.701f, 7.405982f, 93f, 5f),
			new SpotPosition(-285.76755f, 6630.83f, 7.2895026f, 93f, 5f),
			new SpotPosition(-287.3584f, 6629.454f, 7.197286f, 93f, 5f),
			new SpotPosition(-283.57883f, 6625.2266f, 7.198342f, 93f, 5f),
			new SpotPosition(-285.73218f, 6627.3105f, 7.136251f, 93f, 5f),
			new SpotPosition(-279.963f, 6621.5073f, 7.449249f, 93f, 5f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Losos,
			ItemId.Tunec
		}),
		new FishSpot("Зона рыбалки", 20f, new Vector3(3866.4597, 4463.7676, 2.7274485), new List<SpotPosition>
		{
			new SpotPosition(3867.3103f, 4463.664f, 2.7243242f, 93f, 5f),
			new SpotPosition(3866.4934f, 4462.3936f, 2.7273374f, 93f, 5f),
			new SpotPosition(3864.476f, 4462.354f, 2.7224035f, 93f, 5f),
			new SpotPosition(3862.04f, 4462.714f, 2.724004f, 93f, 5f),
			new SpotPosition(3866.3647f, 4464.8525f, 2.7278147f, 93f, 5f),
			new SpotPosition(3864.5083f, 4464.98f, 2.7239177f, 93f, 5f),
			new SpotPosition(3862.4265f, 4464.9873f, 2.7239783f, 93f, 5f),
			new SpotPosition(3860.6152f, 4465.097f, 2.7162397f, 93f, 5f),
			new SpotPosition(3859.4207f, 4465.198f, 2.716363f, 93f, 5f)
		}, new List<ItemId>
		{
			ItemId.Sterlad,
			ItemId.Osetr,
			ItemId.Skat,
			ItemId.Malma
		}),
		new FishSpot("Зона рыбалки", 10f, new Vector3(4876.61, -4800.22, 1.0420382), new List<SpotPosition>
		{
			new SpotPosition(13256f / (float)Math.E, -4800.22f, 1.0420382f, 93f, 10f)
		}, new List<ItemId>
		{
			ItemId.BlackAmur,
			ItemId.Skat,
			ItemId.Fugu
		})
	};

	public static readonly Dictionary<int, int> EXP_LVL_DATA = new Dictionary<int, int>
	{
		{ 1, 50 },
		{ 2, 75 },
		{ 3, 125 },
		{ 4, 175 },
		{ 5, 250 }
	};

	public static List<StorePlace> STORES = new List<StorePlace>
	{
		new StorePlace("Рыболовный магазин", "~y~NPC~w~ Андрей\nПродавец магазина", new Vector3(-1600.9585, 5195.631, 4.3280463), -72.06621f, 1f, 356u, 38, "cs_old_man2", ColShapeEnums.FishBuyMarket, new Dictionary<string, List<StoreItem>>
		{
			{
				"fishingCategoryRod",
				new List<StoreItem>
				{
					new StoreItem("Удочка", ItemId.Rod, 1000000, 3000000),
					new StoreItem("Удочка улучш.", ItemId.RodUpgraded, 2000000, 6000000),
					new StoreItem("Удочка Mk2", ItemId.RodMk2, 4000000, 12000000)
				}
			},
			{
				"fishingCategoryBait",
				new List<StoreItem>
				{
					new StoreItem("Наживка", ItemId.Bait, 100000, 500000)
				}
			}
		}),
		new StorePlace("Скупщик рыбы", "~y~NPC~w~ Дмитрий\nСкупщик рыбы", new Vector3(-1231.7976, -1509.167, 4.351304), -56.0635f, 0.5f, 780u, 38, "mp_m_exarmy_01", ColShapeEnums.FishSellMarket, new Dictionary<string, List<StoreItem>> { 
		{
			"fishingCategoryFish",
			new List<StoreItem>
			{
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[0].ItemId].Name ?? "", FISH_ITEMS_DATA[0].ItemId, FISH_ITEMS_DATA[0].MinPrice, FISH_ITEMS_DATA[0].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[0].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[1].ItemId].Name ?? "", FISH_ITEMS_DATA[1].ItemId, FISH_ITEMS_DATA[1].MinPrice, FISH_ITEMS_DATA[1].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[1].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[2].ItemId].Name ?? "", FISH_ITEMS_DATA[2].ItemId, FISH_ITEMS_DATA[2].MinPrice, FISH_ITEMS_DATA[2].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[2].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[3].ItemId].Name ?? "", FISH_ITEMS_DATA[3].ItemId, FISH_ITEMS_DATA[3].MinPrice, FISH_ITEMS_DATA[3].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[3].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[4].ItemId].Name ?? "", FISH_ITEMS_DATA[4].ItemId, FISH_ITEMS_DATA[4].MinPrice, FISH_ITEMS_DATA[4].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[4].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[5].ItemId].Name ?? "", FISH_ITEMS_DATA[5].ItemId, FISH_ITEMS_DATA[5].MinPrice, FISH_ITEMS_DATA[5].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[5].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[6].ItemId].Name ?? "", FISH_ITEMS_DATA[6].ItemId, FISH_ITEMS_DATA[6].MinPrice, FISH_ITEMS_DATA[6].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[6].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[7].ItemId].Name ?? "", FISH_ITEMS_DATA[7].ItemId, FISH_ITEMS_DATA[7].MinPrice, FISH_ITEMS_DATA[7].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[7].IsDonate)
			}
		} }),
		new StorePlace("Скупщик рыбы", "~y~NPC~w~ Дмитрий\nСкупщик рыбы", new Vector3(-719.3986, 5821.9224, 18.114435), 67.35734f, 0.5f, 780u, 38, "mp_m_exarmy_01", ColShapeEnums.FishSellMarket, new Dictionary<string, List<StoreItem>> { 
		{
			"fishingCategoryFish",
			new List<StoreItem>
			{
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[0].ItemId].Name ?? "", FISH_ITEMS_DATA[0].ItemId, FISH_ITEMS_DATA[0].MinPrice, FISH_ITEMS_DATA[0].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[0].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[1].ItemId].Name ?? "", FISH_ITEMS_DATA[1].ItemId, FISH_ITEMS_DATA[1].MinPrice, FISH_ITEMS_DATA[1].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[1].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[2].ItemId].Name ?? "", FISH_ITEMS_DATA[2].ItemId, FISH_ITEMS_DATA[2].MinPrice, FISH_ITEMS_DATA[2].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[2].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[3].ItemId].Name ?? "", FISH_ITEMS_DATA[3].ItemId, FISH_ITEMS_DATA[3].MinPrice, FISH_ITEMS_DATA[3].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[3].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[4].ItemId].Name ?? "", FISH_ITEMS_DATA[4].ItemId, FISH_ITEMS_DATA[4].MinPrice, FISH_ITEMS_DATA[4].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[4].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[5].ItemId].Name ?? "", FISH_ITEMS_DATA[5].ItemId, FISH_ITEMS_DATA[5].MinPrice, FISH_ITEMS_DATA[5].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[5].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[6].ItemId].Name ?? "", FISH_ITEMS_DATA[6].ItemId, FISH_ITEMS_DATA[6].MinPrice, FISH_ITEMS_DATA[6].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[6].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[7].ItemId].Name ?? "", FISH_ITEMS_DATA[7].ItemId, FISH_ITEMS_DATA[7].MinPrice, FISH_ITEMS_DATA[7].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[7].IsDonate)
			}
		} }),
		new StorePlace("Скупщик рыбы", "~y~NPC~w~ Дмитрий\nСкупщик рыбы", new Vector3(1800.9109, 4592.585, 37.68259), 101.03006f, 0.5f, 780u, 38, "mp_m_exarmy_01", ColShapeEnums.FishSellMarket, new Dictionary<string, List<StoreItem>> { 
		{
			"fishingCategoryFish",
			new List<StoreItem>
			{
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[0].ItemId].Name ?? "", FISH_ITEMS_DATA[0].ItemId, FISH_ITEMS_DATA[0].MinPrice, FISH_ITEMS_DATA[0].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[0].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[1].ItemId].Name ?? "", FISH_ITEMS_DATA[1].ItemId, FISH_ITEMS_DATA[1].MinPrice, FISH_ITEMS_DATA[1].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[1].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[2].ItemId].Name ?? "", FISH_ITEMS_DATA[2].ItemId, FISH_ITEMS_DATA[2].MinPrice, FISH_ITEMS_DATA[2].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[2].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[3].ItemId].Name ?? "", FISH_ITEMS_DATA[3].ItemId, FISH_ITEMS_DATA[3].MinPrice, FISH_ITEMS_DATA[3].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[3].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[4].ItemId].Name ?? "", FISH_ITEMS_DATA[4].ItemId, FISH_ITEMS_DATA[4].MinPrice, FISH_ITEMS_DATA[4].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[4].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[5].ItemId].Name ?? "", FISH_ITEMS_DATA[5].ItemId, FISH_ITEMS_DATA[5].MinPrice, FISH_ITEMS_DATA[5].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[5].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[6].ItemId].Name ?? "", FISH_ITEMS_DATA[6].ItemId, FISH_ITEMS_DATA[6].MinPrice, FISH_ITEMS_DATA[6].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[6].IsDonate),
				new StoreItem(NeptuneEvo.Chars.Repository.ItemsInfo[FISH_ITEMS_DATA[7].ItemId].Name ?? "", FISH_ITEMS_DATA[7].ItemId, FISH_ITEMS_DATA[7].MinPrice, FISH_ITEMS_DATA[7].MaxPrice, 1, isUpdated: true, isSell: true, FISH_ITEMS_DATA[7].IsDonate)
			}
		} })
	};

	public static void Initialize()
	{
		STORES.ForEach((StorePlace b) =>
		{
			b.GTAElements();
			b.UpdatePrices();
		});
		SPOTS_DATA.ForEach((FishSpot s) =>
		{
			s.GTAElements();
		});
		FISH_ITEMS_DATA = FISH_ITEMS_DATA.OrderBy((FishItemData x) => x.Chance).Reverse().ToList();
	}
}
