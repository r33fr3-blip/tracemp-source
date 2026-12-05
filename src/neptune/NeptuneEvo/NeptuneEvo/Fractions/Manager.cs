using System;
using System.Collections.Concurrent;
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
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Manager : Script
{
	public class FracMatsData
	{
		public int Id { get; set; }

		public string? Name { get; set; }

		public string? Icon { get; set; }

		public string? Price { get; set; }

		public int ItemId { get; set; }

		public int MaterialsCost { get; set; }

		public string? MaterialsCostText { get; set; }

		public FracMatsData(int Id, string? Name, string? Icon, string? Price, int ItemId = 0, int materialsCost = -1, string? materialsCostText = null)
		{
			this.Id = Id;
			this.Name = Name;
			this.Icon = Icon;
			this.Price = Price;
			this.ItemId = ItemId;
			MaterialsCost = materialsCost;
			MaterialsCostText = materialsCostText;
		}
	}

	public static readonly nLog Log = new nLog("Fractions.FractionManager");

	private static readonly ConcurrentDictionary<int, object> StockLocks = new ConcurrentDictionary<int, object>();

	public static IReadOnlyDictionary<WeaponRepository.Hash, int> matsForGun = new Dictionary<WeaponRepository.Hash, int>
	{
		{
			WeaponRepository.Hash.Pistol,
			50
		},
		{
			WeaponRepository.Hash.SNSPistol,
			40
		},
		{
			WeaponRepository.Hash.CeramicPistol,
			60
		},
		{
			WeaponRepository.Hash.DoubleBarrelShotgun,
			80
		},
		{
			WeaponRepository.Hash.SawnOffShotgun,
			100
		},
		{
			WeaponRepository.Hash.MachinePistol,
			110
		},
		{
			WeaponRepository.Hash.MiniSMG,
			120
		},
		{
			WeaponRepository.Hash.Bat,
			30
		},
		{
			WeaponRepository.Hash.Machete,
			30
		},
		{
			WeaponRepository.Hash.Pistol50,
			80
		},
		{
			WeaponRepository.Hash.CombatPistol,
			70
		},
		{
			WeaponRepository.Hash.VintagePistol,
			70
		},
		{
			WeaponRepository.Hash.PumpShotgun,
			120
		},
		{
			WeaponRepository.Hash.BullpupShotgun,
			200
		},
		{
			WeaponRepository.Hash.AssaultRifle,
			150
		},
		{
			WeaponRepository.Hash.CompactRifle,
			120
		},
		{
			WeaponRepository.Hash.HeavyPistol,
			90
		},
		{
			WeaponRepository.Hash.Hatchet,
			50
		},
		{
			WeaponRepository.Hash.GolfClub,
			50
		},
		{
			WeaponRepository.Hash.SwitchBlade,
			50
		},
		{
			WeaponRepository.Hash.Hammer,
			50
		},
		{
			WeaponRepository.Hash.MicroSMG,
			150
		},
		{
			WeaponRepository.Hash.SMGMk2,
			180
		},
		{
			WeaponRepository.Hash.Nightstick,
			30
		},
		{
			WeaponRepository.Hash.SMG,
			100
		},
		{
			WeaponRepository.Hash.CombatPDW,
			100
		},
		{
			WeaponRepository.Hash.StunGun,
			5
		},
		{
			WeaponRepository.Hash.CarbineRifle,
			50
		},
		{
			WeaponRepository.Hash.SmokeGrenade,
			5
		},
		{
			WeaponRepository.Hash.HeavyShotgun,
			800
		},
		{
			WeaponRepository.Hash.Knife,
			20
		},
		{
			WeaponRepository.Hash.SniperRifle,
			1500
		},
		{
			WeaponRepository.Hash.HeavySniper,
			4000
		},
		{
			WeaponRepository.Hash.AssaultSMG,
			100
		},
		{
			WeaponRepository.Hash.AdvancedRifle,
			150
		},
		{
			WeaponRepository.Hash.Gusenberg,
			200
		},
		{
			WeaponRepository.Hash.CombatMG,
			1500
		},
		{
			WeaponRepository.Hash.SweeperShotgun,
			120
		},
		{
			WeaponRepository.Hash.PumpShotgunMk2,
			140
		},
		{
			WeaponRepository.Hash.SNSPistolMk2,
			60
		},
		{
			WeaponRepository.Hash.BullpupRifle,
			160
		},
		{
			WeaponRepository.Hash.PistolMk2,
			75
		},
		{
			WeaponRepository.Hash.CarbineRifleMk2,
			200
		},
		{
			WeaponRepository.Hash.APPistol,
			50
		},
		{
			WeaponRepository.Hash.GrenadeLauncherSmoke,
			15000
		},
		{
			WeaponRepository.Hash.AssaultShotgun,
			800
		},
		{
			WeaponRepository.Hash.CombatMGMk2,
			3000
		},
		{
			WeaponRepository.Hash.BullpupRifleMk2,
			260
		},
		{
			WeaponRepository.Hash.MarksmanRifleMk2,
			3500
		},
		{
			WeaponRepository.Hash.MarksmanRifle,
			2000
		},
		{
			WeaponRepository.Hash.SpecialCarbineMk2,
			380
		},
		{
			WeaponRepository.Hash.SpecialCarbine,
			350
		},
		{
			WeaponRepository.Hash.AssaultRifleMk2,
			250
		},
		{
			WeaponRepository.Hash.MilitaryRifle,
			600
		},
		{
			WeaponRepository.Hash.HeavyRifle,
			456
		},
		{
			WeaponRepository.Hash.PrecisionRifle,
			4500
		}
	};

	private static readonly Dictionary<string, int> criminalCraftMats = new Dictionary<string, int>
	{
		{ "APPistol", 200 },
		{ "DoubleBarrelShotgun", 300 },
		{ "CarbineRifle", 350 },
		{ "SpecialCarbine", 400 },
		{ "BodyArmorHeavyCriminal", 250 },
		{ "PrecisionRifle", 4500 }
	};

	private static List<string>[] gangGuns = new List<string>[6]
	{
		new List<string> { "APPistol", "CeramicPistol", "HeavyPistol", "Pistol50" },
		new List<string> { "DoubleBarrelShotgun", "SawnOffShotgun", "AssaultShotgun", "BullpupShotgun" },
		new List<string> { "MicroSMG", "MiniSMG", "CombatPDW", "SMG" },
		new List<string> { "CompactRifle", "AdvancedRifle", "BullpupRifleMk2", "CarbineRifle", "SpecialCarbine" },
		new List<string> { "PrecisionRifle" },
		new List<string> { "BodyArmorHeavyCriminal" }
	};

	private static List<string>[] govCraft = new List<string>[0];

	private static List<string>[] nongovGuns = new List<string>[4]
	{
		new List<string> { "Pistol", "APPistol", "CombatPistol", "CeramicPistol", "HeavyPistol", "Pistol50" },
		new List<string> { "PumpShotgun", "BullpupShotgun", "SawnOffShotgun", "AssaultShotgun", "DoubleBarrelShotgun" },
		new List<string> { "SMG", "CombatPDW", "MicroSMG", "MiniSMG" },
		new List<string> { "AdvancedRifle", "CompactRifle", "BullpupRifleMk2" }
	};

	private static List<string>[] mafiaGuns = new List<string>[6]
	{
		new List<string> { "Pistol50", "CeramicPistol", "HeavyPistol", "APPistol" },
		new List<string> { "DoubleBarrelShotgun", "SawnOffShotgun", "AssaultShotgun", "BullpupShotgun" },
		new List<string> { "MiniSMG", "MicroSMG", "CombatPDW", "SMG", "Gusenberg" },
		new List<string> { "CompactRifle", "AdvancedRifle", "BullpupRifleMk2", "CarbineRifle", "SpecialCarbine" },
		new List<string> { "PrecisionRifle" },
		new List<string> { "BodyArmorHeavyCriminal" }
	};

	private static List<string>[] organizationsGuns = new List<string>[4]
	{
		new List<string> { "Pistol", "Pistol50", "HeavyPistol", "APPistol" },
		new List<string> { "PumpShotgun", "DoubleBarrelShotgun", "SawnOffShotgun" },
		new List<string> { "MiniSMG", "MicroSMG", "CombatPDW", "SMG" },
		new List<string> { "CompactRifle", "AdvancedRifle" }
	};

	private static List<string>[] bikersGuns = new List<string>[4]
	{
		new List<string> { "Pistol", "CombatPistol", "CeramicPistol", "HeavyPistol", "Pistol50", "APPistol" },
		new List<string> { "PumpShotgun", "SawnOffShotgun", "DoubleBarrelShotgun", "AssaultShotgun", "BullpupShotgun" },
		new List<string> { "MicroSMG", "CombatPDW", "MiniSMG", "SMG" },
		new List<string> { "CompactRifle", "AdvancedRifle", "BullpupRifleMk2" }
	};

	public static Dictionary<int, FractionData> Fractions = new Dictionary<int, FractionData>();

	public static ConcurrentDictionary<int, List<FractionMemberData>> AllMembers = new ConcurrentDictionary<int, List<FractionMemberData>>();

	public static bool LazyFracMembers = true;

	private static readonly ConcurrentDictionary<int, byte> LoadedFracMembers = new ConcurrentDictionary<int, byte>();

	private static readonly AsyncSingleFlight<int, bool> FracMemberLoads = new AsyncSingleFlight<int, bool>();

	public static IReadOnlyDictionary<int, Vector3> FractionSpawns = new Dictionary<int, Vector3>
	{
		{
			1,
			new Vector3(-238.3085, -1488.0835, 32.934383)
		},
		{
			2,
			new Vector3(-97.38316, -1794.7169, 28.994207)
		},
		{
			3,
			new Vector3(971.1962, -1852.4076, 35.50149)
		},
		{
			4,
			new Vector3(1029.1881, -2547.0488, 28.30251)
		},
		{
			5,
			new Vector3(477.14044, -1308.8184, 29.20964)
		},
		{
			6,
			new Vector3(-557.77997, -207.43723, 47.52187)
		},
		{
			7,
			new Vector3(474.11832, -990.75507, 30.70953)
		},
		{
			8,
			new Vector3(1119.0391, -1535.8413, 35.032963)
		},
		{
			9,
			new Vector3(2514.373, -343.37378, 101.89324)
		},
		{
			10,
			new Vector3(1387.338, 1155.952, 115.2144)
		},
		{
			11,
			new Vector3(-1540.1582, 127.11258, 56.778774)
		},
		{
			12,
			new Vector3(-3019.5105, 86.16622, 11.60811)
		},
		{
			13,
			new Vector3(-1888.7389, 2048.4946, 140.98264)
		},
		{
			14,
			new Vector3(-2285.5208, 3256.8638, 30.109957)
		},
		{
			15,
			new Vector3(-563.7617, -934.2492, 23.866652)
		},
		{
			16,
			new Vector3(982.2743, -104.14917, 73.72877)
		},
		{
			17,
			new Vector3(2154.641, 2921.034, -63.02243)
		},
		{
			18,
			SheriffLocations.Spawn.Position
		}
	};

	public static IReadOnlyDictionary<int, FractionsType> FractionTypes = new Dictionary<int, FractionsType>
	{
		{
			0,
			FractionsType.None
		},
		{
			1,
			FractionsType.Gangs
		},
		{
			2,
			FractionsType.Gangs
		},
		{
			3,
			FractionsType.Gangs
		},
		{
			4,
			FractionsType.Gangs
		},
		{
			5,
			FractionsType.Gangs
		},
		{
			6,
			FractionsType.Gov
		},
		{
			7,
			FractionsType.Gov
		},
		{
			8,
			FractionsType.Gov
		},
		{
			9,
			FractionsType.Gov
		},
		{
			10,
			FractionsType.Mafia
		},
		{
			11,
			FractionsType.Mafia
		},
		{
			12,
			FractionsType.Mafia
		},
		{
			13,
			FractionsType.Mafia
		},
		{
			14,
			FractionsType.Gov
		},
		{
			15,
			FractionsType.Gov
		},
		{
			16,
			FractionsType.Bikers
		},
		{
			17,
			FractionsType.Nongov
		},
		{
			18,
			FractionsType.Gov
		}
	};

	public const int MilitaryTicketRequiredAboveRank = 6;

	private static readonly HashSet<int> MilitaryTicketPromotionFractions = new HashSet<int> { 7, 18, 9, 14 };

	public static IReadOnlyDictionary<int, string> FractionNames = new Dictionary<int, string>
	{
		{
			0,
			string.Empty
		},
		{ 1, "The Families" },
		{ 2, "The Ballas Gang" },
		{ 3, "Los Santos Vagos" },
		{ 4, "Marabunta Grande" },
		{ 5, "Blood Street" },
		{ 6, "Cityhall" },
		{ 7, "Police" },
		{ 8, "Hospital" },
		{ 9, "FIB" },
		{ 10, "La Cosa Nostra" },
		{ 11, "Russian Mafia" },
		{ 12, "Yakuza" },
		{ 13, "Armenian Mafia" },
		{ 14, "Army" },
		{ 15, "News" },
		{ 16, "The Lost" },
		{ 17, "Merryweather Security" },
		{ 18, "Sheriff" }
	};

	private static readonly List<GarageData> GaragesData = new List<GarageData>
	{
		new GarageData(6, new Vector3(-582.0108, -133.29233, 35.260548), new Vector3(), FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, new Vector3(-582.0108, -133.29233, 35.260548), new Vector3(-582.0108, -133.29233, 35.260548), new Vector3(0.0, 0.0, -160.65694), FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation),
		new GarageData(7, new Vector3(440.9119, -996.00586, 30.709988), new Vector3(0.0, 0.0, -177.84567), FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, new Vector3(441.49725, -974.5775, 21.449778), new Vector3(443.47748, -960.96954, 21.449778), new Vector3(0.0, 0.0, -94.37718), FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation),
		new GarageData(8, new Vector3(1148.9259, -1594.0397, 34.420802), new Vector3(), FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, new Vector3(1137.3468, -1601.923, 34.692554), new Vector3(1137.3468, -1601.923, 34.692554), new Vector3(0.0, 0.0, -164.51295), FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation),
		new GarageData(15, new Vector3(-543.7394, -889.4364, 24.71014), new Vector3(), FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, new Vector3(-543.7394, -889.4364, 24.71014), new Vector3(-532.5438, -889.4513, 24.555765), new Vector3(-6.857542, -0.17768654, 178.8801), FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation),
		new GarageData(18, SheriffLocations.GaragePlayerExit.Position, SheriffLocations.GaragePlayerExit.Rotation, FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, SheriffLocations.GarageEnter.Position, SheriffLocations.GarageVehicleExit.Position, SheriffLocations.GarageVehicleExit.Rotation, FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation, 1850)
	};

	public static List<int> GovIds = new List<int> { 6, 7, 8, 9, 14, 15, 17, 18 };

	public static Dictionary<int, string> GovTags = new Dictionary<int, string>
	{
		{ 7, "LSPD" },
		{ 6, "GOV" },
		{ 8, "EMS" },
		{ 9, "FIB" },
		{ 14, "ARMY" },
		{ 15, "NEWS" },
		{ 17, "MWS" },
		{ 18, "SHERIFF" }
	};

	public static readonly IReadOnlyDictionary<int, string> FractionTags = new Dictionary<int, string>
	{
		{ 1, "GSF" },
		{ 2, "BLS" },
		{ 3, "VGS" },
		{ 4, "MRB" },
		{ 5, "BLDS" },
		{ 6, "GOV" },
		{ 7, "LSPD" },
		{ 8, "EMS" },
		{ 9, "FIB" },
		{ 10, "LCN" },
		{ 11, "RM" },
		{ 12, "YKZ" },
		{ 13, "ARM" },
		{ 14, "ARMY" },
		{ 15, "NEWS" },
		{ 16, "LOST" },
		{ 17, "MWS" },
		{ 18, "SHERIFF" }
	};

	public static IReadOnlyDictionary<WeaponRepository.Hash, int> WeaponsMaxAmmo = new Dictionary<WeaponRepository.Hash, int>
	{
		{
			WeaponRepository.Hash.Nightstick,
			1
		},
		{
			WeaponRepository.Hash.Pistol,
			12
		},
		{
			WeaponRepository.Hash.SMG,
			30
		},
		{
			WeaponRepository.Hash.PumpShotgun,
			8
		},
		{
			WeaponRepository.Hash.StunGun,
			100
		},
		{
			WeaponRepository.Hash.Pistol50,
			9
		},
		{
			WeaponRepository.Hash.CarbineRifle,
			30
		},
		{
			WeaponRepository.Hash.SmokeGrenade,
			1
		},
		{
			WeaponRepository.Hash.HeavyShotgun,
			6
		},
		{
			WeaponRepository.Hash.Knife,
			1
		},
		{
			WeaponRepository.Hash.SniperRifle,
			10
		},
		{
			WeaponRepository.Hash.AssaultSMG,
			30
		},
		{
			WeaponRepository.Hash.Gusenberg,
			50
		},
		{
			WeaponRepository.Hash.CombatPistol,
			10
		},
		{
			WeaponRepository.Hash.Revolver,
			6
		},
		{
			WeaponRepository.Hash.HeavyPistol,
			10
		},
		{
			WeaponRepository.Hash.SawnOffShotgun,
			6
		},
		{
			WeaponRepository.Hash.BullpupShotgun,
			10
		},
		{
			WeaponRepository.Hash.DoubleBarrelShotgun,
			2
		},
		{
			WeaponRepository.Hash.MicroSMG,
			15
		},
		{
			WeaponRepository.Hash.MachinePistol,
			13
		},
		{
			WeaponRepository.Hash.CombatPDW,
			30
		},
		{
			WeaponRepository.Hash.MiniSMG,
			13
		},
		{
			WeaponRepository.Hash.SpecialCarbine,
			30
		},
		{
			WeaponRepository.Hash.AssaultRifle,
			30
		},
		{
			WeaponRepository.Hash.BullpupRifle,
			30
		},
		{
			WeaponRepository.Hash.AdvancedRifle,
			30
		},
		{
			WeaponRepository.Hash.CompactRifle,
			30
		},
		{
			WeaponRepository.Hash.CombatMG,
			100
		}
	};

	public static Dictionary<int, FracMatsData> FractionDataMats = new Dictionary<int, FracMatsData>
	{
		{
			0,
			new FracMatsData(0, "Услуга по отмыву денег", "inv-item-briefcase", "")
		},
		{
			1,
			new FracMatsData(1, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BagWithDrill].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BagWithDrill].Icon, $"{Main.BlackMarketDrill}$", 15)
		},
		{
			2,
			new FracMatsData(2, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Lockpick].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Lockpick].Icon, $"{Main.BlackMarketLockPick}$", 11)
		},
		{
			106,
			new FracMatsData(106, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SteelMultitool].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SteelMultitool].Icon, $"{Main.BlackMarketCctvTools}$", 1082)
		},
		{
			102,
			new FracMatsData(102, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.WireCutters].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.WireCutters].Icon, $"{Main.BlackMarketCctvTools}$", 832)
		},
		{
			103,
			new FracMatsData(103, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ScrewdriverSet].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ScrewdriverSet].Icon, $"{Main.BlackMarketCctvTools}$", 399)
		},
		{
			104,
			new FracMatsData(104, "Сдать повреждённую камеру", NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CctvDamaged].Icon, $"{Main.BlackMarketCctvDamaged}$", 838)
		},
		{
			3,
			new FracMatsData(3, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmyLockpick].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmyLockpick].Icon, $"{Main.BlackMarketArmyLockPick}$", 16)
		},
		{
			4,
			new FracMatsData(4, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Cuffs].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Cuffs].Icon, $"{Main.BlackMarketCuffs}$", 18)
		},
		{
			5,
			new FracMatsData(5, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pocket].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pocket].Icon, $"{Main.BlackMarketPocket}$", 17)
		},
		{
			6,
			new FracMatsData(6, "Понизить розыск", "sm-icon-wanted", $"{Main.BlackMarketWanted}$")
		},
		{
			7,
			new FracMatsData(7, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorLightCriminal].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorLightCriminal].Icon, "150 мат.", 57)
		},
		{
			69,
			new FracMatsData(69, "Взломать наручники", "sm-icon-arrested", $"{Main.BlackMarketUnCuff}$")
		},
		{
			78,
			new FracMatsData(78, "Лицензия на оружие", "inv-item-modifications", $"{Main.BlackMarketGunLic}$")
		},
		{
			79,
			new FracMatsData(79, "Мед. карта", NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Note].Icon, $"{Main.BlackMarketMedCard}$", 223)
		},
		{
			80,
			new FracMatsData(80, "QR-код", NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Note].Icon, $"{Main.BlackQrFake}$", 223)
		},
		{
			8,
			new FracMatsData(8, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Nightstick].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Nightstick].Icon, null)
		},
		{
			9,
			new FracMatsData(9, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.StunGun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.StunGun].Icon, null)
		},
		{
			10,
			new FracMatsData(10, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatPistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatPistol].Icon, null)
		},
		{
			11,
			new FracMatsData(11, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMG].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMG].Icon, null)
		},
		{
			12,
			new FracMatsData(12, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgun].Icon, null)
		},
		{
			13,
			new FracMatsData(13, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatPDW].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatPDW].Icon, null)
		},
		{
			14,
			new FracMatsData(14, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CarbineRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CarbineRifle].Icon, null)
		},
		{
			15,
			new FracMatsData(15, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavySniper].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavySniper].Icon, null)
		},
		{
			16,
			new FracMatsData(16, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AdvancedRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AdvancedRifle].Icon, null)
		},
		{
			17,
			new FracMatsData(17, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Gusenberg].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Gusenberg].Icon, null)
		},
		{
			18,
			new FracMatsData(18, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatMG].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatMG].Icon, null)
		},
		{
			19,
			new FracMatsData(19, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PistolAmmo].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PistolAmmo].Icon, null)
		},
		{
			20,
			new FracMatsData(20, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ShotgunsAmmo].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ShotgunsAmmo].Icon, null)
		},
		{
			21,
			new FracMatsData(21, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGAmmo].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGAmmo].Icon, null)
		},
		{
			23,
			new FracMatsData(23, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.RiflesAmmo].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.RiflesAmmo].Icon, null)
		},
		{
			24,
			new FracMatsData(24, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SniperAmmo].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SniperAmmo].Icon, null)
		},
		{
			25,
			new FracMatsData(25, "Бейдж", "sm-icon-documents", null)
		},
		{
			26,
			new FracMatsData(26, "Сдать бронежилет", "sm-icon-remove-armour", null)
		},
		{
			27,
			new FracMatsData(27, "Угон автотранспорта", "sm-icon-hijacking", null)
		},
		{
			28,
			new FracMatsData(28, "Ограбление дома", "sm-icon-house-robbery", null)
		},
		{
			29,
			new FracMatsData(29, "Перевозка оружия", "sm-icon-truck-ammo", null)
		},
		{
			30,
			new FracMatsData(30, "Перевозка денег", "sm-icon-truck-cash", null)
		},
		{
			31,
			new FracMatsData(31, "Перевозка трупов", "sm-icon-truck-corpses", null)
		},
		{
			32,
			new FracMatsData(32, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HealthKit].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HealthKit].Icon, null)
		},
		{
			33,
			new FracMatsData(33, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorHeavyService].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorHeavyService].Icon, null, 613)
		},
		{
			99,
			new FracMatsData(99, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorLightService].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BodyArmorLightService].Icon, null, 456)
		},
		{
			100,
			new FracMatsData(100, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmorPlate].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmorPlate].Icon, null, 614)
		},
		{
			101,
			new FracMatsData(101, "Наёмный убийца", "sm-icon-hitman", null)
		},
		{
			1102,
			new FracMatsData(1102, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Epinephrine].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Epinephrine].Icon, null, 280)
		},
		{
			1103,
			new FracMatsData(1103, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.defibrillator].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.defibrillator].Icon, null, 393)
		},
		{
			1104,
			new FracMatsData(1104, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CodeineTablets].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CodeineTablets].Icon, null, 623)
		},
		{
			1105,
			new FracMatsData(1105, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmyRation].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.ArmyRation].Icon, null, 639)
		},
		{
			34,
			new FracMatsData(34, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CeramicPistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CeramicPistol].Icon, null)
		},
		{
			35,
			new FracMatsData(35, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyPistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyPistol].Icon, null)
		},
		{
			36,
			new FracMatsData(36, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.VintagePistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.VintagePistol].Icon, null)
		},
		{
			37,
			new FracMatsData(37, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pistol50].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pistol50].Icon, null)
		},
		{
			38,
			new FracMatsData(38, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgun].Icon, null)
		},
		{
			39,
			new FracMatsData(38, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGMk2].Icon, null)
		},
		{
			40,
			new FracMatsData(40, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MachinePistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MachinePistol].Icon, null)
		},
		{
			41,
			new FracMatsData(41, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MiniSMG].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MiniSMG].Icon, null)
		},
		{
			42,
			new FracMatsData(42, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CompactRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CompactRifle].Icon, null)
		},
		{
			43,
			new FracMatsData(43, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultRifle].Icon, null)
		},
		{
			44,
			new FracMatsData(44, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PistolMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PistolMk2].Icon, null)
		},
		{
			46,
			new FracMatsData(46, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SNSPistolMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SNSPistolMk2].Icon, null)
		},
		{
			47,
			new FracMatsData(47, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.DoubleBarrelShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.DoubleBarrelShotgun].Icon, null)
		},
		{
			48,
			new FracMatsData(48, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SawnOffShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SawnOffShotgun].Icon, null)
		},
		{
			49,
			new FracMatsData(49, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgunMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PumpShotgunMk2].Icon, null)
		},
		{
			50,
			new FracMatsData(50, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SweeperShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SweeperShotgun].Icon, null)
		},
		{
			51,
			new FracMatsData(51, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MicroSMG].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MicroSMG].Icon, null)
		},
		{
			52,
			new FracMatsData(52, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SMGMk2].Icon, null)
		},
		{
			53,
			new FracMatsData(53, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultRifleMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultRifleMk2].Icon, null)
		},
		{
			54,
			new FracMatsData(54, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupRifle].Icon, null)
		},
		{
			55,
			new FracMatsData(55, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.APPistol].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.APPistol].Icon, null)
		},
		{
			56,
			new FracMatsData(56, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.GrenadeLauncherSmoke].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.GrenadeLauncherSmoke].Icon, null)
		},
		{
			57,
			new FracMatsData(57, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultShotgun].Icon, null)
		},
		{
			58,
			new FracMatsData(58, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultSMG].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.AssaultSMG].Icon, null)
		},
		{
			60,
			new FracMatsData(60, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatMGMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CombatMGMk2].Icon, null)
		},
		{
			61,
			new FracMatsData(61, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CarbineRifleMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CarbineRifleMk2].Icon, null)
		},
		{
			62,
			new FracMatsData(62, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupRifleMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupRifleMk2].Icon, null)
		},
		{
			63,
			new FracMatsData(63, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MarksmanRifleMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.MarksmanRifleMk2].Icon, null)
		},
		{
			64,
			new FracMatsData(64, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyShotgun].Icon, null)
		},
		{
			65,
			new FracMatsData(65, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupShotgun].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.BullpupShotgun].Icon, null)
		},
		{
			66,
			new FracMatsData(66, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SpecialCarbine].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SpecialCarbine].Icon, null)
		},
		{
			67,
			new FracMatsData(67, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SpecialCarbineMk2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SpecialCarbineMk2].Icon, null)
		},
		{
			68,
			new FracMatsData(68, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SniperRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.SniperRifle].Icon, null)
		},
		{
			95,
			new FracMatsData(95, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyRifle].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.HeavyRifle].Icon, null, 387)
		},
		{
			96,
			new FracMatsData(96, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PoliceDrone].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PoliceDrone].Icon, null, 617)
		},
		{
			93,
			new FracMatsData(93, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CctvSpeedCamera].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CctvSpeedCamera].Icon, null)
		},
		{
			70,
			new FracMatsData(70, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework1].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework1].Icon, Main.PricesSettings.FireworkPrices[0] + "$")
		},
		{
			71,
			new FracMatsData(71, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework2].Icon, Main.PricesSettings.FireworkPrices[1] + "$")
		},
		{
			72,
			new FracMatsData(72, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework3].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework3].Icon, Main.PricesSettings.FireworkPrices[2] + "$")
		},
		{
			73,
			new FracMatsData(73, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework4].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Firework4].Icon, Main.PricesSettings.FireworkPrices[3] + "$")
		},
		{
			74,
			new FracMatsData(74, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.WorkAxe].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.WorkAxe].Icon, Main.PricesSettings.InstrumentPrices[0] + "$")
		},
		{
			75,
			new FracMatsData(75, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe1].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe1].Icon, Main.PricesSettings.InstrumentPrices[1] + "$")
		},
		{
			76,
			new FracMatsData(76, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe2].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe2].Icon, Main.PricesSettings.InstrumentPrices[2] + "$")
		},
		{
			77,
			new FracMatsData(77, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe3].Name, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Pickaxe3].Icon, Main.PricesSettings.InstrumentPrices[3] + "$")
		}
	};

	private static Dictionary<ItemId, int> MatsForAmmoType = new Dictionary<ItemId, int>
	{
		{
			ItemId.PistolAmmo,
			1
		},
		{
			ItemId.ShotgunsAmmo,
			1
		},
		{
			ItemId.SMGAmmo,
			1
		},
		{
			ItemId.RiflesAmmo,
			2
		},
		{
			ItemId.SniperAmmo,
			5
		}
	};

	private static int[] MatsForAmmo = new int[5] { 1, 1, 1, 2, 5 };

	private static ItemId[] AmmoTypes = new ItemId[5]
	{
		ItemId.PistolAmmo,
		ItemId.ShotgunsAmmo,
		ItemId.SMGAmmo,
		ItemId.RiflesAmmo,
		ItemId.SniperAmmo
	};

	public static int matsForArmor { get; } = 30;

	public static int matsForArmorLight { get; } = 15;

	public static int matsForArmorPlate { get; } = 5;

	public static int matsForPoliceDrone { get; } = 40000;

	public static object GetStockLock(int fractionId)
	{
		return StockLocks.GetOrAdd(fractionId, (int _) => new object());
	}

	public static void onResourceStart()
	{
		try
		{
			Main.CreateBlip(new Main.BlipData(661, "The Lost", FractionSpawns[16], 4, shortRange1: true, 1.3f));
			Main.CreateBlip(new Main.BlipData(459, "News", LsNewsSystem.LSNewsCoords[0], 4, shortRange1: true, 1.3f));
			Main.CreateBlip(new Main.BlipData(61, LangFunc.GetText(LangType.Ru, DataName.Bolnica), Ems.emsCheckpoints[0], 1, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(60, "FIB", Fbi.GpsPosition, 40, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(84, "The Families", FractionSpawns[1], 25, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(84, "The Ballas Gang", FractionSpawns[2], 7, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(84, "Los Santos Vagos", FractionSpawns[3], 5, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(84, "Marabunta Grande", FractionSpawns[4], 3, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(84, "Blood Street", FractionSpawns[5], 1, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(685, "La Cosa Nostra", FractionSpawns[10], 4, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(685, "Russian Mafia", FractionSpawns[11], 4, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(685, "Yakuza", FractionSpawns[12], 4, shortRange1: true));
			Main.CreateBlip(new Main.BlipData(685, "Armenian Mafia", FractionSpawns[13], 4, shortRange1: true));
			CreateGarageData();
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	private static int GetCraftMatsCost(int fracId, string itemName)
	{
		if (FractionTypes.TryGetValue(fracId, out var value) && (value == FractionsType.Gangs || value == FractionsType.Mafia) && criminalCraftMats.TryGetValue(itemName, out var value2))
		{
			return value2;
		}
		if (itemName == "BodyArmorHeavyCriminal")
		{
			return criminalCraftMats[itemName];
		}
		if (itemName == "PoliceDrone")
		{
			return matsForPoliceDrone;
		}
		return matsForGun[WeaponRepository.GetHash(itemName)];
	}

	public static int GetFractionIssueMaterialsCost(int menuId)
	{
		return menuId switch
		{
			1102 => 10, 
			1103 => 400, 
			1104 => 1, 
			1105 => 5, 
			99 => matsForArmorLight, 
			100 => matsForArmorPlate, 
			33 => matsForArmor, 
			96 => matsForPoliceDrone, 
			8 => matsForGun[WeaponRepository.Hash.Nightstick], 
			9 => matsForGun[WeaponRepository.Hash.StunGun], 
			44 => matsForGun[WeaponRepository.Hash.PistolMk2], 
			10 => matsForGun[WeaponRepository.Hash.CombatPistol], 
			37 => matsForGun[WeaponRepository.Hash.Pistol50], 
			35 => matsForGun[WeaponRepository.Hash.HeavyPistol], 
			11 => matsForGun[WeaponRepository.Hash.SMG], 
			58 => matsForGun[WeaponRepository.Hash.AssaultSMG], 
			13 => matsForGun[WeaponRepository.Hash.CombatPDW], 
			16 => matsForGun[WeaponRepository.Hash.AdvancedRifle], 
			14 => matsForGun[WeaponRepository.Hash.CarbineRifle], 
			55 => matsForGun[WeaponRepository.Hash.APPistol], 
			56 => matsForGun[WeaponRepository.Hash.GrenadeLauncherSmoke], 
			49 => matsForGun[WeaponRepository.Hash.PumpShotgunMk2], 
			48 => matsForGun[WeaponRepository.Hash.SawnOffShotgun], 
			57 => matsForGun[WeaponRepository.Hash.AssaultShotgun], 
			50 => matsForGun[WeaponRepository.Hash.SweeperShotgun], 
			60 => matsForGun[WeaponRepository.Hash.CombatMGMk2], 
			61 => matsForGun[WeaponRepository.Hash.CarbineRifleMk2], 
			62 => matsForGun[WeaponRepository.Hash.BullpupRifleMk2], 
			15 => matsForGun[WeaponRepository.Hash.HeavySniper], 
			63 => matsForGun[WeaponRepository.Hash.MarksmanRifleMk2], 
			34 => matsForGun[WeaponRepository.Hash.CeramicPistol], 
			64 => matsForGun[WeaponRepository.Hash.HeavyShotgun], 
			65 => matsForGun[WeaponRepository.Hash.BullpupShotgun], 
			54 => matsForGun[WeaponRepository.Hash.BullpupRifle], 
			66 => matsForGun[WeaponRepository.Hash.SpecialCarbine], 
			67 => matsForGun[WeaponRepository.Hash.SpecialCarbineMk2], 
			68 => matsForGun[WeaponRepository.Hash.SniperRifle], 
			95 => matsForGun[WeaponRepository.Hash.HeavyRifle], 
			18 => matsForGun[WeaponRepository.Hash.CombatMG], 
			_ => -1, 
		};
	}

	public static IEnumerable<string> GetCraftWeaponKeysForFraction(int fracId)
	{
		if (!FractionTypes.TryGetValue(fracId, out var value))
		{
			yield break;
		}
		List<string>[] array = value switch
		{
			FractionsType.Gangs => gangGuns, 
			FractionsType.Mafia => mafiaGuns, 
			FractionsType.Nongov => nongovGuns, 
			FractionsType.Bikers => bikersGuns, 
			FractionsType.Gov => govCraft, 
			_ => null, 
		};
		if (array == null)
		{
			yield break;
		}
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<string>[] array2 = array;
		foreach (List<string> list in array2)
		{
			foreach (string item in list)
			{
				if (seen.Add(item))
				{
					yield return item;
				}
			}
		}
	}

	public static IEnumerable<string> GetOrganizationCraftWeaponKeys()
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<string>[] array = organizationsGuns;
		foreach (List<string> list in array)
		{
			foreach (string item in list)
			{
				if (seen.Add(item))
				{
					yield return item;
				}
			}
		}
	}

	public static FractionData? GetFractionData(int fractionId)
	{
		if (Fractions.ContainsKey(fractionId))
		{
			return Fractions[fractionId];
		}
		return null;
	}

	public static bool AreFracMembersLoaded(int fracId)
	{
		if (LazyFracMembers && fracId > 0)
		{
			return LoadedFracMembers.ContainsKey(fracId);
		}
		return true;
	}

	private static FractionMemberData ParseFracMemberRow(DataRow row, int fracId)
	{
		return new FractionMemberData
		{
			UUID = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "uuid"),
			Name = (row["name"].ToString() ?? ""),
			Id = fracId,
			Rank = NeptuneEvo.Utils.Repository.SafeConvertToByte(row, "rank", 0),
			Date = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(row, "date"),
			LastLoginDate = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(row, "lastLoginDate"),
			Avatar = (row["avatar"].ToString() ?? ""),
			Time = (JsonConvert.DeserializeObject<TimeInfo>(row["time"].ToString() ?? "{}") ?? new TimeInfo()),
			TasksData = JsonConvert.DeserializeObject<TableTaskPlayerData[]>(row["tasks"].ToString() ?? "[]"),
			DepartmentId = DepartmentPersistence.ReadMemberDepartmentId(row),
			DepartmentRank = DepartmentPersistence.ReadMemberDepartmentRank(row),
			Access = (JsonConvert.DeserializeObject<List<RankToAccess>>(row["access"].ToString() ?? "[]") ?? new List<RankToAccess>()),
			Lock = (JsonConvert.DeserializeObject<List<RankToAccess>>(row["lock"].ToString() ?? "[]") ?? new List<RankToAccess>()),
			Warns = NeptuneEvo.Utils.Repository.SafeConvertToByte(row, "warns", 0),
			InvitedBy = ((row["invited_by"] != DBNull.Value && row["invited_by"] != null) ? (row["invited_by"].ToString() ?? "") : "")
		};
	}

	public static FractionMemberData? FindFractionMemberData(int uuid)
	{
		return AllMembers.Values.SelectMany((List<FractionMemberData> list) => list).FirstOrDefault((FractionMemberData member) => member.UUID == uuid);
	}

	public static void RegisterFractionMember(FractionMemberData member)
	{
		RemoveFractionMemberDataFromAll(member.UUID);
		AllMembers.AddOrUpdate(member.Id, (int _) => new List<FractionMemberData> { member }, (int _, List<FractionMemberData> list) => list.Concat(new FractionMemberData[1] { member }).ToList());
	}

	public static void EnsureFracMembers(int fracId)
	{
		if (!LazyFracMembers || fracId <= 0 || LoadedFracMembers.ContainsKey(fracId))
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await EnsureFracMembersAsync(fracId).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureFracMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 524) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write($"EnsureFracMembers admit rejected frac={fracId}");
			}
		}
		else
		{
			EnsureFracMembersAsync(fracId).GetAwaiter().GetResult();
		}
	}

	public static Task<bool> EnsureFracMembersAsync(int fracId)
	{
		if (!LazyFracMembers || fracId <= 0 || LoadedFracMembers.ContainsKey(fracId))
		{
			return Task.FromResult(result: true);
		}
		return FracMemberLoads.RunAsync(fracId, async () =>
		{
			if (LoadedFracMembers.ContainsKey(fracId))
			{
				return true;
			}
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(default, 10000);
			Members.LoadFence fence = await Members.WatchLoadAsync(fracId, organization: false, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				long version = fence.Version;
				try
				{
					using MySqlCommand cmd = new MySqlCommand("SELECT * FROM `fracranks` WHERE `id`=@id");
					cmd.Parameters.AddWithValue("@id", fracId);
					using DataTable rows = await MySQL.ReadAsync(cmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					List<FractionMemberData> loaded = (from DataRow row in rows.Rows
						select ParseFracMemberRow(row, fracId)).ToList();
					bool applied = false;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (fence.Version == version)
						{
							AllMembers.TryGetValue(fracId, out List<FractionMemberData> value);
							List<FractionMemberData> list = value?.ToList() ?? new List<FractionMemberData>();
							HashSet<int> hashSet = new HashSet<int>(from member in AllMembers.Values.SelectMany((List<FractionMemberData> members) => members)
								select member.UUID);
							foreach (FractionMemberData item in loaded)
							{
								if (!Members.IsPending(item.UUID, organization: false) && hashSet.Add(item.UUID))
								{
									list.Add(item);
								}
							}
							AllMembers[fracId] = list;
							LoadedFracMembers.TryAdd(fracId, 0);
							applied = true;
						}
					}, budget.Token, "EnsureFracMembersAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 546).ConfigureAwait(continueOnCapturedContext: false);
					return applied;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception arg)
				{
					Log.Write($"EnsureFracMembers Exception: {arg}");
					return false;
				}
			}
			finally
			{
				if (fence != null)
				{
					((IDisposable)fence).Dispose();
				}
			}
		});
	}

	public static FractionMemberData? GetFractionMemberData(int uuid)
	{
		foreach (List<FractionMemberData> item in AllMembers.Values.ToList())
		{
			FractionMemberData fractionMemberData = item.FirstOrDefault((FractionMemberData p) => p.UUID == uuid);
			if (fractionMemberData != null)
			{
				return fractionMemberData;
			}
		}
		if (!LazyFracMembers)
		{
			return null;
		}
		if (Trigger.IsOnMainThread)
		{
			return null;
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "SELECT * FROM `fracranks` WHERE `uuid`=@uuid LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return null;
			}
			int fracId = NeptuneEvo.Utils.Repository.SafeConvertToInt32(dataTable.Rows[0], "id");
			EnsureFracMembers(fracId);
			return GetFractionMemberData(uuid, fracId);
		}
		catch (Exception ex)
		{
			Log.Write("GetFractionMemberData uuid Exception: " + ex.ToString());
			return null;
		}
	}

	public static FractionMemberData? GetFractionMemberData(string name)
	{
		foreach (List<FractionMemberData> item in AllMembers.Values.ToList())
		{
			FractionMemberData fractionMemberData = item.FirstOrDefault((FractionMemberData p) => p.Name.Equals(name));
			if (fractionMemberData != null)
			{
				return fractionMemberData;
			}
		}
		if (!LazyFracMembers || string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (Trigger.IsOnMainThread)
		{
			return null;
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "SELECT * FROM `fracranks` WHERE `name`=@name LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@name", name);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return null;
			}
			int fracId = NeptuneEvo.Utils.Repository.SafeConvertToInt32(dataTable.Rows[0], "id");
			EnsureFracMembers(fracId);
			return GetFractionMemberData(name, fracId);
		}
		catch (Exception ex)
		{
			Log.Write("GetFractionMemberData name Exception: " + ex.ToString());
			return null;
		}
	}

	public static FractionMemberData? GetFractionMemberData(int uuid, int fracId)
	{
		EnsureFracMembers(fracId);
		if (AllMembers.ContainsKey(fracId))
		{
			FractionMemberData fractionMemberData = AllMembers[fracId].FirstOrDefault((FractionMemberData p) => p.UUID == uuid);
			if (fractionMemberData != null)
			{
				return fractionMemberData;
			}
		}
		return null;
	}

	public static FractionMemberData? GetFractionMemberData(string name, int fracId)
	{
		EnsureFracMembers(fracId);
		if (AllMembers.ContainsKey(fracId))
		{
			FractionMemberData fractionMemberData = AllMembers[fracId].FirstOrDefault((FractionMemberData p) => p.Name.Equals(name));
			if (fractionMemberData != null)
			{
				return fractionMemberData;
			}
		}
		return null;
	}

	public static void RemoveFractionMemberData(string name)
	{
		try
		{
			FractionMemberData memberFractionData = GetFractionMemberData(name);
			if (memberFractionData != null)
			{
				AllMembers[memberFractionData.Id] = AllMembers[memberFractionData.Id].Where((FractionMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveFractionMemberData(int uuid)
	{
		try
		{
			FractionMemberData memberFractionData = GetFractionMemberData(uuid);
			if (memberFractionData != null)
			{
				AllMembers[memberFractionData.Id] = AllMembers[memberFractionData.Id].Where((FractionMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveFractionMemberData(string name, int fracId)
	{
		try
		{
			FractionMemberData memberFractionData = GetFractionMemberData(name, fracId);
			if (memberFractionData != null)
			{
				AllMembers[fracId] = AllMembers[fracId].Where((FractionMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveFractionMemberData(int uuid, int fracId)
	{
		try
		{
			FractionMemberData memberFractionData = GetFractionMemberData(uuid, fracId);
			if (memberFractionData != null)
			{
				AllMembers[fracId] = AllMembers[fracId].Where((FractionMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static bool RemoveFractionMemberDataFromAll(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		bool result = false;
		try
		{
			foreach (int item in AllMembers.Keys.ToList())
			{
				if (AllMembers.TryGetValue(item, out List<FractionMemberData> value) && value != null)
				{
					List<FractionMemberData> list = value.Where((FractionMemberData member) => member.UUID != uuid).ToList();
					if (list.Count != value.Count)
					{
						AllMembers[item] = list;
						result = true;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFractionMemberDataFromAll Exception: " + ex.ToString());
		}
		return result;
	}

	public static bool RequiresMilitaryTicketForPromotion(int fractionId)
	{
		return MilitaryTicketPromotionFractions.Contains(fractionId);
	}

	internal static void EnsureFleetGarage(int fractionId, Vector3 streetPosition, Vector3 streetRotation)
	{
		if (!GaragesData.Any((GarageData g) => g.FractionId == fractionId))
		{
			Vector3 vector = new Vector3(streetPosition.X, streetPosition.Y, streetPosition.Z);
			Vector3 vector2 = new Vector3(streetRotation.X, streetRotation.Y, streetRotation.Z);
			GaragesData.Add(new GarageData(fractionId, vector, vector2, FractionGarageInterior.PedestrianArrival(0).Position, FractionGarageInterior.PedestrianArrival(0).Rotation, vector, vector, vector2, FractionGarageInterior.VehicleExits[0].Position, FractionGarageInterior.VehicleEntrances[0].Position, FractionGarageInterior.VehicleEntrances[0].Rotation));
			Log.Write($"Created fleet garage entrance: fraction={fractionId}, position={vector}");
		}
	}

	private static string GarageScene(GarageData garage)
	{
		return "garageFraction96";
	}

	internal static GarageType? GetFractionGarageLayout(int fractionId)
	{
		if (!GaragesData.Any((GarageData g) => g.FractionId == fractionId))
		{
			return null;
		}
		return FractionGarageInterior.Layout;
	}

	internal static uint GetFractionGarageDimension(int fractionId)
	{
		return (uint)((GaragesData.FirstOrDefault((GarageData g) => g.FractionId == fractionId)?.DefaultDimension ?? 1750) + fractionId);
	}

	public static int GetGarageFractionId(int index)
	{
		if (index < 0 || index >= GaragesData.Count)
		{
			return 0;
		}
		return GaragesData[index].FractionId;
	}

	private static void CreateGarageData()
	{
		int num = 0;
		foreach (GarageData garagesDatum in GaragesData)
		{
			CustomColShape.CreateCylinderColShape(garagesDatum.VehEnterPosPoint, 3f, 2f, 0u, ColShapeEnums.FractionGarageEnter, num);
			NAPI.Marker.CreateMarker(36, garagesDatum.VehEnterPosPoint - new Vector3(0f, 0f, 0.05f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, 0u);
			uint fractionGarageDimension = GetFractionGarageDimension(garagesDatum.FractionId);
			(Vector3, Vector3)[] vehicleExits = FractionGarageInterior.VehicleExits;
			for (int i = 0; i < vehicleExits.Length; i++)
			{
				(Vector3, Vector3) tuple = vehicleExits[i];
				CustomColShape.CreateCylinderColShape(tuple.Item1, 3f, 4f, fractionGarageDimension, ColShapeEnums.FractionGarageExit, num);
				NAPI.Marker.CreateMarker(36, tuple.Item1 - new Vector3(0f, 0f, 0.05f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, fractionGarageDimension);
			}
			vehicleExits = FractionGarageInterior.PedestrianEntrances;
			for (int i = 0; i < vehicleExits.Length; i++)
			{
				(Vector3, Vector3) tuple2 = vehicleExits[i];
				CustomColShape.CreateCylinderColShape(tuple2.Item1, 1.5f, 2f, fractionGarageDimension, ColShapeEnums.FractionGarageExit, num, 1);
				NAPI.Marker.CreateMarker(1, tuple2.Item1 - new Vector3(0f, 0f, 1f), new Vector3(), new Vector3(), 0.8f, new Color(255, 255, 255, 180), bobUpAndDown: false, fractionGarageDimension);
			}
			num++;
		}
	}

	private static List<ExtPlayer> CaptureGarageOccupants(Vehicle vehicle, ExtPlayer driver)
	{
		List<ExtPlayer> list = new List<ExtPlayer> { driver };
		List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(vehicle);
		if (vehicleOccupants == null)
		{
			return list;
		}
		foreach (Entity item in vehicleOccupants)
		{
			ExtPlayer extPlayer = ExtPlayer.FromEntity(item);
			if (extPlayer != null && extPlayer.Exists && !list.Contains(extPlayer))
			{
				list.Add(extPlayer);
			}
		}
		return list;
	}

	[Interaction(ColShapeEnums.FractionGarageEnter, false, false)]
	public static void FractionGarageEnter(ExtPlayer player, int index)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				FractionGarageEnter(player, index);
			}, "FractionGarageEnter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 951).GetAwaiter().GetResult();
		}
		else
		{
			if (!CanUseGarageEntrance(player, index))
			{
				return;
			}
			Vehicle vehicle = (player.IsInVehicle ? player.Vehicle : null);
			if (vehicle != null && player.VehicleSeat != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeDriver), 3000);
				return;
			}
			bool driving = vehicle != null;
			FrameListData frameListData = new FrameListData
			{
				Header = (driving ? "Выберите заезд в гараж" : "Выберите вход в гараж"),
				Callback = (ExtPlayer live, string choice) =>
				{
					if (int.TryParse(choice, out var result) && result >= 0 && result < 2)
					{
						EnterFractionGarage(live, index, result, driving, vehicle);
					}
				}
			};
			frameListData.List.Add(new ListData(driving ? "Заезд №1" : "Вход №1", "0"));
			frameListData.List.Add(new ListData(driving ? "Заезд №2" : "Вход №2", "1"));
			NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
		}
	}

	private static bool CanUseGarageEntrance(ExtPlayer player, int index)
	{
		if (!player.Exists || index < 0 || index >= GaragesData.Count || player.Dimension != 0 || player.Position.DistanceTo(GaragesData[index].VehEnterPosPoint) > 5f)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return false;
		}
		if (player.GetFractionId() != GaragesData[index].FractionId && characterData.AdminLVL == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotInFraction), 3000);
			return false;
		}
		if (sessionData.Following != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
			return false;
		}
		return true;
	}

	private static void EnterFractionGarage(ExtPlayer player, int index, int entrance, bool driving, Vehicle? selectedVehicle)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				EnterFractionGarage(player, index, entrance, driving, selectedVehicle);
			}, "EnterFractionGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1001).GetAwaiter().GetResult();
		}
		else
		{
			if (entrance < 0 || entrance >= 2 || !CanUseGarageEntrance(player, index) || player.IsInVehicle != driving || (driving && (selectedVehicle == null || !selectedVehicle.Exists || player.Vehicle == null || player.Vehicle.Value != selectedVehicle.Value)))
			{
				return;
			}
			try
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null)
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null || index < 0 || index >= GaragesData.Count)
				{
					return;
				}
				GarageData garageData = GaragesData[index];
				if (player.GetFractionId() != garageData.FractionId && characterData.AdminLVL == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotInFraction), 3000);
					return;
				}
				if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
					return;
				}
				uint num = (uint)(garageData.DefaultDimension + garageData.FractionId);
				if (!player.IsInVehicle)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, FractionGarageInterior.PedestrianArrival(entrance).Position, num, instancedFullVoiceAndRadioReset: false);
					player.Rotation = FractionGarageInterior.PedestrianArrival(entrance).Rotation;
				}
				else
				{
					if (player.Vehicle == null)
					{
						return;
					}
					if (player.VehicleSeat != 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeDriver), 3000);
						return;
					}
					Vehicle vehicle = player.Vehicle;
					if (FractionGarageInterior.StaysOutside(vehicle.Model))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В фракционный гараж можно заехать только на наземном транспорте.", 3000);
						return;
					}
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
					List<ExtPlayer> list = CaptureGarageOccupants(vehicle, player);
					foreach (ExtPlayer item in list)
					{
						TeleportDetectMonitor.ChangeDimensionArmed(item, num);
					}
					if (extVehicle != null && extVehicle.Exists)
					{
						VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, FractionGarageInterior.VehicleEntrances[entrance].Position, FractionGarageInterior.VehicleEntrances[entrance].Rotation, num);
					}
					else
					{
						try
						{
							List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(vehicle);
							if (vehicleOccupants != null)
							{
								foreach (Entity item2 in vehicleOccupants)
								{
									ExtPlayer extPlayer = ExtPlayer.FromEntity(item2);
									if (extPlayer != null && extPlayer.Exists)
									{
										TeleportDetectMonitor.ArmServerTeleport(extPlayer);
									}
								}
							}
						}
						catch
						{
						}
						TeleportDetectMonitor.ArmServerTeleport(player);
						vehicle.Position = FractionGarageInterior.VehicleEntrances[entrance].Position;
						vehicle.Rotation = FractionGarageInterior.VehicleEntrances[entrance].Rotation;
						Trigger.Dimension(vehicle, num);
					}
					foreach (ExtPlayer item3 in list)
					{
						ClientEvents.world_scene(item3, GarageScene(garageData));
						CharacterData characterData2 = item3.GetCharacterData();
						if (characterData2 != null)
						{
							characterData2.ExteriorPos = garageData.VehEnterPos;
						}
					}
				}
				ClientEvents.world_scene(player, GarageScene(garageData));
				characterData.InsideGarageID = -1;
				characterData.InsideHouseID = -1;
				characterData.InsideOrganizationID = -1;
				player.ResetData("_garage.isHouse");
				characterData.ExteriorPos = garageData.VehEnterPos;
			}
			catch (Exception ex)
			{
				Log.Write("FractionGarageEnter Exception: " + ex.ToString());
			}
		}
	}

	[Interaction(ColShapeEnums.FractionGarageExit, false, false)]
	public static void FractionGarageExit(ExtPlayer player, int index)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				FractionGarageExit(player, index);
			}, "FractionGarageExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1100).GetAwaiter().GetResult();
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || index < 0 || index >= GaragesData.Count)
			{
				return;
			}
			GarageData garageData = GaragesData[index];
			if (player.Dimension != GetFractionGarageDimension(garageData.FractionId) || (!FractionGarageInterior.VehicleExits.Any(((Vector3 Position, Vector3 Rotation) exit) => player.Position.DistanceTo(exit.Position) <= 6f) && (player.IsInVehicle || !FractionGarageInterior.PedestrianEntrances.Any(((Vector3 Position, Vector3 Rotation) entrance) => player.Position.DistanceTo(entrance.Position) <= 3f))))
			{
				return;
			}
			if (player.GetFractionId() != garageData.FractionId && characterData.AdminLVL == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotInFraction), 3000);
				return;
			}
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
				return;
			}
			if (!player.IsInVehicle)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, garageData.VehEnterPos, 0u, instancedFullVoiceAndRadioReset: false);
				player.Rotation = garageData.VehEnterRot;
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				if (player.VehicleSeat != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeDriver), 3000);
					return;
				}
				Vehicle vehicle = player.Vehicle;
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
				List<ExtPlayer> list = CaptureGarageOccupants(vehicle, player);
				foreach (ExtPlayer item in list)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(item);
				}
				if (extVehicle != null && extVehicle.Exists)
				{
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, garageData.VehEnterPos, garageData.VehEnterRot, 0u);
				}
				else
				{
					try
					{
						List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(vehicle);
						if (vehicleOccupants != null)
						{
							foreach (Entity item2 in vehicleOccupants)
							{
								ExtPlayer extPlayer = ExtPlayer.FromEntity(item2);
								if (extPlayer != null && extPlayer.Exists)
								{
									TeleportDetectMonitor.ArmServerTeleport(extPlayer);
								}
							}
						}
					}
					catch
					{
					}
					TeleportDetectMonitor.ArmServerTeleport(player);
					vehicle.Position = garageData.VehEnterPos;
					vehicle.Rotation = garageData.VehEnterRot;
					Trigger.Dimension(vehicle);
				}
				foreach (ExtPlayer item3 in list)
				{
					ClientEvents.world_scene(item3, string.Empty);
					CharacterData characterData2 = item3.GetCharacterData();
					if (characterData2 != null)
					{
						characterData2.ExteriorPos = new Vector3();
					}
				}
			}
			ClientEvents.world_scene(player, string.Empty);
			characterData.ExteriorPos = new Vector3();
		}
		catch (Exception ex)
		{
			Log.Write("FractionGarageExit Exception: " + ex.ToString());
		}
	}

	public static void fractionChat(ExtPlayer player, string message)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			int fracId = fractionMemberData.Id;
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else
			{
				if (characterData.DemorganTime >= 1)
				{
					return;
				}
				string msgSender = "!{#5DB6E5}[F] " + GetDepartmentTag(fracId, fractionMemberData.DepartmentId) + " " + GetFractionRankName(fracId, fractionMemberData.Rank) + " " + player.Name.ToString().Replace('_', ' ') + " (" + player.Value + "): " + Commands.RainbowExploit(message);
				ForEachOnlineFractionMember(fracId, (ExtPlayer foreachPlayer) =>
				{
					NAPI.Chat.SendChatMessageToPlayer(foreachPlayer, msgSender);
					if (Configs.IsFractionPolic(fracId) || fracId == 14)
					{
						foreachPlayer.Eval("mp.game.audio.playPoliceReport(\"LAMAR_1_POLICE_LOST\", 0.0);");
					}
				});
				NeptuneEvo.Core.GameLog.AddInfo($"(FChat({fracId})) player({characterData.UUID}) {message}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("fractionChat Exception: " + ex.ToString());
		}
	}

	public static void fractionChatOOC(ExtPlayer player, string message)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			int id = fractionMemberData.Id;
			if (id == 0)
			{
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else if (characterData.DemorganTime < 1)
			{
				string msgSender = "~b~ (( [F] " + player.Name.ToString().Replace('_', ' ') + " (" + player.Value + "): " + Commands.RainbowExploit(message) + " ))";
				ForEachOnlineFractionMember(id, (ExtPlayer foreachPlayer) =>
				{
					NAPI.Chat.SendChatMessageToPlayer(foreachPlayer, msgSender);
				});
				NeptuneEvo.Core.GameLog.AddInfo($"(FBChat({id})) player({characterData.UUID}) {message}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("fractionChatOOC Exception: " + ex.ToString());
		}
	}

	public static void govFractionChat(ExtPlayer player, string message)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Dep) || player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			int id = fractionMemberData.Id;
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else
			{
				if (characterData.DemorganTime >= 1 || !GovIds.Contains(id))
				{
					return;
				}
				string msgSender = "!{#B8962E}[" + GovTags[id] + "] " + GetFractionRankName(id, fractionMemberData.Rank) + " " + player.Name.ToString().Replace('_', ' ') + " (" + player.Value + "): " + Commands.RainbowExploit(message);
				RunFractionBroadcastOnMain(() =>
				{
					foreach (int govId in GovIds)
					{
						ForEachOnlineFractionMember(govId, (ExtPlayer foreachPlayer) =>
						{
							NAPI.Chat.SendChatMessageToPlayer(foreachPlayer, msgSender);
						});
					}
				});
				NeptuneEvo.Core.GameLog.FracLog(id, characterData.UUID, -1, player.Name, "-1", "dep(" + message + ")");
				NeptuneEvo.Core.GameLog.AddInfo($"(DChat) player({characterData.UUID}) {message}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("govFractionChat Exception: " + ex.ToString());
		}
	}

	public static int FractionMembersCount(int fracId)
	{
		try
		{
			if (!AllMembers.TryGetValue(fracId, out List<FractionMemberData> value) || value == null)
			{
				return 0;
			}
			int num = 0;
			lock (value)
			{
				for (int i = 0; i < value.Count; i++)
				{
					FractionMemberData fractionMemberData = value[i];
					if (fractionMemberData != null && fractionMemberData.PlayerId >= 0 && PlayerLookup.GetPlayerByID(fractionMemberData.PlayerId) != null)
					{
						num++;
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("countOfFractionMembers Exception: " + ex.ToString());
			return 0;
		}
	}

	public static int FractionMembersCount(int[] fracsId)
	{
		try
		{
			int num = 0;
			foreach (int fracId in fracsId)
			{
				num += FractionMembersCount(fracId);
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("countOfFractionMembers Exception: " + ex.ToString());
			return 0;
		}
	}

	public static string? GetName(int fracId)
	{
		try
		{
			if (!FractionNames.ContainsKey(fracId))
			{
				return null;
			}
			return FractionNames[fracId];
		}
		catch (Exception ex)
		{
			Log.Write("getName Exception: " + ex.ToString());
			return null;
		}
	}

	public static string GetShortName(int fracId)
	{
		if (FractionTags.TryGetValue(fracId, out string value) && !string.IsNullOrWhiteSpace(value))
		{
			return value;
		}
		if (GovTags.TryGetValue(fracId, out string value2) && !string.IsNullOrWhiteSpace(value2))
		{
			return value2;
		}
		return GetName(fracId) ?? "";
	}

	public static void AcceptCallFractionMemberDialog(ExtPlayer player, int fracId)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				AcceptCallFractionMemberDialog(player, fracId);
			}, "AcceptCallFractionMemberDialog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1391);
		}
		else
		{
			if (!Main.SafeEntityExists(player))
			{
				return;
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
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (sessionData.IsCalledGovMember == 2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CallGov15sec), 3000);
				}
				else
				{
					if (Main.IHaveDemorgan(player, withsmg: true))
					{
						return;
					}
					string text = ((characterData.Sim == -1) ? "" : characterData.Sim.ToString());
					sendFractionMessage(fracId, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.PlayerCallGov, player.Name, player.Value) + " " + text, inChat: true);
					EventSys.SendCoolMsg(player, "Успешно", "Вызов сотрудника", LangFunc.GetText(LangType.Ru, DataName.PlayerSucCallGov) ?? "", "", 10000);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 51);
					sessionData.IsCalledGovMember = 2;
					int playerId = player.Value;
					int gen = player.SessionData?.SessionGeneration ?? 0;
					bool requireGen = player.SessionData != null;
					Timers.StartOnce(60000, () =>
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
								{
									SessionData sessionData2 = player2.GetSessionData();
									if (player2.IsCharacterData() && sessionData2 != null && sessionData2.IsCalledGovMember == 2)
									{
										sessionData2.IsCalledGovMember = 1;
									}
								}
							}
							catch (Exception ex2)
							{
								Log.Write("AcceptCallFractionMemberDialog Task Exception: " + ex2.ToString());
							}
						}, "AcceptCallFractionMemberDialog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1435);
					}, isnapitask: true, "AcceptCallFractionMemberDialog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1435);
				}
			}
			catch (Exception ex)
			{
				Log.Write("AcceptCallFractionMemberDialog Exception: " + ex.ToString());
			}
		}
	}

	public static void ForEachOnlineFractionMember(int fracid, Action<ExtPlayer> action)
	{
		if (action == null)
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				ForEachOnlineFractionMember(fracid, action);
			}, "ForEachOnlineFractionMember", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1464);
		}
		else
		{
			if (!AllMembers.TryGetValue(fracid, out List<FractionMemberData> value) || value == null)
			{
				return;
			}
			FractionMemberData[] array;
			lock (value)
			{
				array = value.ToArray();
			}
			for (int num = 0; num < array.Length; num++)
			{
				try
				{
					FractionMemberData fractionMemberData = array[num];
					if (fractionMemberData != null && fractionMemberData.PlayerId >= 0)
					{
						ExtPlayer playerByID = PlayerLookup.GetPlayerByID(fractionMemberData.PlayerId);
						if (!(playerByID == null) && Main.SafeEntityExists(playerByID))
						{
							action(playerByID);
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ForEachOnlineFractionMember Exception: {arg}");
				}
			}
		}
	}

	internal static void RunFractionBroadcastOnMain(Action broadcast)
	{
		if (broadcast != null)
		{
			if (Trigger.IsOnMainThread)
			{
				broadcast();
			}
			else
			{
				Trigger.SetMainTask(broadcast, "RunFractionBroadcastOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1496);
			}
		}
	}

	public static void sendFractionMessage(int fracid, string message, bool inChat = false)
	{
		try
		{
			if (inChat)
			{
				ForEachOnlineFractionMember(fracid, (ExtPlayer foreachPlayer) =>
				{
					Trigger.SendChatMessage(foreachPlayer, message);
				});
			}
			else
			{
				ForEachOnlineFractionMember(fracid, (ExtPlayer foreachPlayer) =>
				{
					Notify.Send(foreachPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, message, 3000);
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendFractionMessage Exception: " + ex.ToString());
		}
	}

	public static void SendCoolFractionMsg(int fracid, string subTitle, string title, string desc, string image, ushort timeWait)
	{
		try
		{
			ForEachOnlineFractionMember(fracid, (ExtPlayer foreachPlayer) =>
			{
				ClientEvents.hud_event_cool(foreachPlayer, subTitle, title, desc, image, timeWait, "");
			});
		}
		catch (Exception ex)
		{
			Log.Write("sendFractionCoolMessage Exception: " + ex.ToString());
		}
	}

	public static void SendCoolOrganizationMsg(int orgId, string subTitle, string title, string desc, string image, ushort timeWait)
	{
		try
		{
			foreach (ExtPlayer item in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(orgId))
			{
				ClientEvents.hud_event_cool(item, subTitle, title, desc, image, timeWait, "");
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendFractionCoolMessage Exception: " + ex.ToString());
		}
	}

	public static void sendOrganizationMessage(int orgId, string message, bool inChat = false)
	{
		try
		{
			if (inChat)
			{
				foreach (ExtPlayer item in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(orgId))
				{
					Trigger.SendChatMessage(item, message);
				}
				return;
			}
			foreach (ExtPlayer item2 in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(orgId))
			{
				Notify.Send(item2, NotifyType.Warning, NotifyPosition.BottomCenter, message, 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendOrganizationMessage Exception: " + ex.ToString());
		}
	}

	public static void sendFractionPictureNotification(int fracid, string sender, string submessage, string message, string pic)
	{
		try
		{
			ForEachOnlineFractionMember(fracid, (ExtPlayer foreachPlayer) =>
			{
				NAPI.Notification.SendPictureNotificationToPlayer(foreachPlayer, message, pic, 0, 0, sender, submessage);
			});
		}
		catch (Exception ex)
		{
			Log.Write("sendFractionPictureNotification Exception: " + ex.ToString());
		}
	}

	public static bool canGetWeapon(ExtPlayer player, string weapon, bool notify = true)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			FractionData fractionData = GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				if (!CraftAccessService.CanCraftItem(player, fractionData, fractionMemberData.Rank, weapon))
				{
					if (notify)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
					}
					return false;
				}
				return true;
			}
			int id = fractionMemberData.Id;
			int num = 100;
			if (Configs.FractionWeapons.TryGetValue(id, out Dictionary<string, int> value) && value.TryGetValue(weapon, out var value2))
			{
				num = value2;
			}
			if (fractionMemberData.Rank < num)
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
				}
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("canGetWeapon Exception: " + ex.ToString());
			return false;
		}
	}

	public static void SetSkin(ExtPlayer player)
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
			if (sessionData.WorkData.OnDutyName != string.Empty)
			{
				if (!FractionClothingSets.SetPlayerFactionClothingSet(player, player.GetFractionId(), sessionData.WorkData.OnDutyName, characterData.Gender, isDutySet: true))
				{
					sessionData.WorkData.OnDuty = false;
					sessionData.WorkData.OnDutyName = string.Empty;
				}
			}
			else
			{
				sessionData.WorkData.OnDuty = false;
				sessionData.WorkData.OnDutyName = string.Empty;
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetSkin Exception: " + ex.ToString());
		}
	}

	public static string GetFractionRankName(int fractionId, int fracRank)
	{
		FractionData fractionData = GetFractionData(fractionId);
		if (fractionData != null && fractionData.Ranks.ContainsKey(fracRank))
		{
			return fractionData.Ranks[fracRank].Name;
		}
		return "";
	}

	private static string GetDepartmentTag(int fractionId, int departmentId)
	{
		FractionData fractionData = GetFractionData(fractionId);
		if (fractionData != null && departmentId > 0 && fractionData.Departments.ContainsKey(departmentId))
		{
			return "[" + fractionData.Departments[departmentId].Name + "]";
		}
		return "";
	}

	private static bool IsAtMedicalWarehouse(ExtPlayer player, int fractionId)
	{
		if (!Main.SafeEntityExists(player) || player.Dimension != 0)
		{
			return false;
		}
		Vector3 position = player.Position;
		return fractionId switch
		{
			7 => position.DistanceTo(Police.GunsPosition) < 5f || position.DistanceTo(Police.StockNpcPosition) < 5f, 
			18 => position.DistanceTo(Sheriff.FirstGunsPosition) < 5f, 
			9 => position.DistanceTo(Fbi.fbiCheckpoints[10]) < 5f, 
			6 => position.DistanceTo(Cityhall.GiveGunPosition) < 5f, 
			14 => position.DistanceTo(Army.ArmyCheckpoints[0]) < 5f, 
			8 => position.DistanceTo(Ems.emsCheckpoints[3]) < 5f, 
			15 => position.DistanceTo(LsNewsSystem.LSNewsCoords[1]) < 5f, 
			_ => false, 
		};
	}

	private static void GrantMedicalWarehouseItem(ExtPlayer player, int index, int count)
	{
		FractionData stock = player.GetFractionData();
		CharacterData characterData = player.GetCharacterData();
		if (stock == null || characterData == null || count < 1 || count > 100 || !IssueCatalogService.GetFractionIssueMenuIds(stock.Id).Contains(index) || !player.IsFractionAccess((index == 1105) ? RankToAccess.TakeStock : RankToAccess.TakeMedkits))
		{
			return;
		}
		if (!IsAtMedicalWarehouse(player, stock.Id))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFarFromVidacha), 3000);
			return;
		}
		if (!stock.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
			return;
		}
		ItemId item = (ItemId)FractionDataMats[index].ItemId;
		if (canGetWeapon(player, item.ToString()))
		{
			int uuid = characterData.UUID;
			string playerName = player.GetName();
			int num = checked(GetFractionIssueMaterialsCost(index) * count);
			string data = ((item == ItemId.defibrillator) ? MedicalItemService.GetInitialDefibrillatorCharges(item).ToString() : "");
			WarehouseItemGrant.Start(player, stock, item, data, (index == 1105) ? num : 0, (index != 1105) ? num : 0, () =>
			{
				NeptuneEvo.Core.GameLog.Stock(stock.Id, uuid, playerName, item.ToString(), count, "out");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, (index == 1105) ? FractionLogsType.TakeStock : FractionLogsType.TakeMedkits, $"Взял {NeptuneEvo.Chars.Repository.ItemsInfo[item].Name} x{count}");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы получили {NeptuneEvo.Chars.Repository.ItemsInfo[item].Name} x{count}", 3000);
			}, count);
		}
	}

	public static void OpenFractionSM(ExtPlayer player, string type)
	{
		bool flag;
		switch (type)
		{
		case "polic":
		case "vagos":
		case "fbi":
		case "gov":
		case "ballas":
		case "bloods":
		case "army":
		case "medical":
		case "families":
		case "marabunta":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag && MajesticCrafts.Applies(player.GetFractionId()))
		{
			QuickSetService.Open(player);
			return;
		}
		if (type == "medical" && !Trigger.IsOnMainThread)
		{
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2))
				{
					OpenFractionSM(player2, type);
				}
			}, "OpenFractionSM", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 1894);
			return;
		}
		try
		{
			if (!player.IsCharacterData() || FractionDataMats.Count == 0)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			List<int> list = IssueCatalogService.GetFractionIssueMenuIds(fractionId);
			if (type == "medical")
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null || !list.Contains(1102) || !fractionData.IsOpenStock || !player.IsFractionAccess(RankToAccess.TakeMedkits) || !IsAtMedicalWarehouse(player, fractionId))
				{
					return;
				}
			}
			if (list.Count == 0)
			{
				switch (type)
				{
				case "families":
				case "ballas":
				case "marabunta":
				case "vagos":
				case "bloods":
					OpenGunCraftMenu(player);
					return;
				}
			}
			string a = "";
			string a2 = "";
			switch (type)
			{
			case "medical":
				a = "Медицинские принадлежности";
				a2 = "inv-item-medical-kit";
				list = IssueCatalogService.GetFractionIssueMenuIds("medical");
				break;
			case "fbi":
				a = "Выдача оружия";
				a2 = "sm-icon-logo-fib";
				if (list.Count == 0)
				{
					list = IssueCatalogService.GetFractionIssueMenuIds("fbi");
				}
				break;
			case "gov":
				a = "Выдача оружия";
				a2 = "sm-icon-logo-gov";
				if (list.Count == 0)
				{
					list = IssueCatalogService.GetFractionIssueMenuIds("gov");
				}
				break;
			case "polic":
				a = "Выдача оружия";
				a2 = "sm-icon-logo-polic";
				if (list.Count == 0)
				{
					list = IssueCatalogService.GetFractionIssueMenuIds("polic");
				}
				break;
			case "army":
				a = "Выдача оружия";
				a2 = "sm-icon-logo-army";
				if (list.Count == 0)
				{
					list = IssueCatalogService.GetFractionIssueMenuIds("army");
				}
				break;
			case "vagos":
			case "ballas":
			case "bloods":
			case "families":
			case "marabunta":
				OpenGunCraftMenu(player);
				return;
			case "gang":
				a = "Выдача миссии";
				a2 = "sm-icon-logo-gang";
				list = new List<int> { 27, 28, 101 };
				break;
			case "mafia":
				a = "Выдача миссии";
				a2 = "sm-icon-mafia";
				list = new List<int> { 29, 30, 31 };
				break;
			case "biker":
				a = "Выдача оружия";
				a2 = "sm-icon-logo-fib";
				list = new List<int> { 29, 30, 31 };
				break;
			}
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				return;
			}
			List<FracMatsData> list2 = new List<FracMatsData>();
			foreach (int item in list)
			{
				if (!FractionDataMats.TryGetValue(item, out FracMatsData value))
				{
					continue;
				}
				int fractionIssueMaterialsCost = GetFractionIssueMaterialsCost(item);
				string materialsCostText = null;
				if (item == 19 || item == 20 || item == 21 || item == 23 || item == 24)
				{
					materialsCostText = "1 мат. за 5 патр.";
				}
				else if (item == 32)
				{
					materialsCostText = "1 аптечка со склада";
				}
				else if ((uint)(item - 1102) <= 2u)
				{
					materialsCostText = $"{fractionIssueMaterialsCost} аптечек со склада";
				}
				else
				{
					switch (item)
					{
					case 105:
						materialsCostText = $"{fractionIssueMaterialsCost} технических материалов";
						break;
					case 96:
						materialsCostText = $"{matsForPoliceDrone} мат.";
						break;
					}
				}
				list2.Add(new FracMatsData(value.Id, value.Name, value.Icon, value.Price, value.ItemId, fractionIssueMaterialsCost, materialsCostText));
			}
			ClientEvents.client_sm_open(player, a, a2, EventJson.Of(list2.Select((FracMatsData d) => new ClientsmOpenShopA0Item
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
			Log.Write("OpenFractionSM Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.sm.crimeMission")]
	public static void CallbackCrimeMission(ExtPlayer player, int kind, int itemIndex)
	{
		try
		{
			if (!InboundArgs.server_sm_crimeMissionArgs.TryParse(new object[2] { kind, itemIndex }, out var dto, out var _))
			{
				return;
			}
			kind = dto.A0;
			itemIndex = dto.A1;
			if (player.IsCharacterData())
			{
				switch (kind)
				{
				case 8:
					CarDelivery.Event_gangMission(player, itemIndex);
					break;
				case 9:
				case 10:
					CarDelivery.Event_mafiaMission(player, itemIndex);
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CallbackCrimeMission Exception: {arg}");
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	[CustomEvent("server.sm.fraction")]
	public static void callback_policeGuns(ExtPlayer player, int index, int count = 1)
	{
		if (!InboundArgs.server_sm_fractionArgs.TryParse(new object[2] { index, count }, out var dto, out var _))
		{
			BusinessManager.UnlockSmBuy(player);
			return;
		}
		index = dto.A0;
		count = dto.A1;
		try
		{
			if (player.GetSessionData() == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!EconomyInputValidation.IsPositiveAmount(count, 5000))
			{
				count = 1;
			}
			if (Thread.CurrentThread.Name == "Main")
			{
				bool flag = player.Position.DistanceTo(Police.GunsPosition) >= 5f && player.Position.DistanceTo(Police.StockNpcPosition) >= 5f && player.Position.DistanceTo(Fbi.fbiCheckpoints[10]) >= 5f && player.Position.DistanceTo(Cityhall.GiveGunPosition) >= 5f && player.Position.DistanceTo(Army.ArmyCheckpoints[0]) >= 5f && player.Position.DistanceTo(Sheriff.FirstGunsPosition) >= 5f && (index < 27 || (index > 31 && index != 101));
				if (flag)
				{
					bool flag2 = (uint)(index - 102) <= 4u;
					flag = !flag2;
				}
				if (flag)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFarFromVidacha), 3000);
					return;
				}
				int hopIndex = index;
				int hopCount = count;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await callback_policeGunsAsync(live, hopIndex, hopCount).ConfigureAwait(continueOnCapturedContext: false);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "callback_policeGuns", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2100) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				callback_policeGunsAsync(player, index, count).GetAwaiter().GetResult();
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_policeGuns Exception: " + ex.ToString());
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	private static async Task callback_policeGunsAsync(ExtPlayer player, int index, int count)
	{
		try
		{
			FractionData craftStock = player.GetFractionData();
			if (craftStock != null && MajesticCrafts.Applies(craftStock.Id) && index != 25)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Enum.TryParse<ItemId>(IssueCatalogService.IndexToAccessKey(index), out var result))
					{
						CraftingManager.StartMajesticCraft(player, craftStock, result, count);
					}
					else
					{
						CraftingManager.NotifyResult(player, success: false, "Используйте актуальное меню крафта на складе.");
					}
				}, "callback_policeGunsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2130).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			int num = index;
			if ((uint)(num - 1102) <= 3u)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					GrantMedicalWarehouseItem(player, index, count);
				}, "callback_policeGunsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2141).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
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
			if (!EconomyInputValidation.IsPositiveAmount(count, 5000))
			{
				count = 1;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			sessionData.ActiveIndex = index;
			string text = player.GetName();
			if (string.IsNullOrEmpty(text))
			{
				text = sessionData.Name ?? "";
			}
			switch (index)
			{
			case 99:
			{
				if (!canGetWeapon(player, "Armor"))
				{
					break;
				}
				if (!BodyArmorCatalog.FractionCanCraftLightService(fractionData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
					break;
				}
				if (fractionData.Materials < matsForArmorLight)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
					break;
				}
				fractionData.Materials -= matsForArmorLight;
				fractionData.UpdateLabel();
				int lightUuid = characterData.UUID;
				int lightFracId = fractionData.Id;
				string lightName = text;
				if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{lightUuid}", "inventory", ItemId.BodyArmorLightService, 1, BodyArmorSerial.ForFractionWarehouse(lightFracId, 50)).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
				{
					fractionData.Materials += matsForArmorLight;
					fractionData.UpdateLabel();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GetBronik), 3000);
				NeptuneEvo.Core.GameLog.Stock(lightFracId, lightUuid, lightName, "armor_light", 1, "out");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.VzyalBron));
				if (lightFracId == 7 || lightFracId == 18 || lightFracId == 6 || lightFracId == 14 || lightFracId == 9)
				{
					sendFractionMessage(lightFracId, LangFunc.GetText(LangType.Ru, DataName.FTakenBronik, lightName, player.Value), inChat: true);
				}
				break;
			}
			case 33:
			{
				if (!canGetWeapon(player, "Armor"))
				{
					break;
				}
				if (!BodyArmorCatalog.FractionCanCraftHeavyService(fractionData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
					break;
				}
				if (fractionData.Materials < matsForArmor)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
					break;
				}
				fractionData.Materials -= matsForArmor;
				fractionData.UpdateLabel();
				int heavyUuid = characterData.UUID;
				int heavyFracId = fractionData.Id;
				string heavyName = text;
				if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{heavyUuid}", "inventory", ItemId.BodyArmorHeavyService, 1, BodyArmorSerial.ForFractionWarehouse(heavyFracId, 100, 100)).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
				{
					fractionData.Materials += matsForArmor;
					fractionData.UpdateLabel();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GetBronik), 3000);
				NeptuneEvo.Core.GameLog.Stock(heavyFracId, heavyUuid, heavyName, "armor_heavy", 1, "out");
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.VzyalBron));
				if (heavyFracId == 7 || heavyFracId == 18 || heavyFracId == 6 || heavyFracId == 14 || heavyFracId == 9)
				{
					sendFractionMessage(heavyFracId, LangFunc.GetText(LangType.Ru, DataName.FTakenBronik, heavyName, player.Value), inChat: true);
				}
				break;
			}
			case 100:
			{
				if (!canGetWeapon(player, "Armor"))
				{
					break;
				}
				if (!BodyArmorCatalog.FractionCanCraftHeavyService(fractionData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
					break;
				}
				int num2 = matsForArmorPlate * count;
				if (fractionData.Materials < num2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
				}
				else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.ArmorPlate, count) == 0)
				{
					if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.ArmorPlate, count) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData.Materials -= num2;
					fractionData.UpdateLabel();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotArmorPlate), 3000);
					NeptuneEvo.Core.GameLog.Stock(fractionData.Id, characterData.UUID, text, "armor_plate", count, "out");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.VzyalArmorPlate));
				}
				break;
			}
			case 32:
				if (!canGetWeapon(player, "Medkits"))
				{
					break;
				}
				if (fractionData.MedKits < count)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoAptekas), 3000);
				}
				else
				{
					if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit, count) != 0)
					{
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit, count) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData.MedKits -= count;
					fractionData.UpdateLabel();
					NeptuneEvo.Core.GameLog.Stock(fractionData.Id, characterData.UUID, text, "medkit", count, "out");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GotApteka), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMedkits, LangFunc.GetText(LangType.Ru, DataName.GetApteka));
					if (fractionData.Id == 7 || fractionData.Id == 18 || fractionData.Id == 6 || fractionData.Id == 14 || fractionData.Id == 9)
					{
						sendFractionMessage(fractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakeApteka, text, player.Value), inChat: true);
					}
				}
				break;
			case 96:
				if (canGetWeapon(player, "PoliceDrone"))
				{
					if (fractionData.Materials < matsForPoliceDrone)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.PoliceDrone) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					fractionData.Materials -= matsForPoliceDrone;
					fractionData.UpdateLabel();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PoliceDrone].Name), 3000);
					NeptuneEvo.Core.GameLog.Stock(fractionData.Id, characterData.UUID, text, "PoliceDrone", 1, "out");
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, "Взял " + NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.PoliceDrone].Name);
				}
				break;
			case 25:
				if (canGetWeapon(player, "FIBB"))
				{
					string text2 = (characterData.Gender ? "128_0_true" : "98_0_false");
					if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Jewelry, text2) != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyHaveBadge), 3000);
						break;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Jewelry, 1, text2) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						break;
					}
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeSpecial, LangFunc.GetText(LangType.Ru, DataName.GetNewBadge));
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotFibBadge), 3000);
				}
				break;
			case 27:
				CarDelivery.Event_gangMission(player, index - 27);
				break;
			case 28:
				HouseRobbery.StartHouseRobberyMission(player);
				break;
			case 101:
				GangHitman.TryStartContract(player);
				break;
			case 29:
			case 30:
			case 31:
				CarDelivery.Event_mafiaMission(player, index - 29);
				break;
			case 19:
				if (canGetWeapon(player, "PistolAmmo"))
				{
					giveAmmo(player, ItemId.PistolAmmo, count);
				}
				break;
			case 20:
				if (canGetWeapon(player, "ShotgunsAmmo"))
				{
					giveAmmo(player, ItemId.ShotgunsAmmo, count);
				}
				break;
			case 21:
				if (canGetWeapon(player, "SMGAmmo"))
				{
					giveAmmo(player, ItemId.SMGAmmo, count);
				}
				break;
			case 23:
				if (canGetWeapon(player, "RiflesAmmo"))
				{
					giveAmmo(player, ItemId.RiflesAmmo, count);
				}
				break;
			case 24:
				if (canGetWeapon(player, "SniperAmmo"))
				{
					giveAmmo(player, ItemId.SniperAmmo, count);
				}
				break;
			case 18:
				giveGun(player, WeaponRepository.Hash.CombatMG, "CombatMG");
				break;
			case 8:
				giveGun(player, WeaponRepository.Hash.Nightstick, "Nightstick");
				break;
			case 9:
				giveGun(player, WeaponRepository.Hash.StunGun, "StunGun");
				break;
			case 44:
				giveGun(player, WeaponRepository.Hash.PistolMk2, "PistolMk2");
				break;
			case 10:
				giveGun(player, WeaponRepository.Hash.CombatPistol, "CombatPistol");
				break;
			case 37:
				giveGun(player, WeaponRepository.Hash.Pistol50, "Pistol50");
				break;
			case 35:
				giveGun(player, WeaponRepository.Hash.HeavyPistol, "HeavyPistol");
				break;
			case 11:
				giveGun(player, WeaponRepository.Hash.SMG, "SMG");
				break;
			case 58:
				giveGun(player, WeaponRepository.Hash.AssaultSMG, "AssaultSMG");
				break;
			case 13:
				giveGun(player, WeaponRepository.Hash.CombatPDW, "CombatPDW");
				break;
			case 16:
				giveGun(player, WeaponRepository.Hash.AdvancedRifle, "AdvancedRifle");
				break;
			case 14:
				giveGun(player, WeaponRepository.Hash.CarbineRifle, "CarbineRifle");
				break;
			case 55:
				giveGun(player, WeaponRepository.Hash.APPistol, "APPistol");
				break;
			case 56:
				giveGun(player, WeaponRepository.Hash.GrenadeLauncherSmoke, "GrenadeLauncherSmoke");
				break;
			case 49:
				giveGun(player, WeaponRepository.Hash.PumpShotgunMk2, "PumpShotgunMk2");
				break;
			case 48:
				giveGun(player, WeaponRepository.Hash.SawnOffShotgun, "SawnOffShotgun");
				break;
			case 57:
				giveGun(player, WeaponRepository.Hash.AssaultShotgun, "AssaultShotgun");
				break;
			case 50:
				giveGun(player, WeaponRepository.Hash.SweeperShotgun, "SweeperShotgun");
				break;
			case 60:
				giveGun(player, WeaponRepository.Hash.CombatMGMk2, "CombatMGMk2");
				break;
			case 61:
				giveGun(player, WeaponRepository.Hash.CarbineRifleMk2, "CarbineRifleMk2");
				break;
			case 62:
				giveGun(player, WeaponRepository.Hash.BullpupRifleMk2, "BullpupRifleMk2");
				break;
			case 15:
				giveGun(player, WeaponRepository.Hash.HeavySniper, "HeavySniper");
				break;
			case 63:
				giveGun(player, WeaponRepository.Hash.MarksmanRifleMk2, "MarksmanRifleMk2");
				break;
			case 34:
				giveGun(player, WeaponRepository.Hash.CeramicPistol, "CeramicPistol");
				break;
			case 64:
				giveGun(player, WeaponRepository.Hash.HeavyShotgun, "HeavyShotgun");
				break;
			case 65:
				giveGun(player, WeaponRepository.Hash.BullpupShotgun, "BullpupShotgun");
				break;
			case 54:
				giveGun(player, WeaponRepository.Hash.BullpupRifle, "BullpupRifle");
				break;
			case 66:
				giveGun(player, WeaponRepository.Hash.SpecialCarbine, "SpecialCarbine");
				break;
			case 67:
				giveGun(player, WeaponRepository.Hash.SpecialCarbineMk2, "SpecialCarbineMk2");
				break;
			case 68:
				giveGun(player, WeaponRepository.Hash.SniperRifle, "SniperRifle");
				break;
			case 95:
				giveGun(player, WeaponRepository.Hash.HeavyRifle, "HeavyRifle");
				break;
			case 82:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Konus, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Konus].Name), 3000);
				break;
			case 83:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Konuss, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Konuss].Name), 3000);
				break;
			case 84:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Otboynik1, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Otboynik1].Name), 3000);
				break;
			case 85:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Otboynik2, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Otboynik2].Name), 3000);
				break;
			case 86:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Dontcross, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Dontcross].Name), 3000);
				break;
			case 87:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Stop, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Stop].Name), 3000);
				break;
			case 88:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.NetProezda, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.NetProezda].Name), 3000);
				break;
			case 89:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Kpp, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Kpp].Name), 3000);
				break;
			case 90:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Zabor1, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Zabor1].Name), 3000);
				break;
			case 91:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Zabor2, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Zabor2].Name), 3000);
				break;
			case 92:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Airlight, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Airlight].Name), 3000);
				break;
			case 93:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.CctvSpeedCamera, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.CctvSpeedCamera].Name), 3000);
				break;
			case 94:
				if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Camera2, 1, "0") == -1)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Camera1].Name), 3000);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_policeGuns Exception: " + ex.ToString());
		}
		finally
		{
			BusinessManager.UnlockSmBuy(player);
		}
	}

	public static void giveGun(ExtPlayer player, WeaponRepository.Hash gun, string weaponstr)
	{
		FractionData fractionData = player.GetFractionData();
		if (fractionData != null && MajesticCrafts.Applies(fractionData.Id))
		{
			if (Enum.TryParse<ItemId>(gun.ToString(), out var result))
			{
				CraftingManager.StartMajesticCraft(player, fractionData, result, 1);
			}
			return;
		}
		try
		{
			if (Thread.CurrentThread.Name != "Main")
			{
				Trigger.SetMainTask(() =>
				{
					giveGun(player, gun, weaponstr);
				}, "giveGun", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2610);
			}
			else
			{
				if (!Main.SafeEntityExists(player))
				{
					return;
				}
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					return;
				}
				FractionData fractionData2 = GetFractionData(fractionMemberData.Id);
				if (fractionData2 == null)
				{
					return;
				}
				if (player.HasData("GET_" + gun) && DateTime.Now < player.GetData<DateTime>("GET_" + gun))
				{
					long num = player.GetData<DateTime>("GET_" + gun).Ticks - DateTime.Now.Ticks;
					if (num > 0)
					{
						DateTime dateTime = new DateTime(num);
						if (dateTime.Hour >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanTakeGun1h, gun.ToString(), dateTime.Hour, dateTime.Minute, dateTime.Second), 5000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanTakeGun, gun.ToString(), dateTime.Minute, dateTime.Second), 5000);
						}
					}
					return;
				}
				int id = fractionMemberData.Id;
				if (!canGetWeapon(player, weaponstr))
				{
					return;
				}
				object result2;
				if (!Configs.FractionWeapons.TryGetValue(id, out Dictionary<string, int> value) || !value.ContainsKey(weaponstr))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorDostupWeapon), 3000);
				}
				else if (fractionData2.Materials < matsForGun[gun])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
				}
				else if (Enum.TryParse(typeof(ItemId), gun.ToString(), ignoreCase: true, out result2) && result2 is ItemId)
				{
					ItemId wType = (ItemId)result2;
					string serial = WeaponRepository.GetSerial(isFraction: true, fractionMemberData.Id);
					string playerName = player.GetName();
					if (string.IsNullOrEmpty(playerName))
					{
						playerName = player.GetSessionData()?.Name ?? "";
					}
					int playerId = player.Value;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await GiveGunOffMainAsync(live, gun, weaponstr, wType, serial, playerName, playerId).ConfigureAwait(continueOnCapturedContext: false);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "giveGun", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2656) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveGun Exception: " + ex.ToString());
		}
	}

	private static async Task GiveGunOffMainAsync(ExtPlayer player, WeaponRepository.Hash gun, string weaponstr, ItemId wType, string serial, string playerName, int playerId)
	{
		try
		{
			if (Trigger.IsRageMainThread)
			{
				await Task.Factory.StartNew(() => GiveGunOffMainAsync(player, gun, weaponstr, wType, serial, playerName, playerId), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap().ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			FractionData fractionData = GetFractionData(memberFractionData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (fractionData.Materials < matsForGun[gun])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
				return;
			}
			int progressGeneration = await Trigger.RunOnMainThreadAsync(() => player.GetSessionData()?.SessionGeneration ?? 0, "GiveGunOffMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2700).ConfigureAwait(continueOnCapturedContext: false);
			if (await WeaponRepository.GiveWeaponAsync(player, wType, serial).ConfigureAwait(continueOnCapturedContext: false) == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			fractionData.Materials -= matsForGun[gun];
			fractionData.UpdateLabel();
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.YouVzyalItem, gun.ToString(), serial));
			int num = 5;
			if (memberFractionData.Id == 7 || memberFractionData.Id == 18)
			{
				num = 10;
			}
			DateTime cooldownUntil = DateTime.Now.AddMinutes(num);
			string cooldownKey = "GET_" + gun;
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(player))
				{
					player.SetData(cooldownKey, cooldownUntil);
				}
			}, "GiveGunOffMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2714);
			NeptuneEvo.Core.GameLog.Stock(memberFractionData.Id, player.GetUUID(), playerName, gun.ToString() + "(" + serial + ")", 1, "out");
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, progressGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == memberFractionData.UUID && player2.GetFractionId() == memberFractionData.Id)
				{
					NeptuneEvo.Fractions.Progress.Repository.Record(player2, "take_item", 1, "weapon:" + serial);
				}
			}, "GiveGunOffMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2721).ConfigureAwait(continueOnCapturedContext: false);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, wType.ToString()), 3000);
			if (memberFractionData.Id == 7 || memberFractionData.Id == 18 || memberFractionData.Id == 6 || memberFractionData.Id == 14 || memberFractionData.Id == 9)
			{
				sendFractionMessage(memberFractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakeGun, playerName, playerId, gun.ToString(), serial), inChat: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GiveGunOffMain Exception: " + ex.ToString());
		}
	}

	public static void giveAmmo(ExtPlayer player, ItemId ammoType, int ammo)
	{
		FractionData fractionData = player.GetFractionData();
		if (fractionData != null && MajesticCrafts.Applies(fractionData.Id))
		{
			CraftingManager.StartMajesticCraft(player, fractionData, ammoType, ammo);
			return;
		}
		try
		{
			if (player == null)
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				if (Main.SafeEntityExists(player))
				{
					string playerName = player.GetName();
					if (string.IsNullOrEmpty(playerName))
					{
						playerName = player.GetSessionData()?.Name ?? "";
					}
					int playerId = player.Value;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await GiveAmmoOffMainAsync(live, ammoType, ammo, playerName, playerId).ConfigureAwait(continueOnCapturedContext: false);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "giveAmmo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2760) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
			else
			{
				string playerName2 = player.GetSessionData()?.Name ?? "";
				int value = player.Value;
				GiveAmmoOffMainAsync(player, ammoType, ammo, playerName2, value).GetAwaiter().GetResult();
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveAmmo Exception: " + ex.ToString());
		}
	}

	private static async Task GiveAmmoOffMainAsync(ExtPlayer player, ItemId ammoType, int ammo, string playerName, int playerId)
	{
		try
		{
			if (Trigger.IsRageMainThread)
			{
				await Task.Factory.StartNew(() => GiveAmmoOffMainAsync(player, ammoType, ammo, playerName, playerId), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap().ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			FractionData fractionData = GetFractionData(memberFractionData.Id);
			if (fractionData == null)
			{
				return;
			}
			int requiredMats = (ammo + 4) / 5;
			if (fractionData.Materials < requiredMats)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseNoMats), 3000);
				return;
			}
			int uuid = player.GetUUID();
			string locationName = $"char_{uuid}";
			NeptuneEvo.Chars.Repository.EnsureLoaded(locationName);
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ammoType, ammo) != 0)
			{
				return;
			}
			int progressGeneration = await Trigger.RunOnMainThreadAsync(() => player.GetSessionData()?.SessionGeneration ?? 0, "GiveAmmoOffMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2815).ConfigureAwait(continueOnCapturedContext: false);
			if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, locationName, "inventory", ammoType, ammo).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			fractionData.Materials -= requiredMats;
			fractionData.UpdateLabel();
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMats, LangFunc.GetText(LangType.Ru, DataName.YouVzyalItem, NeptuneEvo.Chars.Repository.ItemsInfo[ammoType].Name, ammo));
			NeptuneEvo.Core.GameLog.Stock(memberFractionData.Id, uuid, playerName, ammoType.ToString(), 1, "out");
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, progressGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetFractionId() == memberFractionData.Id)
				{
					NeptuneEvo.Fractions.Progress.Repository.Record(player2, "take_item", 1, "legacy_ammo");
				}
			}, "GiveAmmoOffMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 2828).ConfigureAwait(continueOnCapturedContext: false);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGotItem, NeptuneEvo.Chars.Repository.ItemsInfo[ammoType].Name, ammo), 3000);
			if (memberFractionData.Id == 7 || memberFractionData.Id == 18 || memberFractionData.Id == 6 || memberFractionData.Id == 14 || memberFractionData.Id == 9)
			{
				sendFractionMessage(memberFractionData.Id, LangFunc.GetText(LangType.Ru, DataName.FTakeAmmo, playerName, playerId, NeptuneEvo.Chars.Repository.ItemsInfo[ammoType].Name, ammo), inChat: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveAmmo Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.takeFractionAmmo")]
	public static void TakeFractionAmmo(ExtPlayer player, int ammo)
	{
		if (!InboundArgs.server_takeFractionAmmoArgs.TryParse(new object[1] { ammo }, out var dto, out var _))
		{
			return;
		}
		ammo = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (!EconomyInputValidation.IsPositiveAmount(ammo, 5000))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IncrorectInput), 3000);
			}
			else if (ammo >= 1)
			{
				switch (sessionData.ActiveIndex)
				{
				case 19:
					if (canGetWeapon(player, "PistolAmmo"))
					{
						giveAmmo(player, ItemId.PistolAmmo, ammo);
					}
					break;
				case 20:
					if (canGetWeapon(player, "ShotgunsAmmo"))
					{
						giveAmmo(player, ItemId.ShotgunsAmmo, ammo);
					}
					break;
				case 21:
					if (canGetWeapon(player, "SMGAmmo"))
					{
						giveAmmo(player, ItemId.SMGAmmo, ammo);
					}
					break;
				case 23:
					if (canGetWeapon(player, "RiflesAmmo"))
					{
						giveAmmo(player, ItemId.RiflesAmmo, ammo);
					}
					break;
				case 24:
					if (canGetWeapon(player, "SniperAmmo"))
					{
						giveAmmo(player, ItemId.SniperAmmo, ammo);
					}
					break;
				case 22:
					break;
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IncrorectInput), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("enterInterier Exception: " + ex.ToString());
		}
	}

	private static List<List<string>>? GetGunCraftSourceLists(ExtPlayer player, int fracId)
	{
		if (!FractionTypes.TryGetValue(fracId, out var value))
		{
			return null;
		}
		switch (value)
		{
		case FractionsType.None:
		case FractionsType.Gov:
			if (value == FractionsType.None)
			{
				if (!player.IsOrganizationMemberData())
				{
					return null;
				}
				return organizationsGuns.Select((List<string> g) => g.ToList()).ToList();
			}
			return govCraft.Select((List<string> g) => g.ToList()).ToList();
		case FractionsType.Bikers:
			return bikersGuns.Select((List<string> g) => g.ToList()).ToList();
		case FractionsType.Nongov:
			return nongovGuns.Select((List<string> g) => g.ToList()).ToList();
		case FractionsType.Gangs:
			return gangGuns.Select((List<string> g) => g.ToList()).ToList();
		case FractionsType.Mafia:
			return mafiaGuns.Select((List<string> g) => g.ToList()).ToList();
		default:
			return null;
		}
	}

	private static List<List<string>>? BuildGunCraftLists(ExtPlayer player, int fracId, bool useOrgCraftGate)
	{
		List<List<string>> gunCraftSourceLists = GetGunCraftSourceLists(player, fracId);
		if (gunCraftSourceLists == null)
		{
			return null;
		}
		List<List<string>> list = new List<List<string>>();
		for (int i = 0; i < gunCraftSourceLists.Count; i++)
		{
			List<string> list2 = new List<string>();
			foreach (string item in gunCraftSourceLists[i])
			{
				if (!Enum.TryParse(typeof(ItemId), item, ignoreCase: true, out object result) || !(result is ItemId key))
				{
					continue;
				}
				if (useOrgCraftGate)
				{
					OrganizationData organizationData = player.GetOrganizationData();
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationData == null || organizationMemberData == null || !CraftAccessService.CanCraftItem(player, organizationData, organizationMemberData.Rank, item))
					{
						continue;
					}
				}
				else
				{
					FractionData fractionData = player.GetFractionData();
					FractionMemberData fractionMemberData = player.GetFractionMemberData();
					if (fractionData == null || fractionMemberData == null || !CraftAccessService.CanCraftItem(player, fractionData, fractionMemberData.Rank, item))
					{
						continue;
					}
				}
				if (NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(key))
				{
					list2.Add(item);
				}
			}
			list.Add(list2);
		}
		return list;
	}

	public static void OpenGunCraftMenu(ExtPlayer player)
	{
		if (MajesticCrafts.Applies(player.GetFractionId()))
		{
			CraftingManager.OpenMajesticCraft(player, player.GetFractionId());
			return;
		}
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			int fractionId = player.GetFractionId();
			bool flag = (!FractionTypes.TryGetValue(fractionId, out var value) || value != FractionsType.Gov) && player.IsOrganizationMemberData();
			if (flag)
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null || !organizationData.IsCraftEnabled)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
					return;
				}
			}
			else
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null || !fractionData.IsCraftEnabled)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
					return;
				}
			}
			List<List<string>> list = BuildGunCraftLists(player, fractionId, flag);
			if (list == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantCraftWeapon), 3000);
				return;
			}
			List<List<ClientfractionCraftOpenA1Item>> list2 = new List<List<ClientfractionCraftOpenA1Item>>();
			for (int i = 0; i < list.Count; i++)
			{
				List<ClientfractionCraftOpenA1Item> list3 = new List<ClientfractionCraftOpenA1Item>();
				foreach (string item in list[i])
				{
					if (Enum.TryParse(typeof(ItemId), item, ignoreCase: true, out object result) && result is ItemId key)
					{
						list3.Add(new ClientfractionCraftOpenA1Item
						{
							Name = NeptuneEvo.Chars.Repository.ItemsInfo[key].Name,
							Icon = NeptuneEvo.Chars.Repository.ItemsInfo[key].Icon,
							Mats = GetCraftMatsCost(fractionId, item)
						});
					}
				}
				list2.Add(list3);
			}
			List<int> list4 = new List<int>();
			for (int j = 0; j < 5; j++)
			{
				list4.Add(1);
			}
			ClientEvents.client_fraction_craft_open(player, fractionId, EventJson.Of(list2), EventJson.Of(list4));
		}
		catch (Exception ex)
		{
			Log.Write("OpenGunCraftMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.craft.create")]
	public static async Task Event_WCraft(ExtPlayer player, int frac, int cat, int index)
	{
		if (MajesticCrafts.Applies(frac))
		{
			CraftingManager.NotifyResult(player, success: false, "Для крафта используйте склад своей фракции.");
		}
		else if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Event_WCraft(live, frac, cat, index).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_WCraft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3066) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_craft_createArgs.TryParse(new object[3] { frac, cat, index }, out var dto, out var _))
			{
				return;
			}
			frac = Convert.ToInt32(dto.A0);
			cat = Convert.ToInt32(dto.A1);
			index = Convert.ToInt32(dto.A2);
			try
			{
				int crafterPlayerId = player.Value;
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null || (FractionTypes.ContainsKey(frac) && FractionTypes[frac] != FractionsType.None && frac != fractionMemberData.Id))
				{
					return;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				bool num = FractionTypes.TryGetValue(frac, out var value) && value == FractionsType.Gov;
				bool useOrgCraftGate = !num && player.IsOrganizationMemberData();
				if (!num && organizationData != null)
				{
					if (!organizationData.IsCraftEnabled)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
						return;
					}
				}
				else
				{
					FractionData fractionData = player.GetFractionData();
					if (fractionData != null && !fractionData.IsCraftEnabled)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
						return;
					}
				}
				bool flag = FractionTypes.TryGetValue(frac, out var value2) && value2 == FractionsType.None && player.GetOrganizationData() != null;
				List<List<string>> list = BuildGunCraftLists(player, frac, useOrgCraftGate);
				if (list == null || list.Count < 1 || cat < 0 || cat >= list.Count || index < 0 || index >= list[cat].Count)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CraftError), 3000);
					return;
				}
				ItemStruct mItem = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Material);
				int valueOrDefault = (mItem?.Item?.Count).GetValueOrDefault();
				if (mItem == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMats), 3000);
					return;
				}
				string selected = list[cat][index];
				if (flag)
				{
					OrganizationData organizationData2 = player.GetOrganizationData();
					if (organizationData2 == null || !organizationData2.Schemes.ContainsKey(selected) || !organizationData2.Schemes[selected])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FamilyDoesntSel, selected), 3000);
						return;
					}
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationData2 == null || organizationMemberData == null || !CraftAccessService.CanCraftItem(player, organizationData2, organizationMemberData.Rank, selected))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostupWeapon), 3000);
						return;
					}
				}
				else
				{
					FractionData fractionData2 = player.GetFractionData();
					if (fractionData2 == null || !CraftAccessService.CanCraftItem(player, fractionData2, fractionMemberData.Rank, selected))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostupWeapon), 3000);
						return;
					}
				}
				if (frac == 17)
				{
					switch (selected)
					{
					case "PistolMk2":
					case "CombatPistol":
					case "StunGun":
						if (fractionMemberData.Rank <= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен со 2 ранга.", 3000);
							return;
						}
						break;
					case "Pistol50":
					case "HeavyPistol":
						if (fractionMemberData.Rank <= 2)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен со 3 ранга.", 3000);
							return;
						}
						break;
					case "CombatPDW":
					case "SawnOffShotgun":
					case "SMG":
						if (fractionMemberData.Rank <= 3)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен с 4 ранга.", 3000);
							return;
						}
						break;
					case "CarbineRifle":
					case "PumpShotgunMk2":
					case "BullpupShotgun":
					case "AdvancedRifle":
					case "SMGMk2":
						if (fractionMemberData.Rank <= 4)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен с 5 ранга.", 3000);
							return;
						}
						break;
					case "AssaultRifleMk2":
					case "CarbineRifleMk2":
						if (fractionMemberData.Rank <= 5)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен с 6 ранга.", 3000);
							return;
						}
						break;
					case "BullpupRifle":
					case "APPistol":
					case "AssaultShotgun":
					case "SweeperShotgun":
					case "AssaultSMG":
						if (fractionMemberData.Rank <= 7)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Крафт " + selected + " для MerryWeather доступен с 8 ранга.", 3000);
							return;
						}
						break;
					default:
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CraftError), 3000);
						return;
					}
				}
				int requiredMats = GetCraftMatsCost(frac, selected);
				if (valueOrDefault < requiredMats)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMats), 3000);
					return;
				}
				if (!Enum.TryParse(typeof(ItemId), selected, ignoreCase: true, out object result) || !(result is ItemId type))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверное имя оружия", 3000);
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				if (selected == "BodyArmorHeavyCriminal")
				{
					if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId.BodyArmorHeavyCriminal, 1, BodyArmorSerial.WarehouseCraft(100, 100)).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
					{
						await CraftNotifyAsync(NotifyType.Error, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory));
						return;
					}
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, mItem.Location ?? "", mItem.Index, requiredMats).ConfigureAwait(continueOnCapturedContext: false);
					await CraftNotifyAsync(NotifyType.Info, $"Вы скрафтили тяжелый бронежилет за {requiredMats} матов");
				}
				else if (await WeaponRepository.GiveWeaponAsync(player, type, WeaponRepository.GetSerial(isFraction: true, frac, flag)).ConfigureAwait(continueOnCapturedContext: false) == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				}
				else
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, mItem.Location ?? "", mItem.Index, requiredMats).ConfigureAwait(continueOnCapturedContext: false);
					await CraftNotifyAsync(NotifyType.Info, $"Вы скрафтили {selected} за {requiredMats} матов");
				}
				async Task CraftNotifyAsync(NotifyType type2, string text, int duration = 3000)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.IsPlayerTaskAlive(crafterPlayerId) && Main.PlayerIdToEntity.TryGetValue(crafterPlayerId, out ExtPlayer value3) && !(value3 == null))
						{
							Notify.Send(value3, type2, NotifyPosition.BottomCenter, text, duration);
						}
					}, "Event_WCraft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3090).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write("Event_WCraft Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.craft.createAmmo")]
	public static async Task Event_WCraftAmmo(ExtPlayer player, int frac, int category, string rawAmmo)
	{
		if (MajesticCrafts.Applies(frac))
		{
			CraftingManager.NotifyResult(player, success: false, "Для крафта используйте склад своей фракции.");
		}
		else if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Event_WCraftAmmo(live, frac, category, rawAmmo).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_WCraftAmmo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3299) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_craft_createAmmoArgs.TryParse(new object[3] { frac, category, rawAmmo }, out var dto, out var _))
			{
				return;
			}
			frac = Convert.ToInt32(dto.A0);
			category = Convert.ToInt32(dto.A1);
			rawAmmo = Convert.ToString(dto.A2) ?? "";
			try
			{
				int crafterPlayerId = player.Value;
				if (!int.TryParse(rawAmmo, out var ammo) || ammo <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное количество патронов.", 3000);
					return;
				}
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null || (frac != 0 && frac != fractionMemberData.Id) || (FractionTypes[frac] != FractionsType.Mafia && FractionTypes[frac] != FractionsType.Gangs && FractionTypes[frac] != FractionsType.Nongov && FractionTypes[frac] != FractionsType.Bikers && !player.IsOrganizationMemberData()))
				{
					return;
				}
				if (FractionTypes[frac] == FractionsType.Nongov && fractionMemberData.Rank <= 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CraftMW2lvl), 3000);
				}
				else
				{
					if ((frac == 0 && !player.IsOrganizationAccess(RankToAccess.OrgCrime)) || category < 0 || category >= AmmoTypes.Length)
					{
						return;
					}
					ItemStruct mItem = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Material);
					int valueOrDefault = (mItem?.Item?.Count).GetValueOrDefault();
					int requiredMats = (ammo + 4) / 5;
					if (mItem == null || valueOrDefault < requiredMats)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMats), 3000);
						return;
					}
					NeptuneEvo.Chars.Repository.EnsureLoaded($"char_{player.GetUUID()}");
					if (NeptuneEvo.Chars.Repository.isFreeSlots(player, AmmoTypes[category], ammo) != 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						return;
					}
					if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{player.GetUUID()}", "inventory", AmmoTypes[category], ammo).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						return;
					}
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, mItem.Location ?? "", mItem.Index, requiredMats).ConfigureAwait(continueOnCapturedContext: false);
					await CraftNotifyAsync(NotifyType.Success, $"Вы успешно скрафтили {NeptuneEvo.Chars.Repository.ItemsInfo[AmmoTypes[category]].Name} x{ammo}");
				}
				async Task CraftNotifyAsync(NotifyType type, string text, int duration = 3000)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.IsPlayerTaskAlive(crafterPlayerId) && Main.PlayerIdToEntity.TryGetValue(crafterPlayerId, out ExtPlayer value) && !(value == null))
						{
							Notify.Send(value, type, NotifyPosition.BottomCenter, text, duration);
						}
					}, "Event_WCraftAmmo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Manager.cs", 3323).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Event_WCraftAmmo Exception: {arg}");
			}
		}
	}
}
