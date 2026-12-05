using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Atms;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.GasStation;
using NeptuneEvo.Businesses.GasStation.Configs;
using NeptuneEvo.Businesses.GunShop;
using NeptuneEvo.Businesses.GunShop.Configs;
using NeptuneEvo.Businesses.GunShop.Methods;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Businesses.VehiclePetrol.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Clothes;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Gps;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.Voice;
using Newtonsoft.Json;
using Redage.SDK;
using VehicleTuningGuard;

namespace NeptuneEvo.Core;

internal class BusinessManager : Script
{
	public enum AutoSaloType
	{
		None,
		Motors,
		MotorsDonate,
		Passenger,
		Cargo,
		Air,
		Boat,
		Moto,
		Bicycle,
		BattlePass,
		РЎase
	}

	public class VehInfoData
	{
		public AutoSaloType salon { get; set; }

		public long price { get; set; }

		public int kg { get; set; }

		public int speed { get; set; }

		public string? name { get; set; }

		public string? description { get; set; }

		public string? fuel { get; set; }

		public uint? Supply { get; set; }

		public VehInfoData(int salon, long price, int kg, int speed, string name, string description, string fuel, uint? supply = null)
		{
			this.salon = (AutoSaloType)salon;
			this.price = price;
			this.kg = kg;
			this.speed = speed;
			this.name = name;
			this.description = description;
			this.fuel = fuel;
			Supply = supply;
		}
	}

	public enum BusProductToType
	{
		Air = -6,
		Econom,
		Moto,
		Elite,
		Donate,
		None,
		Market,
		Gun,
		Burger
	}

	public class BusProductData
	{
		public int Price { get; set; }

		public int OtherPrice { get; set; }

		public int Percent { get; set; }

		public int MaxCount { get; set; }

		public BusProductToType Type { get; set; }

		public ItemId ItemId { get; set; }

		public bool Toggled { get; set; }

		public BusProductData(int Price, int OtherPrice, int Percent, int MaxCount, sbyte Type, int ItemId, bool Toggled)
		{
			this.Price = Price;
			this.OtherPrice = OtherPrice;
			this.Percent = Percent;
			this.MaxCount = MaxCount;
			this.Type = (BusProductToType)Type;
			this.ItemId = (ItemId)ItemId;
			this.Toggled = Toggled;
		}
	}

	private struct TuningVehicleContext
	{
		public long ModelPrice;

		public bool HasAccess;

		public bool IsOrg;

		public bool Found;
	}

	private sealed class ClothesCartLine
	{
		public string Name = "";

		public int Id;

		public int Texture;

		public int UnitPrice;

		public ClothesShopCurrency Currency;

		public int SlotId;

		public string Data = "";

		public ItemId Item;

		public string ProdName = "";

		public bool WentToAccessory;

		public bool Placed;
	}

	public static readonly nLog Log = new nLog("Core.Businesses");

	private static int lastBizID = 0;

	private static int _moneyAttemptSeq;

	private static LsCustoms[] LsCustomsPlaces = new LsCustoms[5]
	{
		new LsCustoms(new Vector3(-338.5271, -136.7135, 39.06718), new Vector3(0.07063885, -0.2866833, 285.2643)),
		new LsCustoms(new Vector3(731.7056, -1088.896, 22.2262), new Vector3(0.003280999, -0.3730852, 269.6414)),
		new LsCustoms(new Vector3(-1155.194, -2005.489, 13.24107), new Vector3(-0.1381256, 0.1076123, 165.1146)),
		new LsCustoms(new Vector3(-212.5238, -1323.189, 30.94811), new Vector3(-0.2359019, 0.2521333, 130.1107)),
		new LsCustoms(new Vector3(110.9264, 6626.196, 31.84457), new Vector3(0.2491093, 0.2717469, 46.90005))
	};

	public static Dictionary<int, int> LsCustomsPlacesToBusnessId = new Dictionary<int, int>();

	public static Dictionary<int, int> LsCustomsBusnessToPlacesId = new Dictionary<int, int>();

	public static Dictionary<string, VehInfoData> VehInfosData = new Dictionary<string, VehInfoData>();

	public static Dictionary<string, BusProductData> BusProductsData = new Dictionary<string, BusProductData>();

	private static readonly Dictionary<string, ItemId> LegacyAlcoholProducts = new Dictionary<string, ItemId>(StringComparer.OrdinalIgnoreCase)
	{
		{
			"Пиво",
			ItemId.Beer
		},
		{
			"На корке лимона",
			ItemId.RusDrink1
		},
		{
			"На бруснике",
			ItemId.RusDrink2
		},
		{
			"Русский стандарт",
			ItemId.RusDrink3
		},
		{
			"Asahi",
			ItemId.YakDrink1
		},
		{
			"Midori",
			ItemId.YakDrink2
		},
		{
			"Yamazaki",
			ItemId.YakDrink3
		},
		{
			"Martini Asti",
			ItemId.LcnDrink1
		},
		{
			"Sambuca",
			ItemId.LcnDrink2
		},
		{
			"Campari",
			ItemId.LcnDrink3
		},
		{
			"Дживан",
			ItemId.ArmDrink1
		},
		{
			"Арарат",
			ItemId.ArmDrink2
		},
		{
			"Noyan Tapan",
			ItemId.ArmDrink3
		}
	};

	private static volatile Dictionary<string, ItemId> ConfiguredAlcoholProducts = new Dictionary<string, ItemId>(StringComparer.OrdinalIgnoreCase);

	public const float BusinessInteractMaxDistance = 25f;

	public const float BusinessShopMaxDistance = 10f;

	public static ConcurrentDictionary<int, Business> BizList = new ConcurrentDictionary<int, Business>();

	private const int OwnedLabelFanOutBatchSize = 8;

	private const int OwnedLabelFanOutDelayMs = 100;

	private const int OwnedLabelFanOutBackoffMs = 250;

	private const int OwnedLabelFanOutStartOffsetMs = 150;

	public static ConcurrentDictionary<int, int> Orders = new ConcurrentDictionary<int, int>();

	public static string[] BusinessTypeNames = new string[17]
	{
		"24/7", "Petrol Station", "Premium Autoroom", "Medium Autoroom", "Low Autoroom", "Motoroom", "Gun shop", "Магазин одежды", "Burger-Shot", "Tattoo-salon",
		"Barber-Shop", "Masks Shop", "Los Santos Customs", "CarWash", "PetShop", "Elite Autoroom", "Банкомат"
	};

	public static int[] BlipByType = new int[17]
	{
		52, 361, 530, 523, 225, 522, 567, 366, 628, 75,
		71, 362, 72, 524, 273, 669, 500
	};

	public static int[] BlipColorByType = new int[17]
	{
		4, 35, 4, 4, 4, 4, 4, 4, 73, 9,
		4, 50, 4, 3, 4, 4, 2
	};

	public static string[] PetNames = new string[9] { "Husky", "Poodle", "Pug", "Retriever", "Rottweiler", "Shepherd", "Westy", "Cat", "Rabbit" };

	public static int[] PetHashes = new int[9] { 1318032802, 1125994524, 1832265812, 882848737, -1788665315, 1126154828, -1384627013, 1462895032, -541762431 };

	public static IReadOnlyDictionary<string, float> ComponentsPrice = new Dictionary<string, float>
	{
		{ "Spoiler", 2.5f },
		{ "FrontBumper", 2.5f },
		{ "RearBumper", 2.5f },
		{ "SideSkirt", 2.5f },
		{ "Muffler", 2.5f },
		{ "Frame", 2.5f },
		{ "Lattice", 2.5f },
		{ "Hood", 2.5f },
		{ "Wings", 2.5f },
		{ "Roof", 2.5f },
		{ "FrontWheels", 3f },
		{ "BackWheels", 3f },
		{ "Horn", 2f },
		{ "Xenon", 5f },
		{ "Headlights", 5f },
		{ "Engine", 25f },
		{ "Turbo", 25f },
		{ "Transmission", 20f },
		{ "Suspension", 25f },
		{ "Brakes", 25f },
		{ "WindowTint", 7.5f },
		{ "Color1", 2.5f },
		{ "Color2", 2.5f },
		{ "ColorAdditional", 5f },
		{ "Cover", 5f },
		{ "Vinyls", 5f },
		{ "NumberPlate", 5f }
	};

	public static IReadOnlyDictionary<int, int> WindowTintModToIndex = new Dictionary<int, int>
	{
		{ -1, -1 },
		{ 3, 1 },
		{ 2, 2 },
		{ 1, 3 }
	};

	private static readonly HashSet<string> TechTuningCategories = new HashSet<string>(StringComparer.Ordinal) { "Engine", "Turbo", "Transmission", "Suspension", "Brakes" };

	private const float TechTuningNormalizationK = 0.00047169812f;

	private const float TuningMaxVehicleHealth = 1000f;

	public static string[] ClothesShopToType = new string[11]
	{
		ClothesComponent.Hat.ToString(),
		ClothesComponent.Tops.ToString(),
		ClothesComponent.Undershort.ToString(),
		ClothesComponent.Legs.ToString(),
		ClothesComponent.Shoes.ToString(),
		ClothesComponent.Watches.ToString(),
		ClothesComponent.Glasses.ToString(),
		ClothesComponent.Accessories.ToString(),
		ClothesComponent.Ears.ToString(),
		ClothesComponent.Bracelets.ToString(),
		ClothesComponent.Torsos.ToString()
	};

	private static Dictionary<ClothesComponent, int> ClothesComponentToSlot = new Dictionary<ClothesComponent, int>
	{
		{
			ClothesComponent.Hat,
			0
		},
		{
			ClothesComponent.Torsos,
			12
		},
		{
			ClothesComponent.Legs,
			9
		},
		{
			ClothesComponent.Shoes,
			13
		},
		{
			ClothesComponent.Accessories,
			4
		},
		{
			ClothesComponent.BodyArmors,
			7
		},
		{
			ClothesComponent.Tops,
			5
		},
		{
			ClothesComponent.Undershort,
			6
		},
		{
			ClothesComponent.Masks,
			1
		},
		{
			ClothesComponent.Ears,
			2
		},
		{
			ClothesComponent.Watches,
			11
		},
		{
			ClothesComponent.Glasses,
			3
		},
		{
			ClothesComponent.Bugs,
			8
		},
		{
			ClothesComponent.Bracelets,
			10
		}
	};

	private const int ClothesCartMaxLines = 12;

	private static Dictionary<ClothesComponents.BarberComponent, int> BarberComponentToSlot = new Dictionary<ClothesComponents.BarberComponent, int>
	{
		{
			ClothesComponents.BarberComponent.Beard,
			1
		},
		{
			ClothesComponents.BarberComponent.Body,
			10
		},
		{
			ClothesComponents.BarberComponent.Eyebrows,
			2
		},
		{
			ClothesComponents.BarberComponent.Lips,
			8
		},
		{
			ClothesComponents.BarberComponent.Makeup,
			4
		},
		{
			ClothesComponents.BarberComponent.Palette,
			5
		}
	};

	private static Dictionary<ClothesComponents.TattooComponent, int> TattooComponentToSlot = new Dictionary<ClothesComponents.TattooComponent, int>
	{
		{
			ClothesComponents.TattooComponent.Torso,
			0
		},
		{
			ClothesComponents.TattooComponent.Head,
			1
		},
		{
			ClothesComponents.TattooComponent.LeftArm,
			2
		},
		{
			ClothesComponents.TattooComponent.RightArm,
			3
		},
		{
			ClothesComponents.TattooComponent.LeftLeg,
			4
		},
		{
			ClothesComponents.TattooComponent.RightLeg,
			5
		}
	};

	private const int MaxShopBuyCount = 100;

	public static List<int> AmmoPrices = new List<int> { 4, 8, 8, 15, 110 };

	private static List<ItemId> AmmoTypes = new List<ItemId>
	{
		ItemId.PistolAmmo,
		ItemId.ShotgunsAmmo,
		ItemId.SMGAmmo,
		ItemId.RiflesAmmo,
		ItemId.SniperAmmo
	};

	private static List<List<string>> gunsCat = new List<List<string>>
	{
		new List<string> { "Pistol", "CombatPistol", "Revolver", "HeavyPistol", "APPistol", "Pistol50" },
		new List<string> { "BullpupShotgun", "PumpShotgun", "SawnOffShotgun", "DoubleBarrelShotgun", "PumpShotgunMk2" },
		new List<string> { "CombatPDW", "MachinePistol", "SMGMk2", "MiniSMG", "MicroSMG", "SMG" },
		new List<string> { "AssaultRifle", "CompactRifle", "CarbineRifle", "AdvancedRifle", "BullpupRifle" },
		new List<string> { "BodyArmor" }
	};

	private static int GetLsCustomsPlaces(Vector3 pos)
	{
		int num = 0;
		int result = 0;
		float num2 = LsCustomsPlaces[0].Position.DistanceTo(pos);
		LsCustoms[] lsCustomsPlaces = LsCustomsPlaces;
		foreach (LsCustoms lsCustoms in lsCustomsPlaces)
		{
			if (lsCustoms.Position.DistanceTo(pos) < num2 && lsCustoms.Position.DistanceTo(pos) < 50f)
			{
				num2 = lsCustoms.Position.DistanceTo(pos);
				result = num;
			}
			num++;
		}
		return result;
	}

