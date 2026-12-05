using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.Organizations.Table.Player;
using NeptuneEvo.Organizations.Table.Vehicle;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Rank;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Tasks;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.World.ActivityWar;
using NeptuneEvo.World.ActivityWar.Classes;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations;

internal class Manager : Script
{
	public sealed class OrgVehicleBootRow
	{
		public int OrgId;

		public string Number = string.Empty;

		public OrganizationVehicleData Vehicle;
	}

	public sealed class OrganizationBootRow
	{
		public OrganizationData Data;

		public bool CreateStockLabel;
	}

	private sealed class OrgVehicleSaveSnap
	{
		public string Number = "";

		public float Dirt;

		public int Petrol;

		public int Mileage;
	}

	private static readonly nLog Log = new nLog("Organizations.Manager");

	private static int _moneyAttemptSeq;

	private static readonly ConcurrentDictionary<int, object> StockLocks = new ConcurrentDictionary<int, object>();

	public static RankToAccess[] OrganizationDefaultAccess = new RankToAccess[18]
	{
		RankToAccess.Invite,
		RankToAccess.UnInvite,
		RankToAccess.BlacklistManage,
		RankToAccess.SetRank,
		RankToAccess.SetVehicleRank,
		RankToAccess.OrgTuning,
		RankToAccess.OrgUpgrate,
		RankToAccess.OrgBuyCars,
		RankToAccess.OrgSellCar,
		RankToAccess.TableWall,
		RankToAccess.EditAllTabletWall,
		RankToAccess.Logs,
		RankToAccess.Reprimand,
		RankToAccess.OpenCraft,
		RankToAccess.CraftMatrix,
		RankToAccess.StockMatrix,
		RankToAccess.ManageQuickSets,
		RankToAccess.ToggleQuickSets
	};

	private static readonly RankToAccess[] FamilyRemovedAccess = new RankToAccess[5]
	{
		RankToAccess.CreateDepartment,
		RankToAccess.UpdateDepartment,
		RankToAccess.DeleteDepartment,
		RankToAccess.InviteDepartment,
		RankToAccess.ClothesEdit
	};

	public static Dictionary<int, RankData> OrganizationDefaultRanks = new Dictionary<int, RankData>();

	private static Dictionary<int, OrganizationData> Organizations = new Dictionary<int, OrganizationData>();

	public static ConcurrentDictionary<int, List<OrganizationMemberData>> AllMembers = new ConcurrentDictionary<int, List<OrganizationMemberData>>();

	public static bool LazyOrgMembers = true;

	private static readonly ConcurrentDictionary<int, byte> LoadedOrgMembers = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, long> OrgLoadVersions = new ConcurrentDictionary<int, long>();

	private static readonly AsyncSingleFlight<int, bool> OrgMemberLoads = new AsyncSingleFlight<int, bool>();

	private static readonly Vector3 OrgOfficeExitPosition = new Vector3(-1396.274, -480.7186, 57.1);

	public static int MaxMats = 50000;

	public static Dictionary<string, int> WeaponsOrgPrice = new Dictionary<string, int>
	{
		{ "Pistol", 5000 },
		{ "PistolMk2", 5500 },
		{ "Pistol50", 5500 },
		{ "HeavyPistol", 7500 },
		{ "PumpShotgun", 8000 },
		{ "DoubleBarrelShotgun", 7000 },
		{ "SawnOffShotgun", 7500 },
		{ "MiniSMG", 10000 },
		{ "SMGMk2", 15000 },
		{ "MachinePistol", 9000 },
		{ "MicroSMG", 10000 },
		{ "CombatPDW", 13000 },
		{ "CompactRifle", 15000 },
		{ "AssaultRifle", 20000 },
		{ "Armor", 50000 }
	};

	public static Vector3 GarageModShop = new Vector3(-1391.366, -471.936, 77.91);

	private static byte Step;

	private static Vector3[] OutsideGarage = new Vector3[11]
	{
		new Vector3(-138.86053, -586.4818, 32.508766),
		new Vector3(-139.74586, -590.57947, 32.50884),
		new Vector3(-141.39157, -594.52954, 32.508804),
		new Vector3(-142.62326, -598.4336, 32.508648),
		new Vector3(-144.23196, -602.26733, 32.50875),
		new Vector3(-145.62413, -606.335, 32.508778),
		new Vector3(-146.52348, -610.3813, 32.508774),
		new Vector3(-148.2286, -614.2341, 32.50881),
		new Vector3(-150.02121, -618.034, 32.508865),
		new Vector3(-151.61755, -621.74255, 32.50887),
		new Vector3(-152.92038, -625.9092, 32.50873)
	};

	private static readonly Vector3 FamilyStockPosition = new Vector3(-1014.00415, -769.8181, 70.49417);

	public static Vector3[] StockPositions = new Vector3[3] { FamilyStockPosition, FamilyStockPosition, FamilyStockPosition };

	private static readonly Vector3 FamilyCraftPosition = new Vector3(-997.15295, -748.20026, 70.29419);

	public static Vector3[] CraftPositions = new Vector3[3] { FamilyCraftPosition, FamilyCraftPosition, FamilyCraftPosition };

	public static (float, Vector3, int)[] OrganizationTypeList = new (float, Vector3, int)[3]
	{
		(1.5302082f, new Vector3(-1003.16095, -774.5083, 61.8944), 288001),
		(1.5302082f, new Vector3(-1003.16095, -774.5083, 61.8944), 288001),
		(1.5302082f, new Vector3(-1003.16095, -774.5083, 61.8944), 288001)
	};

	public static Vector3[] GaragePositions = new Vector3[15]
	{
		new Vector3(-1389.815, -477.88, 57.31421),
		new Vector3(-1385.699, -472.8283, 57.31377),
		new Vector3(-1377.489, -472.0624, 57.31357),
		new Vector3(-1371.994, -475.9771, 57.31249),
		new Vector3(-1370.637, -482.9035, 57.31341),
		new Vector3(-1389.815, -477.88, 62.65846),
		new Vector3(-1385.699, -472.8283, 62.65843),
		new Vector3(-1377.489, -472.0624, 62.65893),
		new Vector3(-1371.994, -475.9771, 62.65728),
		new Vector3(-1370.637, -482.9035, 62.65884),
		new Vector3(-1389.815, -477.88, 68.00451),
		new Vector3(-1385.699, -472.8283, 68.00307),
		new Vector3(-1377.489, -472.0624, 68.0032),
		new Vector3(-1371.994, -475.9771, 68.00385),
		new Vector3(-1370.637, -482.9035, 68.0045)
	};

	public static float[] GarageRotations = new float[15]
	{
		252.1797f, 223.5804f, 168.2739f, 122.8532f, 74.71387f, -43.0244f, -77.36455f, -91.713135f, 116.91544f, 110.80071f,
		252.1797f, 223.5804f, 168.2739f, 122.8532f, 74.71387f
	};

	internal static readonly GarageType FamilyGarageLayout = new GarageType(OrgOfficeExitPosition, GaragePositions.ToList(), GarageRotations.Select((float heading) => new Vector3(0f, 0f, heading)).ToList(), 15, -1, isDonate: false, null, "garageOffice");

	public static int DefaultDimension = 500000;

	private const int OrgNapiBatchSize = 4;

	private const int OrgNapiChunkDelayMs = 50;

	private static readonly List<OrganizationData> _pendingOrgStockLabels = new List<OrganizationData>();

	private static readonly List<OrganizationData> _pendingOrgOfficeShapes = new List<OrganizationData>();

	private static int _pendingOrgNapiIndex;

	private static Action? _onOrgNapiComplete;

	private const int OrgSpawnBatchSize = 8;

	private const int OrgSpawnChunkDelayMs = 75;

	private static List<(int OrgId, string Number, OrganizationVehicleData Vehicle)>? _pendingOrgSpawns;

	private static int _pendingOrgSpawnIndex;

	private static Action? _onOrgSpawnComplete;

	public static object GetStockLock(int organizationId)
	{
		return StockLocks.GetOrAdd(organizationId, (int _) => new object());
	}

	private static void StripFamilyDepartmentAccess(OrganizationData organizationData)
	{
		if (organizationData?.Ranks == null)
		{
			return;
		}
		bool flag = false;
		foreach (RankData value in organizationData.Ranks.Values)
		{
			if (value?.Access != null)
			{
				int count = value.Access.Count;
				value.Access.RemoveAll((RankToAccess a) => FamilyRemovedAccess.Contains(a));
				if (value.Access.Count != count)
				{
					flag = true;
				}
			}
		}
		if (flag)
		{
			organizationData.SaveRank();
		}
	}

	public static IEnumerable<OrganizationData> EnumerateOrganizations()
	{
		return Organizations.Values;
	}

	public static void RegisterOrganization(OrganizationData data)
	{
		Organizations[data.Id] = data;
	}

	public static bool AreOrgMembersLoaded(int orgId)
	{
		if (LazyOrgMembers && orgId > 0)
		{
			return LoadedOrgMembers.ContainsKey(orgId);
		}
		return true;
	}

	public static OrganizationData? GetOrganizationData(int organizationId)
	{
		if (Organizations.ContainsKey(organizationId))
		{
			return Organizations[organizationId];
		}
		return null;
	}

	public static void CreateOrgOfficeExitColShape(OrganizationData organizationData)
	{
		if (organizationData != null)
		{
			DeleteOrgOfficeExitColShape(organizationData);
			organizationData.OfficeExitColShape = CustomColShape.CreateCylinderColShape(OrgOfficeExitPosition, 2f, 2f, organizationData.GetDimension(), ColShapeEnums.Organizations, 4);
		}
	}

	public static void DeleteOrgOfficeExitColShape(OrganizationData organizationData)
	{
		if (!(organizationData?.OfficeExitColShape == null))
		{
			if (organizationData.OfficeExitColShape.Exists)
			{
				CustomColShape.DeleteColShape(organizationData.OfficeExitColShape);
			}
			organizationData.OfficeExitColShape = null;
		}
	}

