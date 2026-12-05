using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Businesses.VehicleMarket;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Players.Phone.Property.House;
using NeptuneEvo.Premium;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class HouseManager : Script
{
	public sealed class HouseBootRow
	{
		public int Id;

		public int OwnerUuid;

		public string Owner = string.Empty;

		public int Type;

		public Vector3 Position = new Vector3();

		public long Price;

		public bool Locked;

		public int Garage;

		public int Bank;

		public Dictionary<int, ResidentData> Roommates = new Dictionary<int, ResidentData>();

		public bool Healkit;

		public bool Alarm;

		public bool PersonalMechanic;

		public DateTime PersonalMechanicLastPay = DateTime.MinValue;

		public bool IsSave;
	}

	private static readonly nLog Log = new nLog("Houses.HouseManager");

	private static int _moneyAttemptSeq;

	private static readonly ConcurrentDictionary<int, object> HouseBuyLocks = new ConcurrentDictionary<int, object>();

	public static List<House> Houses = new List<House>();

	public static readonly ConcurrentDictionary<int, House> HousesById = new ConcurrentDictionary<int, House>();

	public static readonly ConcurrentDictionary<int, House> DirtyHouses = new ConcurrentDictionary<int, House>();

	public static double HouseTax = 0.05;

	public const long PersonalMechanicBuyPrice = 5000000000L;

	public const long PersonalMechanicDailyPrice = 35000000L;

	public const string UpgradeHealkit = "Healkit";

	public const string UpgradeAlarm = "Alarm";

	public const string UpgradePersonalMechanic = "PersonalMechanic";

	public static List<HouseType> HouseTypeList = new List<HouseType>
	{
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Trailer), new Vector3(1973.056, 3816.448, 32.728), new Vector3(), 0f, "", new Vector3(1969.2036, 3814.9902, 33.428726), new Vector3(1977.835, 3819.5637, 33.45006)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Economy), new Vector3(151.0683, -1007.486, -99.7), new Vector3(), 0f, "", new Vector3(152.04573, -1001.563, -99.000015), new Vector3(153.681, -1006.74274, -99.000015)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.EcenomyPlus), new Vector3(265.9691, -1007.078, -102.0758), new Vector3(), 0f, "hei_hw1_blimp_interior_v_studio_lo_milo_", new Vector3(259.42892, -1003.98883, -99.008575), new Vector3(264.87378, -995.92975, -99.00865)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Comfort), new Vector3(346.6991, -1013.023, -100.3162), new Vector3(349.5223, -994.5601, -99.7562), 264f, "hei_hw1_blimp_interior_v_apart_midspaz_milo_", new Vector3(351.53836, -993.5953, -99.19625), new Vector3(343.31284, -1002.71063, -99.1962)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.ComfortPlus), new Vector3(-31.35483, -594.9686, 78.9109), new Vector3(-25.42115, -581.4933, 79.12776), 159.84f, "hei_hw1_blimp_interior_32_dlc_apart_high2_new_milo_", new Vector3(-12.542769, -597.8484, 79.43021), new Vector3(-12.910802, -589.5863, 79.43073)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Premium), new Vector3(-17.85757, -589.0983, 88.99482), new Vector3(-38.84652, -578.466, 88.58952), 50.8f, "hei_hw1_blimp_interior_10_dlc_apart_high_new_milo_", new Vector3(-12.1309395, -597.44275, 79.43028), new Vector3(-12.910792, -589.58624, 79.43073)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.PremiumPlus), new Vector3(-173.9419, 497.8622, 136.8341), new Vector3(-164.9799, 480.7568, 137.1526), 40f, "apa_ch2_05e_interior_0_v_mp_stilts_b_milo_", new Vector3(-167.43024, 487.92838, 133.8438), new Vector3(-174.52452, 493.20453, 130.04352)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(), new Vector3(), 0f, "", new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.PremiumPlusPlus), new Vector3(373.53, 423.47, 145.05), new Vector3(373.5995, 404.09, 145.407), 234f, "", new Vector3(374.58902, 411.42432, 142.10027), new Vector3(377.38284, 429.69498, 138.30014)),
		new HouseType(LangFunc.GetText(LangType.Ru, DataName.Lux), new Vector3(-774.0425, 342.072, 195.7), new Vector3(-778.88, 320.96, 195.32), 255f, "apa_v_mp_h_05_b", new Vector3(-765.2169, 331.62985, 196.08598), new Vector3(-778.3591, 331.80182, 196.08597)),
		new HouseType("Особняк", new Vector3(-1579.693, -564.8981, 108.5229), new Vector3(-1567.2686, -580.1419, 108.5229), 126f, "ex_sm_13_office_03c", new Vector3(-1576.6022, -582.4352, 108.7077), new Vector3(-1571.4198, -580.3121, 108.7077)),
		new HouseType("Семейный особняк", new Vector3(373.53, 423.47, 145.05), new Vector3(373.5995, 404.09, 145.407), 234f, "", new Vector3(378.79465, 429.9608, 137.18016), new Vector3(373.27136, 431.06036, 137.18016))
	};

	public static Vector3[] HouseHealkitPos = new Vector3[12]
	{
		new Vector3(0f, 0f, 0f),
		new Vector3(154.0405, -1000.846, -99.01329999523163),
		new Vector3(255.6072, -1000.668, -99.02219999523163),
		new Vector3(347.653, -994.1946, -99.19629999523163),
		new Vector3(-41.51153, -584.3834, 78.83024000476837),
		new Vector3(-29.57273, -585.0214, 83.90747000476837),
		new Vector3(-165.624, 495.3055, 133.85450000476837),
		new Vector3(-165.624, 495.3055, 133.85450000476837),
		new Vector3(379.2031, 417.466, 142.10000000476836),
		new Vector3(-754.38, 325.07, 200.03000000476837),
		new Vector3(-1553.0374, -575.2088, 109.82770000476837),
		new Vector3(379.2031, 417.466, 142.10000000476836)
	};

	public static List<int> MaxRoommates = new List<int>
	{
		1, 2, 3, 4, 5, 6, 7, 0, 15, 30,
		50, 100
	};

	public static int DimensionID = 10000;

	private static readonly Dictionary<int, DateTime> LastSpawnTimes = new Dictionary<int, DateTime>();

	private const int SpawnCooldown = 30;

	private const int HouseBootBatchSize = 2;

	private const int HouseBootChunkDelayMs = 50;

	private const int LabelFanOutBatchSize = 8;

	private const int LabelFanOutDelayMs = 100;

	private const int LabelFanOutBackoffMs = 250;

	private const int OrgHouseValidateBatchSize = 8;

	private const int OrgHouseValidateDelayMs = 75;

	private static List<HouseBootRow>? _pendingHouseRows;

	private static int _pendingHouseIndex;

	private static List<House>? _pendingHousesSave;

	private static Action? _onHousesBootComplete;

	private static List<OrganizationData>? _pendingOrgHouseValidate;

	private static int _pendingOrgHouseValidateIndex;

	public static object GetHouseBuyLock(int houseId)
	{
		return HouseBuyLocks.GetOrAdd(houseId, (int _) => new object());
	}

	public static void IndexHouse(House house)
	{
		if (house != null)
		{
			HousesById[house.ID] = house;
		}
	}

	public static House? GetHouseById(int houseId)
	{
		if (houseId <= 0)
		{
			return null;
		}
		if (HousesById.TryGetValue(houseId, out House value) && value != null)
		{
			return value;
		}
		value = Houses.FirstOrDefault((House h) => h.ID == houseId);
		if (value != null)
		{
			HousesById[houseId] = value;
		}
		return value;
	}

	public static void SyncOrganizationBlipForOrg(OrganizationData organizationData)
	{
		if (organizationData != null && organizationData.HouseId > 0)
		{
			GetHouseById(organizationData.HouseId)?.SyncOrganizationBlip(organizationData);
		}
	}

	private static bool TryResolveHouseUpgrade(string raw, out string? upgradeKey)
	{
		upgradeKey = null;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string text = raw.Trim();
		if (text.Equals("Healkit", StringComparison.OrdinalIgnoreCase) || text == "Домашняя аптечка")
		{
			upgradeKey = "Healkit";
			return true;
		}
		if (text.Equals("Alarm", StringComparison.OrdinalIgnoreCase) || text == "Сигнализация")
		{
			upgradeKey = "Alarm";
			return true;
		}
		if (text.Equals("PersonalMechanic", StringComparison.OrdinalIgnoreCase) || text == "Личный механик")
		{
			upgradeKey = "PersonalMechanic";
			return true;
		}
		return false;
	}

	private static int GetUID()
	{
		int newUID;
		for (newUID = 1; Houses.FirstOrDefault((House h) => h.ID == newUID) != null; newUID++)
		{
		}
		return newUID;
	}

	private static void ValidateOrganizationHouseBindingsOnStart()
	{
		_pendingOrgHouseValidate = NeptuneEvo.Organizations.Manager.EnumerateOrganizations().ToList();
		_pendingOrgHouseValidateIndex = 0;
		ProcessOrgHouseValidateChunk();
	}

	private static void ProcessOrgHouseValidateChunk()
	{
		try
		{
			if (ShouldBackoffLabelFanOut())
			{
				Timers.StartOnce(250, () =>
				{
					Trigger.QueueMainTask(ProcessOrgHouseValidateChunk, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1197);
				}, isnapitask: true, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1197);
				return;
			}
			List<OrganizationData> pendingOrgHouseValidate = _pendingOrgHouseValidate;
			if (pendingOrgHouseValidate == null)
			{
				return;
			}
			int num = Math.Min(_pendingOrgHouseValidateIndex + 8, pendingOrgHouseValidate.Count);
			for (int num2 = _pendingOrgHouseValidateIndex; num2 < num; num2++)
			{
				OrganizationData organizationData = pendingOrgHouseValidate[num2];
				if (organizationData.HouseId <= 0)
				{
					continue;
				}
				if (!HousesById.TryGetValue(organizationData.HouseId, out House value) || value == null)
				{
					organizationData.HouseId = -1;
					OrganizationData orgOrphan = organizationData;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await orgOrphan.Save(db);
						}
						catch (Exception arg2)
						{
							Log.Write($"ValidateOrganizationHouseBindingsOnStart orphan Save Exception: {arg2}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1216) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("HouseManager SetDefaultTask admit rejected");
					}
				}
				else if (value.OwnerUuid <= 0 || organizationData.OwnerUUID != value.OwnerUuid)
				{
					value.DestroyOrganizationPlaces();
					organizationData.HouseId = -1;
					value.UpdateLabel();
					OrganizationData orgToSave = organizationData;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await orgToSave.Save(db);
						}
						catch (Exception arg2)
						{
							Log.Write($"ValidateOrganizationHouseBindingsOnStart Save Exception: {arg2}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1240) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("HouseManager SetDefaultTask admit rejected");
					}
				}
			}
			_pendingOrgHouseValidateIndex = num;
			MainThreadFlightTracker.TouchMainHeartbeat();
			if (num < pendingOrgHouseValidate.Count)
			{
				Timers.StartOnce(75, () =>
				{
					Trigger.QueueMainTask(ProcessOrgHouseValidateChunk, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1261);
				}, isnapitask: true, "ProcessOrgHouseValidateChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1261);
			}
			else
			{
				_pendingOrgHouseValidate = null;
				_pendingOrgHouseValidateIndex = 0;
			}
		}
		catch (Exception arg)
		{
			_pendingOrgHouseValidate = null;
			_pendingOrgHouseValidateIndex = 0;
			Log.Write($"ProcessOrgHouseValidateChunk Exception: {arg}");
		}
	}

	public static async Task PreStartValidateOwnersInDatabase()
	{
		_ = 4;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			HashSet<int> validUuids = new HashSet<int>(await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
				where !c.IsDelete
				select c.Uuid));
			var list = await LinqToDBAsyncCompatibility.ToListAsync(db.Houses.Select((global::Database.Houses houses) => new { houses.Id, houses.OwnerUuid }));
			string emptyRm = JsonConvert.SerializeObject(new Dictionary<int, ResidentData>());
			int fixedCount = 0;
			foreach (var h in list)
			{
				if (h.OwnerUuid > 0 && !validUuids.Contains(h.OwnerUuid) && await PropertyOwnershipStore.TryCommitAsync($"house:prestart_clear:{h.Id}:{h.OwnerUuid}", OwnershipAssetKind.house, h.Id, h.OwnerUuid, 0, "prestart_invalid_owner").ConfigureAwait(continueOnCapturedContext: false))
				{
					await db.Houses.Where((global::Database.Houses row) => row.Id == h.Id).Set((global::Database.Houses row) => row.Roommates, emptyRm).UpdateAsync();
					fixedCount++;
				}
			}
			Log.Write($"PreStartValidateOwnersInDatabase: fixed {fixedCount} house rows.");
		}
		catch (Exception arg)
		{
			Log.Write($"PreStartValidateOwnersInDatabase Exception: {arg}");
		}
	}

	public static void ScheduleOwnedLabelsFanOut(List<int> houseIds)
	{
		if (houseIds == null || houseIds.Count == 0)
		{
			return;
		}
		List<int> ids = houseIds;
		WorldBootGate.RunAfterBlockingBoot(() =>
		{
			Timers.StartOnce(100, () =>
			{
				ScheduleOwnedLabelsFanOutChunk(ids, 0);
			}, isnapitask: true, "ScheduleOwnedLabelsFanOut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1345);
		});
	}

	private static bool ShouldBackoffLabelFanOut()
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

	private static void ScheduleOwnedLabelsFanOutChunk(List<int> houseIds, int index)
	{
		if (ShouldBackoffLabelFanOut())
		{
			Timers.StartOnce(250, () =>
			{
				ScheduleOwnedLabelsFanOutChunk(houseIds, index);
			}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1363);
		}
		else if (Trigger.IsOnMainThread)
		{
			Run();
		}
		else
		{
			Trigger.QueueMainTask(Run, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1386);
		}
		void Run()
		{
			if (ShouldBackoffLabelFanOut())
			{
				Timers.StartOnce(250, () =>
				{
					ScheduleOwnedLabelsFanOutChunk(houseIds, index);
				}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1370);
			}
			else
			{
				int end = Math.Min(index + 8, houseIds.Count);
				for (int num = index; num < end; num++)
				{
					if (HousesById.TryGetValue(houseIds[num], out House value))
					{
						value.ApplyLabelTextOnMain();
					}
				}
				MainThreadFlightTracker.TouchMainHeartbeat();
				if (end < houseIds.Count)
				{
					Timers.StartOnce(100, () =>
					{
						ScheduleOwnedLabelsFanOutChunk(houseIds, end);
					}, isnapitask: true, "ScheduleOwnedLabelsFanOutChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1381);
				}
			}
		}
	}

	public static DataTable? PrefetchHousesTable()
	{
		using MySqlCommand command = new MySqlCommand
		{
			CommandText = "SELECT * FROM `houses`"
		};
		return MySQL.QueryRead(command);
	}

	public static List<HouseBootRow> PrefetchAndParseHouses()
	{
		using DataTable dataTable = PrefetchHousesTable();
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return new List<HouseBootRow>();
		}
		return ParseHouseBootRows(dataTable);
	}

	public static void Init(List<HouseBootRow>? prefetchedRows = null, Action? onComplete = null)
	{
		try
		{
			_onHousesBootComplete = onComplete;
			List<HouseBootRow> list = prefetchedRows ?? PrefetchAndParseHouses();
			if (list.Count == 0)
			{
				Log.Write("DB return null result.", nLog.Type.Warn);
				FinishHouseBoot();
				return;
			}
			_pendingHouseRows = list;
			_pendingHouseIndex = 0;
			_pendingHousesSave = new List<House>();
			if (WorldBootGate.IsBlockingBoot)
			{
				while (_onHousesBootComplete != null && _pendingHouseRows != null && _pendingHouseIndex < _pendingHouseRows.Count)
				{
					ProcessHouseBootChunk();
					MainThreadDispatcher.PumpFromMain(16, 64);
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
			}
			else
			{
				Timers.StartOnce(1, () =>
				{
					Trigger.SetMainTask(ProcessHouseBootChunk, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1450);
				}, isnapitask: true, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1450);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
			FinishHouseBoot();
		}
	}

	public static List<HouseBootRow> ParseHouseBootRows(DataTable result)
	{
		List<HouseBootRow> list = new List<HouseBootRow>(result.Rows.Count);
		foreach (DataRow row in result.Rows)
		{
			try
			{
				if (row == null || !int.TryParse(row["id"]?.ToString(), out var result2))
				{
					continue;
				}
				int.TryParse(row["owner_uuid"]?.ToString(), out var result3);
				if (!int.TryParse(row["type"]?.ToString(), out var result4))
				{
					continue;
				}
				Vector3 position = JsonConvert.DeserializeObject<Vector3>(row["position"]?.ToString() ?? "{}") ?? new Vector3();
				if (!long.TryParse(row["price"]?.ToString(), out var result5))
				{
					result5 = 0L;
				}
				if (!bool.TryParse(row["locked"]?.ToString(), out var result6))
				{
					result6 = false;
				}
				if (!int.TryParse(row["garage"]?.ToString(), out var result7))
				{
					result7 = 0;
				}
				if (result7 < 0)
				{
					result7 = 0;
				}
				if (!int.TryParse(row["bank"]?.ToString(), out var result8))
				{
					result8 = 0;
				}
				if (!bool.TryParse(row["healkit"]?.ToString(), out var result9))
				{
					result9 = false;
				}
				Dictionary<int, ResidentData> dictionary = new Dictionary<int, ResidentData>();
				bool isSave = false;
				try
				{
					Dictionary<string, ResidentData> dictionary2 = JsonConvert.DeserializeObject<Dictionary<string, ResidentData>>(row["roommates"]?.ToString() ?? "{}");
					if (dictionary2 != null)
					{
						foreach (KeyValuePair<string, ResidentData> item in dictionary2)
						{
							if (int.TryParse(item.Key, out var result10) && result10 > 0)
							{
								dictionary[result10] = item.Value;
							}
							else if (Main.PlayerUUIDs.TryGetValue(item.Key, out result10) && result10 > 0)
							{
								dictionary[result10] = item.Value;
								isSave = true;
							}
							else
							{
								isSave = true;
							}
						}
					}
				}
				catch
				{
					List<string> list2 = JsonConvert.DeserializeObject<List<string>>(row["roommates"]?.ToString() ?? "[]");
					if (list2 != null)
					{
						foreach (string item2 in list2)
						{
							if (int.TryParse(item2, out var result11) && result11 > 0)
							{
								dictionary[result11] = new ResidentData();
							}
							else if (Main.PlayerUUIDs.TryGetValue(item2, out result11) && result11 > 0)
							{
								dictionary[result11] = new ResidentData();
							}
						}
					}
					isSave = true;
				}
				DateTime personalMechanicLastPay = DateTime.MinValue;
				if (row["personal_mechanic_last_pay"] != DBNull.Value && DateTime.TryParse(row["personal_mechanic_last_pay"].ToString(), out var result12))
				{
					personalMechanicLastPay = result12;
				}
				list.Add(new HouseBootRow
				{
					Id = result2,
					OwnerUuid = result3,
					Owner = string.Empty,
					Type = result4,
					Position = position,
					Price = result5,
					Locked = result6,
					Garage = result7,
					Bank = result8,
					Roommates = dictionary,
					Healkit = result9,
					Alarm = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "alarm"),
					PersonalMechanic = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "personal_mechanic"),
					PersonalMechanicLastPay = personalMechanicLastPay,
					IsSave = isSave
				});
			}
			catch (Exception arg)
			{
				Log.Write($"ParseHouseBootRows Exception: {arg}");
			}
		}
		return list;
	}

	private static void ProcessHouseBootChunk()
	{
		try
		{
			List<HouseBootRow> pendingHouseRows = _pendingHouseRows;
			if (pendingHouseRows == null)
			{
				FinishHouseBoot();
				return;
			}
			int num = Math.Min(_pendingHouseIndex + 2, pendingHouseRows.Count);
			for (int i = _pendingHouseIndex; i < num; i++)
			{
				HouseBootRow houseBootRow = pendingHouseRows[i];
				House house = new House(houseBootRow.Id, houseBootRow.Owner, houseBootRow.OwnerUuid, houseBootRow.Type, houseBootRow.Position, houseBootRow.Price, houseBootRow.Locked, houseBootRow.Garage, houseBootRow.Bank, houseBootRow.Roommates, DimensionID, houseBootRow.Healkit, houseBootRow.Alarm, houseBootRow.PersonalMechanic, houseBootRow.PersonalMechanicLastPay);
				house.SpawnWorldEntities(houseBootRow.Type != 7);
				if (houseBootRow.Type != 7 && !FurnitureManager.LazyFurniture)
				{
					FurnitureManager.Create(houseBootRow.Id);
					house.CreateAllFurnitures();
				}
				Houses.Add(house);
				IndexHouse(house);
				if (houseBootRow.IsSave)
				{
					_pendingHousesSave?.Add(house);
				}
				DimensionID++;
			}
			_pendingHouseIndex = num;
			if (_pendingHouseIndex < pendingHouseRows.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(50, () =>
					{
						Trigger.SetMainTask(ProcessHouseBootChunk, "ProcessHouseBootChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1587);
					}, isnapitask: true, "ProcessHouseBootChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1587);
				}
			}
			else
			{
				FinishHouseBoot();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessHouseBootChunk Exception: {arg}");
			FinishHouseBoot();
		}
	}

	private static void FinishHouseBoot()
	{
		try
		{
			if (_pendingHousesSave != null)
			{
				foreach (House item in _pendingHousesSave)
				{
					item.IsSave = true;
				}
			}
			MainThreadFlightTracker.TouchMainHeartbeat();
			Trigger.QueueMainTask(() =>
			{
				try
				{
					NAPI.Object.CreateObject(132154435, new Vector3(1972.76892, 3815.36694, 33.6632576), new Vector3(0.0, 0.0, -109.999962), byte.MaxValue, NAPI.GlobalDimension);
					NAPI.Object.CreateObject(NAPI.Util.GetHashKey("v_ilev_moteldoorcso"), new Vector3(150.8389, -1008.352, -98.85), new Vector3(0.0, 0.0, -1.0), byte.MaxValue, NAPI.GlobalDimension);
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
				catch (Exception arg2)
				{
					Log.Write($"FinishHouseBoot objects Exception: {arg2}");
				}
			}, "FinishHouseBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1611);
			Log.Write($"Loaded {Houses.Count} houses.", nLog.Type.Success);
			WorldBootGate.RunWhenReady(() =>
			{
				Timers.StartOnce(2000, () =>
				{
					Trigger.QueueMainTask(() =>
					{
						try
						{
							ValidateOrganizationHouseBindingsOnStart();
						}
						catch (Exception arg2)
						{
							Log.Write($"ValidateOrganizationHouseBindings deferred Exception: {arg2}");
						}
					}, "FinishHouseBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1627);
				}, isnapitask: true, "FinishHouseBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1627);
			});
			Trigger.SetTask(() =>
			{
				try
				{
					GarageManager.CleanupCarSlotsAgainstHouses();
				}
				catch (Exception arg2)
				{
					Log.Write($"CleanupCarSlots deferred Exception: {arg2}");
				}
			}, "FinishHouseBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1633);
		}
		catch (Exception arg)
		{
			Log.Write($"FinishHouseBoot Exception: {arg}");
		}
		finally
		{
			_pendingHouseRows = null;
			_pendingHouseIndex = 0;
			_pendingHousesSave = null;
			Action onHousesBootComplete = _onHousesBootComplete;
			_onHousesBootComplete = null;
			if (onHousesBootComplete != null)
			{
				Trigger.QueueMainTask(onHousesBootComplete, "FinishHouseBoot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1651);
			}
		}
	}

	public static void Event_OnPlayerDeath(ExtPlayer player, ExtPlayer? entityKiller, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.IsHicjacking)
			{
				sessionData.IsHicjacking = false;
				ClientEvents.dial(player, "close");
				ClientEvents.fullblockMove(player, false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void Event_OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				LastSpawnTimes.Remove(characterData.UUID);
			}
			if (player.IsCharacterData())
			{
				RemovePlayerFromHouseList(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerDisconnected Exception: " + ex.ToString());
		}
	}

	public static void SavingHouses(bool isRestart = false)
	{
		foreach (House house in Houses)
		{
			house.IsSave = true;
		}
	}

	public static House? GetHouse(ExtPlayer player, bool checkOwner = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			int uuid = characterData.UUID;
			House house = (from h in Houses
				where h.OwnerUuid == uuid
				orderby h.ID
				select h).FirstOrDefault();
			if (house != null)
			{
				return house;
			}
			if (!checkOwner)
			{
				return Houses.FirstOrDefault((House h) => h.Roommates.ContainsKey(uuid));
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("GetHouse Exception: " + ex.ToString());
			return null;
		}
	}

	public static House? GetHouseByIdForOwner(int houseId, int ownerUuid)
	{
		if (houseId <= 0 || ownerUuid <= 0)
		{
			return null;
		}
		return Houses.FirstOrDefault((House h) => h.ID == houseId && h.OwnerUuid == ownerUuid);
	}

	public static House? GetOwnedHouseAtInside(ExtPlayer player, int houseId = 0)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		if (houseId > 0)
		{
			House houseByIdForOwner = GetHouseByIdForOwner(houseId, characterData.UUID);
			if (houseByIdForOwner != null && characterData.InsideHouseID == houseByIdForOwner.ID)
			{
				return houseByIdForOwner;
			}
		}
		if (characterData.InsideHouseID <= 0)
		{
			return null;
		}
		return GetHouseByIdForOwner(characterData.InsideHouseID, characterData.UUID);
	}

	public static House? ResolveOwnedHouse(ExtPlayer player, int houseId = 0, bool requireOwner = true)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		SessionData sessionData = player.GetSessionData();
		if (houseId <= 0 && sessionData != null && sessionData.SelectData.SelectedHouse > 0)
		{
			houseId = sessionData.SelectData.SelectedHouse;
		}
		if (houseId > 0)
		{
			House houseByIdForOwner = GetHouseByIdForOwner(houseId, characterData.UUID);
			if (houseByIdForOwner != null)
			{
				return houseByIdForOwner;
			}
		}
		List<House> list = (from h in GetOwnedHouses(characterData.UUID)
			orderby h.ID
			select h).ToList();
		if (list.Count == 0)
		{
			if (!requireOwner)
			{
				return GetHouse(player);
			}
			return null;
		}
		return list[0];
	}

	public static House? GetHouseWithGarageSpace(ExtPlayer player, int vehicleCount = 0)
	{
		foreach (House item in from h in GetOwnedHouses(player)
			orderby h.ID
			select h)
		{
			if (item.Type != 7)
			{
				Garage garageData = item.GetGarageData();
				if (garageData != null && GarageManager.GarageTypes.ContainsKey(garageData.Type) && VehicleManager.GetVehicleCountForHouse(item.ID, item.GetResidentUuids()) < GarageManager.GarageTypes[garageData.Type].MaxCars)
				{
					return item;
				}
			}
		}
		return null;
	}

	public static House? GetHouseWithGarageSpaceForPlayer(ExtPlayer? player)
	{
		if (player == null)
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return GetHouseWithGarageSpace(player);
		}
		List<House> list = (from h in GetOwnedHouses(player)
			orderby h.ID
			select h).ToList();
		foreach (House house in from h in Houses
			where h.Roommates.ContainsKey(characterData.UUID)
			orderby h.ID
			select h)
		{
			if (list.All((House c) => c.ID != house.ID))
			{
				list.Add(house);
			}
		}
		foreach (House item in list)
		{
			if (item.Type != 7)
			{
				Garage garageData = item.GetGarageData();
				if (garageData != null && GarageManager.GarageTypes.ContainsKey(garageData.Type) && VehicleManager.GetVehicleCountForHouse(item.ID, item.GetResidentUuids()) < GarageManager.GarageTypes[garageData.Type].MaxCars)
				{
					return item;
				}
			}
		}
		return null;
	}

	public static void OnHouseAcquiredByPlayer(ExtPlayer player, House house)
	{
		if (!(player == null) && player.IsCharacterData() && house != null)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				house.SetOwner(characterData.UUID, player, reconcileGarage: true);
			}
		}
	}

	public static House? ResolveHouseForVehicle(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, ExtPlayer? player = null)
	{
		NeptuneEvo.VehicleData.Models.VehicleData vehicleData2 = vehicleData;
		if (vehicleData2 != null && vehicleData2.HomeId > 0)
		{
			House house = Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
			if (house != null)
			{
				return house;
			}
		}
		if (!(player != null))
		{
			return null;
		}
		return ResolveGarageContextHouse(player);
	}

	public static House? ResolveRoommateHouse(ExtPlayer player, int houseId = 0)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		int uuid = characterData.UUID;
		if (houseId > 0)
		{
			House house = Houses.FirstOrDefault((House h) => h.ID == houseId && h.Roommates.ContainsKey(uuid));
			if (house != null)
			{
				return house;
			}
		}
		return (from h in Houses
			where h.Roommates.ContainsKey(uuid)
			orderby h.ID
			select h).FirstOrDefault();
	}

	public static House? ResolveHouseForClose(ExtPlayer? player, int houseId = 0)
	{
		if (player == null)
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		SessionData sessionData = player.GetSessionData();
		if (houseId > 0)
		{
			House houseByIdForOwner = GetHouseByIdForOwner(houseId, characterData.UUID);
			if (houseByIdForOwner != null)
			{
				return houseByIdForOwner;
			}
			House house = Houses.FirstOrDefault((House h) => h.ID == houseId && h.Roommates.ContainsKey(characterData.UUID));
			if (house != null)
			{
				return house;
			}
		}
		House houseFromInsideGarage = GetHouseFromInsideGarage(player);
		if (houseFromInsideGarage != null)
		{
			return houseFromInsideGarage;
		}
		if (sessionData != null && sessionData.SelectData.SelectedHouse > 0)
		{
			House houseByIdForOwner2 = GetHouseByIdForOwner(sessionData.SelectData.SelectedHouse, characterData.UUID);
			if (houseByIdForOwner2 != null)
			{
				return houseByIdForOwner2;
			}
		}
		return ResolveGarageContextHouse(player);
	}

	public static House? GetHouseByGarageId(int garageId)
	{
		if (garageId <= 0)
		{
			return null;
		}
		return Houses.FirstOrDefault((House h) => h.GarageID == garageId);
	}

	public static House? GetHouseFromInsideGarage(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null || characterData.InsideGarageID == -1)
		{
			return null;
		}
		return GetHouseByGarageId(characterData.InsideGarageID);
	}

	public static House? ResolveGarageContextHouse(ExtPlayer? player)
	{
		if (player == null)
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		House houseFromInsideGarage = GetHouseFromInsideGarage(player);
		if (houseFromInsideGarage != null && (houseFromInsideGarage.IsOwner(player) || houseFromInsideGarage.Roommates.ContainsKey(characterData.UUID)))
		{
			return houseFromInsideGarage;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.SelectData.SelectedHouse > 0)
		{
			House houseByIdForOwner = GetHouseByIdForOwner(sessionData.SelectData.SelectedHouse, characterData.UUID);
			if (houseByIdForOwner != null)
			{
				return houseByIdForOwner;
			}
		}
		return GetHouse(player);
	}

	public static void PromptSellHouseToGov(ExtPlayer player)
	{
		PropertyPickerHelper.BeginHousePick(player, "Выберите дом для продажи государству", (ExtPlayer _, int houseId) =>
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				House house = ResolveOwnedHouse(player, houseId);
				if (house == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
				}
				else
				{
					sessionData.SelectData.SelectedHouse = house.ID;
					float govSellMultiplier = NeptuneEvo.Premium.Repository.GetGovSellMultiplier(player);
					long value = PriceMath.SafeDoubleToInt64((float)house.Price * govSellMultiplier);
					Trigger.OpenConfirmDialog(player, "HOUSE_SELL_TOGOV", "Вы действительно хотите продать недвижимость за $" + Wallet.Format(value) + "?");
				}
			}
		});
	}

	public static List<House> GetOwnedHouses(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return new List<House>();
			}
			return GetOwnedHouses(characterData.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("GetOwnedHouses Exception: " + ex.ToString());
			return new List<House>();
		}
	}

	public static List<House> GetOwnedHouses(int ownerUuid)
	{
		try
		{
			if (ownerUuid <= 0)
			{
				return new List<House>();
			}
			return (from h in Houses
				where h.OwnerUuid == ownerUuid
				orderby h.ID
				select h).ToList();
		}
		catch (Exception ex)
		{
			Log.Write("GetOwnedHouses Exception: " + ex.ToString());
			return new List<House>();
		}
	}

	public static List<House> GetOwnedHouses(string playerName)
	{
		try
		{
			if (string.IsNullOrEmpty(playerName))
			{
				return new List<House>();
			}
			if (Main.PlayerUUIDs.TryGetValue(playerName, out var value))
			{
				return GetOwnedHouses(value);
			}
			return new List<House>();
		}
		catch (Exception ex)
		{
			Log.Write("GetOwnedHouses Exception: " + ex.ToString());
			return new List<House>();
		}
	}

	public static House? GetHouse(string name, bool checkOwner = false)
	{
		try
		{
			if (!Main.PlayerUUIDs.TryGetValue(name, out var uuid))
			{
				return null;
			}
			House house = (from h in Houses
				where h.OwnerUuid == uuid
				orderby h.ID
				select h).FirstOrDefault();
			if (house != null)
			{
				return house;
			}
			if (!checkOwner)
			{
				return Houses.FirstOrDefault((House h) => h.Roommates.ContainsKey(uuid));
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("GetHouse Exception: " + ex.ToString());
			return null;
		}
	}

	public static void SetupGarageBlipsForPlayer(ExtPlayer player)
	{
		try
		{
			GarageWorldMarkers.SyncPersonal(player);
		}
		catch (Exception arg)
		{
			Log.Write($"SetupGarageBlipsForPlayer Exception: {arg}");
		}
	}

	public static void RemovePlayerFromHouseList(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.InsideHouseID != -1)
			{
				Houses.FirstOrDefault((House h) => h.ID == characterData.InsideHouseID)?.RemoveFromList(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemovePlayerFromHouseList Exception: " + ex.ToString());
		}
	}

	public static void CheckAndKick(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				House house = GetHouse(player);
				if (house != null && house.Roommates.ContainsKey(characterData.UUID))
				{
					house.Roommates.Remove(characterData.UUID);
					VehicleManager.ClearHomeIdForOwnerInHouse(characterData.UUID, house.ID);
					house.IsSave = true;
					house.GetGarageData()?.DeleteCarToName(player.Name);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckAndKick Exception: " + ex.ToString());
		}
	}

	public static void ChangeOwner(string oldName, string newName)
	{
		try
		{
			if (Main.PlayerUUIDs.TryGetValue(newName, out var value) || Main.PlayerUUIDs.TryGetValue(oldName, out value))
			{
				PropertyOwnerHelper.UpdateDisplayOwnerCache(value, newName);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeOwner Exception: " + ex.ToString());
		}
	}

	public static void UpdateOpenInterfaceOnRename(string oldName, string newName)
	{
		try
		{
			if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName))
			{
				return;
			}
			lock (Houses)
			{
				foreach (House house in Houses)
				{
					if (house.OpenInterface == oldName)
					{
						house.OpenInterface = newName;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateOpenInterfaceOnRename Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.HealkitHouse, false, false)]
	public static void OnHealkitHouse(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int houseID = characterData.InsideHouseID;
		if (houseID == -1)
		{
			return;
		}
		House house = Houses.FirstOrDefault((House h) => h.ID == houseID);
		if (house != null)
		{
			if (!house.IsOwner(player) && !house.Roommates.ContainsKey(characterData.UUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHasNoHouse), 3000);
			}
			else if (house.HealkitTime > DateTime.Now)
			{
				string text = Convert.ToDateTime((house.HealkitTime - DateTime.Now).ToString()).ToString("mm:ss");
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HealthkitUseCan, text), 1500);
			}
			else
			{
				house.HealkitTime = DateTime.Now.AddHours(1.0);
				AnticheatTac.SetPlayerHealth(player, 100);
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HealthkitUse), 3000);
			}
		}
	}

	[Interaction(ColShapeEnums.EnterHouse, true, false)]
	public static void InEnterHouse(ExtPlayer player, int index)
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
		sessionData.HouseID = index;
		if (characterData.WorkID == 2 && sessionData.WorkData.OnWork)
		{
			House house = Houses.FirstOrDefault((House h) => h.ID == index);
			if (house != null && house.Type != 7)
			{
				Gopostal.GoPostal_onEntityEnterColShape(player);
			}
		}
	}

	[Interaction(ColShapeEnums.EnterHouse, false, true)]
	public static void OutEnterHouse(ExtPlayer player, int _)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.HouseID = CustomColShape.GetStandingHouseId(player);
			ClientEvents.client_houseinfo_close(player);
		}
	}

	[Interaction(ColShapeEnums.EnterHouse, false, false)]
	public static void OnEnterHouse(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || player.IsInVehicle)
		{
			return;
		}
		House house = Houses.FirstOrDefault((House h) => h.ID == index);
		if (house == null)
		{
			return;
		}
		if (!house.IsOwned)
		{
			OpenHouseBuyMenu(player);
		}
		else if (house.Type != 7)
		{
			if (house.Locked)
			{
				if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
					return;
				}
				if (sessionData.Follower != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OtpustiteChela), 3000);
					return;
				}
				OrganizationData organizationData = player.GetOrganizationData();
				OrganizationData organizationDataByHouseId = NeptuneEvo.Organizations.Manager.GetOrganizationDataByHouseId(house.ID);
				House house2 = GetHouse(player);
				if (house.IsOwner(player) || (house2 != null && house2.ID == house.ID))
				{
					house.SendPlayer(player);
				}
				else if (organizationDataByHouseId != null && organizationData == organizationDataByHouseId)
				{
					house.SendPlayer(player);
				}
				else if (sessionData.HouseData.InvitedHouseID == house.ID)
				{
					house.SendPlayer(player);
				}
				else if (!FunctionsAccess.IsWorking("crowbar"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				}
				else if (characterData.AdminLVL < 5)
				{
					if (house.Price == 0L)
					{
						return;
					}
					if (house.HijackTime > DateTime.Now)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NedavnoGrabili), 3000);
					}
					else
					{
						if (sessionData.ActiveWeap.Item == null || sessionData.ActiveWeap.Index == -1)
						{
							return;
						}
						InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
						if (itemData.ItemId == ItemId.Debug)
						{
							sessionData.ActiveWeap = new ItemStruct("", -1, null);
							NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
						}
						else
						{
							if (itemData.ItemId != ItemId.Crowbar)
							{
								return;
							}
							FractionMemberData fractionMemberData = player.GetFractionMemberData();
							if (fractionMemberData != null)
							{
								FractionsType fractionsType = NeptuneEvo.Fractions.Manager.FractionTypes[fractionMemberData.Id];
								if ((uint)fractionsType <= 1u || fractionsType == FractionsType.Bikers)
								{
									if (fractionMemberData.Rank < 3)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HomeGrabit3Rank), 3000);
										return;
									}
								}
								else if (!player.IsOrganizationAccess(RankToAccess.OrgCrime))
								{
									return;
								}
							}
							if (!sessionData.IsHicjacking)
							{
								sessionData.IsHicjacking = true;
								if (house.Alarm)
								{
									Selecting.CallPoliceHijack(player, 0, house.Owner, house.ID);
								}
								Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
								ClientEvents.fullblockMove(player, true);
								ClientEvents.freeze(player, true);
								sessionData.CurrentStage = 0;
								ClientEvents.dial(player, "open", house.LockAngles[0]);
								Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HackingHome));
							}
						}
					}
				}
				else
				{
					house.SendPlayer(player);
				}
			}
			else
			{
				house.SendPlayer(player);
			}
		}
		else
		{
			GarageManager.OnEnterGarage(player, index);
		}
	}

	[Interaction(ColShapeEnums.ExitHouse, false, false)]
	public static void OnExitHouse(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.InsideHouseID == -1)
		{
			return;
		}
		House house = Houses.FirstOrDefault((House h) => h.ID == characterData.InsideHouseID);
		if (house != null)
		{
			if (sessionData.HouseData.Editing)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustFinishEdit), 3000);
			}
			else
			{
				house.RemovePlayer(player);
			}
		}
	}

	private static void HouseHijackStop(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.IsHicjacking = false;
				ClientEvents.dial(player, "close");
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				Trigger.StopAnimation(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("HouseHijackStop Exception: " + ex.ToString());
		}
	}

	public static void houseHijack(ExtPlayer player, params object[] arguments)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (CustomColShape.GetStandingHouseId(player) == -1 || sessionData.CurrentStage == -1 || !sessionData.IsHicjacking)
			{
				HouseHijackStop(player);
			}
			else if (sessionData.ActiveWeap.Item != null)
			{
				if (sessionData.ActiveWeap.Index == -1)
				{
					HouseHijackStop(player);
					return;
				}
				if (NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index).ItemId != ItemId.Crowbar)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustHaveLom), 2000);
					HouseHijackStop(player);
					return;
				}
				if (!(bool)arguments[0])
				{
					ItemStruct itemStruct = sessionData.ActiveWeap;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "fastSlots", itemStruct.Index).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "houseHijack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2375) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					HouseHijackStop(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LomBroken), 2000);
					return;
				}
				House house = Houses.FirstOrDefault((House h) => h.ID == CustomColShape.GetStandingHouseId(player));
				if (house == null)
				{
					HouseHijackStop(player);
					return;
				}
				if (!house.IsOwned)
				{
					HouseHijackStop(player);
					return;
				}
				int currentStage = sessionData.CurrentStage;
				if (currentStage == 4)
				{
					sessionData.IsHicjacking = false;
					Trigger.StopAnimation(player);
					ClientEvents.dial(player, "close");
					ClientEvents.fullblockMove(player, false);
					ClientEvents.freeze(player, false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucVzlomDver), 2000);
					player.Eval("mp.game.audio.playSoundFrontend(-1, \"Drill_Pin_Break\", \"DLC_HEIST_FLEECA_SOUNDSET\", true);");
					house.SetLock(locked: false);
					house.HijackTime = DateTime.Now.AddHours(3.0);
					if (!player.HasData("HouseRobberyID") || player.GetData<int>("HouseRobberyID") != house.ID)
					{
						return;
					}
					int num = ThreadSafeRandom.Next(1000, 5001);
					if (player.GetCharacterData() != null)
					{
						InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
						if (itemData.ItemId == ItemId.BagWithDrill)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть сумка с дрелью. Освободите слот для сумки с деньгами.", 3000);
						}
						else if (itemData.ItemId == ItemId.BagWithMoney)
						{
							if (!int.TryParse(itemData.Data?.ToString(), out var result))
							{
								result = 0;
							}
							if (result == SafeMain.MaxMoneyInBag)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваша сумка с деньгами полна.", 3000);
							}
							else
							{
								if (num + result > SafeMain.MaxMoneyInBag)
								{
									num = SafeMain.MaxMoneyInBag - result;
								}
								result += num;
								itemData.Data = $"{result}";
								NeptuneEvo.Chars.Repository.SetItemData(player, "accessories", 8, itemData, send: true);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"В сумке теперь {result}$ (добавлено {num}$)", 3000);
							}
						}
						else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.BagWithMoney) != 0)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет места для сумки с деньгами. Освободите инвентарь.", 3000);
						}
						else if (!NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(player, 8, $"{num}", UpdateSlot: true, ItemId.BagWithMoney))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет места для сумки с деньгами. Освободите инвентарь.", 3000);
						}
						else
						{
							NeptuneEvo.Chars.Repository.AccessoriesUse(player, 8);
							ClothesComponents.UpdateClothes(player);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы получили сумку с деньгами ({num}$)", 3000);
						}
					}
					HouseRobbery.CompleteHouseRobberyMission(player);
				}
				else
				{
					currentStage++;
					if (currentStage <= 4)
					{
						sessionData.CurrentStage = currentStage;
						ClientEvents.dial(player, "open", house.LockAngles[currentStage], true);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Stage5Suc, currentStage), 2000);
						player.Eval("mp.game.audio.playSoundFrontend(-1, \"Player_Enter_Line\", \"GTAO_FM_Cross_The_Line_Soundset\", true);");
					}
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustHaveLom), 2000);
				HouseHijackStop(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("houseHijack Exception: " + ex.ToString());
		}
	}

	public static void OpenHouseBuyMenu(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null || player.GetCharacterData() == null)
			{
				return;
			}
			int standingHouseId = CustomColShape.GetStandingHouseId(player);
			House house = Houses.FirstOrDefault((House h) => h.ID == standingHouseId);
			if (house != null)
			{
				Garage garageData = house.GetGarageData();
				ClienthouseinfoOpenA0Payload clienthouseinfoOpenA0Payload = new ClienthouseinfoOpenA0Payload
				{
					id = house.ID,
					type = house.Type
				};
				if (garageData != null && GarageManager.GarageTypes.ContainsKey(garageData.Type))
				{
					clienthouseinfoOpenA0Payload.cars = GarageManager.GarageTypes[garageData.Type].MaxCars;
				}
				if (!house.IsOwned)
				{
					clienthouseinfoOpenA0Payload.tax = PriceMath.SafeDoubleToInt64((double)(house.Price / 100) * 0.05);
					clienthouseinfoOpenA0Payload.price = house.Price;
				}
				else
				{
					clienthouseinfoOpenA0Payload.owner = house.Owner;
					clienthouseinfoOpenA0Payload.door = house.Locked;
				}
				ClientEvents.client_houseinfo_open(player, EventJson.Of(clienthouseinfoOpenA0Payload));
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenHouseBuyMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.houseinfo.action")]
	private static void OnHouseInfoAction(ExtPlayer player, string action)
	{
		if (!InboundArgs.server_houseinfo_actionArgs.TryParse(new object[1] { action }, out var dto, out var _))
		{
			return;
		}
		action = dto.A0;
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
			if (!(action == "buy"))
			{
				if (!(action == "int"))
				{
					return;
				}
				int intHouseId = CustomColShape.GetStandingHouseId(player);
				if (intHouseId == -1)
				{
					return;
				}
				House house = Houses.FirstOrDefault((House h) => h.ID == intHouseId);
				if (house == null)
				{
					return;
				}
				if (house.Type != 7)
				{
					if (house.IsOwned)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этом доме уже имеется хозяин", 3000);
					}
					else
					{
						house.SendPlayer(player);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У парковочного места нет интерьера", 3000);
				}
			}
			else
			{
				if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
				{
					return;
				}
				int buyHouseId = CustomColShape.GetStandingHouseId(player);
				if (buyHouseId == -1)
				{
					return;
				}
				House house = Houses.FirstOrDefault((House h) => h.ID == buyHouseId);
				if (house == null || house.GarageID == 0)
				{
					return;
				}
				if (house.IsOwned)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У недвижимости уже имеется хозяин", 3000);
				}
				else if (house.Price == 0L && characterData.AdminLVL <= 5)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дом недоступен для покупки.", 3000);
				}
				else if (house.Price > characterData.Money)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает средств для покупки", 3000);
				}
				else if (GetOwnedHouses(player).Count >= NeptuneEvo.Premium.Repository.GetMaxHouseSlots(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете купить больше одной недвижимости", 3000);
				}
				else
				{
					if (!house.CanBuyProperty(player))
					{
						return;
					}
					if (house.IsOwned)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У недвижимости уже имеется хозяин", 3000);
						return;
					}
					long price = house.Price;
					int soldHouseId = house.ID;
					int buyerUuid = characterData.UUID;
					int type = house.Type;
					string opKey = ((type == 7) ? $"park:buy:{soldHouseId}:{buyerUuid}" : $"house:buy:{soldHouseId}:{buyerUuid}");
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						bool ok = await PropertyOwnershipStore.TryCommitAsync(opKey, OwnershipAssetKind.house, soldHouseId, 0, buyerUuid, "gov_buy", null, null, new PropertyEconomyDebitSpec(opKey, "character", buyerUuid, price)).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ok)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает средств для покупки", 3000);
							}
							else
							{
								House house2 = Houses.FirstOrDefault((House h) => h.ID == soldHouseId);
								if (house2 != null && (!house2.IsOwned || house2.OwnerUuid == buyerUuid))
								{
									NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.BuyHouse, price), ServerTime.NowMsk);
									CheckAndKick(player);
									if (house2.Type != 7)
									{
										house2.SetLock(locked: true);
										house2.SendPlayer(player);
										house2.HealkitTime = DateTime.MinValue;
									}
									MarketplaceOwnership.ProjectSet(OwnershipAssetKind.house, house2.ID, buyerUuid, 0, player);
									ClientEvents.client_rieltagency_delBlip(player, 374, house2.ID);
									if (Bank.Get(house2.BankID) != null)
									{
										Bank.SetBalance(house2.BankID, Convert.ToInt64((double)((float)house2.Price / 100f) * HouseTax) * 2);
									}
									if (house2.Type == 7)
									{
										GameLog.Money($"player({buyerUuid})", "server", price, $"parkBuy({house2.ID})");
									}
									else
									{
										GameLog.Money($"player({buyerUuid})", "server", price, $"houseBuy({house2.ID})");
									}
									HouseType houseType = HouseTypeList[house2.Type];
									if (houseType != null && houseType.CraftPosition != null && houseType.StoragePosition != null)
									{
										OrganizationData organizationData = player.GetOrganizationData();
										if (organizationData != null && organizationData.IsLeader(player.GetUUID()) && organizationData.HouseId <= 0)
										{
											organizationData.HouseId = house2.ID;
											house2.CreateOrganizationPlaces();
											OrganizationData orgToSave = organizationData;
											if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
											{
												_ = 1;
												try
												{
													await using ServerBD db = ServerDb.OpenMain();
													await orgToSave.Save(db);
												}
												catch (Exception arg)
												{
													Log.Write($"houseBuy org Save Exception: {arg}");
												}
											}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnHouseInfoAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2664) != TaskQueueAdmitResult.Accepted)
											{
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
											}
											NeptuneEvo.Organizations.Manager.SendOrgMessage(organizationData.Id, "Ваш лидер приобрел дом для штаба!");
										}
									}
									house2.UpdateLabel();
								}
							}
						}, "OnHouseInfoAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2619).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnHouseInfoAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2604) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_housebuy Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.house.close")]
	private void CloseHouseManageMenu(ExtPlayer player, int houseId = 0)
	{
		if (!InboundArgs.server_house_closeArgs.TryParse(new object[1] { houseId }, out var dto, out var _))
		{
			return;
		}
		houseId = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				House house = ((houseId <= 0) ? ResolveHouseForClose(player) : ResolveHouseForClose(player, houseId));
				if (house != null && house.OpenInterface == sessionData.Name)
				{
					house.OpenInterface = string.Empty;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenHouseManageMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.house.action")]
	private void OnHouseAction(ExtPlayer player, string action, int houseId = 0)
	{
		if (!InboundArgs.server_house_actionArgs.TryParse(new object[2] { action, houseId }, out var dto, out var _))
		{
			return;
		}
		action = dto.A0;
		houseId = dto.A1;
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			House house;
			if (!action.Equals("openhouse") && !action.Equals("leavehouse") && !action.Equals("lock"))
			{
				house = ResolveOwnedHouse(player, houseId);
				if (house == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
					return;
				}
			}
			else
			{
				house = ((!action.Equals("leavehouse")) ? (ResolveOwnedHouse(player, houseId) ?? ResolveRoommateHouse(player, houseId)) : ResolveRoommateHouse(player, houseId));
				if (house == null)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы не живете в доме", 3000);
					return;
				}
			}
			switch (action)
			{
			case "leavehouse":
				if (house.Roommates.ContainsKey(characterData.UUID))
				{
					house.Roommates.Remove(characterData.UUID);
					VehicleManager.ClearHomeIdForOwnerInHouse(characterData.UUID, house.ID);
					house.IsSave = true;
				}
				GarageWorldMarkers.SyncPersonal(player);
				house.GetGarageData()?.DeleteCarToName(player.Name);
				break;
			case "lock":
				if (!house.IsOwner(player) && !house.Roommates.ContainsKey(characterData.UUID))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
					break;
				}
				house.SetLock(!house.Locked);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, house.Locked ? "Дом закрыт" : "Дом открыт", 3000);
				NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, house.ID);
				break;
			case "removeall":
				if (characterData.InsideHouseID == -1 || house.ID != characterData.InsideHouseID)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться у себя дома для этого действия", 3000);
					break;
				}
				if (house.Removedall > DateTime.Now)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы недавно выгоняли игроков из дома, следующий раз можно будет использовать в течении 5 минут.", 3000);
					break;
				}
				house.Removedall = DateTime.Now.AddMinutes(5.0);
				house.RemoveAllPlayers(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выгнали всех из дома", 3000);
				break;
			case "sell":
			{
				if (sessionData != null)
				{
					sessionData.SelectData.SelectedHouse = house.ID;
				}
				long num = 0L;
				float govSellMultiplier = NeptuneEvo.Premium.Repository.GetGovSellMultiplier(player);
				num = PriceMath.SafeDoubleToInt64((float)house.Price * govSellMultiplier);
				Trigger.OpenConfirmDialog(player, "HOUSE_SELL_TOGOV", "Вы действительно хотите продать недвижимость за $" + Wallet.Format(num) + "?");
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_housemanage Exception: " + ex.ToString());
		}
	}

	public static void acceptHouseSellToGov(ExtPlayer player, int houseId = 0)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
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
			if (houseId <= 0 && sessionData.SelectData.SelectedHouse > 0)
			{
				houseId = sessionData.SelectData.SelectedHouse;
			}
			House house = ResolveOwnedHouse(player, houseId);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
			}
			else if (characterData.InsideGarageID != -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны выйти из гаража", 3000);
			}
			else if (house.CanBuyProperty(player))
			{
				long price = PriceMath.SafeDoubleToInt64((float)house.Price * NeptuneEvo.Premium.Repository.GetGovSellMultiplier(player));
				int soldHouseId = house.ID;
				int uuid = characterData.UUID;
				string opKey = ((house.Type == 7) ? $"park:sell:{soldHouseId}:{uuid}" : $"house:sell:{soldHouseId}:{uuid}");
				string creditReason = ((house.Type == 7) ? $"parkSell({soldHouseId})" : $"houseSell({soldHouseId})");
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					var (flag, liveOwner) = await MarketplaceOwnership.TryReadDbAsync(OwnershipAssetKind.house, soldHouseId).ConfigureAwait(continueOnCapturedContext: false);
					if (flag && liveOwner != uuid)
					{
						bool flag2 = liveOwner == 0;
						if (flag2)
						{
							flag2 = await MarketplaceListingStore.HasBlockingMarketPresenceAsync(LotType.House, soldHouseId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
						}
						bool listed = flag2;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (liveOwner == 0)
							{
								MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, soldHouseId, uuid);
							}
							ExtPlayer player2 = player;
							string msg = ((liveOwner != 0) ? "Дом принадлежит другому владельцу." : (listed ? "Недвижимость уже на маркете или списана. Продажа государству недоступна." : "Владение домом уже сброшено. Обновите список собственности."));
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
							NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
						}, "acceptHouseSellToGov", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2896).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						bool ok = await PropertyOwnershipStore.TryCommitAsync(opKey, OwnershipAssetKind.house, soldHouseId, uuid, 0, "gov_sell", null, new PropertyEconomyCreditSpec(opKey, "character", uuid, price, creditReason)).ConfigureAwait(continueOnCapturedContext: false);
						if (ok)
						{
							await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ok)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось продать недвижимость. Попробуйте позже.", 3000);
							}
							else
							{
								House house2 = Houses.FirstOrDefault((House h) => h.ID == soldHouseId);
								if (house2 != null && house2.OwnerUuid == uuid)
								{
									house2.RemoveAllPlayers();
									MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, soldHouseId, uuid);
									NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<House> { house2 }, new List<Business>());
									if (house2.Type == 7)
									{
										GameLog.Money("server", $"player({uuid})", price, $"parkSell({soldHouseId})");
									}
									else
									{
										GameLog.Money("server", $"player({uuid})", price, $"houseSell({soldHouseId})");
									}
									NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, LangFunc.GetText(LangType.Ru, DataName.SellDomGos, Wallet.Format(price)), ServerTime.NowMsk);
									sessionData.SelectData.SelectedHouse = -1;
									NeptuneEvo.Chars.Repository.PlayerStats(player);
									NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
								}
							}
						}, "acceptHouseSellToGov", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2924).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "acceptHouseSellToGov", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2888) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("acceptHouseSellToGov Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.garage.update")]
	private async Task GarageUpdateLvl(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await GarageUpdateLvl(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GarageUpdateLvl", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 2983) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (player.GetSessionData() == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			House house = GetHouse(player, checkOwner: true);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
				return;
			}
			Garage garage = house.GetGarageData();
			if (garage == null || garage.Type == 6)
			{
				return;
			}
			if (garage.Type == 9)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваш дом имеет наибольшее количество гаражных мест.", 3000);
				return;
			}
			int type = ((garage.Type + 1 == 6) ? (garage.Type + 2) : (garage.Type + 1));
			if (!GarageManager.GarageTypes.ContainsKey(type))
			{
				return;
			}
			GarageType garageType = GarageManager.GarageTypes[type];
			if (!garageType.IsDonate)
			{
				if (UpdateData.CanIChange(player, garageType.Price, errortext: true) != byte.MaxValue)
				{
					return;
				}
				string operationKey = EconomyOperationKeys.ForActorAction("house", "garage_upgrade", characterData.UUID, $"{garage.Id}:{type}");
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "house", "garage_upgrade", garageType.Price, $"garageUpgrade({garage.Id})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
				GameLog.Money($"player({characterData.UUID})", "server", garageType.Price, $"garageUpgrade({garage.Id})");
			}
			else if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -garageType.Price, "Улучшение гаража").ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас недостаточно TraceCoins.", 3000);
				return;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				garage.Lock(toggled: true);
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					CharacterData characterData2 = player2.GetCharacterData();
					if (characterData2 != null && characterData2.InsideGarageID == garage.Id)
					{
						garage.RemovePlayer(player2);
					}
				}
				List<string> vehiclesCarNumber = house.GetVehiclesCarNumber();
				garage.DestroyCars(vehiclesCarNumber);
				garage.Destroy(withShape: false);
				garage.Type = type;
				if (garage.Type != -1 && garage.Type != 6)
				{
					garage.CreateInterior();
				}
				garage.SpawnCars(vehiclesCarNumber, house);
				garage.Lock(toggled: false);
				garage.Upgraded = true;
				garage.IsSave = true;
				house.IsSave = true;
				house.UpdateLabel();
			}, "GarageUpdateLvl", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3043).ConfigureAwait(continueOnCapturedContext: false);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно улучшили свой гараж до {garageType.MaxCars} мест.", 5000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "При продаже дома все улучшения гаража будут сброшены, помните об этом!", 5000);
		}
		catch (Exception ex)
		{
			Log.Write("GarageUpdateLvl Exception: " + ex.ToString());
		}
	}

	public static void OpenFurniture(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			List<ClientfurnitureOpenA0Item> list = new List<ClientfurnitureOpenA0Item>();
			foreach (KeyValuePair<string, ShopFurnitureBuy> nameModel in FurnitureManager.NameModels)
			{
				list.Add(new ClientfurnitureOpenA0Item
				{
					name = nameModel.Key,
					model = nameModel.Value.Prop,
					type = nameModel.Value.Type,
					price = nameModel.Value.Price,
					items = nameModel.Value.Items.Select((KeyValuePair<ItemId, int> i) => new ClientfurnitureOpenA0RowItem
					{
						itemId = (int)i.Key,
						price = i.Value
					}).ToList()
				});
			}
			ClientEvents.client_furniture_open(player, EventJson.Of(list));
		}
		catch (Exception ex)
		{
			Log.Write("OpenFurniture Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.house.furniture.buy")]
	private async Task OnHouseFurnitureBuy(ExtPlayer player, string name, int houseId = 0)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await OnHouseFurnitureBuy(live, name, houseId);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnHouseFurnitureBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3120) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_house_furniture_buyArgs.TryParse(new object[2] { name, houseId }, out var dto, out var _))
			{
				return;
			}
			name = Convert.ToString(dto.A0) ?? "";
			houseId = Convert.ToInt32(dto.A1);
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				if (TryResolveHouseUpgrade(name, out string upgradeKey))
				{
					House house;
					if (houseId > 0)
					{
						house = GetHouseByIdForOwner(houseId, characterData.UUID);
						if (house == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
							return;
						}
					}
					else
					{
						house = ResolveOwnedHouse(player);
						if (house == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
							return;
						}
					}
					if (!house.IsOwner(player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только владелец дома может управлять улучшениями.", 3000);
						return;
					}
					switch (upgradeKey)
					{
					case "Healkit":
					{
						if (house.Type == 0 || house.Type == 7)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это улучшение недоступно для данного типа дома.", 3000);
							return;
						}
						if (house.Healkit)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас уже куплено данное улучшение.", 3000);
							return;
						}
						if (UpdateData.CanIChange(player, 2500L, errortext: true) != byte.MaxValue)
						{
							return;
						}
						string operationKey = $"house:healkit:{characterData.UUID}:{house.ID}";
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "house", "buy_healkit", 2500L, $"buyFurn({house.ID} | Домашняя аптечка)")))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							return;
						}
						house.Healkit = true;
						house.UpdateColShapeHealkit();
						house.IsSave = true;
						GameLog.Money($"player({characterData.UUID})", "server", 2500L, $"buyFurn({house.ID} | Домашняя аптечка)");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Поздравляем с успешной покупкой домашней аптечки!", 3000);
						break;
					}
					case "Alarm":
					{
						if (house.Type == 0 || house.Type == 7)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это улучшение недоступно для данного типа дома.", 3000);
							return;
						}
						if (house.Alarm)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас уже куплено данное улучшение.", 3000);
							return;
						}
						if (UpdateData.CanIChange(player, 3000L, errortext: true) != byte.MaxValue)
						{
							return;
						}
						string operationKey2 = $"house:alarm:{characterData.UUID}:{house.ID}";
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "house", "buy_alarm", 3000L, $"buyFurn({house.ID} | Сигнализация)")))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							return;
						}
						house.Alarm = true;
						house.IsSave = true;
						GameLog.Money($"player({characterData.UUID})", "server", 3000L, $"buyFurn({house.ID} | Сигнализация)");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Поздравляем с успешной покупкой сигнализации!", 3000);
						break;
					}
					case "PersonalMechanic":
					{
						if (house.Type == 0 || house.Type == 7)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Личный механик недоступен для данного типа дома.", 3000);
							return;
						}
						Garage garageData = house.GetGarageData();
						if (garageData == null || garageData.Type < 0 || garageData.Type == 6)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicNoGarage), 3000);
							return;
						}
						if (house.PersonalMechanic)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicAlreadyOwned), 3000);
							return;
						}
						if (characterData.Bank <= 0 || Bank.GetBalance(characterData.Bank) < 5000000000L)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicNotEnoughMoney), 3000);
							return;
						}
						int bankId = characterData.Bank;
						int houseIdBuy = house.ID;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							bool ok = await BankTransferStore.TryDebitAsync(bankId, 5000000000L, player).ConfigureAwait(continueOnCapturedContext: false);
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicNotEnoughMoney), 3000);
								}
								else
								{
									House house2 = Houses.FirstOrDefault((House h) => h.ID == houseIdBuy);
									if (house2 != null && !house2.PersonalMechanic)
									{
										house2.PersonalMechanic = true;
										house2.PersonalMechanicLastPay = ServerTime.NowMsk;
										house2.IsSave = true;
										GameLog.Money($"bank({bankId})", "server", 5000000000L, $"buyFurn({houseIdBuy} | Личный механик)");
										string text = LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicBuySuccess, 35000000L);
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 8000);
										NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, text, ServerTime.NowMsk);
										NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, houseIdBuy);
									}
								}
							}, "OnHouseFurnitureBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3246).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnHouseFurnitureBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3242) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
						return;
					}
					}
					NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, house.ID);
				}
				else
				{
					OnFurnitureBuy(player, name);
				}
			}
			catch (Exception ex)
			{
				Log.Write("OnHouseFurnitureBuy Exception: " + ex.ToString());
			}
		}
	}

	[CustomEvent("server.house.furniture.disable")]
	private void OnHouseFurnitureDisable(ExtPlayer player, string name, int houseId = 0)
	{
		if (!InboundArgs.server_house_furniture_disableArgs.TryParse(new object[2] { name, houseId }, out var dto, out var _))
		{
			return;
		}
		name = dto.A0;
		houseId = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TryResolveHouseUpgrade(name, out string upgradeKey))
			{
				return;
			}
			House house;
			if (houseId > 0)
			{
				house = GetHouseByIdForOwner(houseId, characterData.UUID);
				if (house == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
					return;
				}
			}
			else
			{
				house = ResolveOwnedHouse(player);
				if (house == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
					return;
				}
			}
			if (!house.IsOwner(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только владелец дома может управлять улучшениями.", 3000);
				return;
			}
			switch (upgradeKey)
			{
			case "Healkit":
				if (!house.Healkit)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это улучшение уже отключено.", 3000);
					return;
				}
				house.Healkit = false;
				house.HealkitTime = DateTime.MinValue;
				house.UpdateColShapeHealkit();
				house.IsSave = true;
				GameLog.Money($"player({characterData.UUID})", "server", 0L, $"disableFurn({house.ID} | Домашняя аптечка)");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Домашняя аптечка отключена.", 3000);
				break;
			case "Alarm":
				if (!house.Alarm)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это улучшение уже отключено.", 3000);
					return;
				}
				house.Alarm = false;
				house.IsSave = true;
				GameLog.Money($"player({characterData.UUID})", "server", 0L, $"disableFurn({house.ID} | Сигнализация)");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Сигнализация отключена.", 3000);
				break;
			case "PersonalMechanic":
			{
				if (!house.PersonalMechanic)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это улучшение уже отключено.", 3000);
					return;
				}
				house.PersonalMechanic = false;
				house.PersonalMechanicLastPay = DateTime.MinValue;
				house.IsSave = true;
				GameLog.Money($"player({characterData.UUID})", "server", 0L, $"disableFurn({house.ID} | Личный механик)");
				string text = LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicDisabledByOwner, house.ID);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 6000);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, text, ServerTime.NowMsk);
				break;
			}
			}
			NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, house.ID);
		}
		catch (Exception ex)
		{
			Log.Write("OnHouseFurnitureDisable Exception: " + ex.ToString());
		}
	}

	private static void UnlockFurnitureBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_furniture_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.furniture.buy")]
	private async Task OnFurnitureBuy(ExtPlayer player, string name, int type = 0)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await OnFurnitureBuy(live, name, type);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnFurnitureBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3396) != TaskQueueAdmitResult.Accepted)
			{
				UnlockFurnitureBuy(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!InboundArgs.server_furniture_buyArgs.TryParse(new object[2] { name, type }, out var dto, out var _))
		{
			UnlockFurnitureBuy(player);
			return;
		}
		name = Convert.ToString(dto.A0) ?? "";
		type = Convert.ToInt32(dto.A1);
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			float num = await Trigger.RunOnMainThreadAsync(() => (!Main.SafeEntityExists(player)) ? float.MaxValue : FurnitureManager.FurnitureBuyPos.DistanceTo(player.Position), "OnFurnitureBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3425);
			if (num == float.MaxValue)
			{
				return;
			}
			if (num > 3f && characterData.InsideHouseID == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться дома или у магазина для этого действия", 3000);
				return;
			}
			House house = GetHouse(player, checkOwner: true);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
				return;
			}
			if (num > 3f && house.ID != characterData.InsideHouseID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться у себя дома для этого действия", 3000);
				return;
			}
			FurnitureManager.EnsureHouseFurniture(house.ID);
			if (!FurnitureManager.HouseFurnitures.ContainsKey(house.ID))
			{
				return;
			}
			Dictionary<int, HouseFurniture> dictionary = FurnitureManager.HouseFurnitures[house.ID];
			if (Enumerable.Count(dictionary) >= 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В Вашей квартире уже слишком много мебели, продайте что-то", 3000);
				return;
			}
			KeyValuePair<string, ShopFurnitureBuy> keyValuePair = FurnitureManager.NameModels.FirstOrDefault((KeyValuePair<string, ShopFurnitureBuy> x) => x.Key == name);
			if (keyValuePair.Key != null)
			{
				if (name == "Взломостойкий сейф" && dictionary.Values.Any((HouseFurniture x) => x.Name == name))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В доме может быть только один взломостойкий сейф.", 3000);
					return;
				}
				if (type == 0)
				{
					int money = keyValuePair.Value.Price;
					if (UpdateData.CanIChange(player, money, errortext: true) != byte.MaxValue)
					{
						return;
					}
					string operationKey = EconomyOperationKeys.ForAttempt("house", "buy_furniture", characterData.UUID, $"{house.ID}:{name}:{money}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "house", "buy_furniture", money, $"buyFurn({house.ID} | {name})")))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						return;
					}
					GameLog.Money($"player({characterData.UUID})", "server", money, $"buyFurn({house.ID} | {name})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно купили " + name, 3000);
				}
				else
				{
					foreach (KeyValuePair<ItemId, int> item in keyValuePair.Value.Items)
					{
						int countItem = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", item.Key, bagsToggled: false);
						if (item.Value > countItem)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас не хватает {NeptuneEvo.Chars.Repository.ItemsInfo[item.Key].Name} {item.Value - countItem} шт.", 5000);
							return;
						}
					}
					foreach (KeyValuePair<ItemId, int> item2 in keyValuePair.Value.Items)
					{
						NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", item2.Key, item2.Value);
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно скрафтили " + name, 3000);
				}
				FurnitureManager.NewFurniture(house.ID, name);
				house.IsFurnitureSave = true;
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка выбора мебели", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_furniture Exception: " + ex.ToString());
		}
		finally
		{
			UnlockFurnitureBuy(player);
		}
	}

	[CustomEvent("server.house.furniture.use")]
	private void OnHouseFurnitureSell(ExtPlayer player, int id, int type, int houseId = 0)
	{
		if (!InboundArgs.server_house_furniture_useArgs.TryParse(new object[3] { id, type, houseId }, out var dto, out var _))
		{
			return;
		}
		id = dto.A0;
		type = dto.A1;
		houseId = dto.A2;
		if (Trigger.IsOnMainThread)
		{
			int sellId = id;
			int sellType = type;
			int sellHouseId = houseId;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
			{
				OnHouseFurnitureSell(live, sellId, sellType, sellHouseId);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnHouseFurnitureSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3535) != TaskQueueAdmitResult.Accepted)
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
			if (characterData.InsideHouseID == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться дома для этого действия", 3000);
				return;
			}
			House ownedHouseAtInside = GetOwnedHouseAtInside(player, houseId);
			if (ownedHouseAtInside == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
				return;
			}
			FurnitureManager.EnsureHouseFurniture(ownedHouseAtInside.ID);
			if (!FurnitureManager.HouseFurnitures.ContainsKey(ownedHouseAtInside.ID))
			{
				return;
			}
			Dictionary<int, HouseFurniture> dictionary = FurnitureManager.HouseFurnitures[ownedHouseAtInside.ID];
			if (Enumerable.Count(dictionary) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет мебели", 3000);
				return;
			}
			if (!dictionary.ContainsKey(id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка выбора мебели, обратитесь в тех.раздел.", 3000);
				return;
			}
			HouseFurniture houseFurniture = dictionary[id];
			switch (type)
			{
			case 0:
				if (houseFurniture.IsSet)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Уберите мебель перед продажей.", 3000);
				}
				else if (FurnitureManager.NameModels.ContainsKey(houseFurniture.Name))
				{
					int num = Convert.ToInt32((double)FurnitureManager.NameModels[houseFurniture.Name].Price * 0.75);
					GameLog.Money($"player({characterData.UUID})", "server", num, $"sellFurn({ownedHouseAtInside.ID} | {houseFurniture.Name})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно продали " + houseFurniture.Name + " за " + Wallet.Format(num) + "$", 3000);
					EconomyGrants.EnqueueCharacterCredit($"house:sellfurn:{characterData.UUID}:{ownedHouseAtInside.ID}:{houseFurniture.Id}", "house", "sell_furniture", characterData.UUID, num, $"sellFurn({ownedHouseAtInside.ID} | {houseFurniture.Name})");
					ownedHouseAtInside.DestroyFurniture(houseFurniture.Id);
					dictionary.Remove(id);
					if (FurnitureManager.NameModels[houseFurniture.Name].Type.Equals("Хранилища"))
					{
						NeptuneEvo.Chars.Repository.RemoveAll($"furniture_{ownedHouseAtInside.ID}_{id}");
					}
					ownedHouseAtInside.IsFurnitureSave = true;
				}
				break;
			case 1:
				if (houseFurniture.IsSet)
				{
					if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey($"furniture_{ownedHouseAtInside.ID}_{id}") && NeptuneEvo.Chars.Repository.ItemsData[$"furniture_{ownedHouseAtInside.ID}_{id}"].ContainsKey("furniture") && NeptuneEvo.Chars.Repository.ItemsData[$"furniture_{ownedHouseAtInside.ID}_{id}"]["furniture"].Count != 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя убрать мебель пока в ней есть предметы.", 3000);
						break;
					}
					ownedHouseAtInside.DestroyFurniture(houseFurniture.Id);
					houseFurniture.IsSet = false;
					ownedHouseAtInside.IsFurnitureSave = true;
				}
				else if (sessionData.HouseData.Editing)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны закончить редактирование", 3000);
				}
				else
				{
					sessionData.HouseData.Editing = true;
					sessionData.HouseData.EditID = houseFurniture.Id;
					ClientEvents.startEditing(player, houseFurniture.Model);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_furniture Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.house.resident.access")]
	private void OnResidentAccess(ExtPlayer player, string name, string action, int houseId = 0)
	{
		if (!InboundArgs.server_house_resident_accessArgs.TryParse(new object[3] { name, action, houseId }, out var dto, out var _))
		{
			return;
		}
		name = dto.A0;
		action = dto.A1;
		houseId = dto.A2;
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			House house = ResolveOwnedHouse(player, houseId);
			if (house == null || !house.IsOwner(player) || !Main.PlayerUUIDs.TryGetValue(name, out var value) || !house.Roommates.ContainsKey(value))
			{
				return;
			}
			ResidentData residentData = house.Roommates[value];
			if (!(action == "isFurniture"))
			{
				if (action == "isPark")
				{
					residentData.isPark = !residentData.isPark;
					if (!residentData.isPark)
					{
						house.GetGarageData()?.DeleteCarToName(name);
					}
				}
			}
			else
			{
				residentData.isFurniture = !residentData.isFurniture;
			}
			house.IsSave = true;
		}
		catch (Exception ex)
		{
			Log.Write("OnResidentAccess Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.house.resident.dell")]
	private void OnResidentDell(ExtPlayer player, string name, int houseId = 0)
	{
		if (!InboundArgs.server_house_resident_dellArgs.TryParse(new object[2] { name, houseId }, out var dto, out var _))
		{
			return;
		}
		name = dto.A0;
		houseId = dto.A1;
		try
		{
			if (player.IsCharacterData())
			{
				House house = ResolveOwnedHouse(player, houseId);
				if (house != null && house.IsOwner(player) && Main.PlayerUUIDs.TryGetValue(name, out var value) && house.Roommates.ContainsKey(value))
				{
					house.Roommates.Remove(value);
					VehicleManager.ClearHomeIdForOwnerInHouse(value, house.ID);
					house.IsSave = true;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выселили " + name + " из своего дома", 3000);
					house.GetGarageData()?.DeleteCarToName(name);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnResidentDell Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicle.tuning")]
	public void VehicleTuning(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!InboundArgs.server_vehicle_tuningArgs.TryParse(new object[1] { vehicle }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		if (player.GetSessionData() == null || player.GetAccountData() == null || player.GetCharacterData() == null || vehicle == null || !vehicle.Exists || !player.IsInVehicle || player.Vehicle == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null || !extVehicle.Exists || extVehicle.Handle != vehicle.Handle)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleLocalData.NumberPlate);
		if (vehicleToNumber == null)
		{
			if (VehicleManager.LazyVehicles && VehicleManager.IsVehicleToNumber(vehicleLocalData.NumberPlate) && Trigger.IsOnMainThread)
			{
				string plate = vehicleLocalData.NumberPlate;
				ExtVehicle hopVeh = vehicle;
				if (Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					VehicleManager.GetVehicleToNumber(plate);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(plate);
					if (vehicleToNumberCached != null)
					{
						VehicleManager.EnsureComponentsLoadedAsync(vehicleToNumberCached).GetAwaiter().GetResult();
					}
					Trigger.SetMainTask(() =>
					{
						VehicleTuning(player, hopVeh);
					}, "VehicleTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3790);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "VehicleTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3784) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете въехать в гараж на этой машине", 3000);
			}
			return;
		}
		if (vehicleToNumber.Components == null && vehicleToNumber.SqlId > 0 && Trigger.IsOnMainThread)
		{
			ExtVehicle hopVeh2 = vehicle;
			NeptuneEvo.VehicleData.Models.VehicleData loaded = vehicleToNumber;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				VehicleManager.EnsureComponentsLoadedAsync(loaded).GetAwaiter().GetResult();
				Trigger.SetMainTask(() =>
				{
					VehicleTuning(player, hopVeh2);
				}, "VehicleTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3808);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "VehicleTuning", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3805) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		string text = vehicleToNumber.Model ?? string.Empty;
		if (text.Length != 0 && BusinessManager.VehInfosData.ContainsKey(text))
		{
			uint num = Dimensions.RequestPrivateDimension(player.Value);
			Vector3 position = new Vector3(-1145.9514, -2864.3853, 13.845062);
			Vector3 rotation = new Vector3(0.01658115, 0.055898327, 149.61893);
			TeleportDetectMonitor.ChangeDimensionArmed(player, num);
			VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, position, rotation, num);
			TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
			long price = BusinessManager.VehInfosData[text].price;
			VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
			ClientEvents.client_custom_open(player, 100, price, EventJson.Of(EventJson.From<ClientcustomOpenA2Payload>(vehicleToNumber.Components ?? new VehicleCustomization())), 2, 0);
			BusinessManager.SendTuningRepairInfo(player, extVehicle, price);
		}
	}

	private static async Task MarkNearestParkingOrGarage(ExtPlayer player, Garage? garage)
	{
		if (!(player == null))
		{
			Vector3 vector = await Trigger.RunOnMainThreadAsync(() => player.Position, "MarkNearestParkingOrGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3837).ConfigureAwait(continueOnCapturedContext: false);
			ParkingZoneData closestParkingBot = Rentcar.GetClosestParkingBot(vector);
			float num = ((closestParkingBot != null) ? Vector3.Distance(vector, closestParkingBot.Position) : float.MaxValue);
			float num2 = ((garage != null) ? Vector3.Distance(vector, garage.Position) : float.MaxValue);
			if (garage != null && num2 <= num)
			{
				ClientEvents.createWaypoint(player, garage.Position.X, garage.Position.Y);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "В GPS отмечен ваш гараж", 3000);
			}
			else if (closestParkingBot != null)
			{
				ClientEvents.createWaypoint(player, closestParkingBot.Position.X, closestParkingBot.Position.Y);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "В GPS отмечена ближайшая парковка для вызова транспорта", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось найти ближайшую парковку", 3000);
			}
		}
	}

	[CustomEvent("server.vehicle.action")]
	public async Task VehicleAction(ExtPlayer player, string number, string action)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await VehicleAction(live, number, action);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "VehicleAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3871) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			if (!InboundArgs.server_vehicle_actionArgs.TryParse(new object[2] { number, action }, out var dto, out var _))
			{
				return;
			}
			number = Convert.ToString(dto.A0) ?? "";
			action = Convert.ToString(dto.A1) ?? "";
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
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(number);
				if (vehicleData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машины не существует", 3000);
					return;
				}
				if (action != "gps" && NeptuneEvo.Businesses.VehicleMarket.Controller.IsVehicleOnSale(vehicleData.SqlId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорт находится на авторынке, взаимодействие с ним невозможно", 3000);
					return;
				}
				bool isAir = AirAutoRoom.isAirCar(vehicleData.Model ?? string.Empty);
				House house = null;
				Garage garage = null;
				if (!isAir)
				{
					if (characterData.InsideGarageID != -1)
					{
						house = GetHouseFromInsideGarage(player);
					}
					if (house == null)
					{
						house = ResolveHouseForVehicle(vehicleData, player);
					}
					garage = house?.GetGarageData();
					if (action != "sell" && action != "gps" && action != "key" && (house == null || garage == null || vehicleData.HomeId != house.ID || !garage.IsCarNumber(vehicleData.SqlId)))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете въехать в гараж на этой машине", 3000);
						return;
					}
				}
				ExtVehicle vehiclePlayer = null;
				(Vector3, Vector3) positionData = default;
				string text = action;
				if (text == null)
				{
					return;
				}
				switch (text.Length)
				{
				case 4:
					switch (text[0])
					{
					case 't':
					{
						if (!(text == "tune") || !isAir || await MainGet<bool>(() => player.IsInVehicle).ConfigureAwait(continueOnCapturedContext: false))
						{
							break;
						}
						if (await MainGet<bool>(() => player.Position.DistanceTo2D(AirAutoRoom.NpcSpawnPosition) > 5f).ConfigureAwait(continueOnCapturedContext: false))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете починить авто рядом с NPC", 3000);
							break;
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehiclePlayer == null)
						{
							break;
						}
						VehicleLocalData vehicleLocalData2 = vehiclePlayer.GetVehicleLocalData();
						if (vehicleLocalData2 == null)
						{
							break;
						}
						if (!(await MainGet<bool>(() => AirAutoRoom.IsVehicleToSpawn(vehiclePlayer.Position)).ConfigureAwait(continueOnCapturedContext: false)))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть рядом с парковкой", 3000);
							break;
						}
						await MainDo(() =>
						{
							if (VehicleStreaming.GetLockState(vehiclePlayer))
							{
								VehicleStreaming.SetLockStatus(vehiclePlayer, status: false);
							}
							ClientEvents.screenFadeOut(player, 0);
							VehicleManager.SafeSetIntoVehicle(player, vehiclePlayer);
						}).ConfigureAwait(continueOnCapturedContext: false);
						int airTunePlayerId = player.Value;
						int airTuneGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
						Timers.StartOnce(1000, () =>
						{
							try
							{
								if (Trigger.TryGetPlayerGeneration(airTunePlayerId, airTuneGeneration, out ExtPlayer player3) && player3.IsCharacterData())
								{
									string text2 = vehicleData.Model ?? string.Empty;
									if (text2.Length != 0 && BusinessManager.VehInfosData.ContainsKey(text2))
									{
										uint num = Dimensions.RequestPrivateDimension(player3.Value);
										Vector3 position = new Vector3(-1145.9514, -2864.3853, 13.845062);
										Vector3 rotation = new Vector3(0.01658115, 0.055898327, 149.61893);
										VehicleSlapperDetectMonitor.MoveVehicleArmed(vehiclePlayer, position, rotation, num);
										TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player3, position, num, instancedFullVoiceAndRadioReset: false);
										TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player3);
										long price = BusinessManager.VehInfosData[text2].price;
										VehicleManager.EnsureComponentsLoaded(vehicleData);
										ClientEvents.client_custom_open(player3, 100, price, EventJson.Of(EventJson.From<ClientcustomOpenA2Payload>(vehicleData.Components ?? new VehicleCustomization())), 2, 0);
										BusinessManager.SendTuningRepairInfo(player3, vehiclePlayer, price);
									}
								}
							}
							catch (Exception ex2)
							{
								Log.Write("UseArmor Task Exception: " + ex2.ToString());
							}
						}, isnapitask: true, "VehicleAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3978);
						break;
					}
					case 's':
						if (!(text == "sell") || vehicleData.OwnerUuid != characterData.UUID)
						{
							break;
						}
						if (!AirAutoRoom.isAirCar(vehicleData.Model ?? string.Empty))
						{
							VehicleGovSellPricing.NotifyValidationError(player, DataName.VehicleSellUseSvalka);
						}
						else if (!Ticket.IsVehicleTickets(vehicleData.SqlId) && vehicleData.CanBuyProperty(player))
						{
							sessionData.CarSellGov = number;
							sessionData.CarSellGovKind = CarSellGovKind.Personal;
							if (VehicleGovSellPricing.TryGetGovSellPayout(vehicleData.Model ?? string.Empty, out var payout, out var catalogPrice))
							{
								Trigger.OpenConfirmDialog(player, "CAR_SELL_TOGOV", VehicleGovSellPricing.FormatGovSellDialog(vehicleData.Model ?? string.Empty, number, catalogPrice, payout, "Вы действительно хотите продать государству?"));
							}
						}
						break;
					case 'e':
					{
						if (!(text == "evac"))
						{
							break;
						}
						if (Ticket.IsVehicleTickets(vehicleData.SqlId))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleData.Model + " (" + number + ") была отогнана на штрафстоянку", 3000);
							break;
						}
						if (isAir)
						{
							if (await MainGet<bool>(() => player.Position.DistanceTo2D(AirAutoRoom.NpcSpawnPosition) > 5f).ConfigureAwait(continueOnCapturedContext: false))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете починить авто рядом с NPC", 3000);
								break;
							}
						}
						else
						{
							if (garage == null)
							{
								break;
							}
							if (garage.IsGarageToNumber(vehicleData.SqlId))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта машина стоит в гараже", 3000);
								break;
							}
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehiclePlayer == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя эвакуировать машину.", 3000);
							break;
						}
						if (isAir && await MainGet<bool>(() => AirAutoRoom.IsVehicleToSpawn(vehiclePlayer.Position)).ConfigureAwait(continueOnCapturedContext: false))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "т/с и так стоит на парковке", 3000);
							break;
						}
						VehicleLocalData vehicleLocalData2 = vehiclePlayer.GetVehicleLocalData();
						if (vehicleLocalData2 == null || vehicleLocalData2.Occupants.Count >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя эвакуировать машину, пока в ней кто-то находится.", 3000);
							break;
						}
						vehicleData.Fuel = vehicleLocalData2.Petrol;
						if (isAir)
						{
							positionData = AirAutoRoom.GetSpawnPosition();
							VehicleManager.SetPersonalVehicleHealth(vehicleData, 1000);
							await MainDo(() =>
							{
								VehicleStreaming.DeleteVehicle(vehiclePlayer);
								vehiclePlayer = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleData.Model ?? string.Empty), positionData.Item1, positionData.Item2.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleData.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleData.Dirt);
								if (vehiclePlayer != null)
								{
									VehicleManager.ApplyCustomization(vehiclePlayer);
								}
							}).ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Ваш вертолет эвакуирован", 3000);
						}
						else
						{
							if (garage == null)
							{
								break;
							}
							await MainDo(() =>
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
							}).ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Ваша машина была отогнана в гараж", 3000);
						}
						break;
					}
					}
					break;
				case 6:
					switch (text[0])
					{
					case 'r':
					{
						if (!(text == "repair"))
						{
							break;
						}
						bool flag = isAir;
						if (flag)
						{
							flag = await MainGet<bool>(() => player.Position.DistanceTo2D(AirAutoRoom.NpcSpawnPosition) > 15f).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (flag)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете починить авто рядом с NPC", 3000);
							break;
						}
						if (Ticket.IsVehicleTickets(vehicleData.SqlId))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleData.Model + " (" + number + ") была отогнана на штрафстоянку", 3000);
							break;
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehiclePlayer == null)
						{
							if (isAir || garage == null || !garage.IsCarNumber(vehicleData.SqlId))
							{
								break;
							}
							if (vehicleData.Health > 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleData.Model + " (" + number + ") не нуждается в восстановлении", 3000);
								break;
							}
							int key = await MainGet<int>(() => NAPI.Vehicle.GetVehicleClass(NAPI.Util.VehicleNameToModel(vehicleData.Model))).ConfigureAwait(continueOnCapturedContext: false);
							int garageRepairPrice = VehicleManager.VehicleRepairPrice[key];
							string operationKey = EconomyOperationKeys.ForAttempt("house", "car_repair", characterData.UUID, number + ":g", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
							if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "house", "car_repair", garageRepairPrice, "carRepair(" + vehicleData.Model + ", " + number + ")")))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								break;
							}
							GameLog.Money($"player({characterData.UUID})", "server", garageRepairPrice, "carRepair(" + vehicleData.Model + ", " + number + ")");
							VehicleManager.SetPersonalVehicleHealth(vehicleData, 1000);
							ExtVehicle garageVehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Garage, number);
							if (garageVehicle != null)
							{
								await MainDo(() =>
								{
									garageVehicle.Repair();
									garageVehicle.SetSharedData("tyreBurstMask", 0);
								}).ConfigureAwait(continueOnCapturedContext: false);
							}
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы восстановили " + vehicleData.Model + " (" + number + ")", 3000);
							break;
						}
						if (await MainGet<bool>(() => vehiclePlayer.Health > 0f).ConfigureAwait(continueOnCapturedContext: false) && vehicleData.Health > 0)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleData.Model + " (" + number + ") не нуждается в восстановлении", 3000);
							break;
						}
						int key2 = await MainGet<int>(() => NAPI.Vehicle.GetVehicleClass(NAPI.Util.VehicleNameToModel(vehicleData.Model))).ConfigureAwait(continueOnCapturedContext: false);
						int repairPrice = VehicleManager.VehicleRepairPrice[key2];
						string operationKey2 = EconomyOperationKeys.ForAttempt("house", "car_repair", characterData.UUID, number + ":w", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
						if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "house", "car_repair", repairPrice, "carRepair(" + vehicleData.Model + ", " + number + ")")))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							break;
						}
						GameLog.Money($"player({characterData.UUID})", "server", repairPrice, "carRepair(" + vehicleData.Model + ", " + number + ")");
						await MainDo(() =>
						{
							vehiclePlayer.Repair();
							vehiclePlayer.SetSharedData("tyreBurstMask", 0);
						}).ConfigureAwait(continueOnCapturedContext: false);
						VehicleManager.SetPersonalVehicleHealth(vehicleData, 1000);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы восстановили " + vehicleData.Model + " (" + number + ")", 3000);
						break;
					}
					case 'u':
					{
						if (!(text == "unload"))
						{
							break;
						}
						if (vehicleData == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машины не существует", 3000);
							break;
						}
						if (vehicleData.OwnerUuid != characterData.UUID)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта машина не принадлежит вам", 3000);
							break;
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehiclePlayer == null)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина не найдена в мире", 3000);
							break;
						}
						VehicleLocalData vehicleLocalData2 = vehiclePlayer.GetVehicleLocalData();
						bool flag = vehicleLocalData2 == null || vehicleLocalData2.Occupants.Count >= 1;
						if (!flag)
						{
							flag = await MainGet<bool>(() => NAPI.Vehicle.GetVehicleDriver(vehiclePlayer) != null).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (flag)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя выгрузить машину, пока в ней кто-то находится", 3000);
							break;
						}
						vehicleData.Fuel = vehicleLocalData2.Petrol;
						await MainDo(() =>
						{
							VehicleStreaming.DeleteVehicle(vehiclePlayer);
						}).ConfigureAwait(continueOnCapturedContext: false);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Машина успешно выгружена", 3000);
						break;
					}
					}
					break;
				case 8:
					switch (text[0])
					{
					case 's':
						if (!(text == "spawnCar"))
						{
							break;
						}
						if (await MainGet<bool>(() => player.IsInVehicle).ConfigureAwait(continueOnCapturedContext: false))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны выйти из машины", 3000);
						}
						else if (Ticket.IsVehicleTickets(vehicleData.SqlId))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleData.Model + " (" + number + ") была отогнана на штрафстоянку", 3000);
						}
						else if (vehicleData.Health == 0)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
						}
						else if (!isAir && garage != null && characterData.InsideGarageID == garage.Id)
						{
							if (vehicleData.OwnerUuid != characterData.UUID)
							{
								break;
							}
							if (house == null || vehicleData.HomeId != house.ID || !garage.IsCarNumber(vehicleData.SqlId))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете въехать в гараж на этой машине", 3000);
								break;
							}
							ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
							if (vehicleToNumber != null)
							{
								VehicleLocalData vehicleLocalData = vehicleToNumber.GetVehicleLocalData();
								if (vehicleLocalData != null && vehicleLocalData.Occupants.Count > 0)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя вызвать машину, пока в ней кто-то находится.", 3000);
									break;
								}
							}
							if (garage.IsOverflowStored(vehicleData.SqlId))
							{
								bool delivered = false;
								await MainDo(() =>
								{
									garage.GetVehicleFromGarage(number);
									ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
									int num;
									if (vehicleToNumber2 != null && vehicleToNumber2.Exists && vehicleToNumber2.Dimension == 0 && vehicleToNumber2.Position.DistanceTo(garage.Position) <= 5f)
									{
										VehicleLocalData? vehicleLocalData3 = vehicleToNumber2.GetVehicleLocalData();
										num = ((vehicleLocalData3 != null && vehicleLocalData3.Occupants.Count == 0) ? 1 : 0);
									}
									else
									{
										num = 0;
									}
									delivered = (byte)num != 0;
									if (delivered)
									{
										garage.RemovePlayer(player);
									}
								}).ConfigureAwait(continueOnCapturedContext: false);
								Notify.Send(player, (!delivered) ? NotifyType.Error : NotifyType.Info, NotifyPosition.BottomCenter, delivered ? "Машина из старого парковочного места выдана у входа в гараж." : "Не удалось выдать машину. Попробуйте ещё раз.", 3000);
								break;
							}
							await MainDo(() =>
							{
								garage.DeleteCar(number);
								if (garage.Type != -1 && garage.Type != 6)
								{
									garage.SpawnCar(number);
								}
								else
								{
									garage.DeleteCar(number);
									garage.GetVehicleFromGarage(number, player);
								}
							}).ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Ваша машина была успешно доставлена!", 3000);
						}
						else if (isAir || house == null || garage == null || !house.PersonalMechanic || !house.CanUsePersonalMechanic(player) || vehicleData.OwnerUuid != characterData.UUID || vehicleData.HomeId != house.ID || !garage.IsCarNumber(vehicleData.SqlId))
						{
							await MainDo(() =>
							{
								VehicleManager.SpawnCarParkingPersonal(player, number);
							}).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							await MainDo(() =>
							{
								VehicleManager.SpawnCarPersonalMechanic(player, number, house, garage);
							}).ConfigureAwait(continueOnCapturedContext: false);
						}
						break;
					case 'e':
					{
						if (!(text == "evac_pos"))
						{
							break;
						}
						if (vehicleData == null)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Машины не существует", 3000);
							break;
						}
						if (vehicleData.Health == 0)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
							break;
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						Vector3 evacPos = await MainGet<Vector3>(() => player.Position).ConfigureAwait(continueOnCapturedContext: false);
						VehicleManager.SetPersonalVehicleHealth(vehicleData, 1000);
						await MainDo(() =>
						{
							if (vehiclePlayer != null)
							{
								VehicleStreaming.DeleteVehicle(vehiclePlayer);
							}
							vehiclePlayer = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleData.Model ?? string.Empty), evacPos, evacPos.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleData.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleData.Dirt);
							if (vehiclePlayer != null)
							{
								VehicleManager.ApplyCustomization(vehiclePlayer);
							}
						}).ConfigureAwait(continueOnCapturedContext: false);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Ваш автомобиль был успешно доставлен.", 3000);
						break;
					}
					}
					break;
				case 3:
					switch (text[0])
					{
					case 'g':
					{
						if (!(text == "gps"))
						{
							break;
						}
						if (Ticket.IsVehicleTickets(vehicleData.SqlId))
						{
							ClientEvents.createWaypoint(player, Ticket.PedPos.X, Ticket.PedPos.Y);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ваш автомобиль находится на штрафстоянке. Метка установлена на карте.", 3000);
							break;
						}
						if (!isAir && garage != null && garage.IsGarageToNumber(vehicleData.SqlId))
						{
							await MarkNearestParkingOrGarage(player, garage).ConfigureAwait(continueOnCapturedContext: false);
							break;
						}
						vehiclePlayer = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehiclePlayer == null)
						{
							if (isAir)
							{
								ClientEvents.createWaypoint(player, AirAutoRoom.NpcSpawnPosition.X, AirAutoRoom.NpcSpawnPosition.Y);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "В GPS было отмечено расположение вызова т/с", 3000);
							}
							else
							{
								await MarkNearestParkingOrGarage(player, garage).ConfigureAwait(continueOnCapturedContext: false);
							}
							break;
						}
						(bool, float, float) tuple = await MainGet<(bool, float, float)>(() => (vehiclePlayer.Health == 0f) ? (ok: false, x: 0f, y: 0f) : (ok: true, x: vehiclePlayer.Position.X, y: vehiclePlayer.Position.Y)).ConfigureAwait(continueOnCapturedContext: false);
						if (!tuple.Item1)
						{
							await MarkNearestParkingOrGarage(player, garage).ConfigureAwait(continueOnCapturedContext: false);
							break;
						}
						ClientEvents.createWaypoint(player, tuple.Item2, tuple.Item3);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "В GPS было отмечено расположение Вашей машины", 3000);
						break;
					}
					case 'k':
						if (text == "key" && vehicleData.OwnerUuid == characterData.UUID)
						{
							if (NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.CarKey, 1, $"{vehicleData.SqlId}_{vehicleData.KeyNum}") == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно места в инвентаре", 3000);
								break;
							}
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили ключ от машины с номером " + number, 3000);
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 96);
						}
						break;
					}
					break;
				case 5:
				{
					if (!(text == "spawn") || vehicleData.OwnerUuid != characterData.UUID || !isAir)
					{
						break;
					}
					if (await MainGet<bool>(() => player.Position.DistanceTo2D(AirAutoRoom.NpcSpawnPosition) > 5f).ConfigureAwait(continueOnCapturedContext: false))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы можете починить авто рядом с NPC", 3000);
						break;
					}
					List<string> vehiclesNumber = VehicleManager.GetVehiclesAirNumberToPlayer(characterData.UUID);
					positionData = AirAutoRoom.GetSpawnPosition();
					VehicleManager.SetPersonalVehicleHealth(vehicleData, 1000);
					await MainDo(() =>
					{
						foreach (string item in vehiclesNumber)
						{
							ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, item);
							if (vehicleToNumber2 != null)
							{
								VehicleStreaming.DeleteVehicle(vehicleToNumber2);
							}
						}
						vehiclePlayer = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleData.Model ?? string.Empty), positionData.Item1, positionData.Item2.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleData.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleData.Dirt);
						if (vehiclePlayer != null)
						{
							VehicleManager.ApplyCustomization(vehiclePlayer);
						}
					}).ConfigureAwait(continueOnCapturedContext: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ваш вертолет ожидает вас на взлетной площадке.", 3000);
					break;
				}
				case 9:
				{
					if (!(text == "changekey") || vehicleData.OwnerUuid != characterData.UUID)
					{
						break;
					}
					if (!isAir)
					{
						Garage garage2 = garage;
						if (garage2 != null && garage2.Type == -1)
						{
							if (await MainGet<bool>(() => player.Position.DistanceTo(garage.Position) > 4f).ConfigureAwait(continueOnCapturedContext: false))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться около гаража", 3000);
								break;
							}
						}
						else
						{
							Garage garage3 = garage;
							if (garage3 != null && garage3.Type == 6)
							{
								if (await MainGet<bool>(() => player.Position.DistanceTo(garage.Position) > 4f).ConfigureAwait(continueOnCapturedContext: false))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться около парковочного места", 3000);
									break;
								}
							}
							else if (characterData.InsideGarageID == -1)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeInGarage), 3000);
								break;
							}
						}
					}
					InventoryDomainService.ExecuteResult executeResult = await VehicleKeyStore.ChangeAsync(characterData.UUID, vehicleData).ConfigureAwait(continueOnCapturedContext: false);
					if (!executeResult.Ok)
					{
						ExtPlayer player2 = player;
						string msg;
						if (executeResult.Error == "inventory_full")
						{
							msg = "Недостаточно места в инвентаре";
						}
						else
						{
							msg = ((executeResult.Error == "insufficient_money") ? "Смена замков стоит $100" : "Не удалось сменить замки. Попробуйте ещё раз.");
						}
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сменили замки на машине " + number + ". Теперь старые ключи не могут быть использованы", 3000);
					}
					break;
				}
				}
			}
			catch (Exception ex)
			{
				Log.Write("callback_selectedcar Exception: " + ex.ToString());
			}
		}
		static Task MainDo(Action a)
		{
			return Trigger.RunOnMainThreadAsync(a, "VehicleAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3935);
		}
		static Task<T> MainGet<T>(Func<T> f)
		{
			return Trigger.RunOnMainThreadAsync(f, "VehicleAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 3936);
		}
	}

	public static void InviteToRoom(ExtPlayer player, ExtPlayer guest)
	{
		try
		{
			PropertyPickerHelper.BeginHousePick(player, "Выберите дом для подселения", (ExtPlayer _, int houseId) =>
			{
				InviteToRoomWithHouse(player, guest, houseId);
			});
		}
		catch (Exception ex)
		{
			Log.Write("InviteToRoom Exception: " + ex.ToString());
		}
	}

	private static void InviteToRoomWithHouse(ExtPlayer player, ExtPlayer guest, int houseId)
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
			if (guest == null || !guest.IsCharacterData())
			{
				Log.Write($"InviteToRoomWithHouse: guest invalid (houseId={houseId}, owner={player?.Value})");
				return;
			}
			SessionData sessionData2 = guest.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			sessionData.SelectData.SelectedHouse = houseId;
			House house = ResolveOwnedHouse(player, houseId);
			if (house == null || house.Type == 7)
			{
				Log.Write($"InviteToRoomWithHouse: no home (houseId={houseId}, owner={player.Value})");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
				return;
			}
			if (sessionData.SellItemData.Seller != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недоступно в данный момент.", 3000);
				return;
			}
			if (characterData.AdminLVL != 9 && house.Roommates.Count >= MaxRoommates[house.Type])
			{
				Log.Write($"InviteToRoomWithHouse: max roommates (houseId={house.ID}, owner={player.Value})");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас в доме проживает максимальное кол-во игроков", 3000);
				return;
			}
			if (GetHouse(guest) != null)
			{
				Log.Write($"InviteToRoomWithHouse: guest already has home (guest={guest.Value}, owner={player.Value})");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже живет в доме", 3000);
				return;
			}
			if (sessionData2.SellItemData.Seller != null || PlayerOfferGate.IsBusy(sessionData2))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			sessionData2.SellItemData.Seller = player;
			sessionData2.SellItemData.Buyer = guest;
			if (!Trigger.OpenConfirmDialog(guest, "ROOM_INVITE", $"Игрок ({player.Value}) предложил Вам подселиться к нему"))
			{
				ClearRoomInviteState(guest);
				PlayerOfferGate.NotifyOfferBusy(player);
			}
			else
			{
				Log.Write($"InviteToRoomWithHouse: sent ROOM_INVITE (houseId={house.ID}, owner={player.Value}, guest={guest.Value})");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили игроку ({guest.Value}) подселиться к Вам", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InviteToRoomWithHouse Exception: " + ex.ToString());
		}
	}

	private static void ClearRoomInviteState(ExtPlayer guest)
	{
		SessionData sessionData = guest?.GetSessionData();
		if (sessionData != null)
		{
			sessionData.SellItemData = new SellItemData();
			sessionData.PendingConfirmCallback = null;
		}
	}

	public static void acceptRoomInvite(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtPlayer seller = sessionData.SellItemData.Seller;
			if (seller == null || !seller.IsCharacterData())
			{
				ClearRoomInviteState(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок недоступен", 3000);
				return;
			}
			SessionData sessionData2 = seller.GetSessionData();
			if (sessionData2 == null)
			{
				ClearRoomInviteState(player);
				return;
			}
			CharacterData characterData = seller.GetCharacterData();
			if (characterData == null)
			{
				ClearRoomInviteState(player);
				return;
			}
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 == null)
			{
				ClearRoomInviteState(player);
				return;
			}
			if (GetHouse(player) != null)
			{
				ClearRoomInviteState(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже живете в доме", 3000);
				return;
			}
			House house = ResolveOwnedHouse(seller, sessionData2.SelectData.SelectedHouse);
			if (house == null || house.Type == 7)
			{
				ClearRoomInviteState(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет личного дома", 3000);
				return;
			}
			if (characterData.AdminLVL != 9 && house.Roommates.Count >= MaxRoommates[house.Type])
			{
				ClearRoomInviteState(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В доме проживает максимальное кол-во игроков", 3000);
				return;
			}
			if (house.Roommates.ContainsKey(characterData2.UUID))
			{
				ClearRoomInviteState(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже подселены в этот дом.", 3000);
				return;
			}
			house.Roommates.Add(characterData2.UUID, new ResidentData());
			house.IsSave = true;
			if (house.GetGarageData() != null)
			{
				GarageWorldMarkers.SyncPersonal(player);
			}
			Notify.Send(seller, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) подселился к Вам", 3000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы подселились к игроку ({seller.Value})", 3000);
			ClearRoomInviteState(player);
		}
		catch (Exception ex)
		{
			Log.Write("acceptRoomInvite Exception: " + ex.ToString());
		}
	}

	[Command("createhouse")]
	public static async Task CMD_CreateHouse(ExtPlayer player, int type, int price)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createhouse"))
			{
				return;
			}
			if (type < 0 || type >= HouseTypeList.Count)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неправильный тип", 3000);
				return;
			}
			Vector3 position = player.Position - new Vector3(0.0, 0.0, 1.12);
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int bankId = await Bank.Create(string.Empty, 2, 0L);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						if (bankId <= 0)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать счёт для недвижимости", 3000);
						}
						else
						{
							DimensionID++;
							House house = new House(GetUID(), string.Empty, 0, type, position, price, locked: false, 0, bankId, new Dictionary<int, ResidentData>(), DimensionID, healkit: false, alarm: false);
							if (!house.Create())
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка записи недвижимости в базу данных", 3000);
							}
							else
							{
								Houses.Add(house);
								IndexHouse(house);
								house.IsSave = true;
								FurnitureManager.Create(house.ID);
								house.SpawnWorldEntities();
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Недвижимость ID {house.ID} создана", 3000);
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("CMD_CreateHouse Exception: " + ex2.ToString());
				}
			}, "CMD_CreateHouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 4690);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CreateHouse Exception: " + ex.ToString());
		}
	}

	[Command("setparkplace")]
	public static async Task CMD_CreateParkPlace(ExtPlayer player, int price)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setparkplace"))
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сидеть в машине", 3000);
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				Vector3 vehiclePosition = player.Vehicle.Position;
				Vector3 vehicleRotation = player.Vehicle.Rotation;
				Vector3 position = player.Position - new Vector3(0.0, 0.0, 1.12);
				int playerId = player.Value;
				int generation = player.GetSessionData()?.SessionGeneration ?? 0;
				int bankId = await Bank.Create(string.Empty, 2, 0L);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					try
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							if (bankId <= 0)
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать счёт для недвижимости", 3000);
							}
							else
							{
								DimensionID++;
								int num = 0;
								do
								{
									num++;
								}
								while (GarageManager.Garages.ContainsKey(num));
								Garage garage = new Garage(num, 6, vehiclePosition, vehicleRotation);
								garage.BDType = 6;
								garage.Dimension = DimensionID;
								garage.Create();
								GarageManager.Garages.Add(garage.Id, garage);
								House house = new House(GetUID(), string.Empty, 0, 7, position, price, locked: false, garage.Id, bankId, new Dictionary<int, ResidentData>(), DimensionID, healkit: false, alarm: false);
								if (!house.Create())
								{
									GarageManager.Garages.Remove(garage.Id);
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка записи недвижимости в базу данных", 3000);
								}
								else
								{
									Houses.Add(house);
									IndexHouse(house);
									house.IsSave = true;
									house.SpawnWorldEntities(createInterior: false);
								}
							}
						}
					}
					catch (Exception ex2)
					{
						Log.Write("CMD_CreateParkPlace Exception: " + ex2.ToString());
					}
				}, "CMD_CreateParkPlace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 4745);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CreateParkPlace Exception: " + ex.ToString());
		}
	}

	[Command("removehouse")]
	public static void CMD_RemoveHouse(ExtPlayer player, int id, string withgarage = "false")
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "removehouse"))
			{
				return;
			}
			if (!bool.TryParse(withgarage, out var withGarageFlag))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /removehouse [id] [true|false]", 5000);
				return;
			}
			House house = Houses.FirstOrDefault((House h) => h.ID == id);
			if (house != null)
			{
				int fromOwner = house.OwnerUuid;
				if (fromOwner <= 0)
				{
					DeleteHouseEntity(house, withGarageFlag);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = await PropertyOwnershipStore.TryCommitAsync($"house:admin_remove:{id}:{fromOwner}", OwnershipAssetKind.house, id, fromOwner, 0, "admin_remove").ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять владельца недвижимости. Попробуйте позже.", 3000);
						}
						else
						{
							MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, id, fromOwner);
							House house2 = Houses.FirstOrDefault((House h) => h.ID == id);
							if (house2 != null)
							{
								DeleteHouseEntity(house2, withGarageFlag);
							}
						}
					}, "CMD_RemoveHouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 4824).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_RemoveHouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 4814) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_RemoveHouse Exception: " + ex.ToString());
		}
	}

	private static void DeleteHouseEntity(House house, bool withgarage)
	{
		OrganizationData organizationDataByHouseId = NeptuneEvo.Organizations.Manager.GetOrganizationDataByHouseId(house.ID);
		if (organizationDataByHouseId != null)
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData != null && organizationMemberData.Id == organizationDataByHouseId.Id)
				{
					GarageWorldMarkers.ClearFamily(player);
				}
			}
		}
		if (withgarage)
		{
			Garage garageData = house.GetGarageData();
			if (garageData != null)
			{
				garageData.Destroy();
				garageData.Delete();
				GarageManager.Garages.Remove(house.GarageID);
			}
		}
		house.Destroy();
		Houses.Remove(house);
		using MySqlCommand mySqlCommand = new MySqlCommand
		{
			CommandText = "DELETE FROM `houses` WHERE `id`=@val0"
		};
		mySqlCommand.Parameters.AddWithValue("@val0", house.ID);
		MySQL.Query(mySqlCommand);
	}

	[Command("housechange")]
	public static void CMD_HouseOwner(ExtPlayer player, string newOwner)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "housechange") || player.GetSessionData() == null)
			{
				return;
			}
			int standingHouseId = CustomColShape.GetStandingHouseId(player);
			if (standingHouseId == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться на маркере дома", 3000);
				return;
			}
			Houses.FirstOrDefault((House h) => h.ID == standingHouseId)?.changeOwner(newOwner);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_HouseOwner Exception: " + ex.ToString());
		}
	}

	[Command("housechangetype")]
	public static void CMD_HouseChangeType(ExtPlayer player, int type)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "housechangetype"))
			{
				return;
			}
			if (type < 0 || type >= HouseTypeList.Count)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неправильный тип", 3000);
			}
			else
			{
				if (player.GetSessionData() == null)
				{
					return;
				}
				int changeTypeHouseId = CustomColShape.GetStandingHouseId(player);
				if (changeTypeHouseId == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться на маркере дома", 3000);
					return;
				}
				Houses.FirstOrDefault((House h) => h.ID == changeTypeHouseId)?.changeType(type);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_HouseChangeType Exception: " + ex.ToString());
		}
	}

	[Command("myguest")]
	public static void CMD_InvitePlayerToHouse(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else if (player.Position.DistanceTo(playerByID.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы находитесь слишком далеко", 3000);
			}
			else
			{
				InvitePlayerToHouse(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_InvitePlayerToHouse Exception: " + ex.ToString());
		}
	}

	public static void InvitePlayerToHouse(ExtPlayer player, ExtPlayer guest)
	{
		try
		{
			PropertyPickerHelper.BeginHousePick(player, "Выберите дом для приглашения", (ExtPlayer _, int houseId) =>
			{
				InvitePlayerToHouseWithHouse(player, guest, houseId);
			});
		}
		catch (Exception ex)
		{
			Log.Write("InvitePlayerToHouse Exception: " + ex.ToString());
		}
	}

	private static void InvitePlayerToHouseWithHouse(ExtPlayer player, ExtPlayer guest, int houseId)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = guest.GetSessionData();
			if (sessionData != null)
			{
				House house = ResolveOwnedHouse(player, houseId);
				if (house == null || house.Type == 7)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет дома", 3000);
					return;
				}
				sessionData.HouseData.InvitedHouseID = house.ID;
				Notify.Send(guest, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) пригласил Вас в свой дом", 3000);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы пригласили игрока ({guest.Value}) в свой дом", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InvitePlayerToHouseWithHouse Exception: " + ex.ToString());
		}
	}

	[Command("sellhouse")]
	public static void CMD_sellHouse(ExtPlayer player, int houseId, int id, long price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				OfferHouseSell(player, playerByID, price, houseId);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sellHouse Exception: " + ex.ToString());
		}
	}

	[Command("sellhousegov")]
	public static void CMD_sellHouseGov(ExtPlayer player, int houseId = 0)
	{
		try
		{
			if (houseId <= 0 && GetOwnedHouses(player).Count > 1)
			{
				PromptSellHouseToGov(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				House house = ResolveOwnedHouse(player, houseId);
				if (house == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
					return;
				}
				sessionData.SelectData.SelectedHouse = house.ID;
				float govSellMultiplier = NeptuneEvo.Premium.Repository.GetGovSellMultiplier(player);
				long value = PriceMath.SafeDoubleToInt64((float)house.Price * govSellMultiplier);
				Trigger.OpenConfirmDialog(player, "HOUSE_SELL_TOGOV", "Вы действительно хотите продать недвижимость за $" + Wallet.Format(value) + "?");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sellHouseGov Exception: " + ex.ToString());
		}
	}

	public static void OfferHouseSell(ExtPlayer player, ExtPlayer target, long price, int houseId = 0)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData())
			{
				return;
			}
			if ((sessionData.SellItemData.Seller != null || sessionData.SellItemData.Buyer != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы находитесь слишком далеко от покупателя", 3000);
				return;
			}
			if (houseId <= 0 && sessionData.SelectData.SelectedHouse > 0)
			{
				houseId = sessionData.SelectData.SelectedHouse;
			}
			House house = ResolveOwnedHouse(player, houseId);
			if (house == null || !house.IsOwner(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
			}
			else
			{
				if (!house.CanBuyProperty(player))
				{
					return;
				}
				if (GetOwnedHouses(target).Count >= NeptuneEvo.Premium.Repository.GetMaxHouseSlots(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока достигнут лимит недвижимости", 3000);
					return;
				}
				long num = house.Price / 2;
				if (house.Type <= 2)
				{
					long num2 = house.Price * 3;
					if (price > num2 || price < num)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Цена должна быть не меньше {num} и не больше {num2}", 5000);
						return;
					}
				}
				else if (price < num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Цена должна быть не меньше {num}", 5000);
					return;
				}
				if ((sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerAlreadyTraded), 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData2))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				Garage garageData = house.GetGarageData();
				if (garageData != null)
				{
					sessionData2.SellItemData.Seller = player;
					sessionData2.SellItemData.Buyer = target;
					sessionData2.SellItemData.Price = price;
					sessionData2.SellItemData.Count = house.ID;
					sessionData.SellItemData.Seller = player;
					sessionData.SellItemData.Buyer = target;
					sessionData.SellItemData.Price = price;
					sessionData.SellItemData.Count = house.ID;
					int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
					string text = LangFunc.GetText(LangType.Ru, DataName.HouseSellOffered, player.Value, maxCars, Wallet.Format(price));
					text = text.Replace("дом", "<span class=\"confirm-highlight\">дом</span>").Replace("\n", "<br/>");
					if (!Trigger.OpenConfirmDialog(target, "HOUSE_SELL", text))
					{
						sessionData2.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
						PlayerOfferGate.NotifyOfferBusy(player);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили игроку ({target.Value}) купить Вашу недвижимость на {maxCars} гаражных мест за ${Wallet.Format(price)}", 5000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OfferHouseSell Exception: " + ex.ToString());
		}
	}

	public static void acceptHouseSell(ExtPlayer player)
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
			ExtPlayer seller = sessionData.SellItemData.Seller;
			if (seller == null)
			{
				return;
			}
			SessionData sessionData2 = seller.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			long price = sessionData.SellItemData.Price;
			CharacterData characterData2 = seller.GetCharacterData();
			if (characterData2 == null)
			{
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellerNotOnline), 3000);
				return;
			}
			if (GetOwnedHouses(player).Count >= NeptuneEvo.Premium.Repository.GetMaxHouseSlots(player))
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас уже достигнут лимит недвижимости", 3000);
				return;
			}
			int count = sessionData.SellItemData.Count;
			House house = ((count > 0) ? GetHouseByIdForOwner(count, characterData2.UUID) : ResolveOwnedHouse(seller));
			if (house == null || !house.IsOwner(seller))
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			if (!house.CanBuyProperty(player))
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long num = PriceMath.SafeDoubleToInt64((double)(house.Price / 100) * 0.05);
			if (Bank.GetBalance(house.BankID) < num * 2)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Продавец должен оплатить налоги минимум на 2 часа перед продажей недвижимости Вам.", 4000);
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			if (Main.ServerNumber != 0 && characterData.AdminLVL >= 1 && characterData.AdminLVL <= 6)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminTransferRestricted), 3000);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long commission = (long)((double)price * 0.1);
			long sellerAmount = price - commission;
			int soldHouseId = house.ID;
			int buyerUuid = characterData.UUID;
			int sellerUuid = characterData2.UUID;
			int houseType = house.Type;
			string opKey = ((houseType == 7) ? $"park:p2p:{soldHouseId}:{sellerUuid}:{buyerUuid}" : $"house:p2p:{soldHouseId}:{sellerUuid}:{buyerUuid}");
			sessionData2.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				var (flag, liveOwner) = await MarketplaceOwnership.TryReadDbAsync(OwnershipAssetKind.house, soldHouseId).ConfigureAwait(continueOnCapturedContext: false);
				if (flag && liveOwner != sellerUuid)
				{
					bool flag2 = liveOwner == 0;
					if (flag2)
					{
						flag2 = await MarketplaceListingStore.HasBlockingMarketPresenceAsync(LotType.House, soldHouseId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
					}
					bool listed = flag2;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (liveOwner == 0)
						{
							MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, soldHouseId, sellerUuid);
						}
						ExtPlayer player2 = player;
						string msg = ((liveOwner != 0) ? "Дом принадлежит другому владельцу. Сделка отменена." : (listed ? "Дом уже на маркете или списан. Сделка отменена." : "Владение домом уже сброшено. Сделка отменена."));
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
						Notify.Send(seller, NotifyType.Error, NotifyPosition.BottomCenter, "Продажа дома недоступна: владение не совпадает с сервером.", 4000);
						NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(seller);
					}, "acceptHouseSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 5236).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					OwnershipCommitResult result = await PropertyOwnershipStore.TryCommitDetailedAsync(opKey, OwnershipAssetKind.house, soldHouseId, sellerUuid, buyerUuid, "p2p_transfer", null, new PropertyEconomyCreditSpec(opKey, "character", sellerUuid, sellerAmount, (houseType == 7) ? $"parkSell({soldHouseId})" : $"houseSell({soldHouseId})"), new PropertyEconomyDebitSpec(opKey, "character", buyerUuid, price)).ConfigureAwait(continueOnCapturedContext: false);
					if (result.Ok)
					{
						await EconomyLedger.DrainCharacterAsync(sellerUuid).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!result.Ok)
						{
							if (result.Reason == OwnershipCommitReason.OwnerMismatch && result.LiveOwner == 0)
							{
								MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, soldHouseId, sellerUuid);
							}
							string msg = result.Reason switch
							{
								OwnershipCommitReason.DebitFailed => LangFunc.GetText(LangType.Ru, DataName.NoMoney), 
								OwnershipCommitReason.OwnerMismatch => (result.LiveOwner != 0) ? "Дом принадлежит другому владельцу. Сделка отменена." : "Дом уже на маркете или списан. Сделка отменена.", 
								_ => "Не удалось завершить сделку. Попробуйте позже.", 
							};
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
						}
						else
						{
							House house2 = Houses.FirstOrDefault((House h) => h.ID == soldHouseId);
							if (house2 != null && (house2.OwnerUuid == sellerUuid || house2.OwnerUuid == buyerUuid))
							{
								CheckAndKick(seller);
								if (houseType == 7)
								{
									GameLog.Money($"player({buyerUuid})", $"player({sellerUuid})", price, $"parkSell({soldHouseId})");
								}
								else
								{
									GameLog.Money($"player({buyerUuid})", $"player({sellerUuid})", price, $"houseSell({soldHouseId})");
								}
								GameLog.Money($"player({sellerUuid})", "server", commission, $"houseSaleCommission({soldHouseId})");
								MarketplaceOwnership.ProjectSet(OwnershipAssetKind.house, soldHouseId, buyerUuid, sellerUuid, player);
								Notify.Send(seller, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) купил у Вас недвижимость", 3000);
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы купили недвижимость у игрока ({seller.Value})", 3000);
							}
						}
					}, "acceptHouseSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 5271).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "acceptHouseSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 5228) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("acceptHouseSell Exception: " + ex.ToString());
		}
	}
}