	public static void InitVehInfo()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		Dictionary<string, VehInfoData> dictionary = new Dictionary<string, VehInfoData>();
		foreach (VehInfo item in configBD.VehInfo.ToList())
		{
			dictionary.Add(item.VehId, new VehInfoData(item.Salon, item.Price, item.Kg, item.Speed, item.Name, item.Description, item.Fuel, item.Supply));
		}
		VehInfosData = dictionary;
	}

	public static VehInfoData GetVehInfoData(string name)
	{
		name = name.ToLower();
		return VehInfosData.FirstOrDefault((KeyValuePair<string, VehInfoData> pd) => pd.Key.ToLower() == name).Value;
	}

	public static void GenerateVehiclesJson()
	{
		try
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			foreach (KeyValuePair<string, VehInfoData> vehInfosDatum in VehInfosData)
			{
				dictionary[vehInfosDatum.Key] = new
				{
					name = vehInfosDatum.Value.name,
					kg = vehInfosDatum.Value.kg,
					maxspeed = vehInfosDatum.Value.speed
				};
			}
			string contents = JsonConvert.SerializeObject(dictionary, Formatting.Indented);
			string text = "json/vehicles.json";
			string directoryName = Path.GetDirectoryName(text);
			if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			File.WriteAllText(text, contents, Encoding.UTF8);
			Log.Write("Vehicles JSON file generated successfully: " + text, nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("Error generating vehicles JSON file: " + ex.Message, nLog.Type.Error);
		}
	}

	private static bool TryResolveAlcoholProductName(string name, out string? resolved)
	{
		resolved = name;
		string key = name.Trim(' ', '<', '>', '«', '»', '"');
		if (!ConfiguredAlcoholProducts.TryGetValue(key, out var value) && !LegacyAlcoholProducts.TryGetValue(key, out value))
		{
			return false;
		}
		resolved = (InventoryItemRetirement.IsRemoved(value) ? null : NeptuneEvo.Chars.Repository.ItemsInfo[InventoryItemRetirement.Resolve(value)].Name);
		return true;
	}

	public static void InitBusProducts()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		Dictionary<string, BusProductData> dictionary = new Dictionary<string, BusProductData>();
		List<BusProducts> source = configBD.BusProducts.ToList();
		ConfiguredAlcoholProducts = source.Where((BusProducts x) =>
		{
			switch (x.ItemId)
			{
			case 4:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
			case 28:
			case 29:
			case 30:
			case 31:
				return true;
			default:
				return false;
			}
		}).GroupBy((BusProducts x) => x.Name.Trim(' ', '<', '>', '«', '»', '"'), StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, BusProducts> x) => x.Key, (IGrouping<string, BusProducts> x) => (ItemId)x.OrderBy((BusProducts row) => (row.ItemId != 30) ? 1 : 0).First().ItemId, StringComparer.OrdinalIgnoreCase);
		string text = NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PitStopToast].Name ?? "Тост Пит-стоп";
		foreach (BusProducts item in source.OrderBy((BusProducts x) => (x.ItemId != 7 && x.ItemId != 30) ? 1 : 0))
		{
			if (item.ItemId == 645 || item.ItemId == 646)
			{
				continue;
			}
			ItemId itemId = InventoryItemRetirement.Resolve((ItemId)item.ItemId);
			if (InventoryItemRetirement.IsRemoved(itemId))
			{
				continue;
			}
			string text2 = ((itemId == ItemId.PitStopToast) ? text : item.Name);
			bool flag;
			switch ((int)itemId)
			{
			case 4:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
			case 28:
			case 29:
			case 30:
			case 31:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			bool flag2 = flag;
			if (TryResolveAlcoholProductName(item.Name, out string resolved))
			{
				if (string.IsNullOrWhiteSpace(resolved))
				{
					continue;
				}
				text2 = resolved;
				flag2 = true;
			}
			else if (flag2)
			{
				text2 = NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name ?? text2;
			}
			if ((itemId != ItemId.PitStopToast || !dictionary.ContainsKey(text2)) && (!flag2 || !dictionary.ContainsKey(text2)))
			{
				int num = item.Percent;
				if (item.Name == "Запчасти" && num < 300)
				{
					num = 300;
				}
				dictionary.Add(text2, new BusProductData(item.Price, item.OtherPrice, num, item.MaxCount, item.Type, (int)itemId, item.Toggled));
			}
		}
		BusProductData busProductData = dictionary.Values.FirstOrDefault((BusProductData x) => x.ItemId == ItemId.HealthKit && x.Type == BusProductToType.Market);
		if (busProductData != null)
		{
			(ItemId, decimal)[] array = new (ItemId, decimal)[16]
			{
				(ItemId.HealthKit, 1m),
				(ItemId.ImprovedHealthKit, 1.5m),
				(ItemId.LargeHealthKit, 2m),
				(ItemId.AntiqueHealthKit, 1m),
				(ItemId.CodeineTablets, 2m),
				(ItemId.Epinephrine, 8m),
				(ItemId.ExpiredEpinephrine, 4m),
				(ItemId.ImprovedEpinephrine, 12m),
				(ItemId.defibrillator, 40m),
				(ItemId.ExpiredDefibrillator, 20m),
				(ItemId.DefibrillatorMk2, 80m),
				(ItemId.RecoveryCapsules, 4m),
				(ItemId.HealingStimulator, 12m),
				(ItemId.self_reanimation, 12m),
				(ItemId.MedicalBag, 20m),
				(ItemId.ImprovedSelfReanimation, 24m)
			};
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				(ItemId Item, decimal PriceScale) medicalProduct = array[num2];
				if (!dictionary.Values.Any((BusProductData x) => x.ItemId == medicalProduct.Item))
				{
					string name = NeptuneEvo.Chars.Repository.ItemsInfo[medicalProduct.Item].Name;
					if (!string.IsNullOrWhiteSpace(name) && !dictionary.ContainsKey(name))
					{
						int price = (int)Math.Clamp(decimal.Round((decimal)busProductData.Price * medicalProduct.PriceScale), 0m, 2147483647m);
						int otherPrice = (int)Math.Clamp(decimal.Round((decimal)busProductData.OtherPrice * medicalProduct.PriceScale), 0m, 2147483647m);
						dictionary.Add(name, new BusProductData(price, otherPrice, busProductData.Percent, busProductData.MaxCount, 0, (int)medicalProduct.Item, busProductData.Toggled));
					}
				}
			}
		}
		(ItemId, ItemId, decimal)[] array2 = new (ItemId, ItemId, decimal)[14]
		{
			(ItemId.CoffeeCup, ItemId.eCola, 0.5m),
			(ItemId.Milk, ItemId.eCola, 0.5m),
			(ItemId.Meteorite, ItemId.Burger, 0.4m),
			(ItemId.EgoChaser, ItemId.Burger, 0.4m),
			(ItemId.Donuts, ItemId.Burger, 0.3m),
			(ItemId.Pancakes, ItemId.Burger, 0.3m),
			(ItemId.Milkshake, ItemId.eCola, 0.75m),
			(ItemId.PitStopToast, ItemId.Burger, 0.4m),
			(ItemId.Shawarma, ItemId.Burger, 1m),
			(ItemId.Rose, ItemId.Burger, 0.5m),
			(ItemId.Bear, ItemId.Burger, 5m),
			(ItemId.Umbrella, ItemId.Burger, 2.5m),
			(ItemId.Hookah, ItemId.Burger, 10m),
			(ItemId.Parachute, ItemId.Burger, 10m)
		};
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			(ItemId Item, ItemId Basis, decimal PriceScale) product = array2[num2];
			if (!dictionary.Values.Any((BusProductData x) => x.ItemId == product.Item))
			{
				BusProductData busProductData2 = dictionary.Values.FirstOrDefault((BusProductData x) => x.ItemId == product.Basis && x.Type == BusProductToType.Market);
				string name2 = NeptuneEvo.Chars.Repository.ItemsInfo[product.Item].Name;
				if (busProductData2 != null && !string.IsNullOrWhiteSpace(name2) && !dictionary.ContainsKey(name2))
				{
					int price2 = (int)Math.Clamp(decimal.Round((decimal)busProductData2.Price * product.PriceScale), 1m, 2147483647m);
					int otherPrice2 = (int)Math.Clamp(decimal.Round((decimal)busProductData2.OtherPrice * product.PriceScale), 1m, 2147483647m);
					dictionary.Add(name2, new BusProductData(price2, otherPrice2, busProductData2.Percent, busProductData2.MaxCount, 0, (int)product.Item, busProductData2.Toggled));
				}
			}
		}
		ProductDataConfig[] products = NeptuneEvo.Businesses.GunShop.Controller.Config.Products;
		foreach (ProductDataConfig gunProduct in products)
		{
			string name3 = gunProduct.ItemId.ToString();
			List<KeyValuePair<string, BusProductData>> list = dictionary.Where((KeyValuePair<string, BusProductData> x) => x.Value.Type == BusProductToType.Gun && (x.Value.ItemId == gunProduct.ItemId || gunProduct.IsValid(x.Key))).ToList();
			BusProductData busProductData3 = (from x in list
				orderby (!(x.Key == name3)) ? 1 : 0
				select x.Value).FirstOrDefault();
			ItemsInfo itemInfo = NeptuneEvo.Chars.Repository.ItemsInfo[gunProduct.ItemId];
			BusProductData busProductData4 = busProductData3 ?? dictionary.Values.FirstOrDefault((BusProductData x) => x.Type == BusProductToType.Gun && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(x.ItemId, out ItemsInfo value2) && value2.functionType == itemInfo.functionType);
			BusProductData value = new BusProductData(OtherPrice: (busProductData4 != null && busProductData4.Price > 0) ? ((int)Math.Clamp(decimal.Round((decimal)busProductData4.OtherPrice * (decimal)gunProduct.BasePrice / (decimal)busProductData4.Price), 1m, 2147483647m)) : gunProduct.BasePrice, Price: gunProduct.BasePrice, Percent: busProductData4?.Percent ?? 100, MaxCount: busProductData4?.MaxCount ?? ((itemInfo.functionType == newItemType.Ammo) ? 5000 : 100), Type: 1, ItemId: (int)gunProduct.ItemId, Toggled: busProductData3?.Toggled ?? true);
			foreach (KeyValuePair<string, BusProductData> item2 in list)
			{
				dictionary[item2.Key] = value;
			}
			dictionary[name3] = value;
		}
		BusProductsData = dictionary;
	}

	public static BusProductData GetBusProductData(string name)
	{
		name = name.ToLower();
		return BusProductsData.FirstOrDefault((KeyValuePair<string, BusProductData> pd) => pd.Key.ToLower() == name).Value;
	}

	public static long GetFinalPrice(Product product)
	{
		if (product == null || !BusProductsData.ContainsKey(product.Name))
		{
			return 0L;
		}
		double num = (double)BusProductsData[product.Name].Price * (1.0 + (double)product.Price / 100.0);
		if (num > 9.223372036854776E+18)
		{
			return long.MaxValue;
		}
		return (long)num;
	}

	public static int GetHistoryUnitCost(string itemName)
	{
		if (string.IsNullOrEmpty(itemName) || !BusProductsData.TryGetValue(itemName, out BusProductData value) || value == null)
		{
			return 0;
		}
		if (value.OtherPrice <= 0 || value.OtherPrice >= value.Price)
		{
			return 0;
		}
		return value.OtherPrice;
	}

	public static bool IsPlayerAtBusiness(ExtPlayer player, Business biz, float maxDistance)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("IsPlayerAtBusiness requires Main; use IsPlayerAtBusinessAsync");
		}
		return IsPlayerAtBusinessOnMain(player, biz, maxDistance);
	}

	public static Task<bool> IsPlayerAtBusinessAsync(ExtPlayer player, Business biz, float maxDistance)
	{
		if (player == null || biz == null)
		{
			return Task.FromResult(result: false);
		}
		if (Trigger.IsOnMainThread)
		{
			return Task.FromResult(IsPlayerAtBusinessOnMain(player, biz, maxDistance));
		}
		return Trigger.RunOnMainThreadAsync(() => IsPlayerAtBusinessOnMain(player, biz, maxDistance), "IsPlayerAtBusinessAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 415);
	}

	private static bool IsPlayerAtBusinessOnMain(ExtPlayer player, Business biz, float maxDistance)
	{
		if (player == null || biz == null || !Main.SafeEntityExists(player))
		{
			return false;
		}
		return player.Position.DistanceTo(biz.EnterPoint) <= maxDistance;
	}

	public static bool TryGetSessionBusiness(ExtPlayer player, [NotNullWhen(true)] out Business? biz, float maxDistance)
	{
		biz = null;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.BizID == -1 || !BizList.TryGetValue(sessionData.BizID, out biz) || biz == null)
		{
			return false;
		}
		if (!IsPlayerAtBusiness(player, biz, maxDistance))
		{
			biz = null;
			return false;
		}
		return true;
	}

	public static async Task<Business?> GetSessionBusinessAsync(ExtPlayer player, float maxDistance)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.BizID == -1 || !BizList.TryGetValue(sessionData.BizID, out Business biz) || biz == null)
		{
			return null;
		}
		if (!(await IsPlayerAtBusinessAsync(player, biz, maxDistance).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		return biz;
	}

	public static int ScaleComponentPriceByBusiness(object componentPriceRaw, long businessFinalPrice)
	{
		return PriceMath.ScaleByBusinessFinalPrice(componentPriceRaw, businessFinalPrice);
	}

	public static void UpdateBusProd(Business data)
	{
		try
		{
			if (data == null)
			{
				return;
			}
			bool flag = false;
			foreach (Product item3 in data.Products.ToList())
			{
				if (!data.Products.Contains(item3) || !TryResolveAlcoholProductName(item3.Name, out string alcoholName))
				{
					continue;
				}
				if (string.IsNullOrWhiteSpace(alcoholName))
				{
					data.Products.Remove(item3);
					flag = true;
					continue;
				}
				List<Product> source = data.Products.Where((Product x) => x.Name == alcoholName || (TryResolveAlcoholProductName(x.Name, out string resolved2) && resolved2 == alcoholName)).ToList();
				Product product = source.FirstOrDefault((Product x) => ConfiguredAlcoholProducts.TryGetValue(x.Name.Trim(' ', '<', '>', '«', '»', '"'), out var value4) && value4 == ItemId.ArmDrink2) ?? source.FirstOrDefault((Product x) => string.Equals(x.Name.Trim(' ', '<', '>', '«', '»', '"'), "Арарат", StringComparison.OrdinalIgnoreCase)) ?? source.FirstOrDefault((Product x) => x.Name == alcoholName) ?? item3;
				int lefts = source.Aggregate(0, (int count, Product x) => checked(count + x.Lefts));
				product.Lefts = lefts;
				product.Name = alcoholName;
				foreach (Product item4 in source.Where((Product x) => x != product))
				{
					data.Products.Remove(item4);
				}
				flag = true;
			}
			foreach (Order item5 in data.Orders.ToList())
			{
				if (TryResolveAlcoholProductName(item5.Name, out string resolved))
				{
					if (string.IsNullOrWhiteSpace(resolved))
					{
						data.Orders.Remove(item5);
						Orders.TryRemove(item5.UID, out var _);
					}
					else
					{
						item5.Name = resolved;
					}
					flag = true;
				}
			}
			foreach (Product product2 in data.Products)
			{
				bool flag2 = !BusProductsData.TryGetValue(product2.Name, out BusProductData value2);
				if (!flag2)
				{
					bool flag3;
					switch ((int)value2.ItemId)
					{
					case 4:
					case 20:
					case 21:
					case 22:
					case 23:
					case 24:
					case 25:
					case 26:
					case 27:
					case 28:
					case 29:
					case 30:
					case 31:
						flag3 = true;
						break;
					default:
						flag3 = false;
						break;
					}
					flag2 = !flag3;
				}
				if (!flag2)
				{
					bool flag4 = data.Orders.Any((Order x) => x.Name == product2.Name);
					if (product2.Ordered != flag4)
					{
						product2.Ordered = flag4;
						flag = true;
					}
				}
			}
			if (data.Type == 0 || data.Type == 1)
			{
				string toastName = NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PitStopToast].Name ?? "Тост Пит-стоп";
				Product legacy = data.Products.FirstOrDefault((Product x) => string.Equals(x.Name, "Хот-Дог", StringComparison.OrdinalIgnoreCase));
				if (legacy != null)
				{
					foreach (Product item6 in data.Products.Where((Product x) => x != legacy && (x.Name == toastName || string.Equals(x.Name, "Хот-Дог", StringComparison.OrdinalIgnoreCase))).ToList())
					{
						legacy.Lefts = checked(legacy.Lefts + item6.Lefts);
						legacy.Ordered |= item6.Ordered;
						data.Products.Remove(item6);
					}
					legacy.Name = toastName;
					flag = true;
				}
				foreach (Order item7 in data.Orders.Where((Order x) => string.Equals(x.Name, "Хот-Дог", StringComparison.OrdinalIgnoreCase)))
				{
					item7.Name = toastName;
					flag = true;
				}
				Product product3 = data.Products.FirstOrDefault((Product x) => x.Name == toastName);
				if (product3 != null)
				{
					bool flag5 = data.Orders.Any((Order x) => x.Name == toastName);
					if (product3.Ordered != flag5)
					{
						product3.Ordered = flag5;
						flag = true;
					}
				}
			}
			foreach (Product product8 in data.Products)
			{
				if (!BusProductsData.ContainsKey(product8.Name))
				{
					continue;
				}
				BusProductData busProductData = BusProductsData[product8.Name];
				if (data.Type == 0 && product8.Name == "Лотерейный билет")
				{
					if (GetFinalPrice(product8) != 500)
					{
						product8.Price = 0;
						flag = true;
					}
					continue;
				}
				int percent = busProductData.Percent;
				if (product8.Price < 0 || product8.Price > percent)
				{
					product8.Price = Math.Clamp(product8.Price, 0, percent);
					flag = true;
				}
			}
			switch (data.Type)
			{
			case 0:
				foreach (KeyValuePair<string, BusProductData> busProductData2 in BusProductsData)
				{
					Product product6 = data.Products.FirstOrDefault((Product x) => x.Name == busProductData2.Key);
					if (product6 == null)
					{
						if (busProductData2.Value.Type == BusProductToType.Market)
						{
							if (busProductData2.Key == "Лотерейный билет")
							{
								data.Products.Add(new Product(0, 0, 0, busProductData2.Key, ordered: false));
							}
							else
							{
								data.Products.Add(new Product(0, busProductData2.Value.MaxCount, 1, busProductData2.Key, ordered: false));
							}
							flag = true;
						}
					}
					else if (data.Products.Contains(product6) && busProductData2.Value.Type != BusProductToType.Market)
					{
						data.Products.Remove(product6);
						flag = true;
					}
				}
				foreach (Product item8 in data.Products.ToList())
				{
					if (item8 != null && !BusProductsData.ContainsKey(item8.Name))
					{
						data.Products.Remove(item8);
						flag = true;
					}
				}
				break;
			case 1:
			{
				List<Product> gasStationsProducts = GetGasStationsProducts();
				foreach (Product product4 in gasStationsProducts)
				{
					if (data.Products.Find((Product x) => x.Name == product4.Name) == null)
					{
						data.Products.Add(product4);
						flag = true;
					}
				}
				foreach (Product product5 in data.Products.ToList())
				{
					if (gasStationsProducts.Find((Product x) => x.Name == product5.Name) == null)
					{
						data.Products.Remove(product5);
						flag = true;
					}
				}
				break;
			}
			case 6:
			{
				ProductDataConfig[] products = NeptuneEvo.Businesses.GunShop.Controller.Config.Products;
				foreach (ProductDataConfig gunProduct in products)
				{
					string name = gunProduct.ItemId.ToString();
					List<Product> list = data.Products.Where((Product x) => Matches(x.Name)).ToList();
					Product product7 = list.FirstOrDefault((Product x) => x.Name == name) ?? list.FirstOrDefault();
					if (product7 == null)
					{
						data.Products.Add(new Product(0, 0, 0, name, ordered: false));
						flag = true;
					}
					else if (product7.Name != name || list.Count > 1)
					{
						product7.Lefts = checked((int)((IEnumerable<Product>)list).Sum((Func<Product, long>)((Product x) => x.Lefts)));
						product7.Ordered = list.Any((Product x) => x.Ordered);
						product7.Name = name;
						foreach (Product item9 in list.Where((Product x) => x != product7))
						{
							data.Products.Remove(item9);
						}
						flag = true;
					}
					foreach (Order item10 in data.Orders.Where((Order x) => x.Name != name && Matches(x.Name)))
					{
						item10.Name = name;
						flag = true;
					}
					bool Matches(string productName)
					{
						if (!gunProduct.IsValid(productName))
						{
							if (BusProductsData.TryGetValue(productName, out BusProductData value4))
							{
								return value4.ItemId == gunProduct.ItemId;
							}
							return false;
						}
						return true;
					}
				}
				(string, string[])[] array = new (string, string[])[4]
				{
					("Pistol", new string[1] { "VintagePistol" }),
					("BullpupShotgun", new string[1] { "AssaultShotgun" }),
					("AdvancedRifle", new string[1] { "SpecialCarbine" }),
					("Патроны", new string[4] { "SniperAmmo", "RifleAmmo556", "ShotgunAmmoRifled", "MagnumAmmo" })
				};
				for (int num = 0; num < array.Length; num++)
				{
					(string Source, string[] Targets) replacement = array[num];
					if (NeptuneEvo.Businesses.GunShop.Controller.Config.Products.Any((ProductDataConfig x) => x.IsValid(replacement.Source)))
					{
						continue;
					}
					Product[] targets = replacement.Targets.Select((string text) => data.Products.FirstOrDefault((Product x) => x.Name == text)).ToArray();
					if (targets.Any((Product x) => x == null))
					{
						continue;
					}
					Product[] array2 = data.Products.Where((Product x) => x.Name == replacement.Source).ToArray();
					Order[] array3 = data.Orders.Where((Order x) => x.Name == replacement.Source).ToArray();
					if (array2.Length == 0 || array3.Any((Order x) => x.Taked))
					{
						continue;
					}
					long remaining = ((IEnumerable<Product>)array2).Sum((Func<Product, long>)((Product x) => Math.Max(0, x.Lefts)));
					int[] array4;
					checked
					{
						int[] amounts = targets.Select((Product x, int i) => (int)(unchecked(remaining / targets.Length) + ((i < unchecked(remaining % targets.Length)) ? 1 : 0))).ToArray();
						array4 = targets.Select((Product x, int i) => x.Lefts + amounts[i]).ToArray();
					}
					Order[] array5;
					for (int num2 = 0; num2 < targets.Length; num2++)
					{
						Product target = targets[num2];
						if (target.Lefts == 0 && target.Price == 0 && target.Autosell == 0)
						{
							target.Price = array2[0].Price;
							target.Autosell = array2[0].Autosell;
						}
						target.Lefts = array4[num2];
						array5 = array3;
						foreach (Order order in array5)
						{
							int num4 = order.Amount / targets.Length + ((num2 < order.Amount % targets.Length) ? 1 : 0);
							if (num4 > 0)
							{
								data.Orders.Add(new Order(target.Name, num4));
							}
						}
						target.Ordered |= data.Orders.Any((Order x) => x.Name == target.Name);
					}
					Product[] array6 = array2;
					foreach (Product item in array6)
					{
						data.Products.Remove(item);
					}
					array5 = array3;
					foreach (Order item2 in array5)
					{
						data.Orders.Remove(item2);
					}
					flag = true;
				}
				if (BusProductsData.ContainsKey("Модификации") && data.Products.All((Product x) => x.Name != "Модификации"))
				{
					data.Products.Add(new Product(0, 0, 0, "Модификации", ordered: false));
					flag = true;
				}
				break;
			}
			case 12:
				if (data.Products.FirstOrDefault((Product x) => x.Name == "Запчасти") == null)
				{
					int left = (BusProductsData.TryGetValue("Запчасти", out BusProductData value3) ? value3.MaxCount : 30000);
					data.Products.Add(new Product(29000, left, 0, "Запчасти", ordered: false));
					flag = true;
				}
				break;
			}
			if (data.Products.Count != 0)
			{
				foreach (Product item11 in data.Products.ToList())
				{
					if (BusProductsData.ContainsKey(item11.Name))
					{
						int percent2 = BusProductsData[item11.Name].Percent;
						if (item11.Price < 0 || item11.Price > percent2)
						{
							item11.Price = Math.Clamp(item11.Price, 0, percent2);
							flag = true;
						}
					}
				}
			}
			if (flag)
			{
				data.IsSave = true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateBusProd Exception: " + ex.ToString());
		}
	}

	public static void Init()
	{
		try
		{
			Main.CreateBlip(new Main.BlipData(73, "Premium Clothes Shop", new Vector3(-696.94507, -380.24866, 34.45946), 35, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("a_m_y_hipster_01", new Vector3(-712.66046, -412.74008, 34.558372), -77.944756f, 0u, null, ColShapeEnums.PremiumShop, "~y~NPC~w~ Мишка");
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM businesses"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Log.Write("DB biz return null result.", nLog.Type.Warn);
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				try
				{
					if (row == null)
					{
						continue;
					}
					string text = row["enterpoint"]?.ToString();
					string text2 = row["unloadpoint"]?.ToString();
					string text3 = row["products"]?.ToString();
					string text4 = row["orders"]?.ToString();
					if (text == null || text2 == null || text3 == null || text4 == null)
					{
						continue;
					}
					Vector3 vector = JsonConvert.DeserializeObject<Vector3>(text);
					Vector3 vector2 = JsonConvert.DeserializeObject<Vector3>(text2);
					int bankID = Convert.ToInt32(row["money"]);
					List<Product> list = JsonConvert.DeserializeObject<List<Product>>(text3);
					List<Order> list2 = JsonConvert.DeserializeObject<List<Order>>(text4);
					if (vector == null || vector2 == null || list == null || list2 == null)
					{
						continue;
					}
					int num = Convert.ToInt32(row["id"]);
					int num2 = Convert.ToInt32(row["type"]);
					if (num2 == 16)
					{
						continue;
					}
					int result = 0;
					int.TryParse(row["owner_uuid"]?.ToString(), out result);
					string owner = ((result > 0) ? string.Empty : "Государство");
					Business business = new Business(num, owner, result, Convert.ToInt64(row["sellprice"]), num2, list, vector, vector2, bankID, Convert.ToInt32(row["mafia"]), list2, Convert.ToDouble(row["tax"]));
					int result2 = 0;
					int.TryParse(row["cash_bank_id"]?.ToString(), out result2);
					business.CashBankId = result2;
					if (num > lastBizID)
					{
						lastBizID = num;
					}
					UpdateBusProd(business);
					if (business.Type == 12)
					{
						int lsCustomsPlaces = GetLsCustomsPlaces(business.EnterPoint);
						if (!LsCustomsPlacesToBusnessId.ContainsKey(lsCustomsPlaces))
						{
							LsCustomsPlacesToBusnessId.Add(lsCustomsPlaces, num);
						}
						if (!LsCustomsBusnessToPlacesId.ContainsKey(num))
						{
							LsCustomsBusnessToPlacesId.Add(num, lsCustomsPlaces);
						}
					}
					BizList.TryAdd(num, business);
				}
				catch (Exception ex)
				{
					Log.Write("Cant load Business: " + ex.ToString());
				}
			}
			NeptuneEvo.Players.Phone.Gps.Repository.Init();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await HealBusinessCashBanks();
			}, -1, default, 600000, TaskQueueWorkPolicy.ExecuteAll, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 792) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("HealBusinessCashBanks SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex2)
		{
			Log.Write("onResourceStart Exception: " + ex2.ToString());
		}
	}

	private static async Task HealBusinessCashBanks()
	{
		_ = 2;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			foreach (Business biz in BizList.Values.ToList())
			{
				if (biz.CashBankId <= 0)
				{
					Business business = biz;
					business.CashBankId = await Bank.Create("", 3, 0L);
					if (biz.CashBankId > 0)
					{
						await biz.Save(db);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"HealBusinessCashBanks Exception: {arg}");
		}
	}

	public static void SavingBusiness()
	{
		try
		{
			foreach (int key in BizList.Keys)
			{
				BizList[key].IsSave = true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("SavingBusiness Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void OnResourceStop()
	{
		try
		{
			if (!Admin.IsServerStoping)
			{
				SavingBusiness();
				NeptuneEvo.Atms.Repository.MarkAllSave();
				Admin.SaveServer();
			}
			PlayersOnlineSync.Stop();
			TclMapSync.Stop();
			TclStatsSync.Stop();
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStop Exception: " + ex.ToString());
		}
	}

	public static void ScheduleOwnedLabelsFanOut(List<int> bizIds)
	{
		if (bizIds == null || bizIds.Count == 0)
		{
			return;
		}
		List<int> ids = bizIds;
		WorldBootGate.RunAfterBlockingBoot(() =>
		{
			Timers.StartOnce(150, () =>
			{
				ScheduleOwnedLabelsFanOutChunk(ids, 0);
			}, isnapitask: true, "ScheduleOwnedLabelsFanOut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 868);
		});
	}

	private static bool ShouldBackoffOwnedLabelFanOut()
	{
		if (WorldBootGate.ShouldPauseBackgroundWorkers)
		{
			return true;
		}
		if (MainThreadDispatcher.Health != MainThreadHealthState.Healthy)
		{
			return true;
		}
		if (MainThreadDispatcher.CriticalDepth > 8)
		{
			return true;
		}
		return MainThreadDispatcher.OldestCriticalAgeMs() > 100;
	}

	private static void ScheduleOwnedLabelsFanOutChunk(List<int> bizIds, int index)
	{
		if (ShouldBackoffOwnedLabelFanOut())
		{
			Timers.StartOnce(250, () =>
			{
				ScheduleOwnedLabelsFanOutChunk(bizIds, index);
			}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 886);
		}
		else if (Trigger.IsOnMainThread)
		{
			Run();
		}
		else
		{
			Trigger.QueueMainTask(Run, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 909);
		}
		void Run()
		{
			if (ShouldBackoffOwnedLabelFanOut())
			{
				Timers.StartOnce(250, () =>
				{
					ScheduleOwnedLabelsFanOutChunk(bizIds, index);
				}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 893);
			}
			else
			{
				int end = Math.Min(index + 8, bizIds.Count);
				for (int num = index; num < end; num++)
				{
					if (BizList.TryGetValue(bizIds[num], out Business value))
					{
						value?.ApplyLabelTextOnMain();
					}
				}
				MainThreadFlightTracker.TouchMainHeartbeat();
				if (end < bizIds.Count)
				{
					Timers.StartOnce(100, () =>
					{
						ScheduleOwnedLabelsFanOutChunk(bizIds, end);
					}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 904);
				}
			}
		}
	}

	public static string? GetModelName(string identifier)
	{
		if (!BusProductsData.ContainsKey(identifier))
		{
			return null;
		}
		return identifier;
	}

	public static List<Product> GetGasStationsProducts()
	{
		List<Product> list = new List<Product>();
		foreach (KeyValuePair<PetrolType, PetrolTypeData> petrolType in NeptuneEvo.Businesses.GasStation.Controller.Config.PetrolTypes)
		{
			if (!string.IsNullOrEmpty(petrolType.Value.Name))
			{
				list.Add(new Product(0, 0, 0, petrolType.Value.Name, ordered: false));
			}
		}
		foreach (ProductData product in NeptuneEvo.Businesses.GasStation.Controller.Config.Products)
		{
			if (!string.IsNullOrEmpty(product.Name))
			{
				list.Add(new Product(0, 0, 0, product.Name, ordered: false));
			}
		}
		return list;
	}

	public static List<Product> fillProductList(int type)
	{
		try
		{
			List<Product> list = new List<Product>();
			switch (type)
			{
			case 0:
				foreach (KeyValuePair<string, BusProductData> busProductsDatum in BusProductsData)
				{
					if (busProductsDatum.Value.Type == BusProductToType.Market)
					{
						Product item = ((busProductsDatum.Key == "Лотерейный билет") ? new Product(500, 0, 0, busProductsDatum.Key, ordered: false) : new Product(busProductsDatum.Value.Price, 0, 1, busProductsDatum.Key, ordered: false));
						list.Add(item);
					}
				}
				break;
			case 1:
				if (BusProductsData.ContainsKey("Бензин"))
				{
					list.AddRange(GetGasStationsProducts());
				}
				break;
			case 6:
			{
				ProductDataConfig[] products = NeptuneEvo.Businesses.GunShop.Controller.Config.Products;
				foreach (ProductDataConfig productDataConfig in products)
				{
					list.Add(new Product(0, 0, 5, productDataConfig.ItemId.ToString(), ordered: false));
				}
				if (BusProductsData.ContainsKey("Патроны"))
				{
					list.Add(new Product(BusProductsData["Патроны"].Price, 0, 5, "Патроны", ordered: false));
				}
				if (BusProductsData.ContainsKey("Модификации"))
				{
					list.Add(new Product(BusProductsData["Модификации"].Price, 0, 5, "Модификации", ordered: false));
				}
				break;
			}
			case 7:
			{
				list.Add(new Product(50, BusProductsData.TryGetValue("Одежда", out BusProductData value4) ? value4.MaxCount : 0, 10, "Одежда", ordered: false));
				break;
			}
			case 9:
			{
				list.Add(new Product(0, BusProductsData.TryGetValue("Расходники", out BusProductData value6) ? value6.MaxCount : 0, 0, "Расходники", ordered: false));
				list.Add(new Product(50, 0, 0, "Татуировки", ordered: false));
				break;
			}
			case 10:
			{
				list.Add(new Product(0, BusProductsData.TryGetValue("Расходники", out BusProductData value2) ? value2.MaxCount : 0, 0, "Расходники", ordered: false));
				list.Add(new Product(50, 0, 0, "Парики", ordered: false));
				break;
			}
			case 11:
			{
				list.Add(new Product(100, BusProductsData.TryGetValue("Маски", out BusProductData value3) ? value3.MaxCount : 0, 0, "Маски", ordered: false));
				break;
			}
			case 12:
			{
				list.Add(new Product(29000, BusProductsData.TryGetValue("Запчасти", out BusProductData value7) ? value7.MaxCount : 0, 0, "Запчасти", ordered: false));
				break;
			}
			case 13:
			{
				list.Add(new Product(50, BusProductsData.TryGetValue("Средство для мытья", out BusProductData value5) ? value5.MaxCount : 0, 0, "Средство для мытья", ordered: false));
				break;
			}
			case 14:
			{
				list.Add(new Product(645000, BusProductsData.TryGetValue("Корм для животных", out BusProductData value) ? value.MaxCount : 0, 0, "Корм для животных", ordered: false));
				break;
			}
			default:
				Log.Write($"fillProductList: Unknown type {type}");
				break;
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("fillProductList Exception: " + ex.ToString());
			return new List<Product>();
		}
	}

	[Interaction(ColShapeEnums.BusinessAction, false, true)]
	public static void OutBusinessAction(ExtPlayer player, int _)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.BizID = -1;
		}
	}

	[Interaction(ColShapeEnums.BusinessAction, false, false)]
	public static void OnBusinessAction(ExtPlayer player, int ID)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1)
			{
				return;
			}
			sessionData.BizID = ID;
			int bizID = sessionData.BizID;
			if (bizID == -1)
			{
				return;
			}
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
			}
			else
			{
				if (!BizList.ContainsKey(bizID))
				{
					return;
				}
				Business business = BizList[bizID];
				if (business.IsOwner() && !Main.PlayerNames.ContainsKey(business.OwnerUuid))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizNotWork, BusinessTypeNames[business.Type]), 3000);
					return;
				}
				switch (business.Type)
				{
				case 0:
					OpenBizShopMenu(player);
					break;
				case 1:
					NeptuneEvo.Businesses.GasStation.Controller.Interaction(player, business);
					break;
				case 6:
					NeptuneEvo.Businesses.GunShop.Controller.Open(player, business);
					break;
				case 7:
					if ((sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov) || sessionData.WorkData.OnWork)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
						break;
					}
					sessionData.TempBizID = business.ID;
					OpenClothes(player, business, isDonate: false, isGloves: true);
					break;
				case 8:
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот бизнес отключён", 3000);
					break;
				case 11:
					if ((sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov) || sessionData.WorkData.OnWork)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
						break;
					}
					sessionData.TempBizID = business.ID;
					OpenClothes(player, business, isDonate: false, isGloves: false, new List<string>
					{
						ClothesComponent.Hat.ToString(),
						ClothesComponent.Tops.ToString(),
						ClothesComponent.Undershort.ToString(),
						ClothesComponent.Legs.ToString(),
						ClothesComponent.Shoes.ToString(),
						ClothesComponent.Watches.ToString(),
						ClothesComponent.Glasses.ToString(),
						ClothesComponent.Accessories.ToString(),
						ClothesComponent.Ears.ToString(),
						ClothesComponent.Bracelets.ToString(),
						ClothesComponent.Torsos.ToString()
					}, new List<string> { ClothesComponent.Masks.ToString() });
					Customization.ApplyMaskFace(player);
					break;
				case 9:
				{
					if ((sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov) || sessionData.WorkData.OnWork)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
						break;
					}
					PlayerCustomization customization = player.GetCustomization();
					if (customization != null)
					{
						sessionData.TempBizID = business.ID;
						uint dimension = Dimensions.RequestPrivateDimension(player.Value);
						TeleportDetectMonitor.ChangeDimensionArmed(player, dimension);
						VoiceSession.ApplyInteriorVoiceIsolation(player, business.ID);
						TeleportDetectMonitor.SetEntityPositionWithReset(player, player.Position + new Vector3(0f, 0f, 0.2f));
						Dictionary<string, List<ClientshopOpenA3Item>> value2 = BuildTattooShopPrices(business.Products[1], out List<string> realClothes2);
						TryUpdateArmor(player);
						ClientEvents.client_shop_open(player, "tattoo", characterData.Gender, EventJson.Of(realClothes2), EventJson.Of(value2), 0, EventJson.Of(customization.Tattoos));
						Zdobich.CreditOwnedStyleTattoo(player);
						TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
					}
					break;
				}
				case 10:
				{
					if ((sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov) || sessionData.WorkData.OnWork)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
						break;
					}
					sessionData.TempBizID = business.ID;
					uint dimension = Dimensions.RequestPrivateDimension(player.Value);
					TeleportDetectMonitor.ChangeDimensionArmed(player, dimension);
					VoiceSession.ApplyInteriorVoiceIsolation(player, business.ID);
					if (!BarberSceneExits.TryTeleportFromBusinessEntry(player, business.EnterPoint))
					{
						TeleportDetectMonitor.SetEntityPositionWithReset(player, player.Position + new Vector3(0f, 0f, 0.2f));
					}
					Product product = BarberPriceProduct(business);
					if (product != null)
					{
						Dictionary<string, List<ClientshopOpenA3Item>> value = BuildBarberShopPrices(characterData.Gender, product, out List<string> realClothes);
						TryUpdateArmor(player);
						ClientEvents.client_shop_open(player, "barber", characterData.Gender, EventJson.Of(realClothes), EventJson.Of(value), 0);
						TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
					}
					break;
				}
				case 12:
					StartTuning(player);
					break;
				case 13:
				{
					if (!player.IsInVehicle)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
						break;
					}
					long finalPrice = GetFinalPrice(business.Products[0]);
					Trigger.OpenConfirmDialog(player, "CARWASH_PAY", LangFunc.GetText(LangType.Ru, DataName.CarWashWant, (int)finalPrice));
					break;
				}
				case 2:
				case 3:
				case 4:
				case 5:
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnBusinessAction Exception: " + ex.ToString());
		}
	}

	public static async Task Carwash_Pay(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Carwash_Pay(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1331) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Business biz = await GetSessionBusinessAsync(player, 25f).ConfigureAwait(continueOnCapturedContext: false);
			if (biz == null)
			{
				return;
			}
			(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.Item1 || tuple.Item3 == null)
			{
				return;
			}
			ExtVehicle vehicle = tuple.Item3;
			if (!(await Main.RunOnMainAsync(() => Main.SafeEntityExists(player) && player.IsInVehicle && player.VehicleSeat == 0, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1354).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OnlyDriverWashCar), 5000);
				}, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1359).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (VehicleStreaming.GetVehicleDirt(vehicle) >= 0.01f)
			{
				int price = (int)GetFinalPrice(biz.Products[0]);
				int washUuid = characterData.UUID;
				int washBizId = biz.ID;
				if (characterData.Money < price)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1375).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				bool washOk = await TryBuyFromBizAsync(player, washBizId, "Средство для мытья", 1, price, "Wallet", cloth: false, () => DeliverOnMain(() =>
				{
					VehicleStreaming.SetVehicleDirt(vehicle, 0f);
					return true;
				})).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!washOk)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					}
					else
					{
						GameLog.Money($"player({washUuid})", $"biz({washBizId})", price, "carwash");
						if (BizList.TryGetValue(washBizId, out Business value))
						{
							value.BuyItemBusiness(washUuid, "Средство для мытья", price);
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WashedCar), 5000);
						if (vehicleLocalData.Access == VehicleAccess.Fraction)
						{
							player.AddTableScore(TableTaskId.Item2);
						}
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 27);
					}
				}, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1387).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotDirtyCar), 5000);
				}, "Carwash_Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1405).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Carwash_Pay Exception: " + ex.ToString());
		}
	}

	private static void ResyncTuningStateOnAdmitReject(ExtPlayer player)
	{
		try
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			if (!player.IsInVehicle || !(player.Vehicle is ExtVehicle { NumberPlate: var numberPlate } extVehicle) || string.IsNullOrEmpty(numberPlate))
			{
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber != null)
			{
				VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
				if (Main.SafeEntityExists(extVehicle))
				{
					VehicleManager.ApplyCustomization(extVehicle);
				}
				ClientEvents.client_custom_updatecomponents(player, EventJson.Of(EventJson.From<ClientcustomUpdatecomponentsA0Payload>(vehicleToNumber.Components ?? new VehicleCustomization())), "", -1);
				SendTuningRepairInfo(player, extVehicle, 0L);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResyncTuningStateOnAdmitReject Exception: {arg}");
		}
	}

	private static void ResyncBarberStateOnAdmitReject(ExtPlayer player)
	{
		try
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			Customization.ApplyCharacter(player);
		}
		catch (Exception arg)
		{
			Log.Write($"ResyncBarberStateOnAdmitReject Exception: {arg}");
		}
	}

	public static void StartTuning(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.TuningShop != -1)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
			}
			else if (player.VehicleSeat != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeDriver), 3000);
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				if (vehicleLocalData.Access == VehicleAccess.Personal)
				{
					if (extVehicle.Class == 13)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VeloCantBeTuned), 3000);
						return;
					}
					if (AirAutoRoom.isAirCar(extVehicle.Model))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Воздушный транспорт не может быть затюнингован", 3000);
						return;
					}
					int bizID = sessionData.BizID;
					if (!BizList.ContainsKey(bizID))
					{
						return;
					}
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						return;
					}
					Business business = BizList[bizID];
					if (business == null)
					{
						return;
					}
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(extVehicle.NumberPlate);
					if (vehicleToNumber == null)
					{
						return;
					}
					string model = vehicleToNumber.Model;
					if (model == null || !VehInfosData.ContainsKey(model))
					{
						return;
					}
					characterData.TuningShop = bizID;
					uint num = Dimensions.RequestPrivateDimension(player.Value);
					Vector3 position;
					Vector3 rotation;
					if (!LsCustomsBusnessToPlacesId.ContainsKey(bizID))
					{
						position = new Vector3(-337.7784, -136.5316, 39.4032);
						rotation = new Vector3(0.0, 0.0, 148.9986);
					}
					else
					{
						LsCustoms obj = LsCustomsPlaces[LsCustomsBusnessToPlacesId[bizID]];
						position = obj.Position;
						rotation = obj.Rotation;
					}
					TeleportDetectMonitor.ChangeDimensionArmed(player, num);
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, position, rotation, num);
					TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
					long price = VehInfosData[model].price;
					Product partsProduct = GetPartsProduct(business);
					if (partsProduct == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetails), 3000);
						return;
					}
					long finalPrice = GetFinalPrice(partsProduct);
					int price2 = partsProduct.Price;
					VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
					if (vehicleToNumber.Components != null)
					{
						ClientEvents.client_custom_open(player, (int)finalPrice, price, EventJson.Of(EventJson.From<ClientcustomOpenA2Payload>(vehicleToNumber.Components)), 0, price2);
						SendTuningRepairInfo(player, extVehicle, price);
					}
				}
				else
				{
					if (vehicleLocalData.Access != VehicleAccess.Organization || !player.IsOrganizationAccess(RankToAccess.OrgTuning))
					{
						return;
					}
					int bizID2 = sessionData.BizID;
					if (!BizList.ContainsKey(bizID2))
					{
						return;
					}
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						return;
					}
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
					if (organizationData == null)
					{
						return;
					}
					characterData.TuningShop = bizID2;
					OrganizationVehicleData organizationVehicleData = organizationData.Vehicles[extVehicle.NumberPlate];
					string model2 = organizationVehicleData.model;
					if (model2 != null && VehInfosData.ContainsKey(model2))
					{
						uint num2 = Dimensions.RequestPrivateDimension(player.Value);
						Vector3 position2;
						Vector3 rotation2;
						if (!LsCustomsBusnessToPlacesId.ContainsKey(bizID2))
						{
							position2 = new Vector3(-337.7784, -136.5316, 39.4032);
							rotation2 = new Vector3(0.0, 0.0, 148.9986);
						}
						else
						{
							LsCustoms obj2 = LsCustomsPlaces[LsCustomsBusnessToPlacesId[bizID2]];
							position2 = obj2.Position;
							rotation2 = obj2.Rotation;
						}
						TeleportDetectMonitor.ChangeDimensionArmed(player, num2);
						VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, position2, rotation2, num2);
						TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
						long price3 = VehInfosData[model2].price;
						if (organizationVehicleData.customization != null)
						{
							ClientEvents.client_custom_open(player, 100, price3, EventJson.Of(EventJson.From<ClientcustomOpenA2Payload>(organizationVehicleData.customization)), 1, 0);
							SendTuningRepairInfo(player, extVehicle, price3);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartTuning Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.custom.exit")]
	public static void RemoteEvent_exitTuning(ExtPlayer player, int eventType)
	{
		if (!InboundArgs.server_custom_exitArgs.TryParse(new object[1] { eventType }, out var dto, out var _))
		{
			return;
		}
		eventType = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			int tuningShop = characterData.TuningShop;
			switch (eventType)
			{
			case 0:
				if (tuningShop == -1)
				{
					break;
				}
				TeleportDetectMonitor.ChangeDimensionArmed(player);
				VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, new Vector3(BizList[tuningShop].EnterPoint.X, BizList[tuningShop].EnterPoint.Y, (double)BizList[tuningShop].EnterPoint.Z + 1.0), new Vector3(0f, 0f, player.Vehicle.Rotation.Z), 0u);
				goto IL_0153;
			case 2:
			{
				(Vector3, Vector3) spawnPosition = AirAutoRoom.GetSpawnPosition();
				TeleportDetectMonitor.ChangeDimensionArmed(player);
				VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, spawnPosition.Item1, spawnPosition.Item2, 0u);
				goto IL_0153;
			}
			case 1:
				{
					if (tuningShop == -1)
					{
						break;
					}
					OrganizationData organizationData = player.GetOrganizationData();
					if (organizationData != null)
					{
						TeleportDetectMonitor.ChangeDimensionArmed(player);
						VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, new Vector3(BizList[tuningShop].EnterPoint.X, BizList[tuningShop].EnterPoint.Y, (double)BizList[tuningShop].EnterPoint.Z + 1.0), new Vector3(0f, 0f, player.Vehicle.Rotation.Z), 0u);
						string vehicleNumberPlate = NAPI.Vehicle.GetVehicleNumberPlate(extVehicle);
						OrganizationVehicleData organizationVehicleData = organizationData.Vehicles[vehicleNumberPlate];
						VehicleManager.GetVehicleCustomization(player, extVehicle);
						if (organizationVehicleData.customization != null)
						{
							VehicleManager.OrgApplyCustomization(extVehicle, organizationVehicleData.customization);
						}
						characterData.TuningShop = -1;
					}
					break;
				}
				IL_0153:
				VehicleManager.ApplyCustomization(extVehicle);
				VehicleManager.GetVehicleCustomization(player, extVehicle);
				characterData.TuningShop = -1;
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_exitTuning Exception: " + ex.ToString());
		}
	}

	private static Product? GetPartsProduct(Business? biz)
	{
		return biz?.Products?.Find((Product x) => x.Name == "Запчасти");
	}

	private static bool TryValidateTuningBuyArgs(ExtPlayer player, string category, int index, int otherIndex, int r, int g, int b)
	{
		if (string.IsNullOrWhiteSpace(category) || !ComponentsPrice.ContainsKey(category) || index < -1 || otherIndex < 0 || r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
			return false;
		}
		return Guard.CanBuy(player, category, index);
	}

	public static int GetPrice(string category, int index, int pricePercent, long priceVehicle, int ownerMarkupPercent = 0)
	{
		try
		{
			if (category == "WindowTint" && WindowTintModToIndex.ContainsKey(index))
			{
				index = WindowTintModToIndex[index];
			}
			if (TechTuningCategories.Contains(category))
			{
				return GetTechTuningPrice(category, index, priceVehicle, ownerMarkupPercent);
			}
			float num = (float)((pricePercent == 0) ? 100 : pricePercent) / 100f;
			float num2 = (float)priceVehicle / 100f;
			switch (index)
			{
			case -1:
				return PriceMath.SafeDoubleToInt32(num * num2 * ComponentsPrice[category] * 0.005f);
			case 0:
				index = 1;
				break;
			}
			float num3 = (float)index / 100f;
			return PriceMath.SafeDoubleToInt32(num * num2 * ComponentsPrice[category] * num3);
		}
		catch (Exception ex)
		{
			Log.Write("GetPrice Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int GetTechTuningPrice(string category, int index, long priceVehicle, int ownerMarkupPercent)
	{
		if (!ComponentsPrice.ContainsKey(category))
		{
			return 0;
		}
		return PriceMath.SafeDoubleToInt32((1f + (float)ownerMarkupPercent / 100f) * (float)priceVehicle * ComponentsPrice[category] * index switch
		{
			0 => 1f, 
			-1 => 0.5f, 
			_ => index, 
		} * 0.00047169812f);
	}

	private static float ClampTuningVehicleHealth(float value)
	{
		if (float.IsNaN(value) || float.IsInfinity(value))
		{
			return 1000f;
		}
		return Math.Max(0f, Math.Min(1000f, value));
	}

	private static float GetEffectiveTuningVehicleHealth(ExtVehicle vehicle, float bodyHealth, float engineHealth)
	{
		float num = ClampTuningVehicleHealth(vehicle.Health);
		if (bodyHealth >= 0f)
		{
			num = Math.Min(num, ClampTuningVehicleHealth(bodyHealth));
		}
		if (engineHealth >= 0f)
		{
			num = Math.Min(num, ClampTuningVehicleHealth(engineHealth));
		}
		return num;
	}

	public static int GetRepairPrice(float vehicleHealth, long modelPrice)
	{
		try
		{
			if (vehicleHealth >= 990f)
			{
				return 0;
			}
			float num = Math.Max(0f, 1000f - vehicleHealth) / 1000f;
			int num2 = Math.Max(5000, (int)(modelPrice / 500));
			int val = (int)Math.Ceiling(num * (float)num2);
			return Math.Max(500, val);
		}
		catch (Exception ex)
		{
			Log.Write("GetRepairPrice Exception: " + ex.ToString());
			return 0;
		}
	}

	public static void SendTuningRepairInfo(ExtPlayer player, ExtVehicle vehicle, long modelPrice, float bodyHealth = -1f, float engineHealth = -1f)
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(() =>
			{
				SendTuningRepairInfo(player, vehicle, modelPrice, bodyHealth, engineHealth);
			}, "SendTuningRepairInfo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1833);
			return;
		}
		try
		{
			if (!(vehicle == null) && Main.SafeEntityExists(vehicle))
			{
				int repairPrice = GetRepairPrice(GetEffectiveTuningVehicleHealth(vehicle, bodyHealth, engineHealth), modelPrice);
				ClientEvents.client_custom_repairSync(player, repairPrice > 0, repairPrice);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendTuningRepairInfo Exception: " + ex.ToString());
		}
	}

	private static bool TryResolveTuningVehicleContext(ExtPlayer player, string number, out TuningVehicleContext ctx)
	{
		ctx = default;
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
		if (vehicleToNumber != null)
		{
			ctx.Found = true;
			ctx.IsOrg = false;
			ctx.HasAccess = VehicleManager.canAccessByNumber(player, number);
			string model = vehicleToNumber.Model;
			if (model == null || !VehInfosData.ContainsKey(model))
			{
				return true;
			}
			ctx.ModelPrice = VehInfosData[model].price;
			return true;
		}
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null && organizationData.Vehicles.ContainsKey(number))
		{
			ctx.Found = true;
			ctx.IsOrg = true;
			ctx.HasAccess = player.IsOrganizationAccess(RankToAccess.OrgTuning);
			string model2 = organizationData.Vehicles[number].model;
			if (model2 == null || !VehInfosData.ContainsKey(model2))
			{
				return true;
			}
			ctx.ModelPrice = VehInfosData[model2].price;
			return true;
		}
		return false;
	}

	private static async Task<bool> TryPayTuningAsync(ExtPlayer player, int price, bool useCash, string operationKey)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (useCash)
		{
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return false;
			}
			return await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "tuning", "pay_tuning", price, "payTuning").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!(await BankTransferStore.TryDebitAsync(characterData.Bank, price, player).ConfigureAwait(continueOnCapturedContext: false)))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			}, "TryPayTuningAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1911).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		return true;
	}

	private static bool IsCardPay(string paymentType)
	{
		if (!string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(paymentType, "Bank", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool CanAffordShop(ExtPlayer player, int price, string paymentType)
	{
		if (IsCardPay(paymentType))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (Bank.GetBalance(characterData.Bank) >= price)
			{
				return true;
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			return false;
		}
		return UpdateData.CanIChange(player, price, errortext: true) == byte.MaxValue;
	}

	private static async Task<bool> ChargeShopAsync(ExtPlayer player, (int Uuid, int Bank) buyer, int price, string paymentType, string operationKey, string reason)
	{
		if (price <= 0)
		{
			return true;
		}
		bool flag = buyer.Uuid <= 0;
		if (!flag)
		{
			flag = !(await Trigger.RunOnMainThreadAsync(() => player.GetCharacterData()?.UUID == buyer.Uuid, "ChargeShopAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1942).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return false;
		}
		if (IsCardPay(paymentType))
		{
			return await EconomyGrants.CreditBankAsync(operationKey, "shop", "buy", buyer.Bank, -price, reason, null, requireFunds: true).ConfigureAwait(continueOnCapturedContext: false);
		}
		return await EconomyGrants.CreditCharacterAsync(operationKey, "shop", "buy", buyer.Uuid, -price, reason, null, requireFunds: true).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static Task RefundShopAsync((int Uuid, int Bank) buyer, int price, string paymentType, string sourceOperationKey)
	{
		if (buyer.Uuid <= 0 || price <= 0)
		{
			return Task.CompletedTask;
		}
		if (IsCardPay(paymentType))
		{
			string key = "refund:" + sourceOperationKey;
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					return await EconomyGrants.CreditBankAsync(key, "shop", "refund", buyer.Bank, price, "shopRefund").ConfigureAwait(continueOnCapturedContext: false);
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = buyer.Uuid,
				MaxAttempts = int.MaxValue
			});
			return Task.CompletedTask;
		}
		EconomyMoneyDebit.EnqueueRefund(sourceOperationKey, "shop", buyer.Uuid, price, "shopRefund");
		return Task.CompletedTask;
	}

	internal static bool DeliverOnMain(Func<bool> deliver)
	{
		if (deliver == null)
		{
			return false;
		}
		if (Thread.CurrentThread.Name == "Main")
		{
			return deliver();
		}
		return Trigger.RunOnMainThreadAsync(deliver, "DeliverOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1976).GetAwaiter().GetResult();
	}

	private static async Task<bool> EnsureDeliverAsync(Func<Task<bool>> deliverAsync)
	{
		if (deliverAsync == null)
		{
			return false;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			return await deliverAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (TaskQueue.EnqueueDefault(async (CancellationToken ct) =>
		{
			try
			{
				TaskCompletionSource<bool> taskCompletionSource = tcs;
				taskCompletionSource.TrySetResult(await deliverAsync().ConfigureAwait(continueOnCapturedContext: false));
			}
			catch (Exception exception)
			{
				tcs.TrySetException(exception);
			}
		}, null, -1, 0L, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureDeliverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 1986) != TaskQueueAdmitResult.Accepted)
		{
			return await Task.Run(async () => await deliverAsync().ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false);
		}
		return await tcs.Task.ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void BeginBuyFromBiz(ExtPlayer player, int bizId, string prodName, int amount, int price, string pay, bool cloth, Func<bool> deliver, Action? onSuccess = null, Action? onFail = null)
	{
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			bool ok = await TryBuyFromBizAsync(live, bizId, prodName, amount, price, pay, cloth, deliver).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (ok)
				{
					onSuccess?.Invoke();
				}
				else
				{
					onFail?.Invoke();
				}
			}, "BeginBuyFromBiz", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2009).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BeginBuyFromBiz", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2005) != TaskQueueAdmitResult.Accepted)
		{
			onFail?.Invoke();
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static Task<bool> TryBuyFromBizAsync(ExtPlayer player, int bizId, string prodName, int amount, int price, string pay, bool cloth, Func<bool> deliver)
	{
		return TryBuyFromBizAsync(player, bizId, prodName, amount, price, pay, cloth, (deliver == null) ? null : ((Func<Task<bool>>)(() => Task.FromResult(deliver()))));
	}

	public static async Task<bool> TryBuyFromBizAsync(ExtPlayer player, int bizId, string prodName, int amount, int price, string pay, bool cloth, Func<Task<bool>>? deliverAsync)
	{
		bool charged = false;
		string chargeOp = "";
		(int Uuid, int Bank) buyer = default;
		try
		{
			if (player == null || deliverAsync == null || amount <= 0 || price < 0)
			{
				return false;
			}
			if (BizList.TryGetValue(bizId, out Business value) && value.Type == 6)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			chargeOp = EconomyOperationKeys.ForAttempt("shop", "buy", characterData.UUID, $"{bizId}:{prodName}:{amount}:{price}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await ChargeShopAsync(player, buyer, price, pay, chargeOp, $"bizBuy({bizId},{prodName})").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			charged = true;
			int uuid = characterData.UUID;
			(bool taken, int credited) take = await Trigger.RunOnMainThreadAsync(() =>
			{
				int credited = 0;
				return (taken: cloth ? takeClothProd(bizId, amount, prodName, price, out credited) : takeProd(bizId, amount, prodName, price, out credited), credited: credited);
			}, "TryBuyFromBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2051).ConfigureAwait(continueOnCapturedContext: false);
			if (!take.taken)
			{
				await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					GameLog.Money($"player({uuid})", $"biz({bizId})", price, "bizBuyRollback");
				}, "TryBuyFromBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2063).ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
			bool flag;
			try
			{
				flag = await EnsureDeliverAsync(deliverAsync).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"TryBuyFromBizAsync deliver Exception: {arg}");
				flag = false;
			}
			if (!flag)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (cloth)
					{
						RestoreClothProd(bizId, amount, prodName, take.credited);
					}
					else
					{
						RestoreProd(bizId, amount, prodName, take.credited);
					}
				}, "TryBuyFromBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2083).ConfigureAwait(continueOnCapturedContext: false);
				await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					GameLog.Money($"player({uuid})", $"biz({bizId})", price, "bizBuyRollback");
				}, "TryBuyFromBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2091).ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
			return true;
		}
		catch (Exception arg2)
		{
			try
			{
				if (charged && buyer.Uuid > 0 && !string.IsNullOrEmpty(chargeOp) && price > 0)
				{
					await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						GameLog.Money($"player({buyer.Uuid})", $"biz({bizId})", price, "bizBuyRollback");
					}, "TryBuyFromBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2109).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch
			{
			}
			Log.Write($"TryBuyFromBizAsync Exception: {arg2}");
			return false;
		}
	}

	[CustomEvent("server.custom.repairInfoRequest")]
	public static async Task RemoteEvent_repairInfoRequest(ExtPlayer player, float bodyHealth = -1f, float engineHealth = -1f)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_repairInfoRequest(live, bodyHealth, engineHealth);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_repairInfoRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2127) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_custom_repairInfoRequestArgs.TryParse(new object[2] { bodyHealth, engineHealth }, out var dto, out var _))
			{
				return;
			}
			bodyHealth = dto.A0;
			engineHealth = dto.A1;
			try
			{
				(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (tuple.Item1 && !(tuple.Item3 == null))
				{
					string item = tuple.Item4;
					if (TryResolveTuningVehicleContext(player, item, out var ctx) && ctx.Found)
					{
						SendTuningRepairInfo(player, tuple.Item3, ctx.ModelPrice, bodyHealth, engineHealth);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_repairInfoRequest Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.custom.repair")]
	public static async Task RemoteEvent_repairVehicle(ExtPlayer player, bool useCash, float bodyHealth = -1f, float engineHealth = -1f)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_repairVehicle(live, useCash, bodyHealth, engineHealth);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_repairVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2168) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_custom_repairArgs.TryParse(new object[3] { useCash, bodyHealth, engineHealth }, out var dto, out var _))
			{
				return;
			}
			useCash = dto.A0;
			bodyHealth = dto.A1;
			engineHealth = dto.A2;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.Item1 || tuple.Item3 == null)
				{
					return;
				}
				ExtVehicle vehicle = tuple.Item3;
				string number = tuple.Item4;
				if (!TryResolveTuningVehicleContext(player, number, out var ctx) || !ctx.Found)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				if (!ctx.HasAccess)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				long modelPrice = ctx.ModelPrice;
				float num = ClampTuningVehicleHealth(tuple.Item5);
				if (bodyHealth >= 0f)
				{
					num = Math.Min(num, ClampTuningVehicleHealth(bodyHealth));
				}
				if (engineHealth >= 0f)
				{
					num = Math.Min(num, ClampTuningVehicleHealth(engineHealth));
				}
				int price = GetRepairPrice(num, modelPrice);
				if (price <= 0)
				{
					SendTuningRepairInfo(player, vehicle, modelPrice, bodyHealth, engineHealth);
				}
				else
				{
					if (!(await TryPayTuningAsync(player, price, useCash, EconomyOperationKeys.ForAttempt("tuning", "repair", characterData.UUID, number, Interlocked.Increment(ref _moneyAttemptSeq).ToString()))))
					{
						return;
					}
					int tuningShop = characterData.TuningShop;
					string to = ((tuningShop != -1 && BizList.ContainsKey(tuningShop)) ? $"biz({tuningShop})" : "customRepair");
					GameLog.Money($"player({characterData.UUID})", to, price, "repairTuning(" + number + ")");
					await Main.RunOnMainAsync(() =>
					{
						if (Main.SafeEntityExists(vehicle))
						{
							VehicleManager.RepairCar(vehicle);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepairVeh), 3000);
							ClientEvents.client_custom_repairSync(player, false, 0);
						}
					}, "RemoteEvent_repairVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2231).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_repairVehicle Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.custom.buy")]
	public static async Task RemoteEvent_buyTuning(ExtPlayer player, string category, int index, int otherIndex, int r, int g, int b, bool useCash = true)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_buyTuning(live, category, index, otherIndex, r, g, b, useCash);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_buyTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2250) != TaskQueueAdmitResult.Accepted)
			{
				ResyncTuningStateOnAdmitReject(player);
			}
		}
		else
		{
			if (!InboundArgs.server_custom_buyArgs.TryParse(new object[7] { category, index, otherIndex, r, g, b, useCash }, out var dto, out var _))
			{
				return;
			}
			category = dto.A0;
			index = dto.A1;
			otherIndex = dto.A2;
			r = dto.A3;
			g = dto.A4;
			b = dto.A5;
			useCash = dto.A6;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null || !TryValidateTuningBuyArgs(player, category, index, otherIndex, r, g, b))
				{
					return;
				}
				(bool Ok, bool InVehicle, ExtVehicle? Vehicle, string NumberPlate, float Health) snap = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (!snap.Ok || snap.Vehicle == null)
				{
					return;
				}
				string number = snap.NumberPlate ?? "";
				if (!VehicleManager.canAccessByNumber(player, number))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				int tuningShop = characterData.TuningShop;
				if (!BizList.ContainsKey(tuningShop))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
					return;
				}
				Business biz = BizList[tuningShop];
				Product partsProduct = GetPartsProduct(biz);
				if (partsProduct == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetails), 3000);
					return;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
				if (vehicleToNumber == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				string model = vehicleToNumber.Model;
				if (model == null || !VehInfosData.ContainsKey(model))
				{
					return;
				}
				long price = VehInfosData[model].price;
				int price2 = partsProduct.Price;
				int price3 = GetPrice(category, index, (int)GetFinalPrice(partsProduct), price, price2);
				if (price3 == 0)
				{
					if (price >= 100000)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetailsError), 3000);
						return;
					}
					price3 = 1;
				}
				string text = (useCash ? "Wallet" : "Card");
				if (CanAffordShop(player, price3, text))
				{
					if (!(await TryBuyFromBizAsync(player, biz.ID, "Запчасти", 1, price3, text, cloth: false, () => DeliverOnMain(() => ApplyVehicleCustomization(player, snap.Vehicle, number, category, index, otherIndex, r, g, b, price3, $"biz({biz.ID})")))))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetails), 3000);
					}
					else
					{
						biz.BuyItemBusiness(characterData.UUID, "Запчасти", price3);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_buyTuning Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.custom.gosBuy")]
	public static async Task RemoteEvent_buyGosTuning(ExtPlayer player, string category, int index, int otherIndex, int r, int g, int b, bool useCash = true)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_buyGosTuning(live, category, index, otherIndex, r, g, b, useCash);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_buyGosTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2347) != TaskQueueAdmitResult.Accepted)
			{
				ResyncTuningStateOnAdmitReject(player);
			}
		}
		else
		{
			if (!InboundArgs.server_custom_gosBuyArgs.TryParse(new object[7] { category, index, otherIndex, r, g, b, useCash }, out var dto, out var _))
			{
				return;
			}
			category = dto.A0;
			index = dto.A1;
			otherIndex = dto.A2;
			r = dto.A3;
			g = dto.A4;
			b = dto.A5;
			useCash = dto.A6;
			try
			{
				if (player.GetCharacterData() == null || !TryValidateTuningBuyArgs(player, category, index, otherIndex, r, g, b))
				{
					return;
				}
				(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.Item1 || tuple.Item3 == null)
				{
					return;
				}
				string number = tuple.Item4 ?? "";
				if (!VehicleManager.canAccessByNumber(player, number))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
				if (vehicleToNumber == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					return;
				}
				string model = vehicleToNumber.Model;
				if (model == null || !VehInfosData.ContainsKey(model))
				{
					return;
				}
				long price = VehInfosData[model].price;
				int num = GetPrice(category, index, 100, price);
				if (num == 0)
				{
					if (price >= 100000)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetailsError), 3000);
						return;
					}
					num = 1;
				}
				if (await SetCustomization(player, category, index, otherIndex, r, g, b, num, useCash))
				{
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_buyGosTuning Exception: " + ex.ToString());
			}
		}
	}

	private static async Task<bool> SetCustomization(ExtPlayer player, string category, int index, int otherIndex, int r, int g, int b, int price, bool useCash = true, string textLogs = "ExoticAutoRoom")
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		(bool Ok, bool InVehicle, ExtVehicle? Vehicle, string NumberPlate, float Health) snap = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		if (!snap.Ok || snap.Vehicle == null)
		{
			return false;
		}
		string plate = snap.NumberPlate ?? "";
		string operationKey = EconomyOperationKeys.ForAttempt("tuning", "buy", characterData.UUID, $"{plate}:{category}:{index}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
		if (!(await TryPayTuningAsync(player, price, useCash, operationKey)))
		{
			return false;
		}
		return await Trigger.RunOnMainThreadAsync(() => ApplyVehicleCustomization(player, snap.Vehicle, plate, category, index, otherIndex, r, g, b, price, textLogs), "SetCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2428).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool ApplyVehicleCustomization(ExtPlayer player, ExtVehicle vehicle, string number, string category, int index, int otherIndex, int r, int g, int b, int price, string textLogs = "ExoticAutoRoom")
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			return DeliverOnMain(() => ApplyVehicleCustomization(player, vehicle, number, category, index, otherIndex, r, g, b, price, textLogs));
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || vehicle == null || string.IsNullOrEmpty(number))
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(number);
		if (vehicleData == null)
		{
			return false;
		}
		VehicleManager.EnsureComponentsLoaded(vehicleData);
		GameLog.Money($"player({characterData.UUID})", textLogs, price, $"buyTuning({number},{category},{index} ({r}, {g}, {b}))");
		vehicleData.Components = GetCustomization(vehicleData.Components, category, index, otherIndex, r, g, b);
		if (!Main.SafeEntityExists(vehicle))
		{
			return false;
		}
		VehicleManager.ApplyCustomization(vehicle);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BuyTunNotify, Wallet.Format(price)), 3000);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 44);
		ClientEvents.client_custom_updatecomponents(player, EventJson.Of(EventJson.From<ClientcustomUpdatecomponentsA0Payload>(vehicleData.Components)), category, index);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.Components, JsonConvert.SerializeObject(vehicleData.Components)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyVehicleCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2457) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Businesses admit rejected");
		}
		return true;
	}

	[CustomEvent("server.custom.orgBuy")]
	public static async Task RemoteEvent_orgBuyTuning(ExtPlayer player, string category, int index, int otherIndex, int r, int g, int b, bool useCash = true)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RemoteEvent_orgBuyTuning(live, category, index, otherIndex, r, g, b, useCash);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_orgBuyTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2485) != TaskQueueAdmitResult.Accepted)
			{
				ResyncTuningStateOnAdmitReject(player);
			}
		}
		else
		{
			if (!InboundArgs.server_custom_orgBuyArgs.TryParse(new object[7] { category, index, otherIndex, r, g, b, useCash }, out var dto, out var _))
			{
				return;
			}
			category = dto.A0;
			index = dto.A1;
			otherIndex = dto.A2;
			r = dto.A3;
			g = dto.A4;
			b = dto.A5;
			useCash = dto.A6;
			try
			{
				if (!player.IsOrganizationAccess(RankToAccess.OrgTuning) || !TryValidateTuningBuyArgs(player, category, index, otherIndex, r, g, b))
				{
					return;
				}
				(bool, bool, ExtVehicle, string, float) tuple = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.Item1 || tuple.Item3 == null)
				{
					return;
				}
				ExtVehicle vehicle = tuple.Item3;
				string number = tuple.Item4 ?? "";
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					ClientEvents.tunBuySuccess(player, -2);
					return;
				}
				if (!organizationData.Vehicles.ContainsKey(number))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					ClientEvents.tunBuySuccess(player, -2);
					return;
				}
				OrganizationVehicleData organizationVehicle = organizationData.Vehicles[number];
				string model = organizationVehicle.model;
				long price = VehInfosData[model].price;
				int price2 = GetPrice(category, index, 100, price);
				if (price2 == 0)
				{
					if (price >= 100000)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDetailsError), 3000);
						return;
					}
					price2 = 1;
				}
				if (await TryPayTuningAsync(player, price2, useCash, EconomyOperationKeys.ForAttempt("tuning", "org", player.GetUUID(), $"{number}:{category}:{index}", Interlocked.Increment(ref _moneyAttemptSeq).ToString())))
				{
					GameLog.Money($"player({player.GetUUID()})", "server", price2, $"buyOrgTuning({number},{category},{index} ({r}, {g}, {b}))");
					if (organizationVehicle.customization == null)
					{
						organizationVehicle.customization = new VehicleCustomization();
					}
					organizationVehicle.customization = GetCustomization(organizationVehicle.customization, category, index, otherIndex, r, g, b);
					organizationVehicle.SaveCustomization(number);
					VehicleCustomization customization = organizationVehicle.customization;
					if (await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!Main.SafeEntityExists(vehicle))
						{
							return false;
						}
						VehicleManager.OrgApplyCustomization(vehicle, customization);
						return true;
					}, "RemoteEvent_orgBuyTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 2560).ConfigureAwait(continueOnCapturedContext: false))
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BuyTunNotify, Wallet.Format(price2)), 3000);
						ClientEvents.client_custom_updatecomponents(player, EventJson.Of(EventJson.From<ClientcustomUpdatecomponentsA0Payload>(organizationVehicle.customization)), category, index);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_orgBuyTuning Exception: " + ex.ToString());
			}
		}
	}

	private static VehicleCustomization GetCustomization(VehicleCustomization? myvehcustom, string category, int index, int otherIndex, int r, int g, int b)
	{
		if (myvehcustom == null)
		{
			myvehcustom = new VehicleCustomization();
		}
		switch (category)
		{
		case "Spoiler":
			myvehcustom.Spoiler = index;
			break;
		case "FrontBumper":
			myvehcustom.FrontBumper = index;
			break;
		case "RearBumper":
			myvehcustom.RearBumper = index;
			break;
		case "SideSkirt":
			myvehcustom.SideSkirt = index;
			break;
		case "Muffler":
			myvehcustom.Muffler = index;
			break;
		case "Frame":
			myvehcustom.Frame = index;
			break;
		case "Lattice":
			myvehcustom.Lattice = index;
			break;
		case "Hood":
			myvehcustom.Hood = index;
			break;
		case "Wings":
			myvehcustom.Wings = index;
			break;
		case "Roof":
			myvehcustom.Roof = index;
			break;
		case "FrontWheels":
			myvehcustom.Wheels = index;
			myvehcustom.WheelsType = otherIndex;
			myvehcustom.WheelsColor = r;
			break;
		case "BackWheels":
			myvehcustom.WheelsRear = index;
			myvehcustom.WheelsType = otherIndex;
			myvehcustom.WheelsColor = r;
			break;
		case "Horn":
			myvehcustom.Horn = index;
			break;
		case "Xenon":
			myvehcustom.NeonIndex = index;
			myvehcustom.NeonColor = new Color(r, g, b, 255);
			break;
		case "Headlights":
			myvehcustom.Headlights = r - 1;
			break;
		case "Engine":
			myvehcustom.Engine = index;
			break;
		case "Turbo":
			myvehcustom.Turbo = index;
			break;
		case "Transmission":
			myvehcustom.Transmission = index;
			break;
		case "Suspension":
			myvehcustom.Suspension = index;
			break;
		case "Brakes":
			myvehcustom.Brakes = index;
			break;
		case "WindowTint":
			myvehcustom.WindowTint = index;
			break;
		case "Color1":
			myvehcustom.PrimColor = new Color(r, g, b);
			break;
		case "Color2":
			myvehcustom.SecColor = new Color(r, g, b);
			break;
		case "ColorAdditional":
			myvehcustom.ColorAdditional = r;
			break;
		case "Cover":
			myvehcustom.Cover = index;
			myvehcustom.CoverColor = r;
			break;
		case "Vinyls":
			myvehcustom.Vinyls = index;
			break;
		case "NumberPlate":
			myvehcustom.NumberPlate = index;
			break;
		}
		return Guard.Purchased(myvehcustom, category, index);
	}

	public static bool takeProd(int bizid, int amount, string prodname, int addMoney)
	{
		int credited;
		return takeProd(bizid, amount, prodname, addMoney, out credited);
	}

	public static bool takeProd(int bizid, int amount, string prodname, int addMoney, out int credited)
	{
		credited = 0;
		try
		{
			if (!BizList.ContainsKey(bizid))
			{
				return false;
			}
			if (addMoney < 0 || amount <= 0)
			{
				return false;
			}
			foreach (Product product in BizList[bizid].Products)
			{
				if (!(product.Name != prodname))
				{
					if (product.Lefts - amount < 0)
					{
						return false;
					}
					product.Lefts -= amount;
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("takeProd Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool takeClothProd(int bizid, int amount, string prodname, int addMoney)
	{
		int credited;
		return takeClothProd(bizid, amount, prodname, addMoney, out credited);
	}

	public static bool takeClothProd(int bizid, int amount, string prodname, int addMoney, out int credited)
	{
		credited = 0;
		try
		{
			if (!BizList.ContainsKey(bizid))
			{
				return false;
			}
			if (addMoney < 0 || amount <= 0)
			{
				return false;
			}
			foreach (Product product in BizList[bizid].Products)
			{
				if (!(product.Name != prodname))
				{
					if (product.Lefts - amount < 0)
					{
						return false;
					}
					product.Lefts -= amount;
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("takeClothProd Exception: " + ex.ToString());
			return false;
		}
	}

	public static void RestoreProd(int bizid, int amount, string prodname, int credited)
	{
		try
		{
			if (amount <= 0 || !BizList.TryGetValue(bizid, out Business value))
			{
				return;
			}
			foreach (Product product in value.Products)
			{
				if (!(product.Name != prodname))
				{
					product.Lefts += amount;
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RestoreProd Exception: {arg}");
		}
	}

	public static void RestoreClothProd(int bizid, int amount, string prodname, int credited)
	{
		RestoreProd(bizid, amount, prodname, credited);
	}

	public static Vector3? getNearestBiz(ExtPlayer player, int type)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return null;
			}
			Vector3 vector = new Vector3();
			foreach (Business value in BizList.Values)
			{
				if (value.Type == type)
				{
					if (vector == new Vector3())
					{
						vector = value.EnterPoint;
					}
					if (player.Position.DistanceTo(value.EnterPoint) < player.Position.DistanceTo(vector))
					{
						vector = value.EnterPoint;
					}
				}
			}
			return vector;
		}
		catch (Exception ex)
		{
			Log.Write("getNearestBiz Exception: " + ex.ToString());
			return null;
		}
	}

	[Interaction(ColShapeEnums.PremiumShop, false, false)]
	public static void OpenPremiumShop(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.IsCharacterData())
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_premium", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_premium", 0, 0, 0);
			}
		}
	}

	private static string ClothesLogo(int bizId)
	{
		switch (bizId)
		{
		case 90:
		case 94:
		case 97:
			return "suburban";
		case 91:
		case 92:
		case 96:
			return "ponsonbys";
		case 93:
		case 95:
			return "binco";
		case 89:
		case 98:
		case 99:
		case 100:
		case 101:
			return "discount";
		default:
			return "suburban";
		}
	}

	private static Dictionary<string, List<ClientshopOpenA3Item>> BuildScaledShopPrices(IEnumerable<KeyValuePair<string, List<List<object>>>> priceList, long businessFinalPrice, out List<string> realClothes)
	{
		realClothes = new List<string>();
		Dictionary<string, List<ClientshopOpenA3Item>> dictionary = new Dictionary<string, List<ClientshopOpenA3Item>>();
		if (priceList == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, List<List<object>>> price in priceList)
		{
			string key = price.Key;
			List<ClientshopOpenA3Item> list = new List<ClientshopOpenA3Item>();
			foreach (List<object> item in price.Value)
			{
				ClientshopOpenA3Item clientshopOpenA3Item = new ClientshopOpenA3Item
				{
					id = item[0],
					price = ScaleComponentPriceByBusiness(item[1], businessFinalPrice)
				};
				if (item.Count > 2)
				{
					int num = PriceMath.FromRawComponentPrice(item[2]);
					if (num > 0)
					{
						clientshopOpenA3Item.donate = num;
					}
				}
				list.Add(clientshopOpenA3Item);
			}
			dictionary[key] = list;
			realClothes.Add(key);
		}
		return dictionary;
	}

	private static Dictionary<string, List<ClientshopOpenA3Item>> BuildTattooShopPrices(Product prod, out List<string> realClothes)
	{
		return BuildScaledShopPrices(ClothesComponents.TattooComponentPriceData, GetFinalPrice(prod), out realClothes);
	}

	private static long TraceCoinShopCash(int traceCoins)
	{
		if (traceCoins <= 0)
		{
			return 0L;
		}
		return (long)traceCoins * 100000L * 25 / 100;
	}

	private static void CreditTraceCoinShop(Business biz, int uuid, string itemName, int traceCoins)
	{
		long num = TraceCoinShopCash(traceCoins);
		if (num > 0 && biz != null)
		{
			int price = (int)((num > int.MaxValue) ? int.MaxValue : num);
			biz.BuyItemBusiness(uuid, itemName, price);
		}
	}

	private static Product? BarberPriceProduct(Business? biz)
	{
		if (biz?.Products == null)
		{
			return null;
		}
		Product product = biz.Products.FirstOrDefault((Product p) => p != null && p.Name == "Парики");
		if (product != null)
		{
			return product;
		}
		if (biz.Products.Count <= 1)
		{
			return null;
		}
		return biz.Products[1];
	}

	private static Dictionary<string, List<ClientshopOpenA3Item>> BuildBarberShopPrices(bool gender, Product prod, out List<string> realClothes)
	{
		return BuildScaledShopPrices(ClothesComponents.GetBarberComponentShopData(gender, isDonate: false), GetFinalPrice(prod), out realClothes);
	}

	private static bool TryBuildClothesShopPrices(ExtPlayer player, Business? biz, bool isDonate, List<string>? dellClothes, List<string>? addClothes, out List<string> realClothes, out Dictionary<string, List<ClientshopOpenA3Item>> dataJson)
	{
		realClothes = ClothesShopToType.ToList();
		dataJson = new Dictionary<string, List<ClientshopOpenA3Item>>();
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (dellClothes != null)
		{
			foreach (string dellClothe in dellClothes)
			{
				if (realClothes.Contains(dellClothe))
				{
					realClothes.Remove(dellClothe);
				}
			}
		}
		if (addClothes != null)
		{
			foreach (string addClothe in addClothes)
			{
				if (!realClothes.Contains(addClothe))
				{
					realClothes.Add(addClothe);
				}
			}
		}
		Dictionary<string, List<ClothesShopPriceRow>> clothesComponentShopData = ClothesComponents.GetClothesComponentShopData(characterData.Gender, isDonate);
		if (isDonate)
		{
			Dictionary<string, List<ClientshopOpenA3Item>> dictionary = NeptuneEvo.ShopSupply.Repository.BuildPremiumClothesPriceList(characterData.Gender, realClothes);
			foreach (string item in realClothes.ToList())
			{
				if (!dictionary.ContainsKey(item) || dictionary[item].Count == 0)
				{
					realClothes.Remove(item);
				}
				else
				{
					dataJson[item] = dictionary[item];
				}
			}
			return true;
		}
		if (biz == null || biz.Products == null || biz.Products.Count == 0)
		{
			return false;
		}
		foreach (string item2 in realClothes.ToList())
		{
			if (!clothesComponentShopData.ContainsKey(item2))
			{
				realClothes.Remove(item2);
				continue;
			}
			long finalPrice = GetFinalPrice(biz.Products[0]);
			List<ClientshopOpenA3Item> list = new List<ClientshopOpenA3Item>();
			foreach (ClothesShopPriceRow item3 in clothesComponentShopData[item2])
			{
				if (item3 != null)
				{
					int price = item3.Price;
					int num = ((item3.CurrencyType == ClothesShopCurrency.Money) ? ScaleComponentPriceByBusiness(price, finalPrice) : price);
					list.Add(new ClientshopOpenA3Item
					{
						id = item3.Id,
						price = num,
						currencyType = ClothesComponents.CurrencyTypeName(item3.CurrencyType)
					});
				}
			}
			if (list.Count > 0)
			{
				dataJson[item2] = list;
			}
			else
			{
				realClothes.Remove(item2);
			}
		}
		return true;
	}

	public static void OpenClothes(ExtPlayer player, Business? biz, bool isDonate = false, bool isGloves = false, List<string>? dellClothes = null, List<string>? addClothes = null)
	{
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
			List<string> realClothes;
			Dictionary<string, List<ClientshopOpenA3Item>> dataJson;
			if (!FunctionsAccess.IsWorking("ClothesShop"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else if ((sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov) || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (TryBuildClothesShopPrices(player, biz, isDonate, dellClothes, addClothes, out realClothes, out dataJson))
			{
				TryUpdateArmor(player);
				TeleportDetectMonitor.ChangeDimensionArmed(player, Dimensions.RequestPrivateDimension(player.Value));
				VoiceSession.ApplyInteriorVoiceIsolation(player, biz?.ID ?? 0);
				TeleportDetectMonitor.ResetAfterServerTeleport(player);
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
				if (isDonate)
				{
					NeptuneEvo.ShopSupply.Repository.RegisterPremiumClothesViewer(player);
				}
				ClientEvents.client_shop_open(player, "clothes", characterData.Gender, EventJson.Of(realClothes), EventJson.Of(dataJson), Convert.ToByte(isDonate), isDonate ? NeptuneEvo.ShopSupply.Repository.GetNextDeliveryUnixMsk().ToString() : ClothesLogo(biz?.ID ?? 0));
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenClothes Exception: " + ex.ToString());
		}
	}

	private static void TryUpdateArmor(ExtPlayer player)
	{
		if (BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7).ItemId))
		{
			int currentArmor = NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player, player.Armor);
			NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, currentArmor, persistSql: true, notifyClient: true);
		}
	}

	private static void UnlockClothesBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_clothes_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.clothes.requestShopPrices")]
	public static void RequestShopPrices(ExtPlayer player, string type)
	{
		if (!InboundArgs.server_clothes_requestShopPricesArgs.TryParse(new object[1] { type }, out var dto, out var _))
		{
			return;
		}
		type = dto.A0 ?? "";
		try
		{
			if (Main.ServerNumber != 0)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			List<string> realClothes;
			switch (type)
			{
			case "clothes":
			{
				bool flag = NeptuneEvo.ShopSupply.Repository.IsPremiumClothesViewer(player);
				Business value3 = null;
				List<string> dellClothes = null;
				List<string> addClothes = null;
				if (flag)
				{
					addClothes = new List<string>
					{
						ClothesComponent.Bugs.ToString(),
						ClothesComponent.Masks.ToString()
					};
				}
				else
				{
					if (sessionData.TempBizID == -1 || !BizList.TryGetValue(sessionData.TempBizID, out value3) || value3 == null)
					{
						break;
					}
					if (value3.Type == 11)
					{
						dellClothes = ClothesShopToType.ToList();
						addClothes = new List<string> { ClothesComponent.Masks.ToString() };
					}
					else if (value3.Type != 7)
					{
						break;
					}
				}
				if (TryBuildClothesShopPrices(player, value3, flag, dellClothes, addClothes, out realClothes, out Dictionary<string, List<ClientshopOpenA3Item>> dataJson))
				{
					ClientEvents.client_clothes_shopPrices(player, "clothes", EventJson.Of(dataJson));
				}
				break;
			}
			case "barber":
			{
				if (sessionData.TempBizID != -1 && BizList.TryGetValue(sessionData.TempBizID, out Business value4) && value4 != null)
				{
					Product product = BarberPriceProduct(value4);
					if (product != null)
					{
						Dictionary<string, List<ClientshopOpenA3Item>> value5 = BuildBarberShopPrices(characterData.Gender, product, out realClothes);
						ClientEvents.client_clothes_shopPrices(player, "barber", EventJson.Of(value5));
					}
				}
				break;
			}
			case "tattoo":
			{
				if (sessionData.TempBizID != -1 && BizList.TryGetValue(sessionData.TempBizID, out Business value) && value != null && value.Products != null && value.Products.Count >= 2)
				{
					Dictionary<string, List<ClientshopOpenA3Item>> value2 = BuildTattooShopPrices(value.Products[1], out realClothes);
					ClientEvents.client_clothes_shopPrices(player, "tattoo", EventJson.Of(value2));
				}
				break;
			}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RequestShopPrices Exception: {arg}");
		}
	}

	private static int ResolveClothesUnitPrice(ClothesData data, bool isLeopold, Product? prod)
	{
		if (!ClothesComponents.IsClothesPurchasable(data) || !data.CurrencyType.HasValue)
		{
			return 0;
		}
		if (data.CurrencyType.Value == ClothesShopCurrency.Money && !isLeopold)
		{
			if (prod == null)
			{
				return 0;
			}
			return ScaleComponentPriceByBusiness(data.Price, GetFinalPrice(prod));
		}
		return data.Price;
	}

	private static async Task<bool> ChargeClothesCurrencyAsync(ExtPlayer player, (int Uuid, int Bank) buyer, ClothesShopCurrency currency, int amount, string pay, string operationKey, string reason)
	{
		if (amount <= 0)
		{
			return true;
		}
		return currency switch
		{
			ClothesShopCurrency.Money => await ChargeShopAsync(player, buyer, amount, pay, operationKey, reason).ConfigureAwait(continueOnCapturedContext: false), 
			ClothesShopCurrency.TraceCoin => (await UpdateData.TraceCoinsTryApplyAsync(player, -amount, reason).ConfigureAwait(continueOnCapturedContext: false)).Item1, 
			ClothesShopCurrency.Ruble => await UpdateData.RubleCoinsTryApplyAsync(player, -amount, reason).ConfigureAwait(continueOnCapturedContext: false), 
			_ => false, 
		};
	}

	private static async Task RefundClothesCurrencyAsync(ExtPlayer player, (int Uuid, int Bank) buyer, ClothesShopCurrency currency, int amount, string pay, string sourceOperationKey, string reason)
	{
		if (amount > 0)
		{
			switch (currency)
			{
			case ClothesShopCurrency.Money:
				await RefundShopAsync(buyer, amount, pay, sourceOperationKey).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case ClothesShopCurrency.TraceCoin:
				await UpdateData.TraceCoinsTryApplyAsync(player, amount, reason).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case ClothesShopCurrency.Ruble:
				await UpdateData.RubleCoinsTryApplyAsync(player, amount, reason).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
		}
	}

	[CustomEvent("server.clothes.buy")]
	public static async Task ClothesBuy(ExtPlayer player, string name, int id, int texture, bool isDonate = false, string paymentType = "Wallet", int count = 1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await ClothesBuy(live, name, id, texture, isDonate, paymentType, count);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClothesBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3196) != TaskQueueAdmitResult.Accepted)
			{
				UnlockClothesBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_clothes_buyArgs.TryParse(new object[6] { name, id, texture, isDonate, paymentType, count }, out var dto, out var _))
		{
			UnlockClothesBuy(player);
			return;
		}
		name = Convert.ToString(dto.A0) ?? "";
		id = Convert.ToInt32(dto.A1);
		texture = Convert.ToInt32(dto.A2);
		isDonate = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(dto.A3);
		paymentType = Convert.ToString(dto.A4) ?? "";
		count = Convert.ToInt32(dto.A5);
		if (count < 1)
		{
			count = 1;
		}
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
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			(int Uuid, int Bank) buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			if (!EconomyInputValidation.IsPositiveAmount(count, 100))
			{
				return;
			}
			bool flag = NeptuneEvo.ShopSupply.Repository.IsPremiumClothesViewer(player);
			if (!flag & isDonate)
			{
				flag = true;
			}
			if (!flag && (sessionData.TempBizID == -1 || !BizList.ContainsKey(sessionData.TempBizID)))
			{
				return;
			}
			Business biz = ((!flag) ? BizList[sessionData.TempBizID] : null);
			Product prod = ((!flag && biz != null && biz.Products.Count > 0) ? biz.Products[0] : null);
			bool gender = characterData.Gender;
			string pay = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
			if (id < 0 || texture < 0 || !Enum.TryParse(typeof(ClothesComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponent dictionary) || !ClothesComponentToSlot.TryGetValue(dictionary, out var slotId))
			{
				return;
			}
			if (dictionary == ClothesComponent.Undershort)
			{
				dictionary = ClothesComponent.Tops;
			}
			ClothesData clothesData;
			if (dictionary == ClothesComponent.Bugs)
			{
				if (!ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs].ContainsKey(id))
				{
					return;
				}
				clothesData = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs][id];
			}
			else
			{
				if (!ClothesComponents.ClothesComponentData[gender].ContainsKey(dictionary) || !ClothesComponents.ClothesComponentData[gender][dictionary].ContainsKey(id))
				{
					return;
				}
				clothesData = ClothesComponents.ClothesComponentData[gender][dictionary][id];
			}
			if (clothesData == null)
			{
				return;
			}
			if (clothesData.IsLeopold != flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				return;
			}
			if (!ClothesComponents.IsClothesPurchasable(clothesData) || !clothesData.CurrencyType.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				return;
			}
			ClothesShopCurrency currency = clothesData.CurrencyType.Value;
			int num = ResolveClothesUnitPrice(clothesData, flag, prod);
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				return;
			}
			long num2 = (long)num * (long)count;
			int totalPrice = (int)((num2 > int.MaxValue) ? int.MaxValue : num2);
			if (currency == ClothesShopCurrency.Money && !CanAffordShop(player, totalPrice, pay))
			{
				return;
			}
			ItemId clothesItemId;
			bool accessoryEmpty;
			string Data;
			if (currency == ClothesShopCurrency.TraceCoin && accountData.TraceCoins < totalPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			}
			else if (currency == ClothesShopCurrency.Ruble && accountData.RubleCoins < totalPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			}
			else
			{
				if (slotId == -1 || !NeptuneEvo.Chars.Repository.AccessoriesInfo.TryGetValue(slotId, out clothesItemId))
				{
					return;
				}
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", slotId);
				accessoryEmpty = itemData == null || itemData.ItemId == ItemId.Debug;
				int num3 = (accessoryEmpty ? Math.Max(0, count - 1) : count);
				if (num3 > 0 && NeptuneEvo.Chars.Repository.isFreeSlots(player, clothesItemId, num3) != 0)
				{
					return;
				}
				Data = $"{id}_{texture}_{gender}";
				if (flag)
				{
					int clothesRemaining = NeptuneEvo.ShopSupply.Repository.GetClothesRemaining(gender, dictionary, id);
					if (clothesRemaining != -1 && clothesRemaining < count)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ShopSupplyOutOfStock), 3000);
						return;
					}
					int num4;
					for (num4 = 0; num4 < count; num4++)
					{
						if (!NeptuneEvo.ShopSupply.Repository.TryDecrementClothes(gender, dictionary, id))
						{
							break;
						}
					}
					if (num4 < count)
					{
						for (int num5 = 0; num5 < num4; num5++)
						{
							NeptuneEvo.ShopSupply.Repository.TryIncrementClothes(gender, dictionary, id);
						}
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ShopSupplyOutOfStock), 3000);
						return;
					}
					string premOp = EconomyOperationKeys.ForAttempt("shop", "buy_prem_clothes", characterData.UUID, $"{name}:{id}:{count}:{totalPrice}:{currency}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await ChargeClothesCurrencyAsync(player, buyer, currency, totalPrice, pay, premOp, $"buyClothes_premium({name}x{count})").ConfigureAwait(continueOnCapturedContext: false)))
					{
						for (int num6 = 0; num6 < count; num6++)
						{
							NeptuneEvo.ShopSupply.Repository.TryIncrementClothes(gender, dictionary, id);
						}
						NeptuneEvo.ShopSupply.Repository.BroadcastClothesStockUpdate(name, id, NeptuneEvo.ShopSupply.Repository.GetClothesRemaining(gender, dictionary, id));
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						return;
					}
					if (!GiveClothesBatch())
					{
						for (int num7 = 0; num7 < count; num7++)
						{
							NeptuneEvo.ShopSupply.Repository.TryIncrementClothes(gender, dictionary, id);
						}
						await RefundClothesCurrencyAsync(player, buyer, currency, totalPrice, pay, premOp, "buyClothes_premiumRefund").ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.ShopSupply.Repository.BroadcastClothesStockUpdate(name, id, NeptuneEvo.ShopSupply.Repository.GetClothesRemaining(gender, dictionary, id));
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
						return;
					}
					if (currency == ClothesShopCurrency.Money)
					{
						GameLog.Money($"player({characterData.UUID})", "server", totalPrice, $"buyClothes_premium({name}x{count})");
					}
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.PremClothB, Wallet.Format(totalPrice)), ServerTime.NowMsk);
					NeptuneEvo.ShopSupply.Repository.BroadcastClothesStockUpdate(name, id, NeptuneEvo.ShopSupply.Repository.GetClothesRemaining(gender, dictionary, id));
				}
				else
				{
					if (biz == null)
					{
						return;
					}
					string premOp = ((dictionary == ClothesComponent.Masks) ? "Маски" : "Одежда");
					if (currency == ClothesShopCurrency.Money)
					{
						if (!(await TryBuyFromBizAsync(player, biz.ID, premOp, count, totalPrice, pay, true, (Func<bool>)GiveClothesBatch)))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
							return;
						}
						GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", totalPrice, $"buyClothes({name}{Data}x{count})");
						biz.BuyItemClothBusiness(characterData.UUID, premOp, totalPrice);
					}
					else
					{
						if (!takeClothProd(biz.ID, count, premOp, 0, out var _))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
							return;
						}
						string op = EconomyOperationKeys.ForAttempt("shop", "buy_clothes", characterData.UUID, $"{biz.ID}:{name}:{id}:{count}:{totalPrice}:{currency}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						if (!(await ChargeClothesCurrencyAsync(player, buyer, currency, totalPrice, pay, op, $"buyClothes({name}{Data}x{count})").ConfigureAwait(continueOnCapturedContext: false)))
						{
							RestoreClothProd(biz.ID, count, premOp, 0);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							return;
						}
						if (!GiveClothesBatch())
						{
							RestoreClothProd(biz.ID, count, premOp, 0);
							await RefundClothesCurrencyAsync(player, buyer, currency, totalPrice, pay, op, "buyClothesRefund").ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
							return;
						}
					}
				}
				EventSys.SendCoolMsg(player, "Покупка", "Покупка одежды", LangFunc.GetText(LangType.Ru, DataName.BuyNewClothes) ?? "", "", 6000);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BuyNewClothesView, Wallet.Format(totalPrice)), 2000);
				if (dictionary == ClothesComponent.Masks)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 34);
				}
				else
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 8);
				}
				Zdobich.OnStyleStep(player, 4);
			}
			bool GiveClothesBatch()
			{
				bool flag2 = accessoryEmpty;
				int i;
				for (i = 0; i < count; i++)
				{
					if (!NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(player, slotId, Data))
					{
						break;
					}
				}
				if (i == count)
				{
					return true;
				}
				int num8 = ((flag2 && i > 0) ? 1 : 0);
				int num9 = (flag2 ? Math.Max(0, i - 1) : i);
				if (num8 > 0)
				{
					Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "accessories", slotId).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClothesBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3342);
				}
				if (num9 > 0)
				{
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", clothesItemId, num9, Data);
				}
				return false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_buyClothes Exception: " + ex.ToString());
		}
		finally
		{
			UnlockClothesBuy(player);
		}
	}

	[CustomEvent("server.clothes.buyCart")]
	public static async Task ClothesBuyCart(ExtPlayer player, string payload, string paymentType = "Wallet", bool wear = false)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await ClothesBuyCart(live, payload, paymentType, wear);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClothesBuyCart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3484) != TaskQueueAdmitResult.Accepted)
			{
				UnlockClothesBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_clothes_buyCartArgs.TryParse(new object[3] { payload, paymentType, wear }, out var dto, out var _))
		{
			UnlockClothesBuy(player);
			return;
		}
		payload = Convert.ToString(dto.A0) ?? "";
		paymentType = Convert.ToString(dto.A1) ?? "Wallet";
		wear = dto.A2;
		string pay = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			AccountData accountData = player.GetAccountData();
			if (sessionData == null || characterData == null || accountData == null)
			{
				return;
			}
			(int Uuid, int Bank) buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			if (NeptuneEvo.ShopSupply.Repository.IsPremiumClothesViewer(player) || sessionData.TempBizID == -1 || !BizList.ContainsKey(sessionData.TempBizID))
			{
				return;
			}
			Business biz = BizList[sessionData.TempBizID];
			Product product = ((biz.Products.Count > 0) ? biz.Products[0] : null);
			if (product == null)
			{
				return;
			}
			List<ClothesCartLine> list;
			try
			{
				list = JsonConvert.DeserializeObject<List<ClothesCartLine>>(payload);
			}
			catch
			{
				list = null;
			}
			if (list == null || list.Count < 1 || list.Count > 12)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				return;
			}
			bool gender = characterData.Gender;
			List<ClothesCartLine> lines = new List<ClothesCartLine>();
			HashSet<string> hashSet = new HashSet<string>();
			foreach (ClothesCartLine item2 in list)
			{
				if (item2 == null || item2.Id < 0 || item2.Texture < 0 || !Enum.TryParse(typeof(ClothesComponent), item2.Name, ignoreCase: true, out object result) || !(result is ClothesComponent clothesComponent))
				{
					return;
				}
				string item = clothesComponent.ToString() + ":" + item2.Id + ":" + item2.Texture;
				if (!hashSet.Add(item) || !ClothesComponentToSlot.TryGetValue(clothesComponent, out var value))
				{
					return;
				}
				if (clothesComponent == ClothesComponent.Undershort)
				{
					clothesComponent = ClothesComponent.Tops;
				}
				ClothesData clothesData;
				if (clothesComponent == ClothesComponent.Bugs)
				{
					if (!ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs].ContainsKey(item2.Id))
					{
						return;
					}
					clothesData = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs][item2.Id];
				}
				else
				{
					if (!ClothesComponents.ClothesComponentData[gender].ContainsKey(clothesComponent) || !ClothesComponents.ClothesComponentData[gender][clothesComponent].ContainsKey(item2.Id))
					{
						return;
					}
					clothesData = ClothesComponents.ClothesComponentData[gender][clothesComponent][item2.Id];
				}
				if (clothesData == null || clothesData.IsLeopold || !ClothesComponents.IsClothesPurchasable(clothesData) || !clothesData.CurrencyType.HasValue)
				{
					return;
				}
				int num = ResolveClothesUnitPrice(clothesData, isLeopold: false, product);
				if (num <= 0 || value == -1 || !NeptuneEvo.Chars.Repository.AccessoriesInfo.TryGetValue(value, out var value2))
				{
					return;
				}
				lines.Add(new ClothesCartLine
				{
					Name = item2.Name,
					Id = item2.Id,
					Texture = item2.Texture,
					UnitPrice = num,
					Currency = clothesData.CurrencyType.Value,
					SlotId = value,
					Data = $"{item2.Id}_{item2.Texture}_{gender}",
					Item = value2,
					ProdName = ((clothesComponent == ClothesComponent.Masks) ? "Маски" : "Одежда")
				});
			}
			if (wear)
			{
				HashSet<int> hashSet2 = new HashSet<int>();
				foreach (ClothesCartLine item3 in lines)
				{
					if (!hashSet2.Add(item3.SlotId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Надеть сразу можно только одну вещь на слот", 3000);
						return;
					}
				}
			}
			int num2 = 0;
			HashSet<int> hashSet3 = new HashSet<int>();
			foreach (ClothesCartLine item4 in lines)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", item4.SlotId);
				if (wear)
				{
					if (itemData != null && itemData.ItemId != ItemId.Debug)
					{
						num2++;
					}
				}
				else if ((itemData != null && itemData.ItemId != ItemId.Debug) || !hashSet3.Add(item4.SlotId))
				{
					num2++;
				}
			}
			if (num2 > 0 && NeptuneEvo.Chars.Repository.isFreeSlots(player, lines[0].Item, num2) != 0)
			{
				return;
			}
			int moneyTotal = lines.Where((ClothesCartLine l) => l.Currency == ClothesShopCurrency.Money).Sum((ClothesCartLine l) => l.UnitPrice);
			int tcTotal = lines.Where((ClothesCartLine l) => l.Currency == ClothesShopCurrency.TraceCoin).Sum((ClothesCartLine l) => l.UnitPrice);
			int rubleTotal = lines.Where((ClothesCartLine l) => l.Currency == ClothesShopCurrency.Ruble).Sum((ClothesCartLine l) => l.UnitPrice);
			if (moneyTotal > 0 && !CanAffordShop(player, moneyTotal, pay))
			{
				return;
			}
			if (tcTotal > 0 && accountData.TraceCoins < tcTotal)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			if (rubleTotal > 0 && accountData.RubleCoins < rubleTotal)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return;
			}
			List<IGrouping<string, ClothesCartLine>> groups = (from l in lines
				group l by l.ProdName).ToList();
			List<(string prod, int amount)> taken = new List<(string, int)>();
			foreach (IGrouping<string, ClothesCartLine> item5 in groups)
			{
				int num3 = item5.Count();
				int addMoney = item5.Where((ClothesCartLine l) => l.Currency == ClothesShopCurrency.Money).Sum((ClothesCartLine l) => l.UnitPrice);
				if (!takeClothProd(biz.ID, num3, item5.Key, addMoney, out var _))
				{
					foreach (var item6 in taken)
					{
						RestoreClothProd(biz.ID, item6.amount, item6.prod, 0);
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					return;
				}
				taken.Add((item5.Key, num3));
			}
			string moneyOp = null;
			string tcOp = null;
			string rubleOp = null;
			bool moneyCharged = false;
			bool tcCharged = false;
			bool rubleCharged = false;
			if (moneyTotal > 0)
			{
				moneyOp = EconomyOperationKeys.ForAttempt("shop", "buy_cart", characterData.UUID, $"{biz.ID}:{lines.Count}:{moneyTotal}:Money", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeClothesCurrencyAsync(player, buyer, ClothesShopCurrency.Money, moneyTotal, pay, moneyOp, $"buyClothesCart({lines.Count})").ConfigureAwait(continueOnCapturedContext: false)))
				{
					await RollbackCharges().ConfigureAwait(continueOnCapturedContext: false);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				moneyCharged = true;
			}
			if (tcTotal > 0)
			{
				tcOp = EconomyOperationKeys.ForAttempt("shop", "buy_cart", characterData.UUID, $"{biz.ID}:{lines.Count}:{tcTotal}:TraceCoin", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeClothesCurrencyAsync(player, buyer, ClothesShopCurrency.TraceCoin, tcTotal, pay, tcOp, $"buyClothesCart({lines.Count})").ConfigureAwait(continueOnCapturedContext: false)))
				{
					await RollbackCharges().ConfigureAwait(continueOnCapturedContext: false);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				tcCharged = true;
			}
			if (rubleTotal > 0)
			{
				rubleOp = EconomyOperationKeys.ForAttempt("shop", "buy_cart", characterData.UUID, $"{biz.ID}:{lines.Count}:{rubleTotal}:Ruble", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeClothesCurrencyAsync(player, buyer, ClothesShopCurrency.Ruble, rubleTotal, pay, rubleOp, $"buyClothesCart({lines.Count})").ConfigureAwait(continueOnCapturedContext: false)))
				{
					await RollbackCharges().ConfigureAwait(continueOnCapturedContext: false);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				rubleCharged = true;
			}
			if (!GiveAll())
			{
				foreach (ClothesCartLine line in lines)
				{
					if (!line.Placed)
					{
						continue;
					}
					if (line.WentToAccessory)
					{
						Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "accessories", line.SlotId).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClothesBuyCart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3721);
					}
					else if (line.Data.Length > 0)
					{
						NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", line.Item, 1, line.Data);
					}
				}
				await RollbackCharges().ConfigureAwait(continueOnCapturedContext: false);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				return;
			}
			if (moneyTotal > 0)
			{
				GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", moneyTotal, $"buyClothesCart({lines.Count})");
				foreach (IGrouping<string, ClothesCartLine> item7 in groups)
				{
					int num4 = item7.Where((ClothesCartLine l) => l.Currency == ClothesShopCurrency.Money).Sum((ClothesCartLine l) => l.UnitPrice);
					if (num4 > 0)
					{
						biz.BuyItemClothBusiness(characterData.UUID, item7.Key, num4, item7.Count((ClothesCartLine l) => l.Currency == ClothesShopCurrency.Money));
					}
				}
			}
			EventSys.SendCoolMsg(player, "Покупка", "Покупка одежды", LangFunc.GetText(LangType.Ru, DataName.BuyNewClothes) ?? "", "", 6000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BuyNewClothesView, Wallet.Format(moneyTotal + tcTotal + rubleTotal)), 2000);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 8);
			Zdobich.OnStyleStep(player, 4);
			ClientEvents.client_clothes_cartClear(player);
			bool GiveAll()
			{
				foreach (ClothesCartLine item8 in lines)
				{
					InventoryItemData itemData2 = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", item8.SlotId);
					item8.WentToAccessory = wear || itemData2 == null || itemData2.ItemId == ItemId.Debug;
					if (!NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(player, item8.SlotId, item8.Data, wear))
					{
						return false;
					}
					item8.Placed = true;
				}
				return true;
			}
			async Task RollbackCharges()
			{
				if (moneyCharged && moneyOp != null)
				{
					await RefundClothesCurrencyAsync(player, buyer, ClothesShopCurrency.Money, moneyTotal, pay, moneyOp, "buyClothesCartRefund").ConfigureAwait(continueOnCapturedContext: false);
				}
				if (tcCharged)
				{
					await RefundClothesCurrencyAsync(player, buyer, ClothesShopCurrency.TraceCoin, tcTotal, pay, tcOp ?? "", "buyClothesCartRefund").ConfigureAwait(continueOnCapturedContext: false);
				}
				if (rubleCharged)
				{
					await RefundClothesCurrencyAsync(player, buyer, ClothesShopCurrency.Ruble, rubleTotal, pay, rubleOp ?? "", "buyClothesCartRefund").ConfigureAwait(continueOnCapturedContext: false);
				}
				foreach (var item9 in taken)
				{
					RestoreClothProd(biz.ID, item9.amount, item9.prod, 0);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ClothesBuyCart Exception: {arg}");
		}
		finally
		{
			UnlockClothesBuy(player);
		}
	}

	private static void FinishClothesShopSession(ExtPlayer player, bool stopAnim)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			int tempBizID = sessionData.TempBizID;
			sessionData.TempBizID = -1;
			NeptuneEvo.ShopSupply.Repository.UnregisterViewer(player);
			if (stopAnim)
			{
				Trigger.StopAnimation(player);
			}
			if (tempBizID != -1)
			{
				Customization.ApplyCharacter(player);
			}
			else if (sessionData.TempClothingData.NewName != null)
			{
				NeptuneEvo.Fractions.Table.Clothes.Repository.RestoreAfterFractionClothesEdit(player);
			}
			TeleportDetectMonitor.ChangeDimensionArmed(player);
			TeleportDetectMonitor.ResetAfterServerTeleport(player);
			VoiceSession.ClearInteriorVoiceIsolation(player);
		}
	}

	private static bool HasClothesShopSession(SessionData? sessionData)
	{
		if (sessionData != null)
		{
			if (sessionData.TempBizID == -1)
			{
				return sessionData.TempClothingData?.NewName != null;
			}
			return true;
		}
		return false;
	}

	private static void EmitClothesShopAppearanceReady(ExtPlayer player)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					ClientEvents.client_shop_appearanceReady(player2);
				}
			}
			catch (Exception ex)
			{
				Log.Write("EmitClothesShopAppearanceReady Exception: " + ex.ToString());
			}
		}, "EmitClothesShopAppearanceReady", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3785);
	}

	[CustomEvent("server.shop.close")]
	public static void RemoteEvent_cancelClothes(ExtPlayer player)
	{
		bool flag = false;
		try
		{
			flag = HasClothesShopSession(player.GetSessionData());
			FinishClothesShopSession(player, stopAnim: false);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_cancelClothes Exception: " + ex.ToString());
		}
		finally
		{
			if (flag)
			{
				EmitClothesShopAppearanceReady(player);
			}
		}
	}

	[CustomEvent("cancelClothes")]
	public static void RemoteEvent_cancelClothesOpenClothes(ExtPlayer player)
	{
		bool flag = false;
		try
		{
			flag = HasClothesShopSession(player.GetSessionData());
			FinishClothesShopSession(player, stopAnim: true);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_cancelClothesOpenClothes Exception: " + ex.ToString());
		}
		finally
		{
			if (flag)
			{
				EmitClothesShopAppearanceReady(player);
			}
		}
	}

	[CustomEvent("server.barber.buy")]
	public static async Task BarberBuy(ExtPlayer player, string name, int id, int color, int colorHighlight, float opacity, bool isDonate = false, string paymentType = "Wallet")
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BarberBuy(live, name, id, color, colorHighlight, opacity, isDonate, paymentType);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BarberBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 3856) != TaskQueueAdmitResult.Accepted)
			{
				ResyncBarberStateOnAdmitReject(player);
			}
		}
		else
		{
			if (!InboundArgs.server_barber_buyArgs.TryParse(new object[7] { name, id, color, colorHighlight, opacity, isDonate, paymentType }, out var dto, out var _))
			{
				return;
			}
			name = dto.A0 ?? string.Empty;
			id = dto.A1;
			color = dto.A2;
			colorHighlight = dto.A3;
			opacity = dto.A4;
			isDonate = dto.A5;
			paymentType = dto.A6 ?? paymentType;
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
				AccountData accountData = player.GetAccountData();
				if (accountData == null || sessionData.TempBizID == -1 || !BizList.ContainsKey(sessionData.TempBizID) || !BizList.TryGetValue(sessionData.TempBizID, out Business value) || value == null)
				{
					return;
				}
				Business business = value;
				bool gender = characterData.Gender;
				string text = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
				if (!Enum.TryParse(typeof(ClothesComponents.BarberComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponents.BarberComponent))
				{
					return;
				}
				ClothesComponents.BarberComponent dictionary = (ClothesComponents.BarberComponent)result;
				if (!ClothesComponents.BarberComponentData[gender].ContainsKey(dictionary) || !ClothesComponents.BarberComponentData[gender][dictionary].ContainsKey(id))
				{
					return;
				}
				BarberData barberData = ClothesComponents.BarberComponentData[gender][dictionary][id];
				if (dictionary == ClothesComponents.BarberComponent.Hair && ClothesComponents.IsBannedBarberHair(gender, id, barberData))
				{
					return;
				}
				if (dictionary == ClothesComponents.BarberComponent.Hair)
				{
					DateTime dateTime = sessionData.LastHairChangeTime;
					if (dateTime == DateTime.MinValue && characterData != null)
					{
						dateTime = (sessionData.LastHairChangeTime = characterData.LastHairChangeTime);
					}
					TimeSpan timeSpan = DateTime.Now - dateTime;
					if (timeSpan.TotalSeconds < 10800.0)
					{
						int num = 10800 - (int)timeSpan.TotalSeconds;
						int num2 = num / 3600;
						int num3 = num % 3600 / 60;
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HairChangeCooldown, $"{num2}ч {num3}м"), 3000);
						return;
					}
				}
				BarberData barberData2 = barberData;
				Product product = BarberPriceProduct(business);
				PlayerCustomization custom = player.GetCustomization();
				if (product == null || custom == null || characterData == null)
				{
					return;
				}
				Product product2 = product;
				CharacterData barberCharacter = characterData;
				Business barberBiz = business;
				bool useDonate = (barberData2.Donate > 0) | isDonate;
				int num4 = ((barberData2.Donate > 0) ? barberData2.Donate : barberData2.Price);
				long businessFinalPrice = (useDonate ? 0 : GetFinalPrice(product2));
				int price = (useDonate ? num4 : ScaleComponentPriceByBusiness(num4, businessFinalPrice));
				if (price <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
				}
				else
				{
					if (!useDonate && !CanAffordShop(player, price, text))
					{
						return;
					}
					if (useDonate && accountData.TraceCoins < price)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
						return;
					}
					if (!useDonate)
					{
						if (!(await TryBuyFromBizAsync(player, business.ID, "Расходники", 1, price, text, cloth: false, () =>
						{
							switch (dictionary)
							{
							case ClothesComponents.BarberComponent.Hair:
								custom.Hair = new HairData(id, color, colorHighlight);
								NeptuneEvo.BattlePass.Repository.UpdateReward(player, 170);
								break;
							case ClothesComponents.BarberComponent.Eyes:
								custom.EyeColor = id;
								break;
							default:
							{
								int num6 = BarberComponentToSlot[dictionary];
								custom.Appearance[num6].Value = id;
								custom.Appearance[num6].Color = color;
								custom.Appearance[num6].Opacity = opacity;
								break;
							}
							}
							return true;
						})))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
							return;
						}
						GameLog.Money($"player({barberCharacter.UUID})", $"biz({barberBiz.ID})", price, "buyBarber(" + name + ")");
						barberBiz.BuyItemBusiness(barberCharacter.UUID, "Расходники", price);
					}
					else
					{
						if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -price, LangFunc.GetText(LangType.Ru, DataName.PremiumClothesBuy)).ConfigureAwait(continueOnCapturedContext: false)).Item1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
							return;
						}
						switch (dictionary)
						{
						case ClothesComponents.BarberComponent.Hair:
							custom.Hair = new HairData(id, color, colorHighlight);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 170);
							break;
						case ClothesComponents.BarberComponent.Eyes:
							custom.EyeColor = id;
							break;
						default:
						{
							int num5 = BarberComponentToSlot[dictionary];
							custom.Appearance[num5].Value = id;
							custom.Appearance[num5].Color = color;
							custom.Appearance[num5].Opacity = opacity;
							break;
						}
						}
						CreditTraceCoinShop(barberBiz, barberCharacter.UUID, "Расходники", price);
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, useDonate ? $"Вы оплатили услугу Барбер-Шопа ({price} TC)" : LangFunc.GetText(LangType.Ru, DataName.BarberBuy, Wallet.Format(price)), 5000);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 53);
					Zdobich.OnStyleStep(player, 1);
					switch (dictionary)
					{
					case ClothesComponents.BarberComponent.Hair:
						Customization.ApplyHairFromCustom(player);
						return;
					case ClothesComponents.BarberComponent.Eyes:
						Customization.ApplyEyeColorFromCustom(player);
						return;
					}
					if (BarberComponentToSlot.TryGetValue(dictionary, out var value2))
					{
						Customization.ApplyAppearanceSlotFromCustom(player, value2);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_buyBarber Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.tattoo.buy")]
	public static async Task TattooBuy(ExtPlayer player, string name, int id, bool isDonate = false, string paymentType = "Wallet")
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await TattooBuy(live, name, id, isDonate, paymentType);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TattooBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4056) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_tattoo_buyArgs.TryParse(new object[4] { name, id, isDonate, paymentType }, out var dto, out var _))
			{
				return;
			}
			name = dto.A0?.ToString() ?? string.Empty;
			id = NeptuneEvo.Utils.Repository.SafeConvert(dto.A1, id);
			isDonate = NeptuneEvo.Utils.Repository.SafeConvert(dto.A2, isDonate);
			paymentType = dto.A3?.ToString() ?? paymentType;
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
				AccountData accountData = player.GetAccountData();
				if (accountData == null)
				{
					return;
				}
				PlayerCustomization customization = player.GetCustomization();
				if (customization == null || sessionData.TempBizID == -1 || !BizList.ContainsKey(sessionData.TempBizID) || !Enum.TryParse(typeof(ClothesComponents.TattooComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponents.TattooComponent))
				{
					return;
				}
				ClothesComponents.TattooComponent dictionary = (ClothesComponents.TattooComponent)result;
				if (!ClothesComponents.TattooComponentData.ContainsKey(dictionary) || !ClothesComponents.TattooComponentData[dictionary].ContainsKey(id))
				{
					return;
				}
				TattooData tattooData = ClothesComponents.TattooComponentData[dictionary][id];
				string text = (characterData.Gender ? tattooData.MaleHash : tattooData.FemaleHash);
				if (string.IsNullOrWhiteSpace(text))
				{
					return;
				}
				Dictionary<int, List<Tattoo>> customTattoos = customization.Tattoos;
				if (tattooData.Slots == null)
				{
					return;
				}
				Tattoo newTattoo = new Tattoo(tattooData.Dictionary, text, tattooData.Slots);
				int num = 0;
				string text2 = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
				bool useDonate = tattooData.Donate > 0;
				foreach (List<Tattoo> value in customTattoos.Values)
				{
					num += Enumerable.Count(value);
					if (value.Any((Tattoo c) => c.Dictionary == newTattoo.Dictionary && c.Hash == newTattoo.Hash))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ThisTattooIs), 3000);
						return;
					}
				}
				if (num >= 60)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxTattoo), 3000);
				}
				else
				{
					if (!BizList.TryGetValue(sessionData.TempBizID, out Business biz) || biz == null)
					{
						return;
					}
					Product product = ((biz.Products.Count > 1) ? biz.Products[1] : null);
					if (product == null || (!useDonate && tattooData.Price <= 0))
					{
						return;
					}
					int num2 = (useDonate ? tattooData.Donate : tattooData.Price);
					long businessFinalPrice = (useDonate ? 0 : GetFinalPrice(product));
					int price = (useDonate ? num2 : ScaleComponentPriceByBusiness(num2, businessFinalPrice));
					if (price <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBuyThis), 3000);
					}
					else
					{
						if (!useDonate && !CanAffordShop(player, price, text2))
						{
							return;
						}
						if (useDonate && accountData.TraceCoins < price)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
							return;
						}
						if (!useDonate)
						{
							if (!(await TryBuyFromBizAsync(player, biz.ID, "Расходники", 1, price, text2, cloth: false, () => DeliverOnMain(ApplyTattoo))))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
								return;
							}
							GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", price, "buyTattoo(" + name + ")");
							biz.BuyItemBusiness(characterData.UUID, "Расходники", price);
						}
						else
						{
							if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -price, LangFunc.GetText(LangType.Ru, DataName.PremiumClothesBuy)).ConfigureAwait(continueOnCapturedContext: false)).Item1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
								return;
							}
							CreditTraceCoinShop(biz, characterData.UUID, "Расходники", price);
						}
						string tattooName = tattooData.Name;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (useDonate)
							{
								ApplyTattoo();
							}
							Zdobich.OnStyleStep(player, 2);
							try
							{
								player.Eval("mp.game.audio.playSoundFrontend(-1, \"Tattooing_Oneshot\", \"TATTOOIST_SOUNDS\", true);");
							}
							catch (Exception arg)
							{
								Log.Write($"buyTattoo sound: {arg}");
							}
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, useDonate ? $"Вам набили татуировку {tattooName} за {price} TC" : LangFunc.GetText(LangType.Ru, DataName.TattooBuy, tattooName, Wallet.Format(price)), 8000);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 18);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 169);
						}, "TattooBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4192).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				bool ApplyTattoo()
				{
					customTattoos[TattooComponentToSlot[dictionary]].Add(newTattoo);
					ClientEvents.client_shop_tattoos(player, EventJson.Of(customTattoos));
					Customization.ApplyTattoo(player, newTattoo);
					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Write("RemoteEvent_buyTattoo Exception: " + ex.ToString());
			}
		}
	}

	private static int TattooShopUnitPrice(TattooData? data, long finalPrice)
	{
		if (data == null || data.Price <= 0 || string.IsNullOrEmpty(data.Dictionary))
		{
			return 0;
		}
		int num = ScaleComponentPriceByBusiness(data.Price, finalPrice);
		if (num <= 0)
		{
			return 0;
		}
		return num;
	}

	private static int TattooRemoveHalf(int buyPrice)
	{
		if (buyPrice <= 0)
		{
			return 0;
		}
		return buyPrice / 2;
	}

	private static bool SameTattooText(string left, string right)
	{
		return string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
	}

	private static TattooData? FindInTattooZone(ClothesComponents.TattooComponent zone, string dictionary, string hash, bool ignoreDictionary)
	{
		if (!ClothesComponents.TattooComponentData.TryGetValue(zone, out ConcurrentDictionary<int, TattooData> value) || value == null)
		{
			return null;
		}
		foreach (TattooData value2 in value.Values)
		{
			if (value2 != null && (ignoreDictionary || string.IsNullOrEmpty(dictionary) || SameTattooText(value2.Dictionary, dictionary)) && (SameTattooText(value2.MaleHash, hash) || SameTattooText(value2.FemaleHash, hash)))
			{
				return value2;
			}
		}
		return null;
	}

	private static TattooData? FindOwnedTattoo(ClothesComponents.TattooComponent zone, string dictionary, string hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return null;
		}
		TattooData tattooData = FindInTattooZone(zone, dictionary, hash, ignoreDictionary: false) ?? FindInTattooZone(zone, dictionary, hash, ignoreDictionary: true);
		if (tattooData != null)
		{
			return tattooData;
		}
		foreach (ClothesComponents.TattooComponent key in ClothesComponents.TattooComponentData.Keys)
		{
			if (!key.Equals(zone))
			{
				tattooData = FindInTattooZone(key, dictionary, hash, ignoreDictionary: false) ?? FindInTattooZone(key, dictionary, hash, ignoreDictionary: true);
				if (tattooData != null)
				{
					return tattooData;
				}
			}
		}
		return null;
	}

	[CustomEvent("server.tattoo.remove")]
	public static async Task TattooRemove(ExtPlayer player, string name, int id, string paymentType = "Wallet")
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await TattooRemove(live, name, id, paymentType);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TattooRemove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4271) != TaskQueueAdmitResult.Accepted)
			{
				UnlockClothesBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_tattoo_removeArgs.TryParse(new object[3] { name, id, paymentType }, out var dto, out var _))
		{
			UnlockClothesBuy(player);
			return;
		}
		name = Convert.ToString(dto.A0) ?? "";
		id = dto.A1;
		paymentType = Convert.ToString(dto.A2) ?? "Wallet";
		string pay = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
		bool charged = false;
		bool removed = false;
		bool donateRemove = false;
		string chargeOp = "";
		int price = 0;
		(int Uuid, int Bank) buyer = default;
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			PlayerCustomization custom = player.GetCustomization();
			if (custom == null || sessionData.TempBizID == -1 || !BizList.TryGetValue(sessionData.TempBizID, out Business biz) || biz == null || !Enum.TryParse(typeof(ClothesComponents.TattooComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponents.TattooComponent key) || !ClothesComponents.TattooComponentData.ContainsKey(key) || !ClothesComponents.TattooComponentData[key].ContainsKey(id))
			{
				return;
			}
			TattooData tattooData = ClothesComponents.TattooComponentData[key][id];
			if (tattooData == null || string.IsNullOrEmpty(tattooData.Dictionary) || (tattooData.Donate <= 0 && tattooData.Price <= 0))
			{
				return;
			}
			string tattooHash = (characterData.Gender ? tattooData.MaleHash : tattooData.FemaleHash);
			if (string.IsNullOrEmpty(tattooHash) || !TattooComponentToSlot.TryGetValue(key, out var slot))
			{
				return;
			}
			PlayerCustomization playerCustomization = custom;
			if (playerCustomization.Tattoos == null)
			{
				playerCustomization.Tattoos = new Dictionary<int, List<Tattoo>>();
			}
			if (!custom.Tattoos.TryGetValue(slot, out List<Tattoo> value) || value == null || !value.Any((Tattoo t) => t != null && t.Dictionary == tattooData.Dictionary && t.Hash == tattooHash))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этой татуировки нет", 3000);
				return;
			}
			Product product = ((biz.Products.Count > 1) ? biz.Products[1] : null);
			if (product == null)
			{
				return;
			}
			donateRemove = tattooData.Donate > 0;
			if (donateRemove)
			{
				price = TattooRemoveHalf(tattooData.Donate);
				if (price <= 0)
				{
					return;
				}
				AccountData accountData = player.GetAccountData();
				if (accountData == null || accountData.TraceCoins < price)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
					return;
				}
				if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -price, "Сведение татуировки").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
					return;
				}
			}
			else
			{
				price = TattooRemoveHalf(TattooShopUnitPrice(tattooData, GetFinalPrice(product)));
				if (price <= 0 || !CanAffordShop(player, price, pay))
				{
					return;
				}
				chargeOp = EconomyOperationKeys.ForAttempt("shop", "tattoo_remove", characterData.UUID, $"{biz.ID}:{name}:{id}:{price}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeShopAsync(player, buyer, price, pay, chargeOp, "removeTattoo(" + name + ")").ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			charged = true;
			string collection = tattooData.Dictionary;
			removed = await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!custom.Tattoos.TryGetValue(slot, out List<Tattoo> value2) || value2 == null)
				{
					return false;
				}
				int num = -1;
				for (int i = 0; i < value2.Count; i++)
				{
					Tattoo tattoo = value2[i];
					if (tattoo != null && tattoo.Dictionary == collection && tattoo.Hash == tattooHash)
					{
						num = i;
						break;
					}
				}
				if (num < 0)
				{
					return false;
				}
				value2.RemoveAt(num);
				Customization.ApplyTattoos(player);
				ClientEvents.client_shop_tattoos(player, EventJson.Of(custom.Tattoos));
				return true;
			}, "TattooRemove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4365).ConfigureAwait(continueOnCapturedContext: false);
			if (!removed)
			{
				if (!donateRemove)
				{
					await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await UpdateData.TraceCoinsTryApplyAsync(player, price, "Возврат за сведение татуировки").ConfigureAwait(continueOnCapturedContext: false);
				}
				charged = false;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этой татуировки нет", 3000);
				return;
			}
			if (donateRemove)
			{
				CreditTraceCoinShop(biz, characterData.UUID, "Расходники", price);
			}
			else
			{
				GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", price, "removeTattoo(" + name + ")");
				biz.BuyItemBusiness(characterData.UUID, "Расходники", price);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Татуировка сведена", 3000);
		}
		catch (Exception arg)
		{
			if (charged && !removed && price > 0)
			{
				try
				{
					if (!donateRemove)
					{
						await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await UpdateData.TraceCoinsTryApplyAsync(player, price, "Возврат за сведение татуировки").ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"TattooRemove refund Exception: {arg2}");
				}
			}
			Log.Write($"TattooRemove Exception: {arg}");
		}
		finally
		{
			UnlockClothesBuy(player);
		}
	}

	[CustomEvent("server.tattoo.removeZone")]
	public static async Task TattooRemoveZone(ExtPlayer player, string name, string paymentType = "Wallet")
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await TattooRemoveZone(live, name, paymentType);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TattooRemoveZone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4430) != TaskQueueAdmitResult.Accepted)
			{
				UnlockClothesBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_tattoo_removeZoneArgs.TryParse(new object[2] { name, paymentType }, out var dto, out var _))
		{
			UnlockClothesBuy(player);
			return;
		}
		name = Convert.ToString(dto.A0) ?? "";
		paymentType = Convert.ToString(dto.A1) ?? "Wallet";
		string pay = (string.Equals(paymentType, "Card", StringComparison.OrdinalIgnoreCase) ? "Card" : "Wallet");
		bool charged = false;
		bool removed = false;
		string chargeOp = "";
		int price = 0;
		int zoneTc = 0;
		bool zoneTcCharged = false;
		(int Uuid, int Bank) buyer = default;
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			PlayerCustomization custom = player.GetCustomization();
			if (custom == null || sessionData.TempBizID == -1 || !BizList.TryGetValue(sessionData.TempBizID, out Business biz) || biz == null || !Enum.TryParse(typeof(ClothesComponents.TattooComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponents.TattooComponent tattooComponent) || !TattooComponentToSlot.TryGetValue(tattooComponent, out var slot))
			{
				return;
			}
			PlayerCustomization playerCustomization = custom;
			if (playerCustomization.Tattoos == null)
			{
				playerCustomization.Tattoos = new Dictionary<int, List<Tattoo>>();
			}
			if (!custom.Tattoos.TryGetValue(slot, out List<Tattoo> value) || value == null || value.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этой зоне нет татуировок", 3000);
				return;
			}
			Product product = ((biz.Products.Count > 1) ? biz.Products[1] : null);
			if (product == null)
			{
				return;
			}
			long finalPrice = GetFinalPrice(product);
			long num = 0L;
			int num2 = 0;
			int num3 = 0;
			List<(string Dictionary, string Hash)> snapshot = new List<(string, string)>();
			foreach (Tattoo item in value)
			{
				string text = item?.Dictionary ?? "";
				string text2 = item?.Hash ?? "";
				snapshot.Add((text, text2));
				TattooData tattooData = (string.IsNullOrEmpty(text2) ? null : FindOwnedTattoo(tattooComponent, text, text2));
				if (tattooData != null && tattooData.Donate > 0)
				{
					long num4 = (long)zoneTc + (long)TattooRemoveHalf(tattooData.Donate);
					if (num4 > int.MaxValue)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось свести зону", 3000);
						return;
					}
					zoneTc = (int)num4;
					continue;
				}
				int num5 = TattooRemoveHalf(TattooShopUnitPrice(tattooData, finalPrice));
				if (num5 <= 0 && tattooData != null && tattooData.Price > 0)
				{
					num5 = TattooRemoveHalf(tattooData.Price);
				}
				if (num5 <= 0)
				{
					num2++;
					continue;
				}
				num += num5;
				if (num3 == 0)
				{
					num3 = num5;
				}
				if (num <= int.MaxValue)
				{
					continue;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось свести зону", 3000);
				return;
			}
			if (num2 > 0)
			{
				if (num3 == 0 && finalPrice > 0 && finalPrice <= int.MaxValue)
				{
					num3 = TattooRemoveHalf((int)finalPrice);
				}
				if (num3 > 0)
				{
					num += (long)num3 * (long)num2;
				}
			}
			if (num > int.MaxValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось свести зону", 3000);
				return;
			}
			price = (int)num;
			if (zoneTc > 0)
			{
				AccountData accountData = player.GetAccountData();
				if (accountData == null || accountData.TraceCoins < zoneTc)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
					return;
				}
			}
			if (price > 0 && !CanAffordShop(player, price, pay))
			{
				return;
			}
			if (price > 0)
			{
				chargeOp = EconomyOperationKeys.ForAttempt("shop", "tattoo_remove_zone", characterData.UUID, $"{biz.ID}:{name}:{snapshot.Count}:{price}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeShopAsync(player, buyer, price, pay, chargeOp, "removeTattooZone(" + name + ")").ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				charged = true;
			}
			if (zoneTc > 0)
			{
				if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -zoneTc, "Сведение татуировок").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					if (charged)
					{
						await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
					}
					charged = false;
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
					return;
				}
				zoneTcCharged = true;
				charged = true;
			}
			removed = await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!custom.Tattoos.TryGetValue(slot, out List<Tattoo> value2) || value2 == null || value2.Count != snapshot.Count)
				{
					return false;
				}
				for (int i = 0; i < snapshot.Count; i++)
				{
					Tattoo tattoo = value2[i];
					if (tattoo == null)
					{
						if (!string.IsNullOrEmpty(snapshot[i].Dictionary) || !string.IsNullOrEmpty(snapshot[i].Hash))
						{
							return false;
						}
					}
					else if (tattoo.Dictionary != snapshot[i].Dictionary || tattoo.Hash != snapshot[i].Hash)
					{
						return false;
					}
				}
				value2.Clear();
				Customization.ApplyTattoos(player);
				ClientEvents.client_shop_tattoos(player, EventJson.Of(custom.Tattoos));
				return true;
			}, "TattooRemoveZone", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4568).ConfigureAwait(continueOnCapturedContext: false);
			if (!removed)
			{
				if ((price > 0) & charged)
				{
					await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (zoneTcCharged)
				{
					await UpdateData.TraceCoinsTryApplyAsync(player, zoneTc, "Возврат за сведение татуировок").ConfigureAwait(continueOnCapturedContext: false);
				}
				charged = false;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Список тату изменился", 3000);
				return;
			}
			if (price > 0)
			{
				GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", price, "removeTattooZone(" + name + ")");
				biz.BuyItemBusiness(characterData.UUID, "Расходники", price);
			}
			if (zoneTc > 0)
			{
				CreditTraceCoinShop(biz, characterData.UUID, "Расходники", zoneTc);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Татуировки сведены", 3000);
		}
		catch (Exception arg)
		{
			if (charged && !removed)
			{
				try
				{
					if (price > 0)
					{
						await RefundShopAsync(buyer, price, pay, chargeOp).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (zoneTcCharged)
					{
						await UpdateData.TraceCoinsTryApplyAsync(player, zoneTc, "Возврат за сведение татуировок").ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"TattooRemoveZone refund Exception: {arg2}");
				}
			}
			Log.Write($"TattooRemoveZone Exception: {arg}");
		}
		finally
		{
			UnlockClothesBuy(player);
		}
	}

	[CustomEvent("cancelBody")]
	public static void RemoteEvent_cancelTattoo(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(player);
					Trigger.StopAnimation(player);
					characterData.ExteriorPos = new Vector3();
					sessionData.TempBizID = -1;
					TeleportDetectMonitor.ResetAfterServerTeleport(player);
					VoiceSession.ClearInteriorVoiceIsolation(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_cancelTattoo Exception: " + ex.ToString());
		}
	}

	[CustomEvent("petrol")]
	public static async Task fillCar(ExtPlayer player, int lvl)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await fillCar(live, lvl);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "fillCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4671) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.petrolArgs.TryParse(new object[1] { lvl }, out var dto, out var _))
			{
				return;
			}
			lvl = dto.A0;
			try
			{
				if (player.GetSessionData() == null)
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				(bool Ok, bool InVehicle, ExtVehicle? Vehicle, string NumberPlate, float Health) snap = await Main.TryGetPlayerVehicleSnapshotOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false);
				if (!snap.Ok || snap.Vehicle == null)
				{
					return;
				}
				Business bizAtPump = await GetSessionBusinessAsync(player, 25f).ConfigureAwait(continueOnCapturedContext: false);
				if (bizAtPump == null)
				{
					return;
				}
				ExtVehicle vehicle = snap.Vehicle;
				string numberPlate = snap.NumberPlate ?? "";
				(bool, int) tuple = await Trigger.RunOnMainThreadAsync(() => (!Main.SafeEntityExists(player) || !Main.SafeEntityExists(vehicle)) ? (false, 0) : (player.VehicleSeat == 0, vehicle.Class), "fillCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4701).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.Item1)
				{
					return;
				}
				int item = tuple.Item2;
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				int tfuel;
				if (lvl <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				}
				else if (lvl != 9999 && lvl != 99999 && lvl > 200)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				}
				else if (vehicleLocalData.Petrol <= -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantZapravit), 3000);
				}
				else
				{
					if (!VehicleManager.VehicleTank.TryGetValue(item, out var value))
					{
						return;
					}
					int fuel = vehicleLocalData.Petrol;
					if (fuel >= value)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FullFuel), 3000);
						return;
					}
					bool flag = false;
					if (lvl == 9999)
					{
						lvl = value - fuel;
					}
					else if (lvl == 99999)
					{
						flag = true;
						lvl = value - fuel;
					}
					if (lvl < 0)
					{
						return;
					}
					tfuel = fuel + lvl;
					if (tfuel > VehicleManager.VehicleTank[item])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
						return;
					}
					FractionData fractionData = player.GetFractionData();
					Business biz = bizAtPump;
					int price = PriceMath.SafeMultiply(lvl, (int)GetFinalPrice(biz.Products[0]));
					if (flag)
					{
						if (fractionData == null || NeptuneEvo.Fractions.Manager.FractionTypes[fractionData.Id] != FractionsType.Gov)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GosZapravit), 6000);
							return;
						}
						if (vehicleLocalData.Access != VehicleAccess.Fraction || vehicleLocalData.Fraction != fractionData.Id)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GosGosZapravit), 6000);
							return;
						}
						if (lvl > fractionData.FuelLeft)
						{
							lvl = fractionData.FuelLeft;
						}
					}
					if (flag)
					{
						FractionData fractionData2 = NeptuneEvo.Fractions.Manager.GetFractionData(6);
						if (fractionData2 != null && fractionData2.Money < price)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyGov), 3000);
							return;
						}
					}
					else if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
					{
						return;
					}
					if (flag)
					{
						int credited = 0;
						if (!takeProd(biz.ID, lvl, "Бензин", price, out credited))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ZapravkaIs, biz.Products[0].Lefts), 7000);
							return;
						}
						FractionData fractionData3 = NeptuneEvo.Fractions.Manager.GetFractionData(6);
						if (fractionData3 == null)
						{
							RestoreProd(biz.ID, lvl, "Бензин", credited);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyGov), 3000);
							return;
						}
						lock (NeptuneEvo.Fractions.Manager.GetStockLock(fractionData3.Id))
						{
							if (fractionData3.Money < price)
							{
								RestoreProd(biz.ID, lvl, "Бензин", credited);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyGov), 3000);
								return;
							}
							fractionData3.Money -= price;
						}
						GameLog.Money("frac(6)", $"biz({biz.ID})", price, "buyPetrol");
						if (fractionData != null && fractionData.FuelLeft - price >= 0)
						{
							fractionData.FuelLeft -= price;
						}
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.ZapravkaGos), ServerTime.NowMsk);
						ApplyPetrol();
					}
					else
					{
						if (!(await TryBuyFromBizAsync(player, biz.ID, "Бензин", lvl, price, "Wallet", cloth: false, () => DeliverOnMain(ApplyPetrol))))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ZapravkaIs, biz.Products[0].Lefts), 7000);
							return;
						}
						biz.BuyItemBusiness(characterData.UUID, "Бензин", price);
						GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", price, "buyPetrol");
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.ZapravkaSuccess, Wallet.Format(price)), ServerTime.NowMsk);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 40);
						if (vehicleLocalData.Access == VehicleAccess.Fraction)
						{
							player.AddTableScore(TableTaskId.Item1);
						}
						if (fuel >= 20)
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 19);
						}
						if (fuel >= 50)
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 165);
						}
					}
					Commands.RPChat("sme", player, "заправил" + (characterData.Gender ? "" : "а") + LangFunc.GetText(LangType.Ru, DataName.veh));
					VehicleStreaming.SetEngineState(vehicle, status: false);
				}
				bool ApplyPetrol()
				{
					int fuel2 = VehicleStreaming.SetVehiclePetrol(vehicle, tfuel);
					if (vehicleLocalData.Access == VehicleAccess.Personal)
					{
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
						if (vehicleToNumber != null)
						{
							vehicleToNumber.Fuel = fuel2;
						}
					}
					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Write("fillCar Exception: " + ex.ToString());
			}
		}
	}

	private static void NotifyBusinessPurchaseError(ExtPlayer player, int buyerUuid, string message)
	{
		if (Main.SafeEntityExists(player))
		{
			CharacterData? characterData = player.GetCharacterData();
			if (characterData != null && characterData.UUID == buyerUuid)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 5000);
			}
		}
	}

	private static string BusinessPurchaseFailureMessage(OwnershipCommitReason reason)
	{
		return reason switch
		{
			OwnershipCommitReason.OwnerMismatch => "Владелец бизнеса изменился. Предложение больше не действительно.", 
			OwnershipCommitReason.NotFound => "Бизнес больше не доступен для покупки.", 
			OwnershipCommitReason.DebitFailed => "Не удалось списать оплату за бизнес. Проверьте баланс.", 
			_ => "Не удалось завершить покупку бизнеса. Попробуйте позже.", 
		};
	}

	private static TaskQueueAdmitResult QueueBusinessPurchase(ExtPlayer player, int buyerUuid, Func<Task> purchase)
	{
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await purchase().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"Business purchase buyer={buyerUuid} Exception: {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					NotifyBusinessPurchaseError(player, buyerUuid, "Не удалось подтвердить результат покупки. Проверьте имущество перед повторной попыткой.");
				}, "QueueBusinessPurchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4894).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueBusinessPurchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 4885);
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			Log.Write($"Business purchase buyer={buyerUuid} admit={taskQueueAdmitResult}");
			NotifyBusinessPurchaseError(player, buyerUuid, "Покупка не запущена: сервер занят. Попробуйте позже.");
		}
		return taskQueueAdmitResult;
	}

	public static void buyBusinessCommand(ExtPlayer player)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle || characterData.DemorganTime >= 1)
			{
				return;
			}
			int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessAction);
			if (dataToEnum == -99)
			{
				dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessInfo);
			}
			if (dataToEnum < 0 || !BizList.TryGetValue(dataToEnum, out Business value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NeedBeNearBiz), 3000);
			}
			else
			{
				if (!Main.PlayerUUIDs.ContainsKey(player.Name))
				{
					return;
				}
				int maxBusinessSlots = NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player);
				if (GetOwnedBusinessCount(player) >= maxBusinessSlots)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGetMoreThanBiz, maxBusinessSlots), 3000);
				}
				else if (value.IsAuction)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizAuc), 3000);
				}
				else
				{
					if (!value.CanBuyProperty(player))
					{
						return;
					}
					if (value.IsOwner(characterData.UUID))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizYours), 3000);
					}
					else if (value.IsOwner())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizOtherPlayer), 3000);
					}
					else
					{
						if (UpdateData.CanIChange(player, value.SellPrice, errortext: true) != byte.MaxValue)
						{
							return;
						}
						if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 6)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminTransferRestricted), 3000);
						}
						else
						{
							if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
							{
								return;
							}
							if (value.IsOwner())
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizOtherPlayer), 3000);
								return;
							}
							long price = value.SellPrice;
							int bizId = value.ID;
							int buyerUuid = characterData.UUID;
							int bizType = value.Type;
							string opKey = $"biz:buy:{bizId}:{buyerUuid}";
							QueueBusinessPurchase(player, buyerUuid, async () =>
							{
								OwnershipCommitResult result = await PropertyOwnershipStore.TryCommitDetailedAsync(opKey, OwnershipAssetKind.business, bizId, 0, buyerUuid, "gov_buy", null, null, new PropertyEconomyDebitSpec(opKey, "character", buyerUuid, price)).ConfigureAwait(continueOnCapturedContext: false);
								await Trigger.RunOnMainThreadAsync(() =>
								{
									Business value2;
									if (!result.Ok)
									{
										NotifyBusinessPurchaseError(player, buyerUuid, BusinessPurchaseFailureMessage(result.Reason));
									}
									else if (!BizList.TryGetValue(bizId, out value2) || (value2.IsOwner() && value2.OwnerUuid != buyerUuid))
									{
										Log.Write($"Business purchase committed but projection unavailable biz={bizId} buyer={buyerUuid}");
										NotifyBusinessPurchaseError(player, buyerUuid, "Покупка записана, но данные имущества ещё не обновились. Не повторяйте оплату; обратитесь в поддержку.");
									}
									else
									{
										MarketplaceOwnership.ProjectSet(OwnershipAssetKind.business, bizId, buyerUuid, 0, player);
										GameLog.Money($"player({buyerUuid})", "server", price, $"buyBiz({bizId})");
										NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.BizBuy, BusinessTypeNames[bizType], price), ServerTime.NowMsk);
										ClientEvents.client_rieltagency_delBlip(player, 464, bizId);
										List<Order> list = new List<Order>();
										foreach (Order order in value2.Orders)
										{
											if (order.Taked)
											{
												list.Add(order);
											}
											else
											{
												Orders.TryRemove(order.UID, out var _);
											}
										}
										value2.Orders = list;
										NeptuneEvo.Businesses.MarketPlace.Manager.OnBusinessOwnerChanged(value2);
										long num = PriceMath.SafeDoubleToInt64((double)value2.SellPrice / 100.0 * value2.Tax);
										if (Bank.Get(value2.BankID) != null)
										{
											Bank.SetBalance(value2.BankID, num * 2);
										}
										NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
										NeptuneEvo.Chars.Repository.PlayerStats(player);
									}
								}, "buyBusinessCommand", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5011).ConfigureAwait(continueOnCapturedContext: false);
							});
						}
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"buyBusinessCommand Exception: {arg}");
			NotifyBusinessPurchaseError(player, player.GetCharacterData()?.UUID ?? (-1), "Не удалось начать покупку бизнеса. Попробуйте позже.");
		}
	}

	public static async Task createBusinessCommand(ExtPlayer player, long govPrice, int type, double taxes)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createbusiness"))
			{
				return;
			}
			if (taxes < 0.001 || taxes > 0.999)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NalogLimit), 3000);
				return;
			}
			if (type == 16)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmBuyOnlyFromUi), 3000);
				return;
			}
			if (type == 8)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот тип бизнеса отключён", 3000);
				return;
			}
			Vector3 pos = player.Position;
			pos.Z -= 1.12f;
			List<Product> products_list = fillProductList(type);
			string productlist = JsonConvert.SerializeObject(products_list);
			int bankID = await Bank.Create("", 3, 1000L);
			if (bankID <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать счёт для бизнеса", 3000);
				return;
			}
			int cashBankId = await Bank.Create("", 3, 0L);
			if (cashBankId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать кассу для бизнеса", 3000);
				return;
			}
			lastBizID++;
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "INSERT INTO businesses (id, owner_uuid, sellprice, type, products, enterpoint, unloadpoint, money, cash_bank_id, mafia, orders, tax) VALUES (@val0,@val1,@val2,@val3,@val4,@val5,@val6,@val7,@val8,@val9,@val10,@val11)"
			};
			mySqlCommand.Parameters.AddWithValue("@val0", lastBizID);
			mySqlCommand.Parameters.AddWithValue("@val1", 0);
			mySqlCommand.Parameters.AddWithValue("@val2", govPrice);
			mySqlCommand.Parameters.AddWithValue("@val3", type);
			mySqlCommand.Parameters.AddWithValue("@val4", productlist);
			mySqlCommand.Parameters.AddWithValue("@val5", JsonConvert.SerializeObject(pos));
			mySqlCommand.Parameters.AddWithValue("@val6", JsonConvert.SerializeObject(new Vector3()));
			mySqlCommand.Parameters.AddWithValue("@val7", bankID);
			mySqlCommand.Parameters.AddWithValue("@val8", cashBankId);
			mySqlCommand.Parameters.AddWithValue("@val9", -1);
			mySqlCommand.Parameters.AddWithValue("@val10", JsonConvert.SerializeObject(new List<Order>()));
			mySqlCommand.Parameters.AddWithValue("@val11", taxes);
			MySQL.Query(mySqlCommand);
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			int createdBizId = lastBizID;
			Trigger.SetMainTask(() =>
			{
				Business business = new Business(createdBizId, "Государство", 0, govPrice, type, products_list, pos, new Vector3(), bankID, -1, new List<Order>(), taxes);
				business.CashBankId = cashBankId;
				business.UpdateLabel();
				BizList.TryAdd(createdBizId, business);
				if (type == 6)
				{
					using MySqlCommand mySqlCommand2 = new MySqlCommand
					{
						CommandText = "INSERT INTO `weapons`(`id`,`lastserial`) VALUES(@val0,@val1)"
					};
					mySqlCommand2.Parameters.AddWithValue("@val0", business.ID);
					mySqlCommand2.Parameters.AddWithValue("@val1", 0);
					MySQL.Query(mySqlCommand2);
				}
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizCreated, business.ID), 3000);
				}
			}, "createBusinessCommand", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5130);
		}
		catch (Exception ex)
		{
			Log.Write("createBusinessCommand Exception: " + ex.ToString());
		}
	}

	public static void createBusinessUnloadpoint(ExtPlayer player, int bizid)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createunloadpoint"))
			{
				return;
			}
			Vector3 position = player.Position;
			BizList[bizid].UnloadPoint = position;
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "UPDATE businesses SET unloadpoint=@val0 WHERE id=@val1"
			};
			mySqlCommand.Parameters.AddWithValue("@val0", JsonConvert.SerializeObject(position));
			mySqlCommand.Parameters.AddWithValue("@val1", bizid);
			MySQL.Query(mySqlCommand);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PointUnloadBuy, bizid), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("createBusinessUnloadpoint Exception: " + ex.ToString());
		}
	}

	public static void changeBizTax(ExtPlayer player, int id, double taxes)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "changebiztax"))
			{
				return;
			}
			if (taxes < 0.001 || taxes > 0.999)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NalogLimit), 3000);
				return;
			}
			KeyValuePair<int, Business> keyValuePair = BizList.FirstOrDefault((KeyValuePair<int, Business> b) => b.Value.ID == id);
			Business value = keyValuePair.Value;
			if (keyValuePair.Key == 0 || value == null)
			{
				return;
			}
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "UPDATE businesses SET tax=@val0 WHERE id=@val1"
			};
			mySqlCommand.Parameters.AddWithValue("@val0", taxes);
			mySqlCommand.Parameters.AddWithValue("@val1", id);
			MySQL.Query(mySqlCommand);
			ExtPlayer extPlayer = ((value.OwnerUuid > 0) ? Main.GetPlayerByUUID(value.OwnerUuid) : ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(value.Owner)));
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NalogChasIzmenen, id, taxes * 100.0), 3000);
			if (extPlayer != null)
			{
				Notify.Send(extPlayer, NotifyType.Alert, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.NalogIzmenen, value.Tax * 100.0, taxes * 100.0), 10000);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VladeletNotify, extPlayer.Name, extPlayer.Value), 5000);
			}
			value.Tax = taxes;
		}
		catch (Exception ex)
		{
			Log.Write("changeBizTax Exception: " + ex.ToString());
		}
	}

	public static void deleteBusinessCommand(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "deletebusiness"))
			{
				return;
			}
			KeyValuePair<int, Business> keyValuePair = BizList.FirstOrDefault((KeyValuePair<int, Business> b) => b.Value.ID == id);
			Business value = keyValuePair.Value;
			if (keyValuePair.Key == 0 || value == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizIdNotFound), 3000);
				return;
			}
			int ownerUuid = value.OwnerUuid;
			long sellPrice = value.SellPrice;
			int bizId = value.ID;
			int bizType = value.Type;
			if (ownerUuid > 0)
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = false;
					try
					{
						ok = await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"biz:delete:{bizId}:{ownerUuid}", "business", "delete_comp", "character", ownerUuid, sellPrice, "biz_delete_compensation").ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"deleteBusinessCommand credit Exception: {arg}");
					}
					if (!ok)
					{
						EconomyIntegrityDiagnostics.AlertOperational("biz_delete_credit_failed", $"biz={bizId} uuid={ownerUuid} amount={sellPrice}");
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать компенсацию — бизнес не удалён", 5000);
						}, "deleteBusinessCommand", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5290);
					}
					else
					{
						Trigger.SetMainTask(FinishDestroy, "deleteBusinessCommand", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5298);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "deleteBusinessCommand", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5266) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Businesses admit rejected");
				}
			}
			else
			{
				FinishDestroy();
			}
			void FinishDestroy()
			{
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "DELETE FROM businesses WHERE id=@val0"
				};
				mySqlCommand.Parameters.AddWithValue("@val0", bizId);
				MySQL.Query(mySqlCommand);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizDeleted), 3000);
				if (bizType == 6)
				{
					using MySqlCommand mySqlCommand2 = new MySqlCommand
					{
						CommandText = "DELETE FROM `weapons` WHERE id=@val0"
					};
					mySqlCommand2.Parameters.AddWithValue("@val0", bizId);
					MySQL.Query(mySqlCommand2);
				}
				if (BizList.TryGetValue(bizId, out Business value2) && value2 != null)
				{
					value2.Destroy();
					BizList.TryRemove(bizId, out Business _);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("deleteBusinessCommand Exception: " + ex.ToString());
		}
	}

	public static void sellBusinessCommand(ExtPlayer player, ExtPlayer target, int price, int bizId = 0)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			SellItemData sellItemData = sessionData.SellItemData;
			if ((sellItemData.Buyer != null || sellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || target.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SellItemData sellItemData2 = sessionData2.SellItemData;
			if ((sellItemData2.Buyer != null || sellItemData2.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (characterData.DemorganTime >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
				return;
			}
			Business business = null;
			business = ((bizId <= 0 || !BizList.TryGetValue(bizId, out Business value)) ? GetOwnedBusinesses(player).FirstOrDefault() : value);
			if (business == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBusiness), 3000);
			}
			else if (price < business.SellPrice)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizCantSellPrice, business.SellPrice), 3000);
			}
			else
			{
				if (!business.CanBuyProperty(player))
				{
					return;
				}
				if (!business.IsOwner(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizNotYour), 3000);
					return;
				}
				if (GetOwnedBusinessCount(target) >= NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizMaxPlayer), 3000);
					return;
				}
				if (characterData.Money < price)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData2))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sellItemData.Seller = player;
				sellItemData.Price = price;
				sellItemData.Count = business.ID;
				sellItemData2.Seller = player;
				sellItemData2.Price = price;
				sellItemData2.Count = business.ID;
				if (!Trigger.OpenConfirmDialog(target, "BUSINESS_BUY", LangFunc.GetText(LangType.Ru, DataName.YouWantSellBiz, player.Name, BusinessTypeNames[business.Type], Wallet.Format(price))))
				{
					sessionData.SellItemData = new SellItemData();
					sessionData2.SellItemData = new SellItemData();
					PlayerOfferGate.NotifyOfferBusy(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizWantSellToYou, target.Value, Wallet.Format(price)), 5000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("sellBusinessCommand Exception: " + ex.ToString());
		}
	}

	public static void acceptBuyBusiness(ExtPlayer player)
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
			SellItemData sellItemData = sessionData.SellItemData;
			ExtPlayer seller = sellItemData.Seller;
			if (seller == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			SessionData sessionData2 = seller.GetSessionData();
			CharacterData characterData2 = seller.GetCharacterData();
			if (sessionData2 == null || characterData2 == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long price = sellItemData.Price;
			Business business = BizList[sellItemData.Count];
			if (!business.CanBuyProperty(player))
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				return;
			}
			if (player.Position.DistanceTo(seller.Position) > 2f)
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				return;
			}
			if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 6)
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminTransferRestricted), 3000);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				return;
			}
			if (!business.IsOwner(seller))
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizNoBelongsTo), 3000);
				return;
			}
			if (GetOwnedBusinessCount(player) >= NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player))
			{
				sessionData.SellItemData = new SellItemData();
				sessionData2.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxBizAmount), 3000);
				return;
			}
			sessionData.SellItemData = new SellItemData();
			sessionData2.SellItemData = new SellItemData();
			if (!business.IsOwner(seller))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizNoBelongsTo), 3000);
				return;
			}
			long commission = (long)((double)price * 0.05);
			long sellerAmount = price - commission;
			int bizId = business.ID;
			int buyerUuid = characterData.UUID;
			int sellerUuid = characterData2.UUID;
			string bizTypeName = BusinessTypeNames[business.Type];
			string opKey = $"biz:p2p:{bizId}:{sellerUuid}:{buyerUuid}";
			string sellerName = seller.Name.Replace('_', ' ');
			string buyerName = player.Name.Replace('_', ' ');
			ExtPlayer sellerPlayer = seller;
			ExtPlayer buyerPlayer = player;
			QueueBusinessPurchase(buyerPlayer, buyerUuid, async () =>
			{
				OwnershipCommitResult result = await PropertyOwnershipStore.TryCommitDetailedAsync(opKey, OwnershipAssetKind.business, bizId, sellerUuid, buyerUuid, "p2p_transfer", null, new PropertyEconomyCreditSpec(opKey, "character", sellerUuid, sellerAmount, $"buyBiz({bizId})"), new PropertyEconomyDebitSpec(opKey, "character", buyerUuid, price)).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					await EconomyLedger.DrainCharacterAsync(sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Business value;
					if (!result.Ok)
					{
						NotifyBusinessPurchaseError(buyerPlayer, buyerUuid, BusinessPurchaseFailureMessage(result.Reason));
					}
					else if (!BizList.TryGetValue(bizId, out value) || (value.OwnerUuid != sellerUuid && value.OwnerUuid != buyerUuid))
					{
						Log.Write($"Business purchase committed but projection unavailable biz={bizId} buyer={buyerUuid}");
						NotifyBusinessPurchaseError(buyerPlayer, buyerUuid, "Покупка записана, но данные имущества ещё не обновились. Не повторяйте оплату; обратитесь в поддержку.");
					}
					else
					{
						MarketplaceOwnership.ProjectSet(OwnershipAssetKind.business, bizId, buyerUuid, sellerUuid, buyerPlayer);
						GameLog.Money($"player({buyerUuid})", $"player({sellerUuid})", price, $"buyBiz({bizId})");
						GameLog.Money($"player({sellerUuid})", "server", commission, $"businessSaleCommission({bizId})");
						if (Main.SafeEntityExists(buyerPlayer))
						{
							CharacterData? characterData3 = buyerPlayer.GetCharacterData();
							if (characterData3 != null && characterData3.UUID == buyerUuid)
							{
								Notify.Send(buyerPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Вы купили у " + sellerName + " " + bizTypeName + " за " + Wallet.Format(price) + "$", 3000);
							}
						}
						if (Main.SafeEntityExists(sellerPlayer))
						{
							CharacterData? characterData4 = sellerPlayer.GetCharacterData();
							if (characterData4 != null && characterData4.UUID == sellerUuid)
							{
								Notify.Send(sellerPlayer, NotifyType.Info, NotifyPosition.BottomCenter, buyerName + " купил у Вас " + bizTypeName + " за " + Wallet.Format(price) + "$", 3000);
							}
						}
					}
				}, "acceptBuyBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5525).ConfigureAwait(continueOnCapturedContext: false);
			});
		}
		catch (Exception ex)
		{
			Log.Write("acceptBuyBusiness Exception: " + ex.ToString());
			NotifyBusinessPurchaseError(player, player.GetCharacterData()?.UUID ?? (-1), "Не удалось начать покупку бизнеса. Попробуйте позже.");
		}
	}

	public static void OpenBizShopMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || sessionData.BizID == -1 || !BizList.ContainsKey(sessionData.BizID))
			{
				return;
			}
			Business business = BizList[sessionData.BizID];
			List<NeptuneEvo.Fractions.Manager.FracMatsData> list = new List<NeptuneEvo.Fractions.Manager.FracMatsData>();
			int num = 0;
			foreach (Product product in business.Products)
			{
				BusProductData busProductData = BusProductsData[product.Name];
				long finalPrice = GetFinalPrice(product);
				if (busProductData.ItemId != ItemId.Debug)
				{
					list.Add(new NeptuneEvo.Fractions.Manager.FracMatsData(num, NeptuneEvo.Chars.Repository.ItemsInfo[busProductData.ItemId].Name, NeptuneEvo.Chars.Repository.ItemsInfo[busProductData.ItemId].Icon, $"{finalPrice}$", (int)busProductData.ItemId));
				}
				else if (product.Name == "Сим-карта")
				{
					list.Add(new NeptuneEvo.Fractions.Manager.FracMatsData(num, "Сим-карта", "sm-icon-sim", $"{finalPrice}$"));
				}
				else if (product.Name == "Лотерейный билет")
				{
					list.Add(new NeptuneEvo.Fractions.Manager.FracMatsData(num, "Лотерейный билет", "sm-icon-lotary", $"{finalPrice}$"));
				}
				num++;
			}
			ClientEvents.client_sm_openShop(player, EventJson.Of(list.Select((NeptuneEvo.Fractions.Manager.FracMatsData d) => new ClientsmOpenShopA0Item
			{
				Id = d.Id,
				Name = d.Name,
				Icon = d.Icon,
				Price = d.Price,
				ItemId = d.ItemId,
				MaterialsCost = d.MaterialsCost,
				MaterialsCostText = d.MaterialsCostText
			}).ToList()));
		}
		catch (Exception ex)
		{
			Log.Write("OpenBizShopMenu Exception: " + ex.ToString());
		}
	}

	public static void UnlockSmBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_sm_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.sm.shop")]
	public static async Task Event_ShopCallback(ExtPlayer player, int index, int count = 1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Event_ShopCallback(live, index, count);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_ShopCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5619) != TaskQueueAdmitResult.Accepted)
			{
				UnlockSmBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_sm_shopArgs.TryParse(new object[2] { index, count }, out var dto, out var _))
		{
			UnlockSmBuy(player);
			return;
		}
		index = dto.A0;
		count = dto.A1;
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !EconomyInputValidation.IsPositiveAmount(count, 100))
			{
				return;
			}
			(int Uuid, int Bank) buyer = (Uuid: characterData.UUID, Bank: characterData.Bank);
			Business biz = await GetSessionBusinessAsync(player, 10f).ConfigureAwait(continueOnCapturedContext: false);
			if (biz == null || !EconomyInputValidation.IsValidIndex(index, biz.Products.Count))
			{
				return;
			}
			Product prod = biz.Products[index];
			long finalPrice = GetFinalPrice(prod);
			_ = int.MaxValue;
			long num = finalPrice * count;
			int num2 = (int)((num > int.MaxValue) ? int.MaxValue : num);
			if (UpdateData.CanIChange(player, num2, errortext: true) != byte.MaxValue)
			{
				return;
			}
			int simCredited;
			if (prod.Name == "Сим-карта" || (BusProductsData.TryGetValue(prod.Name, out BusProductData value) && value.ItemId == ItemId.SimCard))
			{
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.SimCard, count) != 0)
				{
					return;
				}
				long finalPrice2 = GetFinalPrice(prod);
				int simPriceInt = (int)((finalPrice2 > int.MaxValue) ? int.MaxValue : finalPrice2);
				int simTotal = ((simPriceInt > int.MaxValue / count) ? int.MaxValue : (simPriceInt * count));
				string simOp = EconomyOperationKeys.ForAttempt("shop", "buy_sim", characterData.UUID, $"{biz.ID}:{count}:{simTotal}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await ChargeShopAsync(player, buyer, simTotal, "Wallet", simOp, $"buySim({biz.ID})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				simCredited = 0;
				if (!takeProd(biz.ID, count, prod.Name, simTotal, out simCredited))
				{
					await RefundShopAsync(buyer, simTotal, "Wallet", simOp);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					return;
				}
				uint lastNumber = 0u;
				int given = 0;
				for (int i = 0; i < count; i++)
				{
					lastNumber = (uint)NeptuneEvo.Players.Phone.Sim.Repository.GenerateSimCard();
					if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.SimCard, 1, lastNumber.ToString()).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
					{
						break;
					}
					given++;
				}
				if (given < 1)
				{
					RestoreProd(biz.ID, count, prod.Name, simCredited);
					await RefundShopAsync(buyer, simTotal, "Wallet", simOp);
					GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", simTotal, "bizBuyRollback");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					return;
				}
				if (given < count)
				{
					int num3 = count - given;
					int i = simPriceInt * num3;
					int num4 = ((simCredited > 0) ? (simPriceInt * num3) : 0);
					if (num4 > simCredited)
					{
						num4 = simCredited;
					}
					RestoreProd(biz.ID, num3, prod.Name, num4);
					await RefundShopAsync(buyer, i, "Wallet", simOp);
					GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", i, "bizBuyRollback");
				}
				int num5 = ((simPriceInt > int.MaxValue / given) ? int.MaxValue : (simPriceInt * given));
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (given == 1) ? $"Вы купили сим-карту с номером {lastNumber}. Она добавлена вам в инвентарь" : $"Вы купили сим-карты x{given}. Последний номер: {lastNumber}", 3000);
				biz.BuyItemBusiness(characterData.UUID, prod.Name, num5);
				GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", num5, $"buyShopSim(x{given})");
				Zdobich.TryComplete(player, zdobich_quests.SimCard);
				return;
			}
			long lotteryPrice;
			if (prod.Name == "Лотерейный билет")
			{
				lotteryPrice = GetFinalPrice(prod);
				int given = (int)((lotteryPrice > int.MaxValue) ? int.MaxValue : lotteryPrice);
				uint lastNumber = 0u;
				simCredited = 0;
				for (int simTotal = 0; simTotal < count; simTotal++)
				{
					uint mynumb = 0u;
					if (!(await TryBuyFromBizAsync(player, biz.ID, prod.Name, 1, given, "Wallet", cloth: false, () => Lottery.TryPurchaseTicket(characterData.UUID, out mynumb) ? true : false)))
					{
						break;
					}
					lastNumber = mynumb;
					simCredited++;
					switch (mynumb)
					{
					case 51u:
					case 101u:
					case 201u:
					case 501u:
					case 1001u:
					case 1501u:
					case 2001u:
					case 2501u:
					case 3001u:
					case 5001u:
						NAPI.Chat.SendChatMessageToAll($"~g~[ЛОТЕРЕЯ] Продано более {mynumb - 1} лотерейных билетов. Сумма джекпота: {Wallet.Format(Lottery.Price)}$!");
						NAPI.Chat.SendChatMessageToAll("~g~[ЛОТЕРЕЯ] Билеты продаются во всех магазинах 24/7.");
						break;
					}
					GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", lotteryPrice, $"buyLottery({Lottery.ID} | {mynumb})");
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 6);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 199);
					uint ticketNo = mynumb;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await db.InsertAsync(new LotteryPlayers
							{
								Number = Lottery.ID,
								Ticket = ticketNo,
								Player = characterData.UUID
							});
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_ShopCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5766) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Businesses admit rejected");
					}
				}
				if (simCredited < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					return;
				}
				int price = given * simCredited;
				biz.BuyItemBusiness(characterData.UUID, "Лотерейный билет", price);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, (simCredited == 1) ? $"Вы купили лотерейный билет #{lastNumber}. Дополнительная информация: /lottery" : $"Вы купили лотерейные билеты x{simCredited}. Последний #{lastNumber}", 7000);
				return;
			}
			BusProductData busProductData = BusProductsData[prod.Name];
			lotteryPrice = GetFinalPrice(prod);
			int num6 = (int)((lotteryPrice > int.MaxValue) ? int.MaxValue : lotteryPrice);
			simCredited = ((num6 > int.MaxValue / count) ? int.MaxValue : (num6 * count));
			if (busProductData.ItemId != ItemId.Debug)
			{
				if (NeptuneEvo.Chars.Repository.isFreeSlots(player, busProductData.ItemId, count) != 0)
				{
					return;
				}
				if (!(await TryBuyFromBizAsync(player, biz.ID, prod.Name, count, simCredited, "Wallet", false, (Func<Task<bool>>?)GiveAllShopItemsAsync)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetTovaraNaSkladeBiza), 3000);
					return;
				}
				ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[busProductData.ItemId];
				string text = ((count > 1) ? $"{itemsInfo.Name} x{count}" : itemsInfo.Name);
				EventSys.SendCoolMsg(player, "Покупка", "Покупка предмета", LangFunc.GetText(LangType.Ru, DataName.YouBuy, text, simCredited) ?? "", "", 6000);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBuy, text, simCredited) ?? "", 1000);
				if (itemsInfo.functionType == newItemType.Eat || itemsInfo.functionType == newItemType.Water)
				{
					Zdobich.OnFoodOrDrinkBought(player, itemsInfo.functionType);
				}
				if (busProductData.ItemId == ItemId.WorkAxe || busProductData.ItemId == ItemId.Pickaxe1)
				{
					Zdobich.OnAxeOrPickaxeBought(player, busProductData.ItemId);
				}
				if (busProductData.ItemId == ItemId.SimCard)
				{
					Zdobich.TryComplete(player, zdobich_quests.SimCard);
				}
				if (ItemId.KeyRing == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 45);
				}
				if (ItemId.Flashlight == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 104);
				}
				if (ItemId.Wrench == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 105);
				}
				if (ItemId.Hammer == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 106);
				}
				if (ItemId.Crisps == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 107);
				}
				if (ItemId.Pizza == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 108);
				}
				if (ItemId.GasCan == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 109);
				}
				if (ItemId.Binoculars == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 111);
				}
				if (ItemId.Vape == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 112);
				}
				if (ItemId.Umbrella == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 113);
				}
				if (ItemId.Guitar == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 114);
				}
				if (ItemId.Camera == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 115);
				}
				if (ItemId.Microphone == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 116);
				}
				if (ItemId.Ball == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 117);
				}
				if (ItemId.Crowbar == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 103);
				}
				if (ItemId.Sandwich == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 127);
				}
				if (ItemId.Burger == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 118);
				}
				if (ItemId.PitStopToast == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 119);
				}
				if (ItemId.Sprunk == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 121);
				}
				if (ItemId.eCola == busProductData.ItemId)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 128);
				}
			}
			biz.BuyItemBusiness(characterData.UUID, prod.Name, simCredited, count);
			GameLog.Money($"player({characterData.UUID})", $"biz({biz.ID})", lotteryPrice * count, $"buyShop({prod.Name}x{count})");
			async Task<bool> GiveAllShopItemsAsync()
			{
				if (NeptuneEvo.Chars.Repository.ItemsInfo[busProductData.ItemId].Type == "Медицина" || FoodItemService.IsFood(busProductData.ItemId))
				{
					int uuid = characterData.UUID;
					ItemId item = busProductData.ItemId;
					ItemId itemId = item;
					bool flag = ((itemId == ItemId.defibrillator || (uint)(itemId - 626) <= 1u) ? true : false);
					string data = (flag ? MedicalItemService.GetInitialDefibrillatorCharges(item).ToString() : "");
					string key = $"shop:medical:{uuid}:{Guid.NewGuid():N}";
					string payload = JsonConvert.SerializeObject(new
					{
						bizId = biz.ID,
						item = item,
						count = count,
						data = data
					});
					TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
					int playerId = player.Value;
					int generation = player.GetSessionData()?.SessionGeneration ?? 0;
					flag = DurableWorkRegistry.Enqueue(key, async (CancellationToken ct) =>
					{
						using (SqlExecutionScope.Enter(ct))
						{
							InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "shop_medical", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
							{
								ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, $"char_{uuid}", "inventory", item, count, data, 35, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
								return (Snaps: commitPlanResult.Snaps, ResultJson: commitPlanResult.Ok ? null : ("fail:" + commitPlanResult.Reason));
							}, payload, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
							if (!result.Ok && result.Error != "no_free_slot" && result.Error != "invalid_item" && result.Error != "unknown_item" && result.Error != "invalid_food_data")
							{
								return false;
							}
							if (result.Ok)
							{
								await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
								}
							}, "Event_ShopCallback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 5839).ConfigureAwait(continueOnCapturedContext: false);
							completion.TrySetResult(result.Ok);
							return true;
						}
					}, new DurableWorkOptions
					{
						OwnerUuid = uuid,
						MaxAttempts = int.MaxValue
					});
					if (flag)
					{
						flag = await completion.Task.ConfigureAwait(continueOnCapturedContext: false);
					}
					return flag;
				}
				for (int i2 = 0; i2 < count; i2++)
				{
					if (busProductData.ItemId == ItemId.Beer && i2 == 0)
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 29);
					}
					string text2;
					switch (busProductData.ItemId)
					{
					case ItemId.Pickaxe1:
						text2 = 500.ToString();
						break;
					case ItemId.Pickaxe2:
						text2 = "1248";
						break;
					case ItemId.Pickaxe3:
						text2 = "2250";
						break;
					case ItemId.WorkAxe:
						text2 = "1250";
						break;
					case ItemId.Bong:
						text2 = "420";
						break;
					case ItemId.Vape:
						text2 = "100";
						break;
					case ItemId.Hookah:
						text2 = "1000";
						break;
					case ItemId.defibrillator:
					case ItemId.ExpiredDefibrillator:
					case ItemId.DefibrillatorMk2:
						text2 = MedicalItemService.GetInitialDefibrillatorCharges(busProductData.ItemId).ToString();
						break;
					case ItemId.Bag:
						text2 = "40_0_true";
						break;
					case ItemId.SimCard:
						text2 = NeptuneEvo.Players.Phone.Sim.Repository.GenerateSimCard().ToString();
						break;
					default:
						text2 = "";
						break;
					}
					string itemData = text2;
					if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", busProductData.ItemId, 1, itemData).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
					{
						return false;
					}
				}
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_ShopCallback Exception: " + ex.ToString());
			if (player != null && player.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось купить товар", 3000);
			}
		}
		finally
		{
			UnlockSmBuy(player);
		}
	}

	public static void OpenGunShopMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || sessionData.TempBizID == -1 || !BizList.ContainsKey(sessionData.TempBizID))
			{
				return;
			}
			List<List<ClientfractionCraftOpenA1Item>> list = new List<List<ClientfractionCraftOpenA1Item>>();
			Business business = BizList[sessionData.TempBizID];
			for (int i = 0; i < gunsCat.Count; i++)
			{
				List<ClientfractionCraftOpenA1Item> list2 = new List<ClientfractionCraftOpenA1Item>();
				foreach (Product product3 in business.Products)
				{
					if (gunsCat[i].Contains(product3.Name) && Enum.TryParse(typeof(ItemId), product3.Name, ignoreCase: true, out object result) && result is ItemId key && NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(key))
					{
						long finalPrice = GetFinalPrice(product3);
						int num = (int)((finalPrice > int.MaxValue) ? int.MaxValue : finalPrice);
						list2.Add(new ClientfractionCraftOpenA1Item
						{
							Name = NeptuneEvo.Chars.Repository.ItemsInfo[key].Name,
							Icon = NeptuneEvo.Chars.Repository.ItemsInfo[key].Icon,
							Mats = num
						});
					}
				}
				list.Add(list2);
			}
			Product product = business.Products.FirstOrDefault((Product p) => p.Name == "Патроны");
			long businessFinalPrice = ((product != null) ? GetFinalPrice(product) : 0);
			List<int> list3 = new List<int>();
			foreach (int ammoPrice in AmmoPrices)
			{
				list3.Add(PriceMath.ScaleByBusinessFinalPrice(ammoPrice, businessFinalPrice));
			}
			Product product2 = business.Products.FirstOrDefault((Product p) => p.Name == "Модификации");
			long num2 = ((product2 != null) ? GetFinalPrice(product2) : 0);
			int value = (int)((num2 > int.MaxValue) ? int.MaxValue : num2);
			ClientEvents.client_gunshop_open(player, EventJson.Of(list), EventJson.Of(list3), value);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 129);
		}
		catch (Exception ex)
		{
			Log.Write("OpenGunShopMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.weaponshop.buyComponent")]
	public static Task Event_WShopComponent(ExtPlayer player, int cat, int index, string componentId)
	{
		return RejectLegacyGunShopPurchase(player);
	}

	[CustomEvent("server.weaponshop.buyAmmo")]
	public static Task Event_WShopAmmo(ExtPlayer player, int category, int ammo)
	{
		return RejectLegacyGunShopPurchase(player);
	}

	[CustomEvent("server.weaponshop.buy")]
	public static Task Event_WShop(ExtPlayer player, int cat, int index)
	{
		return RejectLegacyGunShopPurchase(player);
	}

	private static Task RejectLegacyGunShopPurchase(ExtPlayer player)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && BizList.TryGetValue(sessionData.TempBizID, out Business value) && value.Type == 6)
			{
				Buy.UnlockBuyUi(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Используйте актуальный интерфейс оружейного магазина.", 3000);
			}
		}, "RejectLegacyGunShopPurchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6054);
	}

	public static void changeOwner(string oldName, string newName)
	{
		try
		{
			if (!Main.PlayerUUIDs.TryGetValue(oldName, out var uuid) && !Main.PlayerUUIDs.TryGetValue(newName, out uuid))
			{
				if (!(newName == "Государство"))
				{
					return;
				}
				{
					foreach (int item in (from b in BizList
						where b.Value.Owner == oldName
						select b.Key).ToList())
					{
						if (!BizList.TryGetValue(item, out Business value) || value == null)
						{
							continue;
						}
						int fromOwner = value.OwnerUuid;
						if (fromOwner <= 0)
						{
							value.SetDisplayOwner("Государство");
							NeptuneEvo.Businesses.MarketPlace.Manager.OnBusinessOwnerChanged(value);
							continue;
						}
						int bizId = item;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							if (await PropertyOwnershipStore.TryCommitAsync($"biz:changeOwner:clear:{bizId}:{fromOwner}", OwnershipAssetKind.business, bizId, fromOwner, 0, "change_owner_clear").ConfigureAwait(continueOnCapturedContext: false))
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, bizId, fromOwner);
								}, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6140).ConfigureAwait(continueOnCapturedContext: false);
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6129) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Businesses admit rejected");
						}
					}
					return;
				}
			}
			int num = ((!(newName == "Государство")) ? (Main.PlayerUUIDs.TryGetValue(newName, out var value2) ? value2 : uuid) : 0);
			foreach (int item2 in (from b in BizList
				where b.Value.OwnerUuid == uuid
				select b.Key).ToList())
			{
				if (!BizList.TryGetValue(item2, out Business value3) || value3 == null)
				{
					continue;
				}
				if (num <= 0)
				{
					int fromOwner2 = value3.OwnerUuid;
					int bizId2 = item2;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						if (await PropertyOwnershipStore.TryCommitAsync($"biz:changeOwner:clear:{bizId2}:{fromOwner2}", OwnershipAssetKind.business, bizId2, fromOwner2, 0, "change_owner_clear").ConfigureAwait(continueOnCapturedContext: false))
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, bizId2, fromOwner2);
							}, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6175).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6164) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Businesses admit rejected");
					}
					continue;
				}
				if (num == uuid)
				{
					BizList[item2].SetDisplayOwner(newName);
					NeptuneEvo.Businesses.MarketPlace.Manager.OnBusinessOwnerChanged(BizList[item2]);
					continue;
				}
				int fromOwner3 = value3.OwnerUuid;
				int bizId3 = item2;
				int toOwner = num;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (await PropertyOwnershipStore.TryCommitAsync($"biz:changeOwner:{bizId3}:{fromOwner3}:{toOwner}", OwnershipAssetKind.business, bizId3, fromOwner3, toOwner, "change_owner").ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							MarketplaceOwnership.ProjectSet(OwnershipAssetKind.business, bizId3, toOwner, fromOwner3);
						}, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6204).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "changeOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6193) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Businesses admit rejected");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("changeOwner NAPI.Task Exception: " + ex.ToString());
		}
	}

	public static bool IsBizOwner(ExtPlayer player, int bizId)
	{
		if (player == null || bizId < 0)
		{
			return false;
		}
		if (!BizList.TryGetValue(bizId, out Business value))
		{
			return false;
		}
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num > 0)
		{
			return value.IsOwner(num);
		}
		return false;
	}

	public static List<Business> GetOwnedBusinesses(int uuid)
	{
		if (uuid <= 0)
		{
			return new List<Business>();
		}
		return (from b in BizList.Values
			where b.OwnerUuid == uuid
			orderby b.ID
			select b).ToList();
	}

	public static List<Business> GetOwnedBusinesses(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData != null)
		{
			return GetOwnedBusinesses(characterData.UUID);
		}
		return new List<Business>();
	}

	public static int GetOwnedBusinessCount(ExtPlayer player)
	{
		return AtmManager.GetOwnedPropertySlotCount(player);
	}

	public static int GetOwnedBusinessCount(int uuid)
	{
		return AtmManager.GetOwnedPropertySlotCount(uuid);
	}

	public static Business? GetBusinessByIdForOwner(int bizId, int ownerUuid)
	{
		if (bizId <= 0 || ownerUuid <= 0)
		{
			return null;
		}
		if (!BizList.TryGetValue(bizId, out Business value) || value.OwnerUuid != ownerUuid)
		{
			return null;
		}
		return value;
	}

	public static Business? ResolveOwnedBusiness(ExtPlayer player, int bizId = 0)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		SessionData sessionData = player.GetSessionData();
		if (bizId <= 0 && sessionData != null && sessionData.SelectData.SelectedBiz > 0)
		{
			bizId = sessionData.SelectData.SelectedBiz;
		}
		if (bizId > 0)
		{
			Business businessByIdForOwner = GetBusinessByIdForOwner(bizId, characterData.UUID);
			if (businessByIdForOwner != null)
			{
				return businessByIdForOwner;
			}
		}
		return GetOwnedBusinesses(characterData.UUID).FirstOrDefault();
	}

	public static void SetupBusinessBlipsForPlayer(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<Business> ownedBusinesses = GetOwnedBusinesses(characterData.UUID);
			if (ownedBusinesses.Count == 0)
			{
				return;
			}
			ClientEvents.deleteBusinessBlip(player);
			ClientEvents.clearBusinessBlipExtras(player);
			for (int i = 0; i < ownedBusinesses.Count; i++)
			{
				Business business = ownedBusinesses[i];
				if (business.Type >= 0 && business.Type < BlipByType.Length)
				{
					int value = BlipByType[business.Type];
					int value2 = BlipColorByType[business.Type];
					string text = BusinessTypeNames[business.Type];
					if (i == 0)
					{
						ClientEvents.createBusinessBlip(player, business.EnterPoint.X, business.EnterPoint.Y, business.EnterPoint.Z, value, value2, text);
					}
					else
					{
						ClientEvents.createBusinessBlipExtra(player, business.EnterPoint.X, business.EnterPoint.Y, business.EnterPoint.Z, business.ID, value, value2, text);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SetupBusinessBlipsForPlayer Exception: {arg}");
		}
	}

	public static async Task PreStartValidateOwnersInDatabase()
	{
		_ = 3;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			HashSet<int> validUuids = new HashSet<int>(await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
				where !c.IsDelete
				select c.Uuid));
			var list = await LinqToDBAsyncCompatibility.ToListAsync(db.Businesses.Select((global::Database.Businesses b) => new { b.Id, b.OwnerUuid }));
			int fixedCount = 0;
			foreach (var item in list)
			{
				if (item.OwnerUuid > 0 && !validUuids.Contains(item.OwnerUuid) && await PropertyOwnershipStore.TryCommitAsync($"biz:prestart_clear:{item.Id}:{item.OwnerUuid}", OwnershipAssetKind.business, item.Id, item.OwnerUuid, 0, "prestart_invalid_owner").ConfigureAwait(continueOnCapturedContext: false))
				{
					fixedCount++;
				}
			}
			Log.Write($"PreStartValidateOwnersInDatabase: fixed {fixedCount} business rows.");
		}
		catch (Exception arg)
		{
			Log.Write($"PreStartValidateOwnersInDatabase Exception: {arg}");
		}
	}
}