	public static List<OrgVehicleBootRow> ParseOrgVehicleBootRows(DataTable? table)
	{
		List<OrgVehicleBootRow> list = new List<OrgVehicleBootRow>();
		if (table == null || table.Rows.Count == 0)
		{
			return list;
		}
		foreach (DataRow row in table.Rows)
		{
			try
			{
				if (row != null)
				{
					string number = row["number"].ToString() ?? "";
					string model = row["model"].ToString() ?? "";
					byte garageId = Convert.ToByte(row["position"]);
					int rank = Convert.ToInt32(row["rank"]);
					VehicleCustomization customization = JsonConvert.DeserializeObject<VehicleCustomization>(row["components"]?.ToString() ?? "") ?? new VehicleCustomization();
					float dirt = (float)row["dirt"];
					int petrol = Convert.ToInt32(row["petrol"]);
					int mileage = Convert.ToInt32(row["mileage"]);
					int incomePercent = Convert.ToInt32(row["income_percent"]);
					int ownerUuid = Convert.ToInt32(row["owner_uuid"]);
					list.Add(new OrgVehicleBootRow
					{
						OrgId = Convert.ToInt32(row["organization"]),
						Number = number,
						Vehicle = new OrganizationVehicleData(model, rank, garageId, dirt, petrol, customization, mileage, incomePercent, ownerUuid)
					});
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ParseOrgVehicleBootRows Exception: {arg}");
			}
		}
		return list;
	}

	public static void EnsureOrganizationDefaultRanks()
	{
		OrganizationDefaultRanks = new Dictionary<int, RankData>
		{
			{
				1,
				new RankData
				{
					Name = "Участник",
					Salary = 0,
					Access = new List<RankToAccess>()
				}
			},
			{
				2,
				new RankData
				{
					Name = "Заместитель",
					Salary = 0,
					Access = OrganizationDefaultAccess.ToList()
				}
			},
			{
				3,
				new RankData
				{
					Name = "Владелец",
					Salary = 0,
					Access = OrganizationDefaultAccess.ToList()
				}
			}
		};
	}

	public static List<OrganizationBootRow> PrefetchAndParseOrganizations()
	{
		EnsureOrganizationDefaultRanks();
		using MySqlCommand command = new MySqlCommand
		{
			CommandText = "SELECT * FROM `organizations`"
		};
		using DataTable table = MySQL.QueryRead(command);
		return ParseOrganizationBootRows(table);
	}

	public static List<OrganizationBootRow> ParseOrganizationBootRows(DataTable? table)
	{
		FamilyWarehouses.SchemaReady = table?.Columns.Contains("warehouse_slot") ?? false;
		FamilyWarehouseTax.SchemaReady = table != null && table.Columns.Contains("warehouse_tax_paid_until") && table.Columns.Contains("warehouse_auction_id");
		List<OrganizationBootRow> list = new List<OrganizationBootRow>();
		if (table == null || table.Rows.Count == 0)
		{
			return list;
		}
		EnsureOrganizationDefaultRanks();
		foreach (DataRow row in table.Rows)
		{
			try
			{
				if (row != null)
				{
					OrganizationBootRow organizationBootRow = ParseOneOrganizationBootRow(row);
					if (organizationBootRow != null)
					{
						list.Add(organizationBootRow);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ParseOrganizationBootRows Exception: {arg}");
			}
		}
		return list;
	}

	private static OrganizationBootRow? ParseOneOrganizationBootRow(DataRow Row)
	{
		int id = Convert.ToInt32(Row["Organization"]);
		int ownerUUID = Convert.ToInt32(Row["OwnerUUID"]);
		string name = Row["Name"].ToString() ?? "";
		byte officeUpgrade = Convert.ToByte(Row["OfficeUP"]);
		bool stock = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "Stock");
		bool crimeOptions = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "CrimeOptions");
		bool value = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "PistolScheme");
		bool value2 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "PistolMk2Scheme");
		bool value3 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "Pistol50Scheme");
		bool value4 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "HeavyPistolScheme");
		bool value5 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "PumpShotgunScheme");
		bool value6 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "DoubleBarrelShotgunScheme");
		bool value7 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "SawnOffShotgunScheme");
		bool value8 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "MiniSMGScheme");
		bool value9 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "SMGMk2Scheme");
		bool value10 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "MachinePistolScheme");
		bool value11 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "MicroSMGScheme");
		bool value12 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "CombatPDWScheme");
		bool value13 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "CompactRifleScheme");
		bool value14 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "AssaultRifleScheme");
		bool value15 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "ArmorScheme");
		int drugs = Convert.ToInt32(Row["Drugs"]);
		int materials = Convert.ToInt32(Row["Mats"]);
		int medKits = Convert.ToInt32(Row["MedKits"]);
		long money = Convert.ToInt64(Row["Money"]);
		bool isOpenStock = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "IsOpen");
		bool flag = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "Status");
		string text = Row["Ranks"].ToString() ?? "";
		string slogan = Row["slogan"].ToString() ?? "";
		int houseId = Convert.ToInt32(Row["houseId"]);
		OrganizationData organizationData = new OrganizationData
		{
			Id = id,
			OwnerUUID = ownerUUID,
			Name = name,
			OfficeUpgrade = officeUpgrade,
			Stock = stock,
			WarehouseSlot = ((Row.Table.Columns.Contains("warehouse_slot") && Row["warehouse_slot"] != DBNull.Value) ? Convert.ToInt32(Row["warehouse_slot"]) : 0),
			WarehouseTaxPaidUntil = ((Row.Table.Columns.Contains("warehouse_tax_paid_until") && Row["warehouse_tax_paid_until"] != DBNull.Value) ? DateTime.SpecifyKind(Convert.ToDateTime(Row["warehouse_tax_paid_until"]), DateTimeKind.Utc) : DateTime.MinValue),
			WarehouseAuctionId = ((Row.Table.Columns.Contains("warehouse_auction_id") && Row["warehouse_auction_id"] != DBNull.Value) ? Convert.ToInt32(Row["warehouse_auction_id"]) : 0),
			CrimeOptions = crimeOptions,
			Schemes = new Dictionary<string, bool>
			{
				{ "Pistol", value },
				{ "PistolMk2", value2 },
				{ "Pistol50", value3 },
				{ "HeavyPistol", value4 },
				{ "PumpShotgun", value5 },
				{ "DoubleBarrelShotgun", value6 },
				{ "SawnOffShotgun", value7 },
				{ "MiniSMG", value8 },
				{ "SMGMk2", value9 },
				{ "MachinePistol", value10 },
				{ "MicroSMG", value11 },
				{ "CombatPDW", value12 },
				{ "CompactRifle", value13 },
				{ "AssaultRifle", value14 },
				{ "Armor", value15 }
			},
			Materials = materials,
			Drugs = drugs,
			MedKits = medKits,
			Money = money,
			IsOpenStock = isOpenStock,
			IsCraftEnabled = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(Row, "IsCraftEnabled"),
			Status = flag,
			HouseId = houseId,
			Slogan = slogan
		};
		organizationData.WarehouseMinRank = Convert.ToInt32(Row["warehouse_min_rank"]);
		organizationData.GarageMinRank = Convert.ToInt32(Row["garage_min_rank"]);
		organizationData.CraftAccessMatrix = CraftAccessPersistence.DeserializeMatrix(Row["craft_access"]?.ToString());
		organizationData.GunStockAccessMatrix = CraftAccessPersistence.DeserializeMatrix(Row["gun_stock_access"]?.ToString());
		organizationData.Departments = DepartmentPersistence.Deserialize(Row["departments"]?.ToString());
		organizationData.Discord = Row["discord"].ToString() ?? "";
		organizationData.Salary = Convert.ToByte(Row["salary"]);
		string value16 = Row["color"]?.ToString();
		organizationData.Color = (string.IsNullOrEmpty(value16) ? new Color(0, 0, 0) : JsonConvert.DeserializeObject<Color>(value16));
		organizationData.Date = Convert.ToDateTime(Row["date"]);
		organizationData.BoardsList = JsonConvert.DeserializeObject<List<BoardData>>(Row["BoardsList"]?.ToString() ?? "") ?? new List<BoardData>();
		organizationData.LogoUrl = Row["LogoUrl"]?.ToString() ?? "";
		organizationData.Tag = Row["tag"]?.ToString() ?? "";
		organizationData.IpadTheme = Row["ipad_theme"]?.ToString() ?? "black";
		string text2 = Row["color_schema"]?.ToString();
		organizationData.HasCustomColorSchema = !string.IsNullOrWhiteSpace(text2);
		organizationData.ColorSchema = OrgColorSchemaData.FromJson(text2 ?? "");
		organizationData.OfficeSlotId = Convert.ToInt32(Row["office_slot_id"]);
		organizationData.IpadContracts = Row["ipad_contracts"]?.ToString() ?? "";
		if (Row["royalty_paid_until"] != DBNull.Value && Row["royalty_paid_until"] != null)
		{
			organizationData.RoyaltyPaidUntil = Convert.ToDateTime(Row["royalty_paid_until"]);
		}
		organizationData.OrgLevel = Math.Max(1, Convert.ToInt32(Row["org_level"]));
		organizationData.OrgExp = Math.Max(0, Convert.ToInt32(Row["org_exp"]));
		organizationData.Reputation = Convert.ToInt32(Row["reputation"]);
		organizationData.MemberSlotsLevel = Math.Clamp(Convert.ToInt32(Row["member_slots_level"]), 0, 8);
		organizationData.MaxMembers = Math.Max(1, Convert.ToInt32(Row["max_members"]));
		OrganizationProgress.EnsureDefaults(organizationData);
		OrganizationProgress.RecalcMaxMembers(organizationData);
		try
		{
			if (text != "-1" && text.Length > 1)
			{
				organizationData.Ranks = JsonConvert.DeserializeObject<Dictionary<int, RankData>>(text) ?? new Dictionary<int, RankData>(OrganizationDefaultRanks);
			}
			else
			{
				organizationData.Ranks = NeptuneEvo.Utils.Repository.Clone(OrganizationDefaultRanks) ?? new Dictionary<int, RankData>(OrganizationDefaultRanks);
			}
		}
		catch
		{
			organizationData.Ranks = NeptuneEvo.Utils.Repository.Clone(OrganizationDefaultRanks) ?? new Dictionary<int, RankData>(OrganizationDefaultRanks);
		}
		StripFamilyDepartmentAccess(organizationData);
		organizationData.DefaultAccess = OrganizationDefaultAccess.ToList();
		if (organizationData.Stock)
		{
			StockManageAccess.AddOpenStockCatalog(organizationData.DefaultAccess);
		}
		if (organizationData.CrimeOptions)
		{
			organizationData.DefaultAccess.Add(RankToAccess.OrgCrime);
			organizationData.DefaultAccess.Add(RankToAccess.InCar);
			organizationData.DefaultAccess.Add(RankToAccess.Pull);
			organizationData.DefaultAccess.Add(RankToAccess.Cuff);
			FamilyCaptureConfig.ApplyDefaultCaptureAccess(organizationData, enabled: true);
		}
		return new OrganizationBootRow
		{
			Data = organizationData,
			CreateStockLabel = flag
		};
	}

	public static void onResourceStart(List<OrganizationBootRow>? prefetchedOrganizations = null, List<OrgVehicleBootRow>? prefetchedOrgVehicles = null, DataTable? prefetchedOrgMembers = null, Action? onComplete = null)
	{
		try
		{
			EnsureOrganizationDefaultRanks();
			FamilyWarehouses.Initialize();
			Main.CreateBlip(new Main.BlipData(280, "Семьи", new Vector3(-115.68063, -605.091, 36.280727), 4, shortRange1: true));
			foreach (Vector3 item in StockPositions.Distinct())
			{
				CustomColShape.CreateCylinderColShape(item, 2f, 2f, NAPI.GlobalDimension, ColShapeEnums.Organizations, 2);
				NAPI.Marker.CreateMarker(1, item - new Vector3(0.0, 0.0, 1.5), new Vector3(), new Vector3(), 2f, new Color(255, 255, 255, 220), bobUpAndDown: false, NAPI.GlobalDimension);
			}
			NAPI.Marker.CreateMarker(1, new Vector3(-144.30449, -576.7447, 31.124522000000002), new Vector3(), new Vector3(), 3f, new Color(255, 255, 0, 60));
			CustomColShape.CreateCylinderColShape(new Vector3(-144.30449, -576.7447, 31.124522000000002), 3f, 3f, NAPI.GlobalDimension, ColShapeEnums.Organizations, 3);
			NAPI.Marker.CreateMarker(1, FamilyGarageLayout.Position - new Vector3(0.0, 0.0, 1.2), new Vector3(), new Vector3(), 2f, new Color(255, 255, 255, 60), bobUpAndDown: false, NAPI.GlobalDimension);
			NAPI.TextLabel.CreateTextLabel("~w~В гараж", new Vector3(-1000.14856, -774.0971, 61.734413), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			NAPI.Marker.CreateMarker(1, new Vector3(-1000.14856, -774.0971, 60.734413), new Vector3(), new Vector3(), 2f, new Color(255, 255, 255, 60), bobUpAndDown: false, NAPI.GlobalDimension);
			CustomColShape.CreateCylinderColShape(new Vector3(-1000.14856, -774.0971, 60.734413), 2f, 2f, NAPI.GlobalDimension, ColShapeEnums.Organizations, 5);
			NAPI.TextLabel.CreateTextLabel("~w~На улицу", new Vector3(-1003.197, -774.2839, 61.8944), 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			NAPI.Marker.CreateMarker(1, new Vector3(-1003.197, -774.2839, 60.8944), new Vector3(), new Vector3(), 2f, new Color(255, 255, 255, 60), bobUpAndDown: false, NAPI.GlobalDimension);
			CustomColShape.CreateCylinderColShape(new Vector3(-1003.197, -774.2839, 61.8944), 2f, 2f, NAPI.GlobalDimension, ColShapeEnums.Organizations, 6);
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_jackie", new Vector3(-115.68063, -605.091, 36.280727), -112.63735f, 0u, "npc_org", ColShapeEnums.OrgCreate, "~y~NPC~w~ Полли\n Директор Организации", isBlipVisible: false);
			foreach (OrganizationBootRow item2 in prefetchedOrganizations ?? PrefetchAndParseOrganizations())
			{
				OrganizationData data = item2.Data;
				int id = data.Id;
				if (item2.CreateStockLabel)
				{
					_pendingOrgStockLabels.Add(data);
				}
				if (!AllMembers.ContainsKey(id))
				{
					AllMembers.TryAdd(id, new List<OrganizationMemberData>());
				}
				Organizations.Add(id, data);
				_pendingOrgOfficeShapes.Add(data);
			}
			StartChunkedOrgNapi(() =>
			{
				FinishOrgResourceStart(prefetchedOrgVehicles, prefetchedOrgMembers, onComplete);
			});
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
			onComplete?.Invoke();
		}
	}

	private static void StartChunkedOrgNapi(Action onComplete)
	{
		_onOrgNapiComplete = onComplete;
		_pendingOrgNapiIndex = 0;
		if (_pendingOrgOfficeShapes.Count == 0 && _pendingOrgStockLabels.Count == 0)
		{
			FinishOrgNapiChunks();
		}
		else if (WorldBootGate.IsBlockingBoot)
		{
			while (_onOrgNapiComplete != null && (_pendingOrgNapiIndex < _pendingOrgOfficeShapes.Count || _pendingOrgNapiIndex < _pendingOrgStockLabels.Count))
			{
				ProcessOrgNapiChunk();
				MainThreadDispatcher.PumpFromMain(16, 64);
				MainThreadFlightTracker.TouchMainHeartbeat();
			}
		}
		else
		{
			Timers.StartOnce(1, () =>
			{
				Trigger.SetMainTask(ProcessOrgNapiChunk, "StartChunkedOrgNapi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 612);
			}, isnapitask: true, "StartChunkedOrgNapi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 612);
		}
	}

	private static void ProcessOrgNapiChunk()
	{
		try
		{
			int num = Math.Min(_pendingOrgNapiIndex + 4, _pendingOrgOfficeShapes.Count);
			for (int i = _pendingOrgNapiIndex; i < num; i++)
			{
				CreateOrgOfficeExitColShape(_pendingOrgOfficeShapes[i]);
			}
			int pendingOrgNapiIndex = _pendingOrgNapiIndex;
			int num2 = Math.Min(pendingOrgNapiIndex + 4, _pendingOrgStockLabels.Count);
			for (int j = pendingOrgNapiIndex; j < num2; j++)
			{
				OrganizationData organizationData = _pendingOrgStockLabels[j];
				byte officeUpgrade = organizationData.OfficeUpgrade;
				string name = organizationData.Name;
				if (organizationData.Stock)
				{
					organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + name), StockPositions[officeUpgrade], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
				}
				else
				{
					organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + name + "\n~r~Не активен"), StockPositions[officeUpgrade], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
				}
			}
			_pendingOrgNapiIndex += 4;
			bool flag = _pendingOrgNapiIndex < _pendingOrgOfficeShapes.Count;
			bool flag2 = _pendingOrgNapiIndex < _pendingOrgStockLabels.Count;
			if (flag | flag2)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(50, () =>
					{
						Trigger.SetMainTask(ProcessOrgNapiChunk, "ProcessOrgNapiChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 643);
					}, isnapitask: true, "ProcessOrgNapiChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 643);
				}
			}
			else
			{
				FinishOrgNapiChunks();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessOrgNapiChunk Exception: {arg}");
			FinishOrgNapiChunks();
		}
	}

	private static void FinishOrgNapiChunks()
	{
		_pendingOrgStockLabels.Clear();
		_pendingOrgOfficeShapes.Clear();
		_pendingOrgNapiIndex = 0;
		Action? onOrgNapiComplete = _onOrgNapiComplete;
		_onOrgNapiComplete = null;
		onOrgNapiComplete?.Invoke();
	}

	private static void FinishOrgResourceStart(List<OrgVehicleBootRow>? prefetchedOrgVehicles, DataTable? prefetchedOrgMembers, Action? onComplete)
	{
		try
		{
			if (!LazyOrgMembers)
			{
				using MySqlCommand command = new MySqlCommand
				{
					CommandText = "SELECT * FROM `orgranks`"
				};
				using DataTable dataTable = prefetchedOrgMembers ?? MySQL.QueryRead(command);
				if (dataTable != null)
				{
					foreach (DataRow row in dataTable.Rows)
					{
						if (row != null)
						{
							int num = Convert.ToInt32(row["id"]);
							if (!AllMembers.ContainsKey(num))
							{
								AllMembers.TryAdd(num, new List<OrganizationMemberData>());
							}
							RegisterOrganizationMember(ParseOrgMemberRow(row, num));
							LoadedOrgMembers.TryAdd(num, 0);
						}
					}
				}
			}
			RankMigration.MigrateOrganizationRanks();
			StockManageRankMigration.MigrateOrganizationRanks();
			using MySqlCommand command2 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `orgvehicles`"
			};
			List<OrgVehicleBootRow> list = prefetchedOrgVehicles;
			if (list == null)
			{
				using DataTable table = MySQL.QueryRead(command2);
				list = ParseOrgVehicleBootRows(table);
			}
			if (list.Count > 0)
			{
				foreach (OrgVehicleBootRow item in list)
				{
					GetOrganizationData(item.OrgId)?.Vehicles.Add(item.Number, item.Vehicle);
				}
			}
			foreach (OrganizationData value in Organizations.Values)
			{
				if (value != null && NeptuneEvo.Table.Rank.Repository.OrgRanksNeedCompact(value.Ranks))
				{
					NeptuneEvo.Table.Rank.Repository.CompactOrganizationRanks(value);
				}
			}
			if (list.Count > 0)
			{
				StartChunkedOrganizationVehicleSpawn(onComplete);
			}
			else
			{
				onComplete?.Invoke();
			}
			NeptuneEvo.Organizations.Freeze.Repository.LoadAllFreezes();
			Timers.Start("CheckExpiredFreezes", 60000, () =>
			{
				NeptuneEvo.Organizations.Freeze.Repository.CheckExpiredFreezes();
			}, isnapitask: true);
		}
		catch (Exception arg)
		{
			Log.Write($"FinishOrgResourceStart Exception: {arg}");
			onComplete?.Invoke();
		}
	}

	private static void StartChunkedOrganizationVehicleSpawn(Action? onComplete = null)
	{
		_onOrgSpawnComplete = onComplete;
		List<(int, string, OrganizationVehicleData)> list = new List<(int, string, OrganizationVehicleData)>();
		foreach (OrganizationData value in Organizations.Values)
		{
			if (!value.Status)
			{
				continue;
			}
			foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in value.Vehicles)
			{
				list.Add((value.Id, vehicle.Key, vehicle.Value));
			}
		}
		_pendingOrgSpawns = list;
		_pendingOrgSpawnIndex = 0;
		if (list.Count == 0)
		{
			FinishOrgSpawnChunks();
		}
		else if (WorldBootGate.IsBlockingBoot)
		{
			while (_onOrgSpawnComplete != null && _pendingOrgSpawns != null && _pendingOrgSpawnIndex < _pendingOrgSpawns.Count)
			{
				ProcessOrgSpawnChunk();
				MainThreadDispatcher.PumpFromMain(16, 64);
				MainThreadFlightTracker.TouchMainHeartbeat();
			}
		}
		else
		{
			Timers.StartOnce(1, () =>
			{
				Trigger.SetMainTask(ProcessOrgSpawnChunk, "StartChunkedOrganizationVehicleSpawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 786);
			}, isnapitask: true, "StartChunkedOrganizationVehicleSpawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 786);
		}
	}

	private static void ProcessOrgSpawnChunk()
	{
		try
		{
			List<(int, string, OrganizationVehicleData)> pendingOrgSpawns = _pendingOrgSpawns;
			if (pendingOrgSpawns == null)
			{
				FinishOrgSpawnChunks();
				return;
			}
			int num = Math.Min(_pendingOrgSpawnIndex + 8, pendingOrgSpawns.Count);
			for (int i = _pendingOrgSpawnIndex; i < num; i++)
			{
				(int, string, OrganizationVehicleData) tuple = pendingOrgSpawns[i];
				SpawnOrganizationCar(tuple.Item1, tuple.Item2, tuple.Item3);
			}
			_pendingOrgSpawnIndex = num;
			if (_pendingOrgSpawnIndex < pendingOrgSpawns.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(75, () =>
					{
						Trigger.SetMainTask(ProcessOrgSpawnChunk, "ProcessOrgSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 812);
					}, isnapitask: true, "ProcessOrgSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 812);
				}
			}
			else
			{
				FinishOrgSpawnChunks();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessOrgSpawnChunk Exception: {arg}");
			FinishOrgSpawnChunks();
		}
	}

	private static void FinishOrgSpawnChunks()
	{
		_pendingOrgSpawns = null;
		_pendingOrgSpawnIndex = 0;
		Action? onOrgSpawnComplete = _onOrgSpawnComplete;
		_onOrgSpawnComplete = null;
		onOrgSpawnComplete?.Invoke();
	}

	public static async Task ConfirmOrgVehicleSvalkaSell(ExtPlayer player, string number)
	{
		try
		{
			if (string.IsNullOrEmpty(number))
			{
				return;
			}
			ExtVehicle extVehicle = await Trigger.RunOnMainThreadAsync(() =>
			{
				VehicleGovSellPricing.TryGetSeatedVehicle(player, number, out ExtVehicle vehicle);
				return vehicle;
			}, "ConfirmOrgVehicleSvalkaSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 841).ConfigureAwait(continueOnCapturedContext: false);
			if (extVehicle == null)
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNotInVehicle);
				return;
			}
			if (!VehicleGovSellPricing.TryValidateOrganizationForSvalka(player, extVehicle, number, requireInVehicle: false, out OrganizationData organizationData, out string model, out DataName errorKey, out object[] errorArgs) || organizationData == null)
			{
				if (errorKey != DataName.NoEvac)
				{
					VehicleGovSellPricing.NotifyValidationError(player, errorKey, errorArgs);
				}
				return;
			}
			if (!organizationData.Vehicles.TryGetValue(number, out OrganizationVehicleData value) || value == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleSvalkaNotFamilyVehicle), 3000);
				return;
			}
			if (!VehicleGovSellPricing.TryGetGovSellPayout(model, out var price, out var _))
			{
				VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSvalkaNoCatalogPrice);
				return;
			}
			lock (GetStockLock(organizationData.Id))
			{
				if (!organizationData.Vehicles.ContainsKey(number))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleSvalkaNotFamilyVehicle), 3000);
					return;
				}
				int num = organizationData.MoneyMultiplier();
				organizationData.Money += price;
				int num2 = organizationData.MoneyMultiplier();
				if (num != num2)
				{
					UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Money, num2);
				}
			}
			organizationData.SaveProgress();
			NeptuneEvo.Core.GameLog.Money("server", $"org({organizationData.Id})", price, "orgCarSvalkaSell(" + model + "," + number + ")");
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SellCar, model + " (" + number + ") $" + Wallet.Format(price), BalanceLogKind.StockIn);
			if (value.garageId < organizationData.Used.Length)
			{
				organizationData.Used[value.garageId] = false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtVehicle extVehicle2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number) ?? NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, number);
				if (extVehicle2 != null)
				{
					VehicleStreaming.DeleteVehicle(extVehicle2);
				}
				else
				{
					Log.Write($"Organization {organizationData.Id} error in selling vehicle {model} ({number}) for ${price}", nLog.Type.Error);
					Admin.ErrorLog($"[Organizations] {organizationData.Name}: can not find vehicle({number}) (selling for ${price})");
				}
			}, "ConfirmOrgVehicleSvalkaSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 907).ConfigureAwait(continueOnCapturedContext: false);
			NeptuneEvo.Chars.Repository.RemoveAll("vehicle_" + number);
			organizationData.Vehicles.Remove(number);
			NeptuneEvo.Organizations.Table.Vehicle.Repository.GetVehicles(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OrgVehicleSvalkaSold, model, number, Wallet.Format(price)), 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Orgvehicles.Where((Orgvehicles v) => v.Number == number).DeleteAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfirmOrgVehicleSvalkaSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 926) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ConfirmOrgVehicleSvalkaSell Exception: " + ex.ToString());
		}
	}

	public static string CreateVehicle(int orgId, string model, Color color)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				return Trigger.RunOnMainThreadAsync(() => CreateVehicle(orgId, model, color), "CreateVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 953).GetAwaiter().GetResult();
			}
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null)
			{
				return "";
			}
			VehicleCustomization data = new VehicleCustomization
			{
				PrimColor = color,
				SecColor = color
			};
			string number = GenerateNumber(orgId);
			byte position;
			for (position = 0; organizationData.Used[position]; position++)
			{
			}
			organizationData.Used[position] = true;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.InsertAsync(new Orgvehicles
					{
						Organization = orgId,
						Number = number,
						Model = model,
						Position = (sbyte)position,
						Rank = 0,
						Components = JsonConvert.SerializeObject(data),
						Dirt = 0f,
						Petrol = 100,
						Mileage = 0,
						IncomePercent = 0,
						OwnerUuid = 0
					});
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 969) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Manager admit rejected");
			}
			organizationData.Vehicles.Add(number, new OrganizationVehicleData(model, 0, position, 0f, 100, data));
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(model), GaragePositions[position], GarageRotations[position], 0, 0, number, byte.MaxValue, locked: true, engine: false, organizationData.GetDimension(), 100, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, orgId, -1, JobsId.None, 0f, 0);
			if (extVehicle != null)
			{
				VehicleManager.OrgApplyCustomization(extVehicle, data);
			}
			return number;
		}
		catch (Exception ex)
		{
			Log.Write("CreateVehicle Exception: " + ex.ToString());
			return "ERROR";
		}
	}

	[Command("setfamily")]
	public static void CMD_setfamily(ExtPlayer player, int orgId, int status)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setfamily"))
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такой семьи не существует", 3000);
				return;
			}
			if (!organizationData.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта семья не активна", 3000);
				return;
			}
			switch (status)
			{
			case 1:
				if (organizationData.CrimeOptions)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У этой семьи уже активны нелегальные возможности.", 3000);
					return;
				}
				organizationData.CrimeOptions = true;
				organizationData.DefaultAccess.Add(RankToAccess.OrgCrime);
				organizationData.DefaultAccess.Add(RankToAccess.InCar);
				organizationData.DefaultAccess.Add(RankToAccess.Pull);
				organizationData.DefaultAccess.Add(RankToAccess.Cuff);
				FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: true);
				organizationData.SaveCrimeOptions();
				organizationData.SaveRank();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы включили нелегальные возможности для семьи #{orgId}.", 3000);
				break;
			case 0:
				if (!organizationData.CrimeOptions)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У этой семьи отключены нелегальные возможности.", 3000);
					return;
				}
				organizationData.CrimeOptions = false;
				organizationData.DefaultAccess.Remove(RankToAccess.OrgCrime);
				organizationData.DefaultAccess.Remove(RankToAccess.InCar);
				organizationData.DefaultAccess.Remove(RankToAccess.Pull);
				organizationData.DefaultAccess.Remove(RankToAccess.Cuff);
				FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: false);
				organizationData.SaveCrimeOptions();
				organizationData.SaveRank();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы отключили нелегальные возможности для семьи #{orgId}.", 3000);
				break;
			}
			NeptuneEvo.Core.GameLog.Admin(player.GetCharacterData()?.UUID, $"setfamily(FamilyID:{orgId},Status:{status})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setfamily Exception: " + ex.ToString());
		}
	}

	public static bool DestroyOrganization(int orgId, out string orgName, Func<CancellationToken, Task<bool>>? onDeleted = null)
	{
		orgName = "";
		bool result = false;
		TaskCompletionSource<bool> admission = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		try
		{
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null || !organizationData.Status || organizationData.WarehouseSlot > 0 || FamilyWarehouses.IsPropertyOperationPending(orgId))
			{
				return false;
			}
			if (!AreOrgMembersLoaded(orgId))
			{
				EnsureOrgMembers(orgId);
				return false;
			}
			List<OrganizationMemberData> list = (AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value) ? value : new List<OrganizationMemberData>());
			int[] uuids = list.Select((OrganizationMemberData member) => member.UUID).ToArray();
			short orgIdShort = (short)orgId;
			string key = "organization:destroy:" + orgId + ":" + organizationData.Date.Ticks;
			if (DurableWorkRegistry.IsInFlight(key))
			{
				return false;
			}
			if (!DurableWorkRegistry.Enqueue(key, async (CancellationToken ct) =>
			{
				if (!(await admission.Task.ConfigureAwait(continueOnCapturedContext: false)))
				{
					return true;
				}
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 15000);
				await Members.WaitUntilAppliedAsync(uuids, organization: true, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				bool result2;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					await db.Orgvehicles.Where((Orgvehicles v) => v.Organization == orgId).DeleteAsync(budget.Token);
					await db.Familyzones.Where((Familyzones f) => f.Orgid == orgIdShort).Set((Expression<Func<Familyzones, short>>)((Familyzones f) => f.Orgid), (short)0).UpdateAsync(budget.Token);
					await db.FamilyActivities.Where((FamilyActivities a) => a.Owner == orgId).Set((FamilyActivities a) => a.Owner, -1).UpdateAsync(budget.Token);
					await db.Orglogs.Where((Orglogs o) => o.Organization == orgIdShort).DeleteAsync(budget.Token);
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == orgId).DeleteAsync(budget.Token);
					bool flag = onDeleted == null;
					if (!flag)
					{
						flag = await onDeleted(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					}
					result2 = flag;
				}
				return result2;
			}))
			{
				return false;
			}
			if (!Members.TryRemove(list, organization: true))
			{
				return false;
			}
			result = true;
			organizationData.Status = false;
			AllMembers[orgId] = new List<OrganizationMemberData>();
			orgName = organizationData.Name ?? "";
			NeptuneEvo.Organizations.Freeze.Repository.RemoveFreeze(orgId);
			CaptureMapAdminStore.DeleteForOrg(orgId);
			foreach (FamilyZoneData value2 in NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values)
			{
				if (value2.OrganizationId == orgId)
				{
					value2.OrganizationId = 0;
				}
			}
			foreach (ActivityPoint value3 in NeptuneEvo.World.ActivityWar.Manager.Activities.Values)
			{
				if (value3.Owner == orgId)
				{
					value3.Owner = -1;
				}
			}
			DeleteOrgOfficeExitColShape(organizationData);
			if (organizationData.StockLabel != null && organizationData.StockLabel.Exists)
			{
				organizationData.StockLabel.Delete();
			}
			organizationData.StockLabel = null;
			int houseId = organizationData.HouseId;
			organizationData.HouseId = -1;
			if (houseId != -1)
			{
				House? house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == houseId);
				house?.DestroyOrganizationPlaces();
				house?.UpdateLabel();
			}
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"DestroyOrganization Exception: {arg}");
			return result;
		}
		finally
		{
			admission.TrySetResult(result);
		}
	}

	public static void FinishOrganizationDestroy(int orgId)
	{
		UnloadOrgMembers(orgId);
		Organizations.Remove(orgId);
	}

	[Command("delfamily")]
	public static void CMD_delfamily(ExtPlayer player, int orgId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delfamily"))
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такой семьи не существует", 3000);
				return;
			}
			if (!organizationData.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта семья не активна", 3000);
				return;
			}
			if (!AreOrgMembersLoaded(orgId))
			{
				EnsureOrgMembers(orgId);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Участники семьи загружаются, повторите действие", 3000);
				return;
			}
			if (!DestroyOrganization(orgId, out string orgName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (organizationData.WarehouseSlot > 0) ? "Сначала освободите семейный склад: продайте его или дождитесь завершения аукциона." : "Сервис перегружен, попробуйте ещё раз", 5000);
				return;
			}
			foreach (string item in organizationData.Vehicles.Keys.ToList())
			{
				if (organizationData.Vehicles.TryGetValue(item, out OrganizationVehicleData value))
				{
					NeptuneEvo.Chars.Repository.RemoveAll("vehicle_" + item);
					ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, item);
					if (vehicleToNumber != null)
					{
						VehicleStreaming.DeleteVehicle(vehicleToNumber);
					}
					ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, item);
					if (vehicleToNumber2 != null)
					{
						VehicleStreaming.DeleteVehicle(vehicleToNumber2);
					}
					if (value.garageId < organizationData.Used.Length)
					{
						organizationData.Used[value.garageId] = false;
					}
				}
			}
			organizationData.Vehicles.Clear();
			foreach (ExtPlayer item2 in NeptuneEvo.Character.Repository.GetPlayers().ToList())
			{
				if (!(item2 == null) && item2.Exists)
				{
					OrganizationMemberData organizationMemberData = item2.GetOrganizationMemberData();
					if (organizationMemberData != null && orgId == organizationMemberData.Id)
					{
						NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(orgId, item2.GetUUID(), isBdDell: false);
						Notify.Send(item2, NotifyType.Warning, NotifyPosition.BottomCenter, "Семья " + orgName + " была удалена администратором", 3000);
					}
				}
			}
			FinishOrganizationDestroy(orgId);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Семья #{orgId} '{orgName}' успешно удалена", 3000);
			NeptuneEvo.Core.GameLog.Admin(player.GetCharacterData()?.UUID, $"delfamily(OrgID:{orgId})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delfamily Exception: " + ex.ToString());
		}
	}

	[Command("setfamilyname")]
	public static void CMD_setfamilyname(ExtPlayer player, int orgId, string newName)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setfamilyname"))
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такой семьи не существует", 3000);
				return;
			}
			if (!organizationData.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта семья не активна", 3000);
				return;
			}
			if (!OrgNameHelper.TryValidate(newName, out newName, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4500);
				return;
			}
			if (OrgNameHelper.IsNameTaken(newName, organizationData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + newName + " уже существует.", 3000);
				return;
			}
			string text = organizationData.Name ?? "";
			organizationData.Name = newName;
			organizationData.SaveName();
			if (organizationData.StockLabel != null && organizationData.StockLabel.Exists)
			{
				if (organizationData.Stock)
				{
					organizationData.StockLabel.Text = Main.StringToU16("~y~Склад " + newName);
				}
				else
				{
					organizationData.StockLabel.Text = Main.StringToU16("~y~Склад " + newName + "\n~r~Не активен");
				}
			}
			string value = Main.RgbaToHex(organizationData.Color.Red, organizationData.Color.Green, organizationData.Color.Blue, newName);
			foreach (ExtPlayer item in GetMembersInOrganization(organizationData.Id))
			{
				item.SetSharedData("family", value);
			}
			if (organizationData.HouseId != -1)
			{
				House? house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
				house?.UpdateLabel();
				house?.SyncOrganizationBlip(organizationData);
			}
			SendMessageToAllPlayers(organizationData.Id, "Администратор " + player.Name + " сменил название семьи с '" + text + "' на '" + newName + "'!", isNotify: true, NotifyType.Info, 5000);
			foreach (ExtPlayer item2 in GetMembersInOrganization(organizationData.Id))
			{
				NeptuneEvo.Organizations.Table.Player.Repository.MainLoad(item2, isLoadLogs: false);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы сменили название семьи #{orgId} с '{text}' на '{newName}'!", 3000);
			NeptuneEvo.Core.GameLog.Admin(player.GetCharacterData()?.UUID, $"setfamilyname(OrgID:{orgId}, OldName:{text}, NewName:{newName})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setfamilyname Exception: " + ex.ToString());
		}
	}

	public static string GenerateNumber(int orgid)
	{
		if (GetOrganizationData(orgid) == null)
		{
			return "";
		}
		List<string> list = Organizations.Values.SelectMany((OrganizationData o) => o.Vehicles.Keys).ToList();
		string text;
		do
		{
			text = "";
			text += "O";
			text += (char)ThreadSafeRandom.Next(65, 90);
			for (int num = 0; num < 4; num++)
			{
				text += (char)ThreadSafeRandom.Next(48, 57);
			}
			text += (char)ThreadSafeRandom.Next(65, 90);
		}
		while (list.Contains(text));
		return text;
	}

	public static void SetFracRankOffline(ExtPlayer player, int uuid, int rank)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (rank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя установить отрицательный или нулевой ранг", 3000);
			}
			else
			{
				if (uuid == player.GetUUID())
				{
					return;
				}
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData == null)
				{
					return;
				}
				OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
				if (organizationData == null)
				{
					return;
				}
				OrganizationMemberData organizationMemberData2 = GetOrganizationMemberData(uuid, organizationMemberData.Id);
				if (organizationMemberData2 == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока не найдено в Вашей семье.", 3000);
					return;
				}
				if (!organizationData.Ranks.ContainsKey(rank))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
					return;
				}
				if (organizationData.IsLeader(player.GetUUID()))
				{
					if (rank == organizationData.Ranks.Keys.Max())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете установить такой ранг", 3000);
						return;
					}
				}
				else
				{
					if (organizationMemberData2.Rank >= organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете изменить ранг игроку, у которого ранг выше, чем ваш собственный.", 8000);
						return;
					}
					if (rank >= organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете установить такой ранг", 3000);
						return;
					}
				}
				if (organizationMemberData2.Rank > rank)
				{
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, $"Понизил оффлайн {organizationMemberData2.Name} ({organizationMemberData.UUID}) в должности ({organizationMemberData2.Rank} -> {rank})");
				}
				else
				{
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, $"Повысил оффлайн {organizationMemberData2.Name} ({organizationMemberData.UUID}) в должности ({organizationMemberData2.Rank} -> {rank})");
				}
				NeptuneEvo.Organizations.Player.Repository.SetRank(organizationData.Id, uuid, rank);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили ранг игрока " + organizationMemberData2.Name + " на " + organizationData.Ranks[rank].Name, 6000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetFracRankOffline Exception: " + ex.ToString());
		}
	}

	public static void SetFracRank(ExtPlayer player, ExtPlayer target, int newRank)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (newRank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя установить отрицательный или нулевой ранг", 3000);
			}
			else
			{
				if (player == target)
				{
					return;
				}
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData == null)
				{
					return;
				}
				OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
				if (organizationData == null)
				{
					return;
				}
				OrganizationMemberData organizationMemberData2 = target.GetOrganizationMemberData();
				if (organizationMemberData2 == null || organizationMemberData.Id != organizationMemberData2.Id)
				{
					return;
				}
				if (!organizationData.Ranks.ContainsKey(newRank))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
					return;
				}
				if (organizationData.IsLeader(player.GetUUID()))
				{
					if (newRank == organizationData.Ranks.Keys.Max())
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpToRank), 3000);
						return;
					}
				}
				else
				{
					if (newRank >= organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpToRank), 3000);
						return;
					}
					if (organizationMemberData2.Rank >= organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете повысить этого игрока", 3000);
						return;
					}
				}
				if (organizationMemberData2.Rank > newRank)
				{
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, $"Понизил {target.Name} ({organizationMemberData2.UUID}) в должности ({organizationMemberData2.Rank} -> {newRank})");
				}
				else
				{
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, $"Повысил {target.Name} ({organizationMemberData2.UUID}) в должности ({organizationMemberData2.Rank} -> {newRank})");
				}
				NeptuneEvo.Organizations.Player.Repository.SetRank(organizationData.Id, target.GetUUID(), newRank);
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Теперь вы " + organizationData.Ranks[newRank].Name + " в семье", 6000);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили ранг игрока " + target.Name + " на " + organizationData.Ranks[newRank].Name, 6000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetFracRank Exception: " + ex.ToString());
		}
	}

	public static void InviteToOrganization(ExtPlayer sender, ExtPlayer target)
	{
		try
		{
			if (!sender.IsOrganizationAccess(RankToAccess.Invite))
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно прав", 3000);
				return;
			}
			OrganizationMemberData organizationMemberData = sender.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return;
			}
			OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (sender.Position.DistanceTo(target.Position) > 3f)
			{
				Notify.Send(sender, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко от Вас", 3000);
			}
			else if (target.IsOrganizationMemberData())
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже состоит в семье", 3000);
			}
			else
			{
				if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 7)
				{
					return;
				}
				if (characterData.LVL < 3)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Необходим как минимум 3 уровень для приглашения игрока в семью", 3000);
					return;
				}
				if (characterData.Warns > 0)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно принять этого игрока", 3000);
					return;
				}
				if (NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.IsBlacklisted(organizationData.Id, characterData.UUID))
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок в чёрном списке семьи", 3000);
					return;
				}
				OrganizationProgress.EnsureDefaults(organizationData);
				if (((AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value) && value != null) ? value.Count : 0) >= organizationData.MaxMembers)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, $"Достигнут лимит участников ({organizationData.MaxMembers})", 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData))
				{
					PlayerOfferGate.NotifyOfferBusy(sender);
					return;
				}
				sessionData.InviteData.Organization = organizationData.Id;
				sessionData.InviteData.Sender = sender;
				if (!Trigger.OpenConfirmDialog(target, "INVITED_ORG", sender.Name + " пригласил Вас в семью " + organizationData.Name))
				{
					sessionData.InviteData = new InviteData();
					PlayerOfferGate.NotifyOfferBusy(sender);
				}
				else
				{
					Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пригласили в семью " + target.Name, 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("InviteToOrganization Exception: " + ex.ToString());
		}
	}

	public static void UnInviteFromOrganization(ExtPlayer sender, ExtPlayer target)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(sender, async (ExtPlayer live, CancellationToken ct) =>
			{
				UnInviteFromOrganization(live, target);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UnInviteFromOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1561) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (!sender.IsOrganizationAccess(RankToAccess.UnInvite))
			{
				return;
			}
			OrganizationMemberData organizationMemberData = sender.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData2 = target.GetOrganizationMemberData();
			if (organizationMemberData2 != null && organizationMemberData.Id == organizationMemberData2.Id && sender.GetUUID() != target.GetUUID())
			{
				if (!organizationData.IsLeader(sender.GetUUID()) && organizationMemberData.Rank <= organizationMemberData2.Rank)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выгнать этого игрока", 3000);
					return;
				}
				if (!NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(organizationMemberData.Id, target.GetUUID()))
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					return;
				}
				Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из семьи " + organizationData.Name, 3000);
				Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выгнали из семьи " + target.Name, 3000);
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(sender, OrganizationLogsType.UnInvite, $"Выгнал {target.Name} ({target.GetUUID()})");
			}
		}
		catch (Exception ex)
		{
			Log.Write("UnInviteFromOrganization Exception: " + ex.ToString());
		}
	}

	public static async Task<bool> StockBuy(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await StockBuy(live).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StockBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1616) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return false;
		}
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OrgUpgrate))
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return false;
			}
			if (organizationData.Stock)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже установлен для Вашей семьи.", 3000);
				return false;
			}
			if (UpdateData.CanIChange(player, Main.PricesSettings.StockPrice, errortext: true) != byte.MaxValue)
			{
				return false;
			}
			string operationKey = EconomyOperationKeys.ForAttempt("organization", "buy_stock", player.GetUUID(), $"org:{organizationData.Id}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "buy_stock", Main.PricesSettings.StockPrice, "orgStock").ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return false;
			}
			organizationData.Stock = true;
			StockManageAccess.AddOpenStockCatalog(organizationData.DefaultAccess);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (organizationData.StockLabel != null && Main.SafeEntityExists(organizationData.StockLabel))
				{
					organizationData.StockLabel.Delete();
				}
				organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + organizationData.Name), StockPositions[organizationData.OfficeUpgrade], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили склад для семьи!", 3000);
			}, "StockBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1653).ConfigureAwait(continueOnCapturedContext: false);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == organizationData.Id).Set((Expression<Func<global::Database.Organizations, sbyte?>>)((global::Database.Organizations o) => o.Stock), (sbyte?)(sbyte)1).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StockBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1669) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.StockPrice, $"OrgStockBuy({organizationData.Id})");
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("StockBuy Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> UpdateCrimeOptions(ExtPlayer player)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return false;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже установлен для Вашей семьи.", 3000);
				return false;
			}
			if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -Main.PricesSettings.UpdateTypeOrganization, "Улучшение семьи").ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает Trace Coins для улучшения семьи.", 3000);
				return false;
			}
			NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.UpdateTypeOrganization, $"OrgUpgrade2({organizationData.Id})");
			organizationData.CrimeOptions = !organizationData.CrimeOptions;
			if (organizationData.CrimeOptions)
			{
				organizationData.DefaultAccess.Add(RankToAccess.OrgCrime);
				organizationData.DefaultAccess.Add(RankToAccess.InCar);
				organizationData.DefaultAccess.Add(RankToAccess.Pull);
				organizationData.DefaultAccess.Add(RankToAccess.Cuff);
				FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: true);
			}
			else
			{
				organizationData.DefaultAccess.Remove(RankToAccess.OrgCrime);
				organizationData.DefaultAccess.Remove(RankToAccess.InCar);
				organizationData.DefaultAccess.Remove(RankToAccess.Pull);
				organizationData.DefaultAccess.Remove(RankToAccess.Cuff);
				FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: false);
			}
			organizationData.SaveCrimeOptions();
			organizationData.SaveRank();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сменили тип организации!", 3000);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setfamily Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> UpdateOrganizationName(ExtPlayer player, string newName)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return false;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только лидер может сменить название семьи.", 3000);
				return false;
			}
			if (accountData.TraceCoins < Main.PricesSettings.UpdateOrganizationName)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает Trace Coins для смены названия семьи.", 3000);
				return false;
			}
			if (!OrgNameHelper.TryValidate(newName, out newName, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4500);
				return false;
			}
			if ((organizationData.Name ?? "").Equals(newName, StringComparison.OrdinalIgnoreCase))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Новое название должно отличаться от текущего.", 3000);
				return false;
			}
			if (OrgNameHelper.IsNameTaken(newName, organizationData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + newName + " уже существует.", 3000);
				return false;
			}
			if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -Main.PricesSettings.UpdateOrganizationName, "Смена названия семьи").ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает Trace Coins для смены названия семьи.", 3000);
				return false;
			}
			bool applied = await Trigger.RunOnMainThreadAsync(() => ApplyOrganizationName(player, organizationData, newName), "UpdateOrganizationName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1805).ConfigureAwait(continueOnCapturedContext: false);
			if (!applied)
			{
				await UpdateData.TraceCoinsTryApplyAsync(player, Main.PricesSettings.UpdateOrganizationName, "Возврат за смену названия семьи").ConfigureAwait(continueOnCapturedContext: false);
			}
			return applied;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateOrganizationName Exception: " + ex.ToString());
		}
		return false;
	}

	private static bool ApplyOrganizationName(ExtPlayer player, OrganizationData organizationData, string newName)
	{
		try
		{
			if (OrgNameHelper.IsNameTaken(newName, organizationData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + newName + " уже существует.", 3000);
				return false;
			}
			string text = organizationData.Name ?? "";
			organizationData.Name = newName;
			NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.UpdateOrganizationName, $"UpdateOrgName({organizationData.Id})");
			organizationData.SaveName();
			if (organizationData.StockLabel != null && organizationData.StockLabel.Exists)
			{
				if (organizationData.Stock)
				{
					organizationData.StockLabel.Text = Main.StringToU16("~y~Склад " + newName);
				}
				else
				{
					organizationData.StockLabel.Text = Main.StringToU16("~y~Склад " + newName + "\n~r~Не активен");
				}
			}
			string value = Main.RgbaToHex(organizationData.Color.Red, organizationData.Color.Green, organizationData.Color.Blue, newName);
			foreach (ExtPlayer item in GetMembersInOrganization(organizationData.Id))
			{
				item.SetSharedData("family", value);
			}
			if (organizationData.HouseId != -1)
			{
				House? house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
				house?.UpdateLabel();
				house?.SyncOrganizationBlip(organizationData);
			}
			string text2 = "Лидер " + player.Name + " сменил название семьи с '" + text + "' на '" + newName + "'!";
			string familyChatColorPrefix = GetFamilyChatColorPrefix(organizationData);
			string message = familyChatColorPrefix + "[FC] " + text2;
			string message2 = familyChatColorPrefix + "[FC] Вы сменили название семьи с '" + text + "' на '" + newName + "'!";
			foreach (ExtPlayer item2 in GetMembersInOrganization(organizationData.Id))
			{
				if (!(item2 == null) && item2.Exists)
				{
					NAPI.Chat.SendChatMessageToPlayer(item2, message);
					NeptuneEvo.Organizations.Table.Player.Repository.MainLoad(item2, isLoadLogs: false);
				}
			}
			NAPI.Chat.SendChatMessageToPlayer(player, message2);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateOrganizationName Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task<bool> SchemeBuy(ExtPlayer player, string scheme, int price = -1)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await SchemeBuy(live, scheme, price).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SchemeBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1883) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return false;
		}
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OrgUpgrate))
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return false;
			}
			Dictionary<string, bool> orgSchemes = organizationData.Schemes;
			if (!orgSchemes.ContainsKey(scheme) || orgSchemes[scheme])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта схема уже куплена в Вашей семье.", 3000);
				return false;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				return false;
			}
			string operationKey = EconomyOperationKeys.ForAttempt("organization", "buy_scheme", player.GetUUID(), $"org:{organizationData.Id}:{scheme}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "buy_scheme", price, "orgScheme(" + scheme + ")").ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				return false;
			}
			orgSchemes[scheme] = true;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == organizationData.Id).Set((global::Database.Organizations o) => o.PistolScheme, Convert.ToSByte(orgSchemes["Pistol"])).Set((global::Database.Organizations o) => o.PistolMk2Scheme, Convert.ToSByte(orgSchemes["PistolMk2"]))
						.Set((global::Database.Organizations o) => o.Pistol50Scheme, Convert.ToSByte(orgSchemes["Pistol50"]))
						.Set((global::Database.Organizations o) => o.HeavyPistolScheme, Convert.ToSByte(orgSchemes["HeavyPistol"]))
						.Set((global::Database.Organizations o) => o.PumpShotgunScheme, Convert.ToSByte(orgSchemes["PumpShotgun"]))
						.Set((global::Database.Organizations o) => o.DoubleBarrelShotgunScheme, Convert.ToSByte(orgSchemes["DoubleBarrelShotgun"]))
						.Set((global::Database.Organizations o) => o.SawnOffShotgunScheme, Convert.ToSByte(orgSchemes["SawnOffShotgun"]))
						.Set((global::Database.Organizations o) => o.MiniSMGScheme, Convert.ToSByte(orgSchemes["MiniSMG"]))
						.Set((global::Database.Organizations o) => o.SMGMk2Scheme, Convert.ToSByte(orgSchemes["SMGMk2"]))
						.Set((global::Database.Organizations o) => o.MachinePistolScheme, Convert.ToSByte(orgSchemes["MachinePistol"]))
						.Set((global::Database.Organizations o) => o.MicroSMGScheme, Convert.ToSByte(orgSchemes["MicroSMG"]))
						.Set((global::Database.Organizations o) => o.CombatPDWScheme, Convert.ToSByte(orgSchemes["CombatPDW"]))
						.Set((global::Database.Organizations o) => o.CompactRifleScheme, Convert.ToSByte(orgSchemes["CompactRifle"]))
						.Set((global::Database.Organizations o) => o.AssaultRifleScheme, Convert.ToSByte(orgSchemes["AssaultRifle"]))
						.Set((global::Database.Organizations o) => o.ArmorScheme, Convert.ToSByte(orgSchemes["Armor"]))
						.UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SchemeBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1923) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы купили чертёж для семьи!", 3000);
			OrgContractsHelper.TryBumpFromGameplay(organizationData, "weapon_scheme");
			NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.StockPrice, $"OrgScheme{scheme}Buy({organizationData.Id})");
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("SchemeBuy Exception: " + ex.ToString());
		}
		return false;
	}

	public static async Task SaveOrganizations(ServerBD db)
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		OrganizationData[] organizations = await Trigger.RunOnMainThreadAsync(() => Organizations.Values.Where((OrganizationData o) => o.Status).ToArray(), cancellationToken, "SaveOrganizations", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 1969).ConfigureAwait(continueOnCapturedContext: false);
		Dictionary<int, List<OrgVehicleSaveSnap>> snapsByOrg = await SnapshotOrgVehiclesForSaveAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		List<Exception> failures = new List<Exception>();
		OrganizationData[] array = organizations;
		foreach (OrganizationData organizationData in array)
		{
			cancellationToken.ThrowIfCancellationRequested();
			try
			{
				if (snapsByOrg.TryGetValue(organizationData.Id, out List<OrgVehicleSaveSnap> value))
				{
					foreach (OrgVehicleSaveSnap snap in value)
					{
						await db.Orgvehicles.Where((Orgvehicles o) => o.Organization == organizationData.Id && o.Number == snap.Number).Set((Orgvehicles o) => o.Dirt, snap.Dirt).Set((Orgvehicles o) => o.Petrol, snap.Petrol)
							.Set((Orgvehicles o) => o.Mileage, snap.Mileage)
							.UpdateAsync(cancellationToken)
							.ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				await organizationData.Save(db).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex2)
			{
				Log.Write($"SaveOrganizations Foreach Exception: {ex2}");
				failures.Add(ex2);
			}
		}
		if (failures.Count > 0)
		{
			throw new AggregateException("Organization persistence failed", failures);
		}
		Log.Write("Organization Vehicles and Stocks has been saved to DB", nLog.Type.Success);
	}

	private static Dictionary<int, List<OrgVehicleSaveSnap>> SnapshotOrgVehiclesFromMemory()
	{
		Dictionary<int, List<OrgVehicleSaveSnap>> dictionary = new Dictionary<int, List<OrgVehicleSaveSnap>>();
		foreach (OrganizationData value in Organizations.Values)
		{
			if (!value.Status)
			{
				continue;
			}
			List<OrgVehicleSaveSnap> list = new List<OrgVehicleSaveSnap>();
			foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in value.Vehicles)
			{
				list.Add(new OrgVehicleSaveSnap
				{
					Number = vehicle.Key,
					Dirt = vehicle.Value.dirt,
					Petrol = vehicle.Value.petrol,
					Mileage = vehicle.Value.mileage
				});
			}
			if (list.Count > 0)
			{
				dictionary[value.Id] = list;
			}
		}
		return dictionary;
	}

	private static Task<Dictionary<int, List<OrgVehicleSaveSnap>>> SnapshotOrgVehiclesForSaveAsync(CancellationToken cancellationToken)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Admin.IsServerStoping)
			{
				return SnapshotOrgVehiclesFromMemory();
			}
			Dictionary<int, List<OrgVehicleSaveSnap>> dictionary = new Dictionary<int, List<OrgVehicleSaveSnap>>();
			foreach (OrganizationData value in Organizations.Values)
			{
				if (value.Status)
				{
					List<OrgVehicleSaveSnap> list = new List<OrgVehicleSaveSnap>();
					foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in value.Vehicles)
					{
						ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, vehicle.Key);
						if (!(vehicleToNumber == null))
						{
							VehicleLocalData vehicleLocalData = vehicleToNumber.GetVehicleLocalData();
							if (vehicleLocalData != null)
							{
								VehicleLocalStateData vehicleLocalStateData = vehicleToNumber.GetVehicleLocalStateData();
								if (vehicleLocalStateData != null)
								{
									OrgVehicleSaveSnap orgVehicleSaveSnap = new OrgVehicleSaveSnap
									{
										Number = vehicleLocalData.NumberPlate,
										Dirt = vehicleLocalStateData.Dirt,
										Petrol = vehicleLocalData.Petrol,
										Mileage = vehicleLocalData.Mileage
									};
									vehicle.Value.dirt = orgVehicleSaveSnap.Dirt;
									vehicle.Value.petrol = orgVehicleSaveSnap.Petrol;
									vehicle.Value.mileage = orgVehicleSaveSnap.Mileage;
									list.Add(orgVehicleSaveSnap);
								}
							}
						}
					}
					if (list.Count > 0)
					{
						dictionary[value.Id] = list;
					}
				}
			}
			return dictionary;
		}, cancellationToken, "SnapshotOrgVehiclesForSaveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2043);
	}

	public static void NewDay()
	{
		try
		{
			foreach (int item in Organizations.Keys.ToList())
			{
				try
				{
					OrganizationData organizationData = GetOrganizationData(item);
					if (organizationData == null)
					{
						continue;
					}
					int time = NeptuneEvo.Table.Tasks.Repository.GetTime();
					foreach (int item2 in organizationData.AttackingCount.Keys.ToList())
					{
						if (time > item2 && organizationData.AttackingCount.ContainsKey(item2))
						{
							organizationData.AttackingCount.Remove(item2);
						}
					}
					foreach (int item3 in organizationData.ProtectingCount.Keys.ToList())
					{
						if (time > item3 && organizationData.ProtectingCount.ContainsKey(item3))
						{
							organizationData.ProtectingCount.Remove(item3);
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("NewDay Foreach Exception: " + ex.ToString());
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("NewDay Exception: " + ex2.ToString());
		}
	}

	public static List<ExtPlayer> GetMembersInOrganization(int id)
	{
		List<ExtPlayer> list = new List<ExtPlayer>();
		OrganizationData organizationData = GetOrganizationData(id);
		if (organizationData == null)
		{
			return list;
		}
		if (!AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value) || value == null)
		{
			return list;
		}
		OrganizationMemberData[] array;
		lock (value)
		{
			array = value.ToArray();
		}
		foreach (OrganizationMemberData organizationMemberData in array)
		{
			if (organizationMemberData != null && organizationMemberData.PlayerId >= 0)
			{
				ExtPlayer playerByID = PlayerLookup.GetPlayerByID(organizationMemberData.PlayerId);
				if (!(playerByID == null) && Trigger.IsPlayerTaskAlive(playerByID, organizationMemberData.PlayerId))
				{
					list.Add(playerByID);
				}
			}
		}
		return list;
	}

	public static void SendMessageToAllPlayers(int id, string message, bool isNotify = false, NotifyType notifyType = NotifyType.Success, int time = 3000)
	{
		try
		{
			OrganizationData organizationData = GetOrganizationData(id);
			if (organizationData == null)
			{
				return;
			}
			foreach (ExtPlayer item in GetMembersInOrganization(organizationData.Id))
			{
				if (!isNotify)
				{
					item.SendChatMessage(message);
				}
				else
				{
					Notify.Send(item, notifyType, NotifyPosition.BottomCenter, message, time);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendMessageToAllPlayers: " + ex.ToString());
		}
	}

	public static async Task<bool> UpgradeOrganization(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await UpgradeOrganization(live).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpgradeOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2169) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return false;
		}
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OrgUpgrate))
			{
				return false;
			}
			if (player.GetAccountData() == null)
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return false;
			}
			byte upgraded = organizationData.OfficeUpgrade;
			if (upgraded >= 2)
			{
				return false;
			}
			if (await Trigger.RunOnMainThreadAsync(() => Main.SafeEntityExists(player) && player.IsInVehicle, "UpgradeOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2194).ConfigureAwait(continueOnCapturedContext: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не должны находиться в транспорте во время покупки улучшения.", 3000);
				return false;
			}
			switch (upgraded)
			{
			case 0:
			{
				string operationKey = EconomyOperationKeys.ForAttempt("organization", "office_upgrade", player.GetUUID(), $"org:{organizationData.Id}:1", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "office_upgrade", Main.PricesSettings.FirstOrgPrice, "OrgUpgrade").ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает денег для улучшения семьи.", 3000);
					return false;
				}
				NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.FirstOrgPrice, $"OrgUpgrade({organizationData.Id})");
				break;
			}
			case 1:
				if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -Main.PricesSettings.SecondOrgPrice, "Улучшение семьи").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает Trace Coins для улучшения семьи.", 3000);
					return false;
				}
				NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.SecondOrgPrice, $"OrgUpgrade2({organizationData.Id})");
				break;
			}
			organizationData.OfficeUpgrade++;
			OrganizationProgress.OnOfficeUpgraded(organizationData);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (organizationData.StockLabel != null && Main.SafeEntityExists(organizationData.StockLabel))
				{
					organizationData.StockLabel.Delete();
				}
				if (organizationData.Stock)
				{
					organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + organizationData.Name), StockPositions[organizationData.OfficeUpgrade], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
				}
				else
				{
					organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + organizationData.Name + "\n~r~Не активен"), StockPositions[organizationData.OfficeUpgrade], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
				}
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null && characterData.InsideOrganizationID == organizationData.Id && Main.SafeEntityExists(player2) && !player2.IsInVehicle)
					{
						SeatingArrangements.LandingEnd(player2);
						SendPlayer(player2, force: true);
					}
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы улучшили семью!", 3000);
			}, "UpgradeOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2228).ConfigureAwait(continueOnCapturedContext: false);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == organizationData.Id).Set((global::Database.Organizations o) => o.OfficeUP, (sbyte)organizationData.OfficeUpgrade).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpgradeOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2265) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			NeptuneEvo.Core.GameLog.Money($"player({player.GetUUID()})", "server", Main.PricesSettings.StockPrice, $"OrgStockBuy({organizationData.Id})");
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("UpgradeOrganization Exception: " + ex.ToString());
		}
		return false;
	}

	public static bool BuyMemberSlots(ExtPlayer player, string type)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OrgUpgrate))
			{
				return false;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return false;
			}
			if (string.IsNullOrWhiteSpace(type) || !type.StartsWith("members_", StringComparison.Ordinal) || !int.TryParse(type.Substring("members_".Length), out var result) || !OrganizationProgress.TryGetSlotUpgrade(result, out var bonus, out var price))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное улучшение", 3000);
				return false;
			}
			int num = organizationData.MemberSlotsLevel + 1;
			if (result != num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (result < num) ? "Улучшение уже куплено" : "Сначала купите предыдущий уровень", 3000);
				return false;
			}
			lock (GetStockLock(organizationData.Id))
			{
				if (organizationData.Money < price)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне семьи", 3000);
					return false;
				}
				organizationData.Money -= price;
				organizationData.MemberSlotsLevel = result;
				OrganizationProgress.RecalcMaxMembers(organizationData);
			}
			organizationData.SaveProgress();
			NeptuneEvo.Core.GameLog.Money($"org({organizationData.Id})", "server", price, $"OrgMemberSlots({result})");
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMoney, $"Слоты участников +{bonus}: ${Wallet.Format(price)} → лимит {organizationData.MaxMembers}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Лимит участников увеличен до {organizationData.MaxMembers}", 3000);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"BuyMemberSlots Exception: {arg}");
		}
		return false;
	}

	[CustomEvent("server.org.create.buy")]
	public static async Task CreateOrganization(ExtPlayer player, bool isCrime, string orgName)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await CreateOrganization(live, isCrime, orgName);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2355) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_org_create_buyArgs.TryParse(new object[2] { isCrime, orgName }, out var _, out var _))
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
				if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				}
				else
				{
					if (player.IsOrganizationMemberData())
					{
						return;
					}
					if (characterData.AdminLVL == 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недоступно для администрации.", 3000);
						ClientEvents.client_org_create_close(player);
						return;
					}
					if (characterData.Warns >= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для создания семьи Вы не должны иметь предупреждений (Warns).", 3000);
						ClientEvents.client_org_create_close(player);
						return;
					}
					if (characterData.LVL < 3)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для создания семьи необходим как минимум 3 уровень.", 3000);
						ClientEvents.client_org_create_close(player);
						return;
					}
					if (!OrgNameHelper.TryValidate(orgName, out orgName, out string error2))
					{
						if (OrgNameHelper.HitsGlobalBlock(orgName))
						{
							sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
							Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, orgName), 0);
							ClientEvents.client_org_create_close(player);
						}
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error2 ?? "", 4500);
						return;
					}
					if (OrgNameHelper.IsNameTaken(orgName))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + orgName + " уже существует.", 3000);
						return;
					}
					string operationKey = EconomyOperationKeys.ForAttempt("organization", "create", player.GetUUID(), "name:" + orgName, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "create", Main.PricesSettings.CreateOrgPrice, "createOrg").ConfigureAwait(continueOnCapturedContext: false)))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает денег для создания семьи.", 3000);
						ClientEvents.client_org_create_close(player);
						return;
					}
					ClientEvents.client_org_create_close(player);
					House house = HouseManager.GetHouse(player, checkOwner: true);
					int houseId = -1;
					if (house != null)
					{
						HouseType houseType = HouseManager.HouseTypeList[house.Type];
						if (houseType != null && houseType.CraftPosition != null && houseType.StoragePosition != null)
						{
							houseId = house.ID;
						}
					}
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							DateTime date = DateTime.Now;
							await using ServerBD db = ServerDb.OpenMain();
							int id = await db.InsertWithInt32IdentityAsync(new global::Database.Organizations
							{
								OwnerUUID = characterData.UUID,
								Name = orgName,
								OfficeUP = 0,
								Customs = 0,
								Stock = 0,
								CrimeOptions = Convert.ToSByte(isCrime),
								PistolScheme = 0,
								PistolMk2Scheme = 0,
								Pistol50Scheme = 0,
								HeavyPistolScheme = 0,
								PumpShotgunScheme = 0,
								DoubleBarrelShotgunScheme = 0,
								SawnOffShotgunScheme = 0,
								MiniSMGScheme = 0,
								SMGMk2Scheme = 0,
								MachinePistolScheme = 0,
								MicroSMGScheme = 0,
								CombatPDWScheme = 0,
								CompactRifleScheme = 0,
								AssaultRifleScheme = 0,
								ArmorScheme = 0,
								Drugs = 0,
								Mats = 0,
								MedKits = 0,
								Money = 0L,
								Weapons = "[]",
								IsOpen = 0,
								Status = (sbyte)1,
								Ranks = JsonConvert.SerializeObject(OrganizationDefaultRanks),
								Discord = "",
								Salary = 0,
								Color = "{}",
								Date = date,
								Slogan = "",
								AttackingCount = "{}",
								ProtectingCount = "{}",
								HouseId = houseId,
								BoardsList = "",
								OrgLevel = 1,
								OrgExp = 0,
								Reputation = 0,
								MemberSlotsLevel = 0,
								MaxMembers = 20
							});
							Trigger.SetMainTask(() =>
							{
								try
								{
									OrganizationData organizationData = new OrganizationData
									{
										Id = id,
										OwnerUUID = characterData.UUID,
										Name = orgName,
										Status = true,
										Ranks = (NeptuneEvo.Utils.Repository.Clone(OrganizationDefaultRanks) ?? new Dictionary<int, RankData>(OrganizationDefaultRanks)),
										DefaultAccess = OrganizationDefaultAccess.ToList(),
										Date = date,
										Discord = "",
										Color = default,
										HouseId = houseId,
										OrgLevel = 1,
										OrgExp = 0,
										Reputation = 0,
										MemberSlotsLevel = 0,
										MaxMembers = 20
									};
									organizationData.CrimeOptions = isCrime;
									if (organizationData.CrimeOptions)
									{
										organizationData.DefaultAccess.Add(RankToAccess.OrgCrime);
										organizationData.DefaultAccess.Add(RankToAccess.InCar);
										organizationData.DefaultAccess.Add(RankToAccess.Pull);
										organizationData.DefaultAccess.Add(RankToAccess.Cuff);
										FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: true);
									}
									CreateOrgOfficeExitColShape(organizationData);
									organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + orgName + "\n~r~Не активен"), StockPositions[0], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
									Organizations.Add(id, organizationData);
									if (EnsureCreatedOrganizationOwner(player, organizationData))
									{
										SendPlayer(player);
										EventSys.SendCoolMsg(player, "Семья", "Создание семьи", "Поздравляем Вас с регистрацией собственной семьи - " + orgName + "!", "", 10000);
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Поздравляем Вас с регистрацией собственной семьи - " + orgName + "!", 5000);
										NeptuneEvo.Core.GameLog.Money($"player({characterData.UUID})", "server", Main.PricesSettings.CreateOrgPrice, $"CreateOrg({id})");
										if (house != null)
										{
											house.UpdateLabel();
										}
									}
								}
								catch (Exception e2)
								{
									NeptuneEvo.Debugs.Repository.Exception(e2);
								}
							}, "CreateOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2497);
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateOrganization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2443) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Manager admit rejected");
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("CreateOrganization Exception: " + ex.ToString());
			}
		}
	}

	public static void UpdateForMembers(int orgId, OrganizationOfficeTypeUpdate type, int count, bool unload = true, bool load = true)
	{
		try
		{
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData == null || !organizationData.Status)
			{
				return;
			}
			int item = OrganizationTypeList[organizationData.OfficeUpgrade].Item3;
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.InsideOrganizationID == orgId)
				{
					ClientEvents.OfficePropLoad(player, item, type.ToString(), count, unload, load);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateForMembers Exception: " + ex.ToString());
		}
	}

	public static void SendOrgStockCounters(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				string a = JsonConvert.SerializeObject(new List<string>
				{
					organizationData.Money.ToString(),
					organizationData.MedKits.ToString(),
					organizationData.Drugs.ToString(),
					organizationData.Materials.ToString(),
					NeptuneEvo.Chars.Repository.getCountToStockItems($"Organization_{organizationData.Id}")
				});
				ClientEvents.openStock(player, a);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendOrgStockCounters Exception: " + ex.ToString());
		}
	}

	public static void OpenOrgStock(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null && (organizationData.WarehouseSlot <= 0 || FamilyWarehouses.IsInside(player)))
				{
					sessionData.IsOrgStockActive = true;
					SendOrgStockCounters(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenOrgStock Exception: " + ex.ToString());
		}
	}

	public static void CraftBodyArmor(ExtPlayer player)
	{
		CraftingManager.NotifyResult(player, success: false, "Крафт бронежилетов перенесён на технические точки крафта семьи.");
	}

	public static void OpenStock(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (characterData.InsideOrganizationID == -1 && characterData.InsideHouseID == -1))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (organizationData.WarehouseSlot > 0)
			{
				if (FamilyWarehouses.IsInside(player))
				{
					OpenWeaponStock(player);
				}
			}
			else
			{
				if (!organizationData.Status)
				{
					return;
				}
				if (!organizationData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Склад семьи закрыт.", 3000);
					return;
				}
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData != null && organizationData.WarehouseMinRank > 0 && organizationMemberData.Rank < organizationData.WarehouseMinRank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточный ранг для склада", 3000);
				}
				else
				{
					OpenOrgStock(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenStock Exception: " + ex.ToString());
		}
	}

	public static void OpenWeaponStock(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!FamilyWarehouses.CanUseStock(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предметы семьи доступны только в купленном семейном складе.", 4000);
			}
			else if (organizationData.Status)
			{
				if (!organizationData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Склад семьи закрыт.", 3000);
					return;
				}
				player.GetSessionData().IsOrgStockActive = true;
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "Organization", organizationData.Id.ToString(), 6, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"]);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenWeaponStock Exception: " + ex.ToString());
		}
	}

	public static async Task inputStocks(ExtPlayer player, string action, int amount)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await inputStocks(live, action, amount).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "inputStocks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 2711) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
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
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.Status)
			{
				return;
			}
			if (!organizationData.IsOpenStock)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Склад семьи закрыт.", 3000);
				return;
			}
			object orgStockLockObj = GetStockLock(organizationData.Id);
			bool stockLockHeld = false;
			try
			{
				Monitor.Enter(orgStockLockObj, ref stockLockHeld);
				if (FamilyWarehouses.IsPropertyOperationPending(organizationData.Id) || sessionData.SelectData.SelectedStock != "money" || (organizationData.WarehouseSlot > 0 && !FamilyWarehouses.IsInside(player)))
				{
					return;
				}
				string text = action;
				string selectedStock;
				long stockContains;
				long playerHave;
				if (!(text == "put_stock"))
				{
					if (!(text == "take_stock"))
					{
						return;
					}
					selectedStock = sessionData.SelectData.SelectedStock;
					stockContains = 0L;
					playerHave = 0L;
					switch (selectedStock)
					{
					case "mats":
						stockContains = organizationData.Materials;
						playerHave = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", ItemId.Material, bagsToggled: false);
						if (playerHave + amount > NeptuneEvo.Chars.Repository.ItemsInfo[ItemId.Material].Stack)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InventoryFilled), 3000);
							return;
						}
						break;
					case "drugs":
						stockContains = organizationData.Drugs;
						playerHave = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", ItemId.Drugs, bagsToggled: false);
						if (playerHave + amount > 50)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InventoryFilled), 3000);
							return;
						}
						break;
					case "money":
						stockContains = organizationData.Money;
						playerHave = characterData.Money;
						break;
					case "medkits":
						stockContains = organizationData.MedKits;
						playerHave = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", ItemId.HealthKit, bagsToggled: false);
						break;
					}
					if (stockContains < amount)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseEmptyNet), 3000);
						return;
					}
					switch (selectedStock)
					{
					case "mats":
					{
						if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Material, amount) != 0)
						{
							return;
						}
						if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Material, amount) == -1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							return;
						}
						int num4 = organizationData.MaterialsMultiplier();
						organizationData.Materials -= amount;
						int num2 = organizationData.MaterialsMultiplier();
						if (num4 != num2)
						{
							UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Materials, num2);
						}
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMats, $"Взял со склада материалы (x{amount})");
						break;
					}
					case "drugs":
					{
						if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Drugs, amount) != 0)
						{
							return;
						}
						if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Drugs, amount) == -1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							return;
						}
						int num3 = organizationData.DrugsMultiplier();
						organizationData.Drugs -= amount;
						int num2 = organizationData.DrugsMultiplier();
						if (num3 != num2)
						{
							UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Drugs, num2);
						}
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeDrugs, $"Взял со склада наркотики (x{amount})");
						break;
					}
					case "money":
					{
						int num5 = organizationData.MoneyMultiplier();
						organizationData.Money -= amount;
						organizationData.Money = Math.Max(0L, organizationData.Money);
						int num2 = organizationData.MoneyMultiplier();
						if (num5 != num2)
						{
							UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Money, num2);
						}
						EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("organization", "stock_take", characterData.UUID, characterData.UUID, $"org:{organizationData.Id}:amt:{amount}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "organization", "stock_take", characterData.UUID, amount, "takeStock");
						NeptuneEvo.Core.GameLog.Money($"org({organizationData.Id})", $"player({characterData.UUID})", amount, "takeStock");
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMoney, "$" + Wallet.Format(amount), BalanceLogKind.StockOut);
						break;
					}
					case "medkits":
					{
						if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.HealthKit, amount) != 0)
						{
							return;
						}
						if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit, amount) == -1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							return;
						}
						int num = organizationData.MedKitsMultiplier();
						organizationData.MedKits -= amount;
						int num2 = organizationData.MedKitsMultiplier();
						if (num != num2)
						{
							UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.MedKits, num2);
						}
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMedkits, $"Взял со склада аптечки (x{amount})");
						break;
					}
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"На складе осталось {stockContains - amount}, у Вас {playerHave + amount}", 3000);
					return;
				}
				selectedStock = sessionData.SelectData.SelectedStock;
				stockContains = 0L;
				playerHave = 0L;
				switch (selectedStock)
				{
				case "mats":
					stockContains = organizationData.Materials;
					if (stockContains + amount > MaxMats)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseTooMuch), 3000);
						return;
					}
					playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Material);
					break;
				case "drugs":
					stockContains = organizationData.Drugs;
					if (stockContains + amount > 10000)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NarkoWarehouseTooMuch), 3000);
						return;
					}
					playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Drugs);
					break;
				case "money":
					stockContains = organizationData.Money;
					playerHave = characterData.Money;
					break;
				case "medkits":
					stockContains = organizationData.MedKits;
					playerHave = NeptuneEvo.Chars.Repository.getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.HealthKit);
					break;
				}
				if (playerHave < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
					return;
				}
				switch (selectedStock)
				{
				case "mats":
				{
					int num10 = organizationData.MaterialsMultiplier();
					organizationData.Materials += amount;
					OrganizationProgress.AddExp(organizationData, Math.Max(1, amount / 10));
					int num11 = organizationData.MaterialsMultiplier();
					if (num10 != num11)
					{
						UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Materials, num11);
					}
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Material, amount);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMats, $"Положил на склад материалы (x{amount})");
					OrgContractsHelper.TryBumpFromGameplay(organizationData, "supply_run", amount);
					break;
				}
				case "drugs":
				{
					int num8 = organizationData.DrugsMultiplier();
					organizationData.Drugs += amount;
					int num9 = organizationData.DrugsMultiplier();
					if (num8 != num9)
					{
						UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Drugs, num9);
					}
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Drugs, amount);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeDrugs, $"Положил на склад наркотики (x{amount})");
					break;
				}
				case "money":
				{
					if (stockLockHeld)
					{
						Monitor.Exit(orgStockLockObj);
						stockLockHeld = false;
					}
					SemaphoreSlim gate = TreasuryBalance.OrganizationGate(organizationData.Id);
					await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
					int beforeMulti;
					bool flag;
					try
					{
						long before = organizationData.Money;
						beforeMulti = organizationData.MoneyMultiplier();
						long next = before + amount;
						string operationKey = EconomyOperationKeys.ForAttempt("organization", "stock_put", characterData.UUID, $"org:{organizationData.Id}:amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						flag = await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "stock_put", amount, "putStock", null, TreasuryBalance.SetOrganization(organizationData.Id, next)).ConfigureAwait(continueOnCapturedContext: false);
						if (flag)
						{
							organizationData.Money = TreasuryBalance.Merge(organizationData.Money, before, next);
						}
					}
					finally
					{
						gate.Release();
					}
					if (!flag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
						return;
					}
					int num12 = organizationData.MoneyMultiplier();
					if (beforeMulti != num12)
					{
						UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.Money, num12);
					}
					NeptuneEvo.Core.GameLog.Money($"player({characterData.UUID})", $"org({organizationData.Id})", amount, "putStock");
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMoney, "$" + Wallet.Format(amount), BalanceLogKind.StockIn);
					break;
				}
				case "medkits":
				{
					int num6 = organizationData.MedKitsMultiplier();
					organizationData.MedKits += amount;
					int num7 = organizationData.MedKitsMultiplier();
					if (num6 != num7)
					{
						UpdateForMembers(organizationData.Id, OrganizationOfficeTypeUpdate.MedKits, num7);
					}
					NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.HealthKit, amount);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeMedkits, $"Положил на склад аптечки (x{amount})");
					break;
				}
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"На складе осталось {stockContains + amount}, у Вас {playerHave - amount}", 3000);
			}
			finally
			{
				if (stockLockHeld)
				{
					Monitor.Exit(orgStockLockObj);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("inputStocks Exception: " + ex.ToString());
		}
	}

	public static void Perform(ExtPlayer player)
	{
		NeptuneEvo.Organizations.Create.Repository.Init(player);
	}

	public static void Take(ExtPlayer player)
	{
		SendPlayer(player);
	}

	[Interaction(ColShapeEnums.OrgCreate, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
		{
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
			}
			else if (sessionData.Follower != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы кого-то тащите", 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_org", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_org", 0, 0, 0);
			}
		}
	}

	[Interaction(ColShapeEnums.Organizations, false, false)]
	public static void OnOrganizations(ExtPlayer player, int intid)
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
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
				return;
			}
			if (sessionData.Follower != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы кого-то тащите", 3000);
				return;
			}
			switch (intid)
			{
			case 1:
			{
				if (characterData.InsideOrganizationID == -1 && characterData.InsideHouseID == -1)
				{
					break;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null && organizationData.Status)
				{
					if (!organizationData.Schemes["Armor"])
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Недоступно для вашей семьи.", 5000);
					}
					else
					{
						CraftBodyArmor(player);
					}
				}
				break;
			}
			case 2:
				OpenStock(player);
				break;
			case 3:
				player.ResetData("_garage.isHouse");
				SetVehicleIntoGarage(player);
				break;
			case 4:
				RemovePlayerFromGarage(player);
				break;
			case 5:
				if (!player.IsInVehicle)
				{
					player.ResetData("_garage.isHouse");
					SendPlayerToGarage(player);
				}
				break;
			case 6:
				if (!player.IsInVehicle)
				{
					RemovePlayer(player);
				}
				break;
			case 7:
				if (!player.IsInVehicle)
				{
					if (!player.IsOrganizationMemberData())
					{
						NeptuneEvo.Organizations.Create.Repository.Init(player);
					}
					else
					{
						SendPlayer(player);
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Interaction Exception: " + ex.ToString());
		}
	}

	private static void callback_organizations(ExtPlayer player, string listItem)
	{
		try
		{
			if (!string.IsNullOrEmpty(listItem) && player.IsCharacterData() && listItem == "createorg")
			{
				FrameListData frameListData = new FrameListData();
				frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.Famka);
				frameListData.Callback = callback_organizations1;
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.OfficePreview), "ofprev"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.GaragePreview), "garprev"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.CreatePrice, Main.PricesSettings.CreateOrgPrice), "createorg"));
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_organizations Exception: " + ex.ToString());
		}
	}

	private static void callback_organizations1(ExtPlayer player, string listItem)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				callback_organizations1(player, listItem);
			}, "callback_organizations1", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3302).GetAwaiter().GetResult();
			return;
		}
		try
		{
			if (string.IsNullOrEmpty(listItem) || !player.IsCharacterData())
			{
				return;
			}
			switch (listItem)
			{
			case "ofprev":
				ClientEvents.freeze(player, true);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, OrganizationTypeList[0].Item2, Dimensions.RequestPrivateDimension(player.Value), instancedFullVoiceAndRadioReset: false);
				ClientEvents.setmyview(player, 1);
				break;
			case "garprev":
				ClientEvents.freeze(player, true);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, FamilyGarageLayout.EntryPosition, Dimensions.RequestPrivateDimension(player.Value), instancedFullVoiceAndRadioReset: false);
				ClientEvents.world_scene(player, "garageOffice");
				player.Rotation = new Vector3(0f, 0f, FamilyGarageLayout.EntryHeading);
				ClientEvents.setmyview(player, 0);
				break;
			case "createorg":
				if (player.IsOrganizationMemberData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже находитесь в семье.", 5000);
				}
				else
				{
					Trigger.OpenConfirmDialog(player, "CreateOrg", $"Вы уверены, что хотите создать свою семью? Названием семьи служит Ваша фамилия, при создании за сумму {Main.PricesSettings.CreateOrgPrice}$ Вы получаете гараж на 5 т.с и офис начального уровня, а так же семейный чат (/fc /fcb).");
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_organizations1 Exception: " + ex.ToString());
		}
	}

	public static void SendPlayerToGarage(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				SendPlayerToGarage(player);
			}, "SendPlayerToGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3347).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, FamilyGarageLayout.EntryPosition, organizationData.GetDimension(), instancedFullVoiceAndRadioReset: false);
					ClientEvents.world_scene(player, "garageOffice");
					player.Rotation = new Vector3(0f, 0f, FamilyGarageLayout.EntryHeading);
					characterData.InsideGarageID = -1;
					characterData.InsideHouseID = -1;
					characterData.InsideOrganizationID = organizationData.Id;
					CustomColShape.ClearPlayerInteractionState(player);
					CustomColShape.BindInteraction(player, ColShapeEnums.Organizations, 4);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendPlayerToGarage Exception: " + ex.ToString());
		}
	}

	public static void RemovePlayerFromGarage(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				RemovePlayerFromGarage(player);
			}, "RemovePlayerFromGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3377).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			OrganizationData orgData = player.GetOrganizationData();
			if (orgData == null)
			{
				return;
			}
			ClientEvents.world_scene(player, string.Empty);
			if (player.HasData("_garage.isHouse"))
			{
				House house = HouseManager.Houses.Find((House x) => x.ID == orgData.HouseId);
				if (house != null)
				{
					Garage garageData = house.GetGarageData();
					if (garageData != null)
					{
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, garageData.Position + new Vector3(0.0, 0.0, 1.2), 0u, instancedFullVoiceAndRadioReset: false);
						player.ResetData("_garage.isHouse");
						characterData.InsideOrganizationID = -1;
						CustomColShape.ClearPlayerInteractionState(player);
					}
				}
			}
			else if (characterData.InsideOrganizationID != -1)
			{
				characterData.InsideOrganizationID = -1;
				SendPlayer(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemovePlayerFromGarage Exception: " + ex.ToString());
		}
	}

	public static void SendPlayer(ExtPlayer player, bool force = false)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				SendPlayer(player, force);
			}, "SendPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3420).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && (force || characterData.InsideOrganizationID == -1))
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, OrganizationTypeList[organizationData.OfficeUpgrade].Item2, organizationData.GetDimension(), instancedFullVoiceAndRadioReset: false);
					ClientEvents.world_scene(player, "familyOffice");
					characterData.InsideGarageID = -1;
					characterData.InsideHouseID = -1;
					player.ResetData("_garage.isHouse");
					player.Rotation = new Vector3(0f, 0f, OrganizationTypeList[organizationData.OfficeUpgrade].Item1);
					characterData.InsideOrganizationID = organizationData.Id;
					CustomColShape.ClearPlayerInteractionState(player);
					CustomColShape.BindInteraction(player, ColShapeEnums.Organizations, 6);
					ClientEvents.OfficeAllPropLoad(player, OrganizationTypeList[organizationData.OfficeUpgrade].Item3, organizationData.MoneyMultiplier(), organizationData.DrugsMultiplier(), organizationData.MedKitsMultiplier(), organizationData.MaterialsMultiplier());
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendPlayer Exception: " + ex.ToString());
		}
	}

	public static void RemovePlayer(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				RemovePlayer(player);
			}, "RemovePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3453).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.InsideOrganizationID != -1)
			{
				Vector3 position = FamilyGarageLayout.Position;
				if (player.Position.DistanceTo(position) < 5f)
				{
					RemovePlayerFromGarage(player);
					return;
				}
				ClientEvents.world_scene(player, string.Empty);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(-113.12018, -606.1072, 36.280727), 0u, instancedFullVoiceAndRadioReset: false);
				player.Rotation = new Vector3(0.0, 0.0, -111.6404);
				characterData.InsideOrganizationID = -1;
				CustomColShape.ClearPlayerInteractionState(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemovePlayer Exception: " + ex.ToString());
		}
	}

	private static OrganizationMemberData ParseOrgMemberRow(DataRow Row, int orgId)
	{
		List<RankToAccess> list = JsonConvert.DeserializeObject<List<RankToAccess>>(Row["access"]?.ToString() ?? "") ?? new List<RankToAccess>();
		List<RankToAccess> list2 = JsonConvert.DeserializeObject<List<RankToAccess>>(Row["lock"]?.ToString() ?? "") ?? new List<RankToAccess>();
		list.RemoveAll((RankToAccess a) => FamilyRemovedAccess.Contains(a));
		list2.RemoveAll((RankToAccess a) => FamilyRemovedAccess.Contains(a));
		return new OrganizationMemberData
		{
			UUID = Convert.ToInt32(Row["uuid"]),
			Name = (Row["name"].ToString() ?? ""),
			Id = orgId,
			Rank = Convert.ToByte(Row["rank"]),
			Date = Convert.ToDateTime(Row["date"]),
			LastLoginDate = Convert.ToDateTime(Row["lastLoginDate"]),
			Avatar = (Row["avatar"].ToString() ?? ""),
			Time = (JsonConvert.DeserializeObject<TimeInfo>(Row["time"].ToString() ?? "{}") ?? new TimeInfo()),
			TasksData = JsonConvert.DeserializeObject<TableTaskPlayerData[]>(Row["tasks"].ToString() ?? "[]"),
			DepartmentId = DepartmentPersistence.ReadMemberDepartmentId(Row),
			DepartmentRank = DepartmentPersistence.ReadMemberDepartmentRank(Row),
			Access = list,
			Lock = list2,
			Warns = Convert.ToByte(Row["warns"]),
			InvitedBy = ((Row["invited_by"] != DBNull.Value && Row["invited_by"] != null) ? (Row["invited_by"].ToString() ?? "") : "")
		};
	}

	public static OrganizationMemberData? FindOrganizationMemberData(int uuid)
	{
		return AllMembers.Values.SelectMany((List<OrganizationMemberData> list) => list).FirstOrDefault((OrganizationMemberData member) => member.UUID == uuid);
	}

	public static bool EnsureCreatedOrganizationOwner(ExtPlayer creator, OrganizationData organization)
	{
		CharacterData characterData = creator.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (creator.AddOrganizationMemberData(organization.Id, 3))
		{
			return true;
		}
		int playerId = creator.Value;
		int generation = creator.GetSessionData()?.SessionGeneration ?? 0;
		DateTime now = DateTime.Now;
		OrganizationMemberData member = new OrganizationMemberData
		{
			UUID = characterData.UUID,
			Name = creator.GetName(),
			Id = organization.Id,
			Rank = 3,
			Date = now,
			LastLoginDate = now
		};
		bool flag = DurableWorkRegistry.Enqueue("organization:owner-membership:" + organization.Id + ":" + organization.Date.Ticks, async (CancellationToken ct) =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
			bool applied = false;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer player;
				if (!Organizations.TryGetValue(organization.Id, out OrganizationData value) || value != organization || !organization.Status)
				{
					applied = true;
				}
				else if (FindOrganizationMemberData(member.UUID) != null)
				{
					applied = true;
				}
				else if (Trigger.TryGetPlayerGeneration(playerId, generation, out player) && (object)player == creator && player.GetUUID() == member.UUID)
				{
					applied = player.AddOrganizationMemberData(member.Id, member.Rank);
					if (applied)
					{
						SendPlayer(player);
					}
				}
				else if (Members.TryAdd(member, organization: true))
				{
					RegisterOrganizationMember(member);
					applied = true;
				}
			}, budget.Token, "EnsureCreatedOrganizationOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3527).ConfigureAwait(continueOnCapturedContext: false);
			return applied;
		});
		if (!flag)
		{
			Log.Write($"Created organization owner retention rejected org={organization.Id} uuid={member.UUID}", nLog.Type.Error);
		}
		return flag;
	}

	public static void RegisterOrganizationMember(OrganizationMemberData member)
	{
		KeyValuePair<int, List<OrganizationMemberData>>[] array = AllMembers.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, List<OrganizationMemberData>> keyValuePair = array[i];
			if (keyValuePair.Value.Any((OrganizationMemberData existing) => existing.UUID == member.UUID))
			{
				AllMembers[keyValuePair.Key] = keyValuePair.Value.Where((OrganizationMemberData existing) => existing.UUID != member.UUID).ToList();
			}
		}
		AllMembers.AddOrUpdate(member.Id, (int _) => new List<OrganizationMemberData> { member }, (int _, List<OrganizationMemberData> list) => list.Concat(new OrganizationMemberData[1] { member }).ToList());
	}

	public static void UnloadOrgMembers(int orgId)
	{
		if (AllMembers.ContainsKey(orgId))
		{
			AllMembers.TryRemove(orgId, out List<OrganizationMemberData> _);
		}
		OrgLoadVersions.AddOrUpdate(orgId, 1L, (int _, long version) => version + 1);
		LoadedOrgMembers.TryRemove(orgId, out var _);
	}

	public static void EnsureOrgMembers(int orgId)
	{
		if (!LazyOrgMembers || orgId <= 0 || LoadedOrgMembers.ContainsKey(orgId))
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await EnsureOrgMembersAsync(orgId).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureOrgMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3570) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write($"EnsureOrgMembers admit rejected org={orgId}");
			}
		}
		else
		{
			EnsureOrgMembersAsync(orgId).GetAwaiter().GetResult();
		}
	}

	public static Task<bool> EnsureOrgMembersAsync(int orgId)
	{
		if (!LazyOrgMembers || orgId <= 0 || LoadedOrgMembers.ContainsKey(orgId))
		{
			return Task.FromResult(result: true);
		}
		return OrgMemberLoads.RunAsync(orgId, async () =>
		{
			if (LoadedOrgMembers.ContainsKey(orgId))
			{
				return true;
			}
			long version = OrgLoadVersions.GetOrAdd(orgId, 0L);
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(default, 10000);
			Members.LoadFence fence = await Members.WatchLoadAsync(orgId, organization: true, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				long revision = fence.Version;
				try
				{
					using MySqlCommand cmd = new MySqlCommand("SELECT * FROM `orgranks` WHERE `id`=@id");
					cmd.Parameters.AddWithValue("@id", orgId);
					using DataTable rows = await MySQL.ReadAsync(cmd, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					List<OrganizationMemberData> loaded = new List<OrganizationMemberData>(rows.Rows.Count);
					foreach (DataRow item in rows.Rows.Cast<DataRow>())
					{
						loaded.Add(ParseOrgMemberRow(item, orgId));
					}
					bool applied = false;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Organizations.TryGetValue(orgId, out OrganizationData value) && value.Status && OrgLoadVersions.GetOrAdd(orgId, 0L) == version && fence.Version == revision)
						{
							if (!AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value2))
							{
								value2 = new List<OrganizationMemberData>();
								AllMembers[orgId] = value2;
							}
							value2 = value2.ToList();
							HashSet<int> hashSet = new HashSet<int>(from member in AllMembers.Values.SelectMany((List<OrganizationMemberData> members) => members)
								select member.UUID);
							foreach (OrganizationMemberData item2 in loaded)
							{
								if (!Members.IsPending(item2.UUID, organization: true) && hashSet.Add(item2.UUID))
								{
									value2.Add(item2);
								}
							}
							AllMembers[orgId] = value2;
							LoadedOrgMembers.TryAdd(orgId, 0);
							applied = true;
						}
					}, budget.Token, "EnsureOrgMembersAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3597).ConfigureAwait(continueOnCapturedContext: false);
					return applied;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception arg)
				{
					Log.Write($"EnsureOrgMembers Exception: {arg}");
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

	public static OrganizationMemberData? GetOrganizationMemberData(int uuid)
	{
		foreach (List<OrganizationMemberData> item in AllMembers.Values.ToList())
		{
			OrganizationMemberData organizationMemberData = item.FirstOrDefault((OrganizationMemberData p) => p.UUID == uuid);
			if (organizationMemberData != null)
			{
				return organizationMemberData;
			}
		}
		if (!LazyOrgMembers)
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
				CommandText = "SELECT * FROM `orgranks` WHERE `uuid`=@uuid LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return null;
			}
			int orgId = Convert.ToInt32(dataTable.Rows[0]["id"]);
			EnsureOrgMembers(orgId);
			return GetOrganizationMemberData(uuid, orgId);
		}
		catch (Exception ex)
		{
			Log.Write("GetOrganizationMemberData uuid Exception: " + ex.ToString());
			return null;
		}
	}

	public static OrganizationMemberData? GetOrganizationMemberData(string name)
	{
		foreach (List<OrganizationMemberData> item in AllMembers.Values.ToList())
		{
			OrganizationMemberData organizationMemberData = item.FirstOrDefault((OrganizationMemberData p) => p.Name.Equals(name));
			if (organizationMemberData != null)
			{
				return organizationMemberData;
			}
		}
		if (!LazyOrgMembers || string.IsNullOrEmpty(name))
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
				CommandText = "SELECT * FROM `orgranks` WHERE `name`=@name LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@name", name);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return null;
			}
			int orgId = Convert.ToInt32(dataTable.Rows[0]["id"]);
			EnsureOrgMembers(orgId);
			return GetOrganizationMemberData(name, orgId);
		}
		catch (Exception ex)
		{
			Log.Write("GetOrganizationMemberData name Exception: " + ex.ToString());
			return null;
		}
	}

	public static OrganizationMemberData? GetOrganizationMemberData(int uuid, int orgId)
	{
		EnsureOrgMembers(orgId);
		if (AllMembers.ContainsKey(orgId))
		{
			OrganizationMemberData organizationMemberData = AllMembers[orgId].FirstOrDefault((OrganizationMemberData p) => p.UUID == uuid);
			if (organizationMemberData != null)
			{
				return organizationMemberData;
			}
		}
		return null;
	}

	public static OrganizationMemberData? GetOrganizationMemberData(string name, int orgId)
	{
		EnsureOrgMembers(orgId);
		if (AllMembers.ContainsKey(orgId))
		{
			OrganizationMemberData organizationMemberData = AllMembers[orgId].FirstOrDefault((OrganizationMemberData p) => p.Name.Equals(name));
			if (organizationMemberData != null)
			{
				return organizationMemberData;
			}
		}
		return null;
	}

	public static void RemoveOrganizationMemberData(string name)
	{
		try
		{
			OrganizationMemberData memberFractionData = GetOrganizationMemberData(name);
			if (memberFractionData != null)
			{
				AllMembers[memberFractionData.Id] = AllMembers[memberFractionData.Id].Where((OrganizationMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveOrganizationMemberData(int uuid)
	{
		try
		{
			OrganizationMemberData memberFractionData = GetOrganizationMemberData(uuid);
			if (memberFractionData != null)
			{
				AllMembers[memberFractionData.Id] = AllMembers[memberFractionData.Id].Where((OrganizationMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveOrganizationMemberData(string name, int orgId)
	{
		try
		{
			OrganizationMemberData memberFractionData = GetOrganizationMemberData(name, orgId);
			if (memberFractionData != null)
			{
				AllMembers[orgId] = AllMembers[orgId].Where((OrganizationMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static void RemoveOrganizationMemberData(int uuid, int orgId)
	{
		try
		{
			OrganizationMemberData memberFractionData = GetOrganizationMemberData(uuid, orgId);
			if (memberFractionData != null)
			{
				AllMembers[orgId] = AllMembers[orgId].Where((OrganizationMemberData member) => member != memberFractionData).ToList();
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromAllMembersOffline Exception: " + ex.ToString());
		}
	}

	public static string GetOrganizationRankName(int orgId, int rank)
	{
		OrganizationData organizationData = GetOrganizationData(orgId);
		if (organizationData != null && organizationData.Ranks.ContainsKey(rank))
		{
			return organizationData.Ranks[rank].Name;
		}
		return "Без ранга";
	}

	private static string GetOrganizationTag(OrganizationData organizationData)
	{
		if (organizationData == null || string.IsNullOrWhiteSpace(organizationData.Tag))
		{
			return "";
		}
		return "[" + organizationData.Tag.ToUpper() + "]";
	}

	private static string GetFcChatTags(int orgId, int _)
	{
		OrganizationData organizationData = GetOrganizationData(orgId);
		if (organizationData == null)
		{
			return "";
		}
		return GetOrganizationTag(organizationData);
	}

	public static string GetFamilyChatColorPrefix(OrganizationData? organizationData)
	{
		string text = organizationData?.ColorSchema?.ChatColor?.Trim();
		if (string.IsNullOrWhiteSpace(text) || text.Length != 7 || text[0] != '#')
		{
			text = "#50C878";
		}
		else
		{
			for (int i = 1; i < 7; i++)
			{
				char c = text[i];
				if ((c < '0' || c > '9') && (c < 'a' || c > 'f') && (c < 'A' || c > 'F'))
				{
					text = "#50C878";
					break;
				}
			}
		}
		return "!{" + text + "}";
	}

	public static void organizationChat(ExtPlayer player, string message)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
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
				string text = (organizationData.Ranks.ContainsKey(organizationMemberData.Rank) ? (organizationData.Ranks[organizationMemberData.Rank].Name + " ") : "Нет ");
				string message2 = GetFamilyChatColorPrefix(organizationData) + "[FC]" + GetFcChatTags(organizationData.Id, organizationMemberData.DepartmentId) + " " + text + player.Name.Replace('_', ' ') + " (" + player.Value + "): " + Commands.RainbowExploit(message);
				foreach (ExtPlayer item in GetMembersInOrganization(organizationData.Id))
				{
					NAPI.Chat.SendChatMessageToPlayer(item, message2);
				}
				NeptuneEvo.Core.GameLog.AddInfo($"(FCChat({organizationData.Id})) player({characterData.UUID}) {message}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("organizationChat Exception: " + ex.ToString());
		}
	}

	public static void organizationChatOOC(ExtPlayer player, string message)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationData organizationData = GetOrganizationData(organizationMemberData.Id);
			if (organizationData == null)
			{
				return;
			}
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
				string text = (organizationData.Ranks.ContainsKey(organizationMemberData.Rank) ? (organizationData.Ranks[organizationMemberData.Rank].Name + " ") : "Нет ");
				string message2 = GetFamilyChatColorPrefix(organizationData) + "(( [FC]" + GetFcChatTags(organizationData.Id, organizationMemberData.DepartmentId) + " " + text + player.Name.Replace('_', ' ') + " (" + player.Value + "): " + Commands.RainbowExploit(message) + " ))";
				foreach (ExtPlayer item in GetMembersInOrganization(organizationData.Id))
				{
					NAPI.Chat.SendChatMessageToPlayer(item, message2);
				}
				NeptuneEvo.Core.GameLog.AddInfo($"(FCBChat({organizationData.Id})) player({characterData.UUID}) {message}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("organizationChatOOC Exception: " + ex.ToString());
		}
	}

	public static OrganizationData? GetOrganizationDataByHouseId(int houseId)
	{
		return Organizations.Values.ToList().Find((OrganizationData x) => x.HouseId == houseId);
	}

	public static bool IsMansion(int houseId)
	{
		return GetOrganizationDataByHouseId(houseId) != null;
	}

	public static void SendOrgMessage(int orgId, string message)
	{
		try
		{
			string message2 = GetFamilyChatColorPrefix(GetOrganizationData(orgId)) + "[ORG] " + message;
			foreach (ExtPlayer item in GetMembersInOrganization(orgId))
			{
				NAPI.Chat.SendChatMessageToPlayer(item, message2);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendOrgMessage: " + ex.ToString());
		}
	}

	public static void SetVehicleIntoGarage(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				SetVehicleIntoGarage(player);
			}, "SetVehicleIntoGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3915).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				SendPlayerToGarage(player);
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Organization && player.VehicleSeat == 0 && vehicleLocalData.Fraction == organizationData.Id && organizationData.Vehicles.TryGetValue(vehicleLocalData.NumberPlate, out OrganizationVehicleData value) && value.garageId >= 0 && value.garageId < GaragePositions.Length)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, FamilyGarageLayout.EntryPosition, organizationData.GetDimension(), instancedFullVoiceAndRadioReset: false);
					ClientEvents.world_scene(player, "garageOffice");
					player.Rotation = new Vector3(0f, 0f, FamilyGarageLayout.EntryHeading);
					characterData.InsideGarageID = -1;
					characterData.InsideHouseID = -1;
					characterData.InsideOrganizationID = organizationData.Id;
					CustomColShape.ClearPlayerInteractionState(player);
					CustomColShape.BindInteraction(player, ColShapeEnums.Organizations, 4);
					int petrol = vehicleLocalData.Petrol;
					float dirt = 0f;
					VehicleLocalStateData vehicleLocalStateData = extVehicle.GetVehicleLocalStateData();
					if (vehicleLocalStateData != null)
					{
						dirt = vehicleLocalStateData.Dirt;
					}
					VehicleStreaming.DeleteVehicle(extVehicle);
					uint hashKey = NAPI.Util.GetHashKey(value.model);
					Vector3 pos = GaragePositions[value.garageId];
					float rot = GarageRotations[value.garageId];
					string numberPlate = vehicleLocalData.NumberPlate;
					uint dimension = organizationData.GetDimension();
					int id = organizationData.Id;
					int rank = value.rank;
					ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(hashKey, pos, rot, 0, 0, numberPlate, byte.MaxValue, locked: true, engine: false, dimension, petrol, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, id, -1, JobsId.None, dirt, rank);
					if (extVehicle2 != null && value.customization != null)
					{
						VehicleManager.OrgApplyCustomization(extVehicle2, value.customization);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetVehicleIntoGarage Exception: " + ex.ToString());
		}
	}

	public static void GetVehicleFromGarage(ExtPlayer player, ExtVehicle vehicle, int orgId)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				GetVehicleFromGarage(player, vehicle, orgId);
			}, "GetVehicleFromGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Manager.cs", 3978).GetAwaiter().GetResult();
		}
		else
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			try
			{
				OrganizationData organizationData = GetOrganizationData(orgId);
				if (organizationData == null)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				characterData.InsideOrganizationID = -1;
				Step = (byte)((Step + 1) % OutsideGarage.Length);
				Vector3 position;
				if (!player.HasData("_garage.isHouse"))
				{
					position = ((Step >= OutsideGarage.Length) ? (OutsideGarage[0] + new Vector3(0f, 0f, 0.3f)) : (OutsideGarage[Step] + new Vector3(0f, 0f, 0.3f)));
				}
				else
				{
					Garage garage = HouseManager.Houses.FirstOrDefault((House x) => x.ID == organizationData.HouseId)?.GetGarageData();
					if (garage?.Position != null)
					{
						position = garage.Position;
					}
					else
					{
						position = ((Step >= OutsideGarage.Length) ? (OutsideGarage[0] + new Vector3(0f, 0f, 0.3f)) : (OutsideGarage[Step] + new Vector3(0f, 0f, 0.3f)));
					}
				}
				TeleportDetectMonitor.ChangeDimensionArmed(player);
				VehicleSlapperDetectMonitor.MoveVehicleArmed(vehicle, position, new Vector3(-0.13580611f, 0.10856849f, 70.13379f), 0u);
				if (organizationData.Vehicles.TryGetValue(vehicle.NumberPlate, out OrganizationVehicleData value))
				{
					vehicleLocalData.Access = VehicleAccess.Organization;
					if (value.customization != null)
					{
						VehicleManager.OrgApplyCustomization(vehicle, value.customization);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"GetVehicleFromGarage Exception: {arg}");
			}
		}
	}

	public static void SpawnOrganizationCar(int orgId, string number, OrganizationVehicleData vehicleOrgData, Vector3? pos = null, float rot = 0f)
	{
		try
		{
			OrganizationData organizationData = GetOrganizationData(orgId);
			if (organizationData != null && organizationData.Vehicles.ContainsKey(number) && vehicleOrgData.garageId >= 0 && vehicleOrgData.garageId < 15 && !Ticket.IsVehicleTickets(number, VehicleTicketType.Organization))
			{
				OrganizationVehicleData organizationVehicleData = organizationData.Vehicles[number];
				if (pos != null && ((pos.X > -1410f && pos.X < -1350f && pos.Y > -515f && pos.Y < -450f && pos.Z > 45f && pos.Z < 85f) || FamilyGarageLayout.Position.DistanceTo(pos) < 60f || (pos.X > -1090f && pos.X < -1030f && pos.Y > -145f && pos.Y < -85f && pos.Z > -65f && pos.Z < -48f)))
				{
					pos = null;
				}
				organizationData.Used[vehicleOrgData.garageId] = true;
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleOrgData.model), pos ?? GaragePositions[vehicleOrgData.garageId], (pos != null) ? rot : GarageRotations[vehicleOrgData.garageId], 0, 0, number, byte.MaxValue, locked: true, engine: false, (!(pos != null)) ? organizationData.GetDimension() : 0u, fr: orgId, minrank: vehicleOrgData.rank, petrol: vehicleOrgData.petrol, workdriv: -1, cm: false, cd: false, cmk: false, by: "NONE", acc: VehicleAccess.OrganizationGarage, numb: -1, work: JobsId.None, dirt: vehicleOrgData.dirt);
				if (extVehicle != null && organizationVehicleData.customization != null)
				{
					VehicleManager.OrgApplyCustomization(extVehicle, organizationVehicleData.customization);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SpawnOrganizationCars Foreach Exception: " + ex.ToString());
		}
	}
}
