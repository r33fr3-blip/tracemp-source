using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Async;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Vehicle;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Table;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.VehicleModel.ChipTuning;
using Newtonsoft.Json;
using Redage.SDK;
using VehicleTuningGuard;

namespace NeptuneEvo.Core;

internal class VehicleManager : Script
{
	public enum PersonalVehicleAssignResult
	{
		Failed,
		AirAssigned,
		GarageAssigned,
		Impounded,
		NoHouse
	}

	private sealed class GarageReconcileContext
	{
		public HashSet<int> OwnedHouseIds = new HashSet<int>();

		public HashSet<int> AssignedSqlIds = new HashSet<int>();

		public Dictionary<int, int> AssignedPerHouse = new Dictionary<int, int>();

		public int TotalImpound;
	}

	public class RentCarCooldown
	{
		public int CallCount { get; set; }

		public DateTime LastCallTime { get; set; } = DateTime.MinValue;
	}

	private sealed class PendingDeletion
	{
		public VehicleDeleteRequest Request = new VehicleDeleteRequest();

		public Guid Ticket;

		public long NextAttempt;

		public int Armed;

		public int Running;

		public int Failures;

		public bool IdentityConflict;
	}

	private static readonly AsyncSingleFlight<string, bool> ComponentLoadFlights = new AsyncSingleFlight<string, bool>();

	private static readonly SemaphoreSlim ComponentLoadGate = new SemaphoreSlim(4, 4);

	private static readonly nLog Log = new nLog("Core.Vehicle");

	public static ConcurrentDictionary<string, NeptuneEvo.VehicleData.Models.VehicleData> Vehicles = new ConcurrentDictionary<string, NeptuneEvo.VehicleData.Models.VehicleData>();

	public static ConcurrentDictionary<string, VehicleMeta> VehiclesMeta = new ConcurrentDictionary<string, VehicleMeta>(StringComparer.Ordinal);

	public static ConcurrentDictionary<int, ConcurrentDictionary<string, byte>> VehiclesByOwner = new ConcurrentDictionary<int, ConcurrentDictionary<string, byte>>();

	public static ConcurrentDictionary<int, ConcurrentDictionary<string, byte>> VehiclesByHome = new ConcurrentDictionary<int, ConcurrentDictionary<string, byte>>();

	public static ConcurrentDictionary<string, byte> DirtyVehicles = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	public static bool LazyVehicleComponents = true;

	public static bool LazyVehicles = true;

	public static HashSet<string> VehicleNumbers = new HashSet<string>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, long> VehicleLastTouchMs = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

	private const int VehicleCacheMaxEntries = 2500;

	private const int VehicleCacheTtlMinutes = 30;

	public static ConcurrentDictionary<int, string> VehiclesSqlIdToNumber = new ConcurrentDictionary<int, string>();

	public static IReadOnlyDictionary<int, int> VehicleTank = new Dictionary<int, int>
	{
		{ -1, 100 },
		{ 0, 120 },
		{ 1, 150 },
		{ 2, 200 },
		{ 3, 100 },
		{ 4, 130 },
		{ 5, 150 },
		{ 6, 100 },
		{ 7, 150 },
		{ 8, 100 },
		{ 9, 200 },
		{ 10, 150 },
		{ 11, 150 },
		{ 12, 150 },
		{ 13, 1 },
		{ 14, 300 },
		{ 15, 400 },
		{ 16, 500 },
		{ 17, 130 },
		{ 18, 200 },
		{ 19, 150 },
		{ 20, 150 }
	};

	public static IReadOnlyDictionary<int, int> VehicleRepairPrice = new Dictionary<int, int>
	{
		{ -1, 10 },
		{ 0, 10 },
		{ 1, 10 },
		{ 2, 10 },
		{ 3, 10 },
		{ 4, 10 },
		{ 5, 10 },
		{ 6, 10 },
		{ 7, 10 },
		{ 8, 10 },
		{ 9, 10 },
		{ 10, 10 },
		{ 11, 10 },
		{ 12, 10 },
		{ 13, 10 },
		{ 14, 10 },
		{ 15, 10 },
		{ 16, 10 },
		{ 17, 10 },
		{ 18, 10 },
		{ 19, 10 },
		{ 20, 10 }
	};

	private static IReadOnlyDictionary<int, int> PetrolRate = new Dictionary<int, int>
	{
		{ -1, 0 },
		{ 0, 1 },
		{ 1, 1 },
		{ 2, 1 },
		{ 3, 1 },
		{ 4, 1 },
		{ 5, 1 },
		{ 6, 1 },
		{ 7, 1 },
		{ 8, 1 },
		{ 9, 1 },
		{ 10, 1 },
		{ 11, 1 },
		{ 12, 1 },
		{ 13, 0 },
		{ 14, 1 },
		{ 15, 1 },
		{ 16, 1 },
		{ 17, 1 },
		{ 18, 1 },
		{ 19, 1 },
		{ 20, 1 }
	};

	private static List<ExtVehicle>? _fuelVehicles;

	private static int _fuelCursor;

	private static List<ExtVehicle>? _deathControlVehicles;

	private static int _deathControlCursor;

	private const int DeathControlBatchSize = 40;

	private static List<ExtVehicle>? _vehiclesDestroyList;

	private static int _vehiclesDestroyCursor;

	private const int VehiclesDestroyBatchSize = 40;

	private static List<uint> VehicleToWeapon = new List<uint>
	{
		NAPI.Util.GetHashKey("Brutus"),
		NAPI.Util.GetHashKey("Imperator"),
		NAPI.Util.GetHashKey("ZR380"),
		NAPI.Util.GetHashKey("Deathbike"),
		NAPI.Util.GetHashKey("Comet4"),
		NAPI.Util.GetHashKey("Savestra"),
		NAPI.Util.GetHashKey("Viseris"),
		NAPI.Util.GetHashKey("Revolter"),
		NAPI.Util.GetHashKey("Speedo4"),
		NAPI.Util.GetHashKey("Mule4"),
		NAPI.Util.GetHashKey("Pounder2"),
		NAPI.Util.GetHashKey("Issi4"),
		NAPI.Util.GetHashKey("Pounder")
	};

	public static Dictionary<int, RentCarCooldown> RentCarCooldowns = new Dictionary<int, RentCarCooldown>();

	private static readonly VehicleDeletionStore DeleteStore = new VehicleDeletionStore(MySQL.GetMainConnectionString);

	private static readonly ConcurrentDictionary<Guid, PendingDeletion> PendingDeletions = new ConcurrentDictionary<Guid, PendingDeletion>();

	private static readonly object DeletionAdmission = new object();

	private static readonly AsyncSingleFlight<string, bool> VehicleLoadFlights = new AsyncSingleFlight<string, bool>();

	private static readonly AsyncSingleFlight<int, bool> VehicleSqlIdLoadFlights = new AsyncSingleFlight<int, bool>();

	private static readonly SemaphoreSlim VehicleLoadGate = new SemaphoreSlim(4, 4);

	private static readonly PublicationFence<string> VehicleLoadFence = new PublicationFence<string>();

	private static readonly ConcurrentDictionary<string, Guid> PendingVehicleRemovals = new ConcurrentDictionary<string, Guid>();

	public static ExtVehicle? CasinoVeh { get; set; }

	public static int PendingDeletionCount => PendingDeletions.Count;

	public static void EnsureComponentsLoaded(string number)
	{
		EnsureComponentsLoaded(GetVehicleToNumberCached(number));
	}

	private static void DeserializeComponentsInPlace(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (!string.IsNullOrEmpty(data.ComponentsJson))
		{
			try
			{
				data.Components = JsonConvert.DeserializeObject<VehicleCustomization>(data.ComponentsJson) ?? new VehicleCustomization();
			}
			catch
			{
				data.Components = new VehicleCustomization();
			}
			data.ComponentsJson = null;
		}
		else
		{
			data.Components = new VehicleCustomization();
		}
	}

	public static void EnsureComponentsLoaded(NeptuneEvo.VehicleData.Models.VehicleData? data)
	{
		if (data != null && data.Components == null)
		{
			if (!string.IsNullOrEmpty(data.ComponentsJson))
			{
				DeserializeComponentsInPlace(data);
			}
			else if (data.SqlId > 0)
			{
				EnsureComponentsLoadedAsync(data);
			}
			else
			{
				data.Components = new VehicleCustomization();
			}
		}
	}

	public static Task EnsureComponentsLoadedAsync(NeptuneEvo.VehicleData.Models.VehicleData? data)
	{
		if (data == null || data.Components != null)
		{
			return Task.CompletedTask;
		}
		if (!string.IsNullOrEmpty(data.ComponentsJson))
		{
			DeserializeComponentsInPlace(data);
			return Task.CompletedTask;
		}
		if (data.SqlId <= 0)
		{
			data.Components = new VehicleCustomization();
			return Task.CompletedTask;
		}
		string key = $"sql:{data.SqlId}";
		return ComponentLoadFlights.RunAsync(key, () => StartComponentsLoadFlight(data));
	}

	private static async Task<bool> StartComponentsLoadFlight(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		int sqlId = data.SqlId;
		string number = data.Number;
		return await Task.Run(async () =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(Admin.LifetimeToken);
			bool entered = false;
			try
			{
				await ComponentLoadGate.WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				entered = true;
				string componentsJson = null;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					var anon = await AsyncExtensions.FirstOrDefaultAsync(from v in db.Vehicles
						where v.AutoId == sqlId
						select new { v.Components }, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (anon == null)
					{
						return false;
					}
					componentsJson = anon.Components;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = data;
				string value2;
				if (!string.IsNullOrEmpty(number) && Vehicles.TryGetValue(number, out NeptuneEvo.VehicleData.Models.VehicleData value) && value != null && value.SqlId == sqlId)
				{
					vehicleData = value;
				}
				else if (VehiclesSqlIdToNumber.TryGetValue(sqlId, out value2) && Vehicles.TryGetValue(value2, out value) && value != null && value.SqlId == sqlId)
				{
					vehicleData = value;
				}
				if (vehicleData.Components == null)
				{
					vehicleData.ComponentsJson = componentsJson;
					DeserializeComponentsInPlace(vehicleData);
				}
				if (!string.IsNullOrEmpty(vehicleData.Number))
				{
					ScheduleVehicleMainApply(vehicleData.Number);
				}
				return true;
			}
			catch (Exception arg)
			{
				Log.Write($"EnsureComponentsLoadedAsync Exception: {arg}");
				return false;
			}
			finally
			{
				if (entered)
				{
					ComponentLoadGate.Release();
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void AddVehicleNumber(string number)
	{
		if (!string.IsNullOrEmpty(number))
		{
			VehicleNumbers.Add(number);
		}
	}

	public static void RemoveVehicleNumber(string number)
	{
		if (!string.IsNullOrEmpty(number))
		{
			VehicleNumbers.Remove(number);
		}
	}

	public static void MarkVehicleDirty(string number)
	{
		if (!string.IsNullOrEmpty(number))
		{
			DirtyVehicles[number] = 0;
		}
	}

	public static void TouchVehicleCache(string number)
	{
		if (!string.IsNullOrEmpty(number))
		{
			VehicleLastTouchMs[number] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		}
	}

	private static bool IsVehicleSpawned(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return false;
		}
		if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Personal, out ConcurrentDictionary<string, ExtVehicle> value) && value.ContainsKey(number))
		{
			return true;
		}
		if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Garage, out ConcurrentDictionary<string, ExtVehicle> value2) && value2.ContainsKey(number))
		{
			return true;
		}
		return false;
	}

	private static VehicleMeta? ToMeta(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data == null || string.IsNullOrEmpty(data.Number))
		{
			return null;
		}
		return new VehicleMeta
		{
			SqlId = data.SqlId,
			Number = data.Number,
			OwnerUuid = data.OwnerUuid,
			HomeId = data.HomeId,
			Model = data.Model,
			Impounded = data.Impounded
		};
	}

	private static void RegisterVehicleMeta(VehicleMeta? meta)
	{
		if (meta == null || string.IsNullOrEmpty(meta.Number))
		{
			return;
		}
		VehiclesMeta[meta.Number] = meta;
		AddVehicleNumber(meta.Number);
		if (meta.SqlId > 0)
		{
			VehiclesSqlIdToNumber[meta.SqlId] = meta.Number;
		}
		if (meta.OwnerUuid > 0)
		{
			VehiclesByOwner.GetOrAdd(meta.OwnerUuid, (int _) => new ConcurrentDictionary<string, byte>())[meta.Number] = 0;
		}
		if (meta.HomeId > 0)
		{
			VehiclesByHome.GetOrAdd(meta.HomeId, (int _) => new ConcurrentDictionary<string, byte>())[meta.Number] = 0;
		}
	}

	private static void UnregisterVehicleMeta(string number, int sqlId, int ownerUuid, int homeId)
	{
		byte value3;
		if (!string.IsNullOrEmpty(number))
		{
			VehiclesMeta.TryRemove(number, out VehicleMeta _);
			RemoveVehicleNumber(number);
			VehicleLastTouchMs.TryRemove(number, out var _);
			DirtyVehicles.TryRemove(number, out value3);
		}
		if (sqlId > 0)
		{
			VehiclesSqlIdToNumber.TryRemove(sqlId, out string _);
		}
		ConcurrentDictionary<string, byte> value6;
		if (ownerUuid > 0 && !string.IsNullOrEmpty(number) && VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value5))
		{
			value5.TryRemove(number, out value3);
			if (value5.IsEmpty)
			{
				VehiclesByOwner.TryRemove(ownerUuid, out value6);
			}
		}
		if (homeId > 0 && !string.IsNullOrEmpty(number) && VehiclesByHome.TryGetValue(homeId, out ConcurrentDictionary<string, byte> value7))
		{
			value7.TryRemove(number, out value3);
			if (value7.IsEmpty)
			{
				VehiclesByHome.TryRemove(homeId, out value6);
			}
		}
	}

	public static void UpsertVehicle(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data != null && !string.IsNullOrEmpty(data.Number))
		{
			string number = data.Number;
			MutateVehicleCache(number, data.SqlId, () =>
			{
				Vehicles[number] = data;
				RegisterVehicleMeta(ToMeta(data));
				TouchVehicleCache(number);
			});
		}
	}

	public static void RenameVehicle(string oldNumber, NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data == null || string.IsNullOrEmpty(data.Number) || string.IsNullOrEmpty(oldNumber))
		{
			return;
		}
		MutateVehicleCache(data.Number, data.SqlId, () =>
		{
			if (!string.Equals(oldNumber, data.Number, StringComparison.Ordinal))
			{
				Vehicles.TryRemove(oldNumber, out NeptuneEvo.VehicleData.Models.VehicleData _);
				VehiclesMeta.TryRemove(oldNumber, out VehicleMeta _);
				RemoveVehicleNumber(oldNumber);
				DirtyVehicles.TryRemove(oldNumber, out var _);
				if (DirtyVehicles.ContainsKey(data.Number) || DirtyVehicles.ContainsKey(oldNumber))
				{
					DirtyVehicles[data.Number] = 0;
				}
				VehicleLastTouchMs.TryRemove(oldNumber, out var _);
			}
			if (!string.IsNullOrEmpty(data.Number))
			{
				string number = data.Number;
				Vehicles[number] = data;
				RegisterVehicleMeta(ToMeta(data));
				TouchVehicleCache(number);
			}
		}, oldNumber);
		OnVehicleNumberChanged(oldNumber, data);
		TouchVehicleCache(data.Number);
		MarkVehicleDirty(data.Number);
	}

	private static NeptuneEvo.VehicleData.Models.VehicleData BuildVehicleDataFromRow(global::Database.Vehicles vehicle, ResourceVehicleCargo? cargo)
	{
		return new NeptuneEvo.VehicleData.Models.VehicleData
		{
			SqlId = vehicle.AutoId,
			Number = vehicle.Number,
			OwnerUuid = vehicle.OwnerUuid,
			Model = vehicle.Model,
			Health = vehicle.Health,
			Fuel = vehicle.Fuel,
			Components = (LazyVehicleComponents ? null : JsonConvert.DeserializeObject<VehicleCustomization>(vehicle.Components)),
			ComponentsJson = (LazyVehicleComponents ? vehicle.Components : null),
			Position = vehicle.Position,
			Rotation = vehicle.Rotation,
			KeyNum = vehicle.Keynum,
			Dirt = vehicle.Dirt,
			Mileage = vehicle.Mileage,
			Impounded = (vehicle.Impounded != 0),
			HomeId = vehicle.HomeId,
			ResourceIron = (cargo?.Iron ?? 0),
			ResourceSand = (cargo?.Sand ?? 0),
			ResourceWood = (cargo?.Wood ?? 0),
			ResourceChips = (cargo?.Chips ?? 0)
		};
	}

	private static void ScheduleVehicleMainApply(string number)
	{
		if (string.IsNullOrEmpty(number) || !IsVehicleSpawned(number))
		{
			return;
		}
		Trigger.SetMainTaskCoalesced("veh-apply:" + number, () =>
		{
			try
			{
				if (TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data) && data != null)
				{
					if (data.Components == null && !string.IsNullOrEmpty(data.ComponentsJson))
					{
						DeserializeComponentsInPlace(data);
					}
					if (data.Components != null)
					{
						ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
						if (vehicleToNumber != null)
						{
							SetCustomization(vehicleToNumber, data.Components);
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ScheduleVehicleMainApply Exception: {arg}");
			}
		}, "ScheduleVehicleMainApply", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 237);
	}

	public static async Task FlushDirtyVehicles(ServerBD db)
	{
		try
		{
			List<string> list = DirtyVehicles.Keys.ToList();
			foreach (string item in list)
			{
				await SaveSql(db, item);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FlushDirtyVehicles Exception: {arg}");
		}
	}

	public static void EvictColdVehicles()
	{
		if (!LazyVehicles || Vehicles.Count <= 2500)
		{
			return;
		}
		try
		{
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			long num2 = 1800000L;
			List<(string, long)> list = new List<(string, long)>();
			foreach (KeyValuePair<string, NeptuneEvo.VehicleData.Models.VehicleData> vehicle in Vehicles)
			{
				string key = vehicle.Key;
				if (!IsVehicleSpawned(key) && !DirtyVehicles.ContainsKey(key))
				{
					VehicleLastTouchMs.TryGetValue(key, out var value);
					if (value == 0L || num - value >= num2)
					{
						list.Add((key, value));
					}
				}
			}
			list.Sort(((string number, long touch) a, (string number, long touch) b) => a.touch.CompareTo(b.touch));
			int num3 = Vehicles.Count - 2500;
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				if (num3 <= 0)
				{
					break;
				}
				string item = list[num4].Item1;
				if (!IsVehicleSpawned(item) && !DirtyVehicles.ContainsKey(item) && Vehicles.TryRemove(item, out NeptuneEvo.VehicleData.Models.VehicleData _))
				{
					VehicleLastTouchMs.TryRemove(item, out var _);
					num3--;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EvictColdVehicles Exception: {arg}");
		}
	}

	private static void RegisterVehicleIndexes(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data == null || string.IsNullOrEmpty(data.Number))
		{
			return;
		}
		if (data.OwnerUuid > 0)
		{
			VehiclesByOwner.GetOrAdd(data.OwnerUuid, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
		if (data.HomeId > 0)
		{
			VehiclesByHome.GetOrAdd(data.HomeId, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
	}

	private static void UnregisterVehicleIndexes(NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data == null || string.IsNullOrEmpty(data.Number))
		{
			return;
		}
		byte value2;
		ConcurrentDictionary<string, byte> value3;
		if (data.OwnerUuid > 0 && VehiclesByOwner.TryGetValue(data.OwnerUuid, out ConcurrentDictionary<string, byte> value))
		{
			value.TryRemove(data.Number, out value2);
			if (value.IsEmpty)
			{
				VehiclesByOwner.TryRemove(data.OwnerUuid, out value3);
			}
		}
		if (data.HomeId > 0 && VehiclesByHome.TryGetValue(data.HomeId, out ConcurrentDictionary<string, byte> value4))
		{
			value4.TryRemove(data.Number, out value2);
			if (value4.IsEmpty)
			{
				VehiclesByHome.TryRemove(data.HomeId, out value3);
			}
		}
	}

	public static void OnVehicleNumberChanged(string oldNumber, NeptuneEvo.VehicleData.Models.VehicleData data)
	{
		if (data == null || string.IsNullOrEmpty(data.Number) || string.IsNullOrEmpty(oldNumber) || oldNumber == data.Number)
		{
			return;
		}
		byte value2;
		if (data.OwnerUuid > 0)
		{
			if (VehiclesByOwner.TryGetValue(data.OwnerUuid, out ConcurrentDictionary<string, byte> value))
			{
				value.TryRemove(oldNumber, out value2);
			}
			VehiclesByOwner.GetOrAdd(data.OwnerUuid, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
		if (data.HomeId > 0)
		{
			if (VehiclesByHome.TryGetValue(data.HomeId, out ConcurrentDictionary<string, byte> value3))
			{
				value3.TryRemove(oldNumber, out value2);
			}
			VehiclesByHome.GetOrAdd(data.HomeId, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
	}

	public static void SetVehicleOwnerProjection(NeptuneEvo.VehicleData.Models.VehicleData data, int ownerUuid)
	{
		if (data == null || string.IsNullOrEmpty(data.Number))
		{
			throw new ArgumentException("Vehicle required");
		}
		MutateVehicleCache(data.Number, data.SqlId, () =>
		{
			if (IsVehicleRemovalPending(data.Number, data.SqlId))
			{
				throw new InvalidOperationException("Vehicle deletion pending");
			}
			int ownerUuid2 = data.OwnerUuid;
			data.OwnerUuid = ownerUuid;
			UpdateOwnerIndex(data, ownerUuid2, ownerUuid);
		});
	}

	private static void UpdateOwnerIndex(NeptuneEvo.VehicleData.Models.VehicleData data, int oldOwner, int newOwner)
	{
		if (data == null || string.IsNullOrEmpty(data.Number) || oldOwner == newOwner)
		{
			return;
		}
		if (oldOwner > 0 && VehiclesByOwner.TryGetValue(oldOwner, out ConcurrentDictionary<string, byte> value))
		{
			value.TryRemove(data.Number, out var _);
			if (value.IsEmpty)
			{
				VehiclesByOwner.TryRemove(oldOwner, out ConcurrentDictionary<string, byte> _);
			}
		}
		if (newOwner > 0)
		{
			VehiclesByOwner.GetOrAdd(newOwner, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
		if (VehiclesMeta.TryGetValue(data.Number, out VehicleMeta value4))
		{
			value4.OwnerUuid = newOwner;
		}
	}

	private static void UpdateHomeIndex(NeptuneEvo.VehicleData.Models.VehicleData data, int oldHome, int newHome)
	{
		if (data == null || string.IsNullOrEmpty(data.Number) || oldHome == newHome)
		{
			return;
		}
		if (oldHome > 0 && VehiclesByHome.TryGetValue(oldHome, out ConcurrentDictionary<string, byte> value))
		{
			value.TryRemove(data.Number, out var _);
			if (value.IsEmpty)
			{
				VehiclesByHome.TryRemove(oldHome, out ConcurrentDictionary<string, byte> _);
			}
		}
		if (newHome > 0)
		{
			VehiclesByHome.GetOrAdd(newHome, (int _) => new ConcurrentDictionary<string, byte>())[data.Number] = 0;
		}
	}

	public static void Init()
	{
		try
		{
			Timers.Start("fuel", 1000, () =>
			{
				FuelControl();
			}, isnapitask: true);
			Log.Write("Loading Vehicles...");
			using ServerBD serverBD = ServerDb.OpenMain();
			int num = serverBD.ResourceVehicleCargo.Where((ResourceVehicleCargo c) => c.AutoId > 0 && c.Iron <= 0 && c.Sand <= 0 && c.Wood <= 0 && c.Chips <= 0).Delete();
			Log.Write($"resource_vehicle_cargo empty deleted={num}", nLog.Type.Success);
			if (LazyVehicles)
			{
				var list = serverBD.Vehicles.Select((global::Database.Vehicles v) => new { v.AutoId, v.Number, v.OwnerUuid, v.HomeId, v.Model, v.Impounded }).ToList();
				foreach (var item in list)
				{
					if (item.OwnerUuid < 0)
					{
						throw new InvalidOperationException("Vehicle " + item.Number + " negative OwnerUuid");
					}
					RegisterVehicleMeta(new VehicleMeta
					{
						SqlId = item.AutoId,
						Number = item.Number,
						OwnerUuid = item.OwnerUuid,
						HomeId = item.HomeId,
						Model = item.Model,
						Impounded = (item.Impounded != 0)
					});
				}
				Log.Write($"Vehicles lazy index: {list.Count}", nLog.Type.Success);
			}
			else
			{
				List<global::Database.Vehicles> list2 = serverBD.Vehicles.ToList();
				Dictionary<int, ResourceVehicleCargo> dictionary = serverBD.ResourceVehicleCargo.ToDictionary((ResourceVehicleCargo c) => c.AutoId);
				foreach (global::Database.Vehicles item2 in list2)
				{
					dictionary.TryGetValue(item2.AutoId, out var value);
					UpsertVehicle(BuildVehicleDataFromRow(item2, value));
				}
				foreach (NeptuneEvo.VehicleData.Models.VehicleData value2 in Vehicles.Values)
				{
					if (value2.OwnerUuid < 0)
					{
						throw new InvalidOperationException("Vehicle " + value2.Number + " negative OwnerUuid");
					}
				}
				Log.Write($"Vehicles are loaded ({list2.Count})", nLog.Type.Success);
			}
			int num2 = RepairOwnerIndexConsistency();
			if (num2 > 0)
			{
				Log.Write($"Vehicles owner index repaired entries={num2}", nLog.Type.Warn);
			}
		}
		catch (Exception ex)
		{
			Log.Write("VehicleManager Exception: " + ex.ToString());
		}
	}

	private static void FuelControl()
	{
		try
		{
			if (WorldBootGate.ShouldPauseBackgroundWorkers)
			{
				return;
			}
			if (_fuelVehicles == null || _fuelCursor >= _fuelVehicles.Count)
			{
				_fuelVehicles = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles;
				_fuelCursor = 0;
				if (_fuelVehicles == null || _fuelVehicles.Count == 0)
				{
					return;
				}
			}
			List<ExtVehicle> fuelVehicles = _fuelVehicles;
			int num = Math.Max(1, (fuelVehicles.Count + 29) / 30);
			int num2 = Math.Min(_fuelCursor + num, fuelVehicles.Count);
			while (_fuelCursor < num2)
			{
				try
				{
					ExtVehicle extVehicle = fuelVehicles[_fuelCursor];
					if (!(extVehicle == null) && extVehicle.Exists && extVehicle.IsVehicleLocalData() && VehicleStreaming.GetEngineState(extVehicle))
					{
						VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
						if (vehicleLocalData != null && PetrolRate.ContainsKey(vehicleLocalData.Class) && vehicleLocalData.Petrol > 0 && vehicleLocalData.Number != -2)
						{
							int petrol = vehicleLocalData.Petrol - PetrolRate[vehicleLocalData.Class];
							int num3 = VehicleStreaming.SetVehiclePetrol(extVehicle, petrol);
							if (num3 <= 0)
							{
								VehicleStreaming.SetEngineState(extVehicle, status: false);
							}
							if (vehicleLocalData.Access == VehicleAccess.Personal)
							{
								string numberPlate = vehicleLocalData.NumberPlate;
								NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = GetVehicleToNumberCached(numberPlate);
								if (vehicleToNumberCached != null)
								{
									vehicleToNumberCached.Fuel = num3;
									MarkVehicleDirty(numberPlate);
								}
							}
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("FuelControl foreach Exception: " + ex.ToString());
				}
				_fuelCursor++;
			}
			if (_fuelCursor >= fuelVehicles.Count)
			{
				_fuelVehicles = null;
			}
		}
		catch (Exception ex2)
		{
			_fuelVehicles = null;
			Log.Write("FuelControl Exception: " + ex2.ToString());
		}
	}

	public static void DeathControler()
	{
		try
		{
			if (_deathControlVehicles == null || _deathControlCursor >= _deathControlVehicles.Count)
			{
				_deathControlVehicles = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle v) => v != null && v.IsVehicleLocalData()).ToList();
				_deathControlCursor = 0;
				if (_deathControlVehicles.Count == 0)
				{
					_deathControlVehicles = null;
					return;
				}
			}
			int num = Math.Min(_deathControlCursor + 40, _deathControlVehicles.Count);
			while (_deathControlCursor < num)
			{
				ExtVehicle extVehicle = _deathControlVehicles[_deathControlCursor];
				if (!(extVehicle == null))
				{
					VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
					if (vehicleLocalData != null && !vehicleLocalData.IsDeath && !(extVehicle.Health >= 1f) && HasReliableVehicleDeathSignal(extVehicle, vehicleLocalData))
					{
						if (vehicleLocalData.Access == VehicleAccess.Casino)
						{
							vehicleLocalData.IsDeath = true;
							LuckyWheel.SpawnPrizeVehicle();
						}
						else
						{
							vehicleLocalData.IsDeath = true;
							vehicleLocalData.DeathTime = ((Main.ServerNumber == 0) ? DateTime.Now : DateTime.Now.AddMinutes(10.0));
						}
					}
				}
				_deathControlCursor++;
			}
			if (_deathControlCursor >= _deathControlVehicles.Count)
			{
				_deathControlVehicles = null;
			}
		}
		catch (Exception ex)
		{
			_deathControlVehicles = null;
			Log.Write("DeathControler Exception: " + ex.ToString());
		}
	}

	public static void VehiclesDestroy()
	{
		try
		{
			if (_vehiclesDestroyList == null || _vehiclesDestroyCursor >= _vehiclesDestroyList.Count)
			{
				_vehiclesDestroyList = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle v) => v.IsVehicleLocalData()).ToList();
				_vehiclesDestroyCursor = 0;
				if (_vehiclesDestroyList.Count == 0)
				{
					_vehiclesDestroyList = null;
					return;
				}
			}
			int num = Math.Min(_vehiclesDestroyCursor + 40, _vehiclesDestroyList.Count);
			while (_vehiclesDestroyCursor < num)
			{
				ExtVehicle extVehicle = _vehiclesDestroyList[_vehiclesDestroyCursor];
				if (!VehicleStreaming.VehiclesDelele.Contains(extVehicle))
				{
					VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
					if (vehicleLocalData != null && vehicleLocalData.Access != VehicleAccess.Casino)
					{
						if (extVehicle.Health > 0f && vehicleLocalData.IsDeath)
						{
							vehicleLocalData.IsDeath = false;
						}
						else if (vehicleLocalData.IsDeath && vehicleLocalData.DeathTime < DateTime.Now)
						{
							Rentcar.Event_vehicleDeath(extVehicle);
							Army.onVehicleDeath(extVehicle);
							Event_vehicleDeath(extVehicle);
						}
						else if ((vehicleLocalData.Access == VehicleAccess.Rent || vehicleLocalData.Access == VehicleAccess.Work) && vehicleLocalData.IsOwnerExit && vehicleLocalData.RentCarDeleteTime < DateTime.Now)
						{
							VehicleStreaming.DeleteVehicle(extVehicle);
						}
						else if (!vehicleLocalData.IsTicket && vehicleLocalData.ExitTime < DateTime.Now && vehicleLocalData.Occupants.Count == 0)
						{
							VehicleUpdateExitStatus(extVehicle, toggled: true);
						}
					}
				}
				_vehiclesDestroyCursor++;
			}
			if (_vehiclesDestroyCursor >= _vehiclesDestroyList.Count)
			{
				_vehiclesDestroyList = null;
			}
		}
		catch (Exception ex)
		{
			_vehiclesDestroyList = null;
			Log.Write("DeathControler Exception: " + ex.ToString());
		}
	}

	private static void VehicleUpdateExitStatus(ExtVehicle vehicle, bool toggled)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.IsTicket != toggled)
		{
			vehicleLocalData.IsTicket = toggled;
			vehicle.SetSharedData("isTicket", toggled);
		}
	}

	public static void CleanupVehicleOccupant(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsInVehicle)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Occupants.Contains(player))
				{
					vehicleLocalData.Occupants.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CleanupVehicleOccupant Exception: " + ex.ToString());
		}
	}

	public static void PruneDeadOccupants(ExtVehicle vehicle)
	{
		try
		{
			if (vehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData?.Occupants == null || vehicleLocalData.Occupants.Count == 0)
			{
				return;
			}
			vehicleLocalData.Occupants.RemoveAll((ExtPlayer p) =>
			{
				if (p == null)
				{
					return true;
				}
				try
				{
					if (!p.Exists)
					{
						return true;
					}
					SessionData sessionData = p.GetSessionData();
					if (sessionData == null || !sessionData.IsConnect)
					{
						return true;
					}
					if (!p.IsInVehicle)
					{
						return true;
					}
					return ExtVehicle.FromVehicle(p.Vehicle) != vehicle;
				}
				catch
				{
					return true;
				}
			});
		}
		catch (Exception ex)
		{
			Log.Write("PruneDeadOccupants Exception: " + ex.ToString());
		}
	}

	public static bool HasLiveOccupants(ExtVehicle vehicle)
	{
		PruneDeadOccupants(vehicle);
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			return vehicleLocalData.Occupants.Count > 0;
		}
		return false;
	}

	[ServerEvent(Event.PlayerEnterVehicleAttempt)]
	public void onPlayerEnterVehicleAttemptHandler(ExtPlayer player, Vehicle vehicle, sbyte seatid)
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
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if ((CasinoVeh != null && extVehicle == CasinoVeh) || characterData.DemorganTime >= 1)
				{
					Trigger.StopAnimation(player);
				}
				NeptuneEvo.Fractions.SupplyCombat.Repository.OnPlayerEnterVehicleAttempt(player, extVehicle);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerEnterVehicleAttemptHandler Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void onPlayerEnterVehicleHandler(ExtPlayer player, Vehicle vehicle, sbyte seatid)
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
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				WarpPlayerOutOfVehicle(player);
				return;
			}
			if (CasinoVeh != null && extVehicle == CasinoVeh)
			{
				player.setKick(LangFunc.GetText(LangType.Ru, DataName.KickVehNoUsing));
				return;
			}
			if (characterData.DemorganTime >= 1)
			{
				player.setKick(LangFunc.GetText(LangType.Ru, DataName.KickVehWarned));
			}
			if (!vehicleLocalData.Occupants.Contains(player))
			{
				switch (extVehicle.Class)
				{
				case 0:
				case 1:
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 9:
				case 10:
				case 11:
				case 14:
				case 15:
				case 20:
					if (vehicleLocalData.Occupants.Count >= 4)
					{
						WarpPlayerOutOfVehicle(player);
						return;
					}
					break;
				case 8:
					if (vehicleLocalData.Occupants.Count >= 2)
					{
						WarpPlayerOutOfVehicle(player);
						return;
					}
					break;
				case 13:
					if (vehicleLocalData.Occupants.Count >= 1)
					{
						WarpPlayerOutOfVehicle(player);
						return;
					}
					break;
				case 2:
				case 12:
				case 18:
					if (vehicleLocalData.Occupants.Count >= 6)
					{
						WarpPlayerOutOfVehicle(player);
						return;
					}
					break;
				}
				vehicleLocalData.Occupants.Add(player);
				VehicleUpdateExitStatus(extVehicle, toggled: false);
			}
			NeptuneEvo.Fractions.SupplyCombat.Repository.OnPlayerEnterVehicle(player, extVehicle);
			WeaponRepository.RemoveHands(player, syncAttachments: true, notifyRp: false);
			if (player.VehicleSeat != 0)
			{
				return;
			}
			sessionData.VehicleWatchGraceTicks = 12;
			vehicleLocalData.ExitTime = DateTime.Now.AddMinutes(10.0);
			if (characterData.Achievements == null)
			{
				characterData.Achievements = new List<bool>();
			}
			while (characterData.Achievements.Count <= 1)
			{
				characterData.Achievements.Add(item: false);
			}
			if (!characterData.Achievements[1])
			{
				characterData.Achievements[1] = true;
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999993, LangFunc.GetText(LangType.Ru, DataName.Podskazka1), ServerTime.NowMsk);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999993, LangFunc.GetText(LangType.Ru, DataName.Podskazka2), ServerTime.NowMsk);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999993, LangFunc.GetText(LangType.Ru, DataName.Podskazka3), ServerTime.NowMsk);
			}
			if (vehicleLocalData.Access == VehicleAccess.Fraction && player.VehicleSeat == 0)
			{
				NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(extVehicle);
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				int fractionId = player.GetFractionId();
				if (Main.GetSharedData(extVehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false) && fractionId != 16 && fractionId != 17)
				{
					int[] array = new int[6] { 14, 6, 18, 7, 9, 8 };
					if (NeptuneEvo.Jobs.Postavka.Repository.IsPlayerInCriminalFaction(fractionId))
					{
						if (fractionId != 0 && Stocks.matsCoords.ContainsKey(fractionId))
						{
							Vector3 vector = Stocks.matsCoords[fractionId];
							ClientEvents.createWaypoint(player, vector.X, vector.Y);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Установлена метка на склад вашей фракции", 10000);
						}
					}
					else if (array.Contains(fractionId))
					{
						int[] array2 = array;
						foreach (int num in array2)
						{
							if (Stocks.matsCoords.ContainsKey(num))
							{
								Vector3 vector2 = Stocks.matsCoords[num];
								string name = NeptuneEvo.Fractions.Manager.GetName(num);
								if (!string.IsNullOrEmpty(name))
								{
									ClientEvents.createBlip(player, name, name + " - Склад", 478, vector2.X, vector2.Y, vector2.Z, 1f, 5, 255);
								}
							}
						}
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "На карте отмечены склады государственных фракций", 10000);
					}
				}
				if (vehicleLocalData.Fraction == 14 && (extVehicle.Model == 3471458123u || extVehicle.Model == 3989239879u || extVehicle.Model == 4244420235u))
				{
					if ((fractionId >= 1 && fractionId <= 5) || (fractionId >= 10 && fractionId <= 13) || fractionId == 16)
					{
						if (ServerTime.NowMsk.Hour < 10)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FractionCarFrom10), 3000);
							WarpPlayerOutOfVehicle(player);
						}
						else
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EngineONB), 3000);
						}
						return;
					}
					if (fractionId == 14)
					{
						if ((fractionMemberData != null && fractionMemberData.Rank < vehicleLocalData.MinRank && characterData.AdminLVL <= 4) || (!sessionData.WorkData.OnDuty && characterData.AdminLVL <= 4))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
							WarpPlayerOutOfVehicle(player);
						}
						else
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EngineONB), 3000);
						}
						return;
					}
					WarpPlayerOutOfVehicle(player);
				}
				if (vehicleLocalData.Fraction == fractionId)
				{
					if ((fractionMemberData != null && fractionMemberData.Rank < vehicleLocalData.MinRank && characterData.AdminLVL <= 4) || ((fractionId == 8 || fractionId == 9 || fractionId == 6 || fractionId == 15 || fractionId == 7 || fractionId == 18 || fractionId == 14) && !sessionData.WorkData.OnDuty && characterData.AdminLVL <= 4))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						WarpPlayerOutOfVehicle(player);
						return;
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EngineONB), 3000);
				}
				else
				{
					if (characterData.AdminLVL <= 4)
					{
						if (Main.GetSharedData(player, "PostavkaColshape", defaultValue: false))
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Пользоваться данным транспортом вы сможете только в данной зоне!"), 3000);
							return;
						}
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						WarpPlayerOutOfVehicle(player);
						return;
					}
					if (vehicleLocalData.Fraction != fractionId && characterData.AdminLVL <= 4)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						WarpPlayerOutOfVehicle(player);
						return;
					}
				}
			}
			else if (vehicleLocalData.Access == VehicleAccess.Work && vehicleLocalData.WorkDriver == characterData.UUID)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EngineONB), 3000);
			}
			if (extVehicle.Model == 1353720154 && !sessionData.IsTicketRender && player.IsFractionAccess(RankToAccess.VehicleTicket, notify: false))
			{
				sessionData.IsTicketRender = true;
				ClientEvents.client_ticket_addRender(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerEnterVehicleHandler Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitVehicleAttempt)]
	public void OnPlayerExitVehicleHandler(ExtPlayer player, Vehicle vehicle)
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
			if (sessionData == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				if (player.VehicleSeat == 0)
				{
					vehicleLocalData.ExitTime = DateTime.Now.AddMinutes(10.0);
				}
				if (vehicleLocalData.Occupants.Contains(player))
				{
					vehicleLocalData.Occupants.Remove(player);
				}
				if (sessionData.IsTicketRender)
				{
					sessionData.IsTicketRender = false;
					ClientEvents.client_ticket_removeRender(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerExitVehicleHandler Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void Event_OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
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
			if (sessionData == null)
			{
				return;
			}
			TeleportDetectMonitor.OnPlayerExitVehicle(player);
			NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlotsAfterExit(player);
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (player.VehicleSeat == 0)
			{
				vehicleLocalData.ExitTime = DateTime.Now.AddMinutes(10.0);
			}
			if (vehicleLocalData.Occupants.Contains(player))
			{
				vehicleLocalData.Occupants.Remove(player);
			}
			if (sessionData.IsTicketRender)
			{
				sessionData.IsTicketRender = false;
				ClientEvents.client_ticket_removeRender(player);
			}
			if (player.VehicleSeat != 0)
			{
				return;
			}
			if (Main.GetSharedData(extVehicle, "MATERIAL_COUNT", 0) > 0)
			{
				ClientEvents.deleteWaypoint(player);
			}
			int[] array = new int[6] { 14, 6, 18, 7, 9, 8 };
			for (int i = 0; i < array.Length; i++)
			{
				string name = NeptuneEvo.Fractions.Manager.GetName(array[i]);
				if (!string.IsNullOrEmpty(name))
				{
					ClientEvents.deleteBlip(player, name);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerExitVehicle Exception: " + ex.ToString());
		}
	}

	private static void CheckVehicleState(ExtPlayer player, int _)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				sessionData.TimersData.CheckInVeh = null;
				ClientEvents.VehicleEnterToggle(player, true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckVehicleState Exception: " + ex.ToString());
		}
	}

	public static void WarpPlayerOutOfVehicle(ExtPlayer player, bool withtimer = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Occupants.Contains(player))
			{
				vehicleLocalData.Occupants.Remove(player);
			}
			if (sessionData.IsConnect)
			{
				player.WarpOutOfVehicle();
			}
			if (!withtimer || !characterData.IsAlive)
			{
				return;
			}
			if (sessionData.TimersData.CheckInVeh != null)
			{
				Timers.Stop(sessionData.TimersData.CheckInVeh);
			}
			ClientEvents.VehicleEnterToggle(player, false);
			int checkInVehPlayerId = player.Value;
			int checkInVehGeneration = sessionData.SessionGeneration;
			int checkInVehId = extVehicle.Value;
			sessionData.TimersData.CheckInVeh = Timers.StartOnce(2500, () =>
			{
				if (Trigger.TryGetPlayerGeneration(checkInVehPlayerId, checkInVehGeneration, out ExtPlayer player2))
				{
					CheckVehicleState(player2, checkInVehId);
				}
			}, isnapitask: true, "WarpPlayerOutOfVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1204);
		}
		catch (Exception ex)
		{
			Log.Write("WarpPlayerOutOfVehicle Exception: " + ex.ToString());
		}
	}

	public static void RepairCar(ExtVehicle vehicle)
	{
		try
		{
			if (vehicle.GetVehicleLocalData() != null)
			{
				vehicle.Repair();
				vehicle.SetSharedData("tyreBurstMask", 0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RepairCar Exception: " + ex.ToString());
		}
	}

	public static void Create(ExtPlayer player, string Model, Color Color1, Color Color2, int Health = 1000, int Fuel = 100, string Text = "", string Logs = "", long price = -1L)
	{
		if (player.IsCharacterData())
		{
			Trigger.SetTask(() =>
			{
				CreateThread(player, Model, Color1, Color2, Health, Fuel, Text, Logs, price);
			}, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1242);
		}
	}

	public static async Task CreateThread(ExtPlayer player, string Model, Color Color1, Color Color2, int Health = 1000, int Fuel = 100, string Text = "", string Logs = "", long price = -1L)
	{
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
			int uuid = characterData.UUID;
			House targetHouse = HouseManager.GetHouseWithGarageSpaceForPlayer(player);
			int homeId = targetHouse?.ID ?? 0;
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = new NeptuneEvo.VehicleData.Models.VehicleData
			{
				OwnerUuid = uuid,
				Model = Model,
				Health = Health,
				Fuel = Fuel,
				HomeId = homeId,
				Components = new VehicleCustomization
				{
					PrimColor = Color1,
					SecColor = Color2
				},
				Dirt = 0f,
				Mileage = 0
			};
			string number = GenerateNumber();
			await using ServerBD db = ServerDb.OpenMain();
			int itemSqlID = await db.InsertWithInt32IdentityAsync(new global::Database.Vehicles
			{
				Number = number,
				OwnerUuid = uuid,
				Model = Model,
				Health = Health,
				Fuel = Fuel,
				Components = "{}",
				Position = "",
				Rotation = "",
				Keynum = 0,
				Dirt = 0f,
				Mileage = 0,
				HomeId = homeId
			});
			vehicleData.SqlId = itemSqlID;
			vehicleData.Number = number;
			vehicleData.ComponentsJson = ((vehicleData.Components != null) ? JsonConvert.SerializeObject(vehicleData.Components) : "{}");
			UpsertVehicle(vehicleData);
			if (Logs.Length > 1)
			{
				GameLog.Money("system", $"player({uuid})", 1L, $"{Logs}, {number}, #{itemSqlID})");
			}
			if (!player.IsCharacterData())
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await NeptuneEvo.Chars.Repository.AddNewItemAsync(null, $"char_{uuid}", "inventory", ItemId.CarKey, 1, $"{itemSqlID}_0", stack: true, 35, isInfo: true, 0, addInWarehouse: true).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"CreateThread offline key Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1318) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Vehicle SetDefaultTask admit rejected");
				}
			}
			else
			{
				if (characterData != null)
				{
					long num = price;
					if (num == -1)
					{
						num = BusinessManager.GetVehInfoData(Model)?.price ?? 0;
					}
					_ = new
					{
						model = Model,
						price = num
					};
				}
				if (!IsAirCarModel(Model))
				{
					int playerId = player.Value;
					int generation = player.SessionData?.SessionGeneration ?? 0;
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.IsCharacterData())
						{
							if (Text.Length > 1)
							{
								Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, Text + " " + number, 3000);
							}
							ExtPlayer keyPlayer = player2;
							int keyUuid = uuid;
							int keySql = itemSqlID;
							if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
							{
								try
								{
									await NeptuneEvo.Chars.Repository.AddNewItemAsync(keyPlayer, $"char_{keyUuid}", "inventory", ItemId.CarKey, 1, $"{keySql}_0", stack: true, 35, isInfo: true, 0, addInWarehouse: true).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch (Exception arg)
								{
									Log.Write($"CreateThread key Exception: {arg}");
								}
							}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1364) != TaskQueueAdmitResult.Accepted)
							{
								Log.Write("Vehicle SetDefaultTask admit rejected");
							}
							Zdobich.TryComplete(player2, zdobich_quests.BuyCar);
							House house = targetHouse ?? HouseManager.GetHouse(player2, checkOwner: true);
							if (house != null && GarageManager.Garages.ContainsKey(house.GarageID))
							{
								Garage garageData = house.GetGarageData();
								if (garageData != null && garageData.Type != -1 && garageData.Type != 6)
								{
									if (!string.IsNullOrEmpty(number))
									{
										garageData.SpawnCar(number);
									}
									else
									{
										garageData.GetVehicleFromGarage(number);
									}
								}
								EventSys.SendCoolMsg(player2, "Транспорт", "Покупка транспорта", LangFunc.GetText(LangType.Ru, DataName.VehSoonGarage) ?? "", "", 12000);
							}
							else
							{
								EventSys.SendCoolMsg(player2, "Транспорт", "Покупка транспорта", LangFunc.GetText(LangType.Ru, DataName.VehWhenHome) ?? "", "", 12000);
							}
						}
					}, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1353);
				}
				else
				{
					int playerId2 = player.Value;
					int generation2 = player.SessionData?.SessionGeneration ?? 0;
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId2, generation2, out ExtPlayer player2) && player2.IsCharacterData())
						{
							if (Text.Length > 1)
							{
								Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, Text + " " + number, 3000);
							}
							ExtPlayer keyPlayer = player2;
							int keyUuid = uuid;
							int keySql = itemSqlID;
							if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
							{
								try
								{
									await NeptuneEvo.Chars.Repository.AddNewItemAsync(keyPlayer, $"char_{keyUuid}", "inventory", ItemId.CarKey, 1, $"{keySql}_0", stack: true, 35, isInfo: true, 0, addInWarehouse: true).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch (Exception arg)
								{
									Log.Write($"CreateThread air key Exception: {arg}");
								}
							}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1418) != TaskQueueAdmitResult.Accepted)
							{
								Log.Write("Vehicle SetDefaultTask admit rejected");
							}
						}
					}, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1407);
				}
			}
			Log.Debug("Created new vehicle with number: " + number);
		}
		catch (Exception ex)
		{
			Log.Write("Create Task Exception: " + ex.ToString());
			if (!(player != null) || !player.IsCharacterData())
			{
				return;
			}
			int couponPlayerId = player.Value;
			int couponGeneration = player.SessionData?.SessionGeneration ?? 0;
			string couponModel = Model ?? "";
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryGetPlayerGeneration(couponPlayerId, couponGeneration, out ExtPlayer couponPlayer) && couponPlayer.IsCharacterData())
				{
					Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						try
						{
							await NeptuneEvo.Chars.Repository.AddNewItemWarehouseAsync(couponPlayer, ItemId.CarCoupon, 1, couponModel).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"CreateThread coupon refund Exception: {arg}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1453);
					Notify.Send(couponPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать автомобиль. Купон возвращён на склад.", 3000);
				}
			}, "CreateThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1449);
		}
	}

	public static void Remove(string number)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				Remove(number);
			}, "Remove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1472);
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(number);
		if (vehicleToNumber == null || vehicleToNumber.SqlId <= 0 || string.IsNullOrWhiteSpace(vehicleToNumber.Model) || IsVehicleRemovalPending(number, vehicleToNumber.SqlId))
		{
			return;
		}
		Guid ticket = BeginVehicleRemoval(number, vehicleToNumber.SqlId, () =>
		{
		});
		VehicleDeleteRequest vehicleDeleteRequest = new VehicleDeleteRequest
		{
			Id = ticket.ToString("N"),
			SqlId = vehicleToNumber.SqlId,
			Number = number,
			Model = (vehicleToNumber.Model ?? ""),
			OwnerUuid = vehicleToNumber.OwnerUuid
		};
		if (!RegisterDeletion(vehicleDeleteRequest, ticket, out PendingDeletion work, armed: false))
		{
			CompleteVehicleRemoval(number, vehicleDeleteRequest.SqlId, ticket);
			Log.Write("Vehicle deletion queue full; request not accepted", nLog.Type.Warn);
			return;
		}
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask((CancellationToken ct) => RunPendingDeletionAsync(ticket, ct), -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Remove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1484);
		if (taskQueueAdmitResult == TaskQueueAdmitResult.Accepted)
		{
			Volatile.Write(ref work.Armed, 1);
		}
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			PendingDeletions.TryRemove(ticket, out PendingDeletion _);
			CompleteVehicleRemoval(number, vehicleDeleteRequest.SqlId, ticket);
			Log.Write("Vehicle deletion admission rejected; vehicle was not removed", nLog.Type.Warn);
		}
	}

	private static void RemoveVehicleWorld(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, string number)
	{
		if (!IsAirCarModel(vehicleData.Model))
		{
			House house;
			if (vehicleData.HomeId > 0)
			{
				house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
			}
			else
			{
				house = ((vehicleData.OwnerUuid > 0) ? HouseManager.GetOwnedHouses(vehicleData.OwnerUuid).FirstOrDefault() : null);
			}
			if (house != null)
			{
				Garage garageData = house.GetGarageData();
				if (garageData != null)
				{
					garageData.DelCarSlotMarker(vehicleData.SqlId);
					garageData.DeleteCar(number, resetPosition: true, isRevive: true);
				}
			}
		}
		else
		{
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (vehicleToNumber != null)
			{
				VehicleStreaming.DeleteVehicle(vehicleToNumber);
			}
		}
	}

	public static string GetVehicleToInventory(int sqlId)
	{
		return $"vehicle_{sqlId}";
	}

	public static string? GetVehicleToInventory(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData != null)
		{
			return GetVehicleToInventory(vehicleData.SqlId);
		}
		return null;
	}

	public static string GetVehicleToInventory(string number)
	{
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(number);
		if (vehicleToNumber != null)
		{
			return GetVehicleToInventory(vehicleToNumber.SqlId);
		}
		return "vehicle_" + number;
	}

	public static async Task SaveSql(ServerBD db, string number)
	{
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = GetVehicleToNumberCached(number);
			if (vehicleData != null)
			{
				string value = ((vehicleData.Components != null) ? JsonConvert.SerializeObject(vehicleData.Components) : (vehicleData.ComponentsJson ?? "{}"));
				await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.Number, number).Set((global::Database.Vehicles v) => v.OwnerUuid, vehicleData.OwnerUuid)
					.Set((global::Database.Vehicles v) => v.Model, vehicleData.Model)
					.Set((global::Database.Vehicles v) => v.Health, vehicleData.Health)
					.Set((global::Database.Vehicles v) => v.Fuel, vehicleData.Fuel)
					.Set((global::Database.Vehicles v) => v.Components, value)
					.Set((global::Database.Vehicles v) => v.Position, (vehicleData.Position == null) ? "" : vehicleData.Position)
					.Set((global::Database.Vehicles v) => v.Rotation, (vehicleData.Rotation == null) ? "" : vehicleData.Rotation)
					.Set((global::Database.Vehicles v) => v.Dirt, vehicleData.Dirt)
					.Set((global::Database.Vehicles v) => v.Mileage, vehicleData.Mileage)
					.Set((global::Database.Vehicles v) => v.Impounded, vehicleData.Impounded ? ((sbyte)1) : ((sbyte)0))
					.Set((global::Database.Vehicles v) => v.HomeId, vehicleData.HomeId)
					.UpdateAsync();
				DirtyVehicles.TryRemove(number, out var _);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveSql Exception: " + ex.ToString());
		}
	}

	public static void SyncResourceCargoFromLocal(ExtVehicle vehicle)
	{
		try
		{
			VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
			if (vehicleLocalData != null && (vehicleLocalData.Access == VehicleAccess.Personal || vehicleLocalData.Access == VehicleAccess.Garage))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(vehicleLocalData.NumberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.ResourceIron = vehicleLocalData.ResourceIron;
					vehicleToNumber.ResourceSand = vehicleLocalData.ResourceSand;
					vehicleToNumber.ResourceWood = vehicleLocalData.ResourceWood;
					vehicleToNumber.ResourceChips = vehicleLocalData.ResourceChips;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncResourceCargoFromLocal Exception: {arg}");
		}
	}

	public static void PersistResourceCargo(ExtVehicle vehicle)
	{
		try
		{
			VehicleLocalData vehicleLocalData = vehicle?.GetVehicleLocalData();
			if (vehicleLocalData == null || (vehicleLocalData.Access != VehicleAccess.Personal && vehicleLocalData.Access != VehicleAccess.Garage))
			{
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(vehicleLocalData.Access, vehicleLocalData.NumberPlate);
			if (vehicleToNumber != null && (object)vehicleToNumber != vehicle)
			{
				return;
			}
			if (vehicle != null)
			{
				SyncResourceCargoFromLocal(vehicle);
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = GetVehicleToNumber(vehicleLocalData.NumberPlate);
			if (vehicleToNumber2 != null && vehicleToNumber2.SqlId > 0 && !string.IsNullOrWhiteSpace(vehicleToNumber2.Number) && !string.IsNullOrWhiteSpace(vehicleToNumber2.Model) && !IsVehicleRemovalPending(vehicleLocalData.NumberPlate, vehicleToNumber2.SqlId))
			{
				int sqlId = vehicleToNumber2.SqlId;
				int ownerUuid = vehicleToNumber2.OwnerUuid;
				string model = vehicleToNumber2.Model;
				string number = vehicleToNumber2.Number;
				int resourceIron = vehicleToNumber2.ResourceIron;
				int resourceSand = vehicleToNumber2.ResourceSand;
				int resourceWood = vehicleToNumber2.ResourceWood;
				int resourceChips = vehicleToNumber2.ResourceChips;
				if (resourceIron <= 0 && resourceSand <= 0 && resourceWood <= 0 && resourceChips <= 0)
				{
					LatestSqlWrites.Put($"resource_cargo:{sqlId}", "DELETE c FROM `resource_vehicle_cargo` c INNER JOIN `vehicles` v ON v.`auto_id`=c.`auto_id` WHERE v.`auto_id`=@id AND v.`owner_uuid`=@owner AND v.`number`=@number AND v.`model`=@model", ("@id", sqlId), ("@owner", ownerUuid), ("@number", number), ("@model", model));
				}
				else
				{
					LatestSqlWrites.Put($"resource_cargo:{sqlId}", "INSERT INTO `resource_vehicle_cargo` (`auto_id`, `iron`, `sand`, `wood`, `chips`) SELECT v.`auto_id`, @iron, @sand, @wood, @chips FROM `vehicles` v WHERE v.`auto_id`=@id AND v.`owner_uuid`=@owner AND v.`number`=@number AND v.`model`=@model ON DUPLICATE KEY UPDATE `iron`=VALUES(`iron`), `sand`=VALUES(`sand`), `wood`=VALUES(`wood`), `chips`=VALUES(`chips`)", ("@id", sqlId), ("@owner", ownerUuid), ("@number", number), ("@model", model), ("@iron", resourceIron), ("@sand", resourceSand), ("@wood", resourceWood), ("@chips", resourceChips));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"PersistResourceCargo Exception: {arg}");
		}
	}

	public static void SaveNumber(string number)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = GetVehicleToNumber(number);
				if (vehicleData != null)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.Number, vehicleData.Number).UpdateAsync();
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1641) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Vehicle SetDefaultTask admit rejected");
		}
	}

	public static void SetVehicleImpounded(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, bool impounded)
	{
		if (vehicleData != null)
		{
			vehicleData.Impounded = impounded;
			if (!string.IsNullOrEmpty(vehicleData.Number) && VehiclesMeta.TryGetValue(vehicleData.Number, out VehicleMeta value))
			{
				value.Impounded = impounded;
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.Impounded, impounded ? ((sbyte)1) : ((sbyte)0)).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetVehicleImpounded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 1675) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Vehicle SetDefaultTask admit rejected");
			}
		}
	}

	public static void ImpoundGarageVehicles(Garage garage)
	{
		if (garage?.CarSlots == null)
		{
			return;
		}
		foreach (int item in garage.CarSlots.Values.ToList())
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = GetVehicleToAutoId(item);
			if (vehicleToAutoId != null)
			{
				SetVehicleImpounded(vehicleToAutoId, impounded: true);
			}
		}
	}

	public static bool IsPersonalVehicleDestroyed(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData != null)
		{
			return vehicleData.Health == 0;
		}
		return false;
	}

	public static void SetPersonalVehicleHealth(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, int health)
	{
		if (vehicleData != null)
		{
			vehicleData.Health = health;
			if (!string.IsNullOrEmpty(vehicleData.Number))
			{
				MarkVehicleDirty(vehicleData.Number);
			}
		}
	}

	public static bool IsVehicleCallable(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (player == null || vehicleData == null)
		{
			return false;
		}
		if (IsPersonalVehicleDestroyed(vehicleData))
		{
			return false;
		}
		if (IsAirCarModel(vehicleData.Model))
		{
			if (!Ticket.IsVehicleTickets(vehicleData.SqlId))
			{
				return !vehicleData.Impounded;
			}
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || vehicleData.OwnerUuid != characterData.UUID)
		{
			return false;
		}
		if (Ticket.IsVehicleTickets(vehicleData.SqlId))
		{
			return false;
		}
		if (vehicleData.Impounded)
		{
			return false;
		}
		if (CanCallViaPersonalMechanic(player, vehicleData))
		{
			return true;
		}
		List<House> ownedHouses = HouseManager.GetOwnedHouses(player);
		if (ownedHouses.Count > 0)
		{
			if (vehicleData.HomeId > 0)
			{
				return ownedHouses.Any((House h) => h.ID == vehicleData.HomeId);
			}
			return false;
		}
		int parkingCallLimit = GarageManager.GetParkingCallLimit(player);
		if (parkingCallLimit <= 0)
		{
			return false;
		}
		HashSet<int> hashSet = new HashSet<int>();
		if (VehiclesByOwner.TryGetValue(characterData.UUID, out ConcurrentDictionary<string, byte> value))
		{
			hashSet = (from m in (from m in value.Keys.Select((string n) => (!TryGetVehicleMeta(n, out VehicleMeta meta)) ? null : meta).OfType<VehicleMeta>()
					where !IsAirCarModel(m.Model)
					orderby m.SqlId
					select m).Take(parkingCallLimit)
				select m.SqlId).ToHashSet();
		}
		return hashSet.Contains(vehicleData.SqlId);
	}

	public static bool CanCallViaPersonalMechanic(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (player == null || vehicleData == null || vehicleData.HomeId <= 0)
		{
			return false;
		}
		House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
		if (house == null || !house.PersonalMechanic || !house.CanUsePersonalMechanic(player))
		{
			return false;
		}
		return house.GetGarageData()?.IsCarNumber(vehicleData.SqlId) ?? false;
	}

	public static bool IsVehicleLockedForPlayer(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		return !IsVehicleCallable(player, vehicleData);
	}

	private static House? FindHouseWithFreeGarageSlot(IEnumerable<House> ownedHouses)
	{
		if (ownedHouses == null)
		{
			return null;
		}
		foreach (House item in ownedHouses.OrderBy((House h) => h.ID))
		{
			Garage garageData = item.GetGarageData();
			if (garageData != null && GarageManager.GarageTypes.ContainsKey(garageData.Type))
			{
				int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
				if (GetVehicleCountForHouse(item.ID, item.GetResidentUuids()) < maxCars)
				{
					return item;
				}
			}
		}
		return null;
	}

	public static void ReleasePersonalVehicleBindings(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData != null)
		{
			RemoveVehicleFromGarageSlots(vehicleData);
			if (vehicleData.HomeId != 0)
			{
				SetVehicleHomeId(vehicleData, 0);
			}
		}
	}

	public static void PurgeNumberFromAllOwnerIndexes(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return;
		}
		foreach (KeyValuePair<int, ConcurrentDictionary<string, byte>> item in VehiclesByOwner)
		{
			if (item.Value.TryRemove(number, out var _) && item.Value.IsEmpty)
			{
				VehiclesByOwner.TryRemove(item.Key, out ConcurrentDictionary<string, byte> _);
			}
		}
		if (VehiclesMeta.TryGetValue(number, out VehicleMeta value3))
		{
			value3.OwnerUuid = 0;
		}
	}

	public static bool IsVehicleClearedForMarketplace(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData == null || string.IsNullOrEmpty(vehicleData.Number))
		{
			return false;
		}
		if (vehicleData.OwnerUuid > 0)
		{
			return false;
		}
		if (VehiclesMeta.TryGetValue(vehicleData.Number, out VehicleMeta value) && value.OwnerUuid > 0)
		{
			return false;
		}
		foreach (KeyValuePair<int, ConcurrentDictionary<string, byte>> item in VehiclesByOwner)
		{
			if (item.Value.ContainsKey(vehicleData.Number))
			{
				return false;
			}
		}
		return true;
	}

	public static bool ClearPersonalVehicleOwnerForMarket(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, bool deleteWorldEntity = true)
	{
		if (vehicleData == null || string.IsNullOrEmpty(vehicleData.Number))
		{
			return false;
		}
		ReleasePersonalVehicleBindings(vehicleData);
		if (deleteWorldEntity)
		{
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleData.Number);
			if (vehicleToNumber != null)
			{
				VehicleStreaming.DeleteVehicle(vehicleToNumber);
			}
		}
		_ = vehicleData.OwnerUuid;
		SetVehicleOwnerProjection(vehicleData, 0);
		PurgeNumberFromAllOwnerIndexes(vehicleData.Number);
		SaveOwner(vehicleData.Number);
		return IsVehicleClearedForMarketplace(vehicleData);
	}

	public static void ApplyMarketplaceOwnershipProjection(int vehicleSqlId, int toOwner, int fromOwner, ExtPlayer? onlinePlayer = null)
	{
		if (vehicleSqlId <= 0)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = GetVehicleToAutoId(vehicleSqlId);
		if (vehicleToAutoId == null || string.IsNullOrEmpty(vehicleToAutoId.Number) || !MarketplaceOwnership.AcceptOwnershipProjection(OwnershipAssetKind.vehicle, vehicleSqlId, fromOwner, toOwner, vehicleToAutoId.OwnerUuid))
		{
			return;
		}
		if (toOwner <= 0)
		{
			ReleasePersonalVehicleBindings(vehicleToAutoId);
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleToAutoId.Number);
			if (vehicleToNumber != null)
			{
				VehicleStreaming.DeleteVehicle(vehicleToNumber);
			}
			_ = vehicleToAutoId.OwnerUuid;
			SetVehicleOwnerProjection(vehicleToAutoId, 0);
			PurgeNumberFromAllOwnerIndexes(vehicleToAutoId.Number);
			NeptuneEvo.Businesses.MarketPlace.Manager.OnVehicleOwnerChanged(vehicleToAutoId);
		}
		else if (vehicleToAutoId.OwnerUuid == toOwner)
		{
			NeptuneEvo.Businesses.MarketPlace.Manager.PurgeStaleStorageEntries(LotType.Vehicle, vehicleSqlId.ToString(), null);
		}
		else
		{
			ReleasePersonalVehicleBindings(vehicleToAutoId);
			_ = vehicleToAutoId.OwnerUuid;
			SetVehicleOwnerProjection(vehicleToAutoId, toOwner);
			PlacePersonalVehicleForOwner(vehicleToAutoId, toOwner, onlinePlayer, spawnIfPossible: true);
			NeptuneEvo.Businesses.MarketPlace.Manager.PurgeStaleStorageEntries(LotType.Vehicle, vehicleSqlId.ToString(), null);
		}
	}

	public static int RepairOwnerIndexConsistency()
	{
		int num = 0;
		KeyValuePair<int, ConcurrentDictionary<string, byte>>[] array = VehiclesByOwner.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, ConcurrentDictionary<string, byte>> keyValuePair = array[i];
			string[] array2 = keyValuePair.Value.Keys.ToArray();
			foreach (string key in array2)
			{
				int num2 = 0;
				VehicleMeta value2;
				if (Vehicles.TryGetValue(key, out NeptuneEvo.VehicleData.Models.VehicleData value))
				{
					num2 = value.OwnerUuid;
				}
				else if (VehiclesMeta.TryGetValue(key, out value2))
				{
					num2 = value2.OwnerUuid;
				}
				if (num2 == keyValuePair.Key)
				{
					continue;
				}
				keyValuePair.Value.TryRemove(key, out var _);
				num++;
				if (num2 > 0)
				{
					VehiclesByOwner.GetOrAdd(num2, (int _) => new ConcurrentDictionary<string, byte>())[key] = 0;
				}
				if (VehiclesMeta.TryGetValue(key, out VehicleMeta value4))
				{
					value4.OwnerUuid = num2;
				}
			}
			if (keyValuePair.Value.IsEmpty)
			{
				VehiclesByOwner.TryRemove(keyValuePair.Key, out ConcurrentDictionary<string, byte> _);
			}
		}
		foreach (KeyValuePair<string, VehicleMeta> vehiclesMetum in VehiclesMeta)
		{
			string key2 = vehiclesMetum.Key;
			int ownerUuid = vehiclesMetum.Value.OwnerUuid;
			if (Vehicles.TryGetValue(key2, out NeptuneEvo.VehicleData.Models.VehicleData value6))
			{
				ownerUuid = value6.OwnerUuid;
			}
			if (vehiclesMetum.Value.OwnerUuid != ownerUuid)
			{
				vehiclesMetum.Value.OwnerUuid = ownerUuid;
				num++;
			}
			if (ownerUuid > 0 && (!VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value7) || !value7.ContainsKey(key2)))
			{
				VehiclesByOwner.GetOrAdd(ownerUuid, (int _) => new ConcurrentDictionary<string, byte>())[key2] = 0;
				num++;
			}
		}
		return num;
	}

	public static PersonalVehicleAssignResult AssignPersonalVehicleToOwner(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, bool spawnIfPossible = true)
	{
		if (player == null || !player.IsCharacterData() || vehicleData == null)
		{
			return PersonalVehicleAssignResult.Failed;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.UUID <= 0)
		{
			return PersonalVehicleAssignResult.Failed;
		}
		return AssignPersonalVehicleToOwner(characterData.UUID, vehicleData, player, spawnIfPossible);
	}

	public static PersonalVehicleAssignResult AssignPersonalVehicleToOwner(int ownerUuid, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, ExtPlayer? onlinePlayer = null, bool spawnIfPossible = true)
	{
		if (ownerUuid <= 0 || vehicleData == null)
		{
			return PersonalVehicleAssignResult.Failed;
		}
		ReleasePersonalVehicleBindings(vehicleData);
		_ = vehicleData.OwnerUuid;
		SetVehicleOwnerProjection(vehicleData, ownerUuid);
		SaveOwner(vehicleData.Number);
		PersonalVehicleAssignResult result = PlacePersonalVehicleForOwner(vehicleData, ownerUuid, onlinePlayer, spawnIfPossible);
		NeptuneEvo.Businesses.MarketPlace.Manager.OnVehicleOwnerChanged(vehicleData);
		return result;
	}

	private static PersonalVehicleAssignResult PlacePersonalVehicleForOwner(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, int ownerUuid, ExtPlayer? onlinePlayer, bool spawnIfPossible)
	{
		PersonalVehicleAssignResult result;
		if (IsAirCarModel(vehicleData.Model))
		{
			SetVehicleImpounded(vehicleData, impounded: false);
			result = PersonalVehicleAssignResult.AirAssigned;
		}
		else
		{
			List<House> list = ((onlinePlayer != null && onlinePlayer.IsCharacterData()) ? HouseManager.GetOwnedHouses(onlinePlayer) : HouseManager.GetOwnedHouses(ownerUuid));
			if (list == null || list.Count == 0)
			{
				SetVehicleHomeId(vehicleData, 0);
				SetVehicleImpounded(vehicleData, impounded: false);
				result = PersonalVehicleAssignResult.NoHouse;
			}
			else
			{
				House house = FindHouseWithFreeGarageSlot(list);
				if (house != null)
				{
					Garage garageData = house.GetGarageData();
					SetVehicleHomeId(vehicleData, house.ID);
					SetVehicleImpounded(vehicleData, impounded: false);
					if (garageData != null && garageData.UpdateCarSlot(vehicleData.SqlId) != -1)
					{
						garageData.IsSave = true;
						if (spawnIfPossible && garageData.Type != -1 && garageData.Type != 6 && !string.IsNullOrEmpty(vehicleData.Number))
						{
							garageData.SpawnCar(vehicleData.Number);
						}
						result = PersonalVehicleAssignResult.GarageAssigned;
					}
					else
					{
						SetVehicleHomeId(vehicleData, 0);
						SetVehicleImpounded(vehicleData, impounded: true);
						result = PersonalVehicleAssignResult.Impounded;
					}
				}
				else
				{
					SetVehicleHomeId(vehicleData, 0);
					SetVehicleImpounded(vehicleData, impounded: true);
					result = PersonalVehicleAssignResult.Impounded;
				}
			}
		}
		if (onlinePlayer != null && onlinePlayer.IsCharacterData())
		{
			NeptuneEvo.Players.Phone.Cars.Repository.SyncAfterHouseOwnershipLost(onlinePlayer);
		}
		VerifyAssignInvariant(vehicleData, result);
		return result;
	}

	private static void VerifyAssignInvariant(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, PersonalVehicleAssignResult result)
	{
		if (vehicleData == null)
		{
			return;
		}
		switch (result)
		{
		case PersonalVehicleAssignResult.GarageAssigned:
			if (vehicleData.Impounded || vehicleData.HomeId <= 0)
			{
				Log.Write($"Assign invariant fail GarageAssigned sqlId={vehicleData.SqlId}");
			}
			break;
		case PersonalVehicleAssignResult.Impounded:
			if (!vehicleData.Impounded || vehicleData.HomeId != 0)
			{
				Log.Write($"Assign invariant fail Impounded sqlId={vehicleData.SqlId}");
			}
			break;
		case PersonalVehicleAssignResult.AirAssigned:
		case PersonalVehicleAssignResult.NoHouse:
			if (vehicleData.Impounded)
			{
				Log.Write($"Assign invariant fail {result} sqlId={vehicleData.SqlId}");
			}
			break;
		}
	}

	public static void OnHouseOwnershipLost(int houseId, Garage? garage, string? ownerName, IEnumerable<string>? roommateNames)
	{
		if (houseId <= 0)
		{
			return;
		}
		if (VehiclesByHome.TryGetValue(houseId, out ConcurrentDictionary<string, byte> value))
		{
			foreach (string item in value.Keys.ToList())
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = GetVehicleToNumber(item);
				if (vehicleData == null)
				{
					continue;
				}
				if (garage != null)
				{
					foreach (int item2 in (from cs in garage.CarSlots
						where cs.Value == vehicleData.SqlId
						select cs.Key).ToList())
					{
						garage.CarSlots.TryRemove(item2, out var _);
					}
					if (!string.IsNullOrEmpty(vehicleData.Number))
					{
						garage.DestroyCar(vehicleData.Number);
					}
				}
				SetVehicleHomeId(vehicleData, 0);
				if (!string.IsNullOrEmpty(ownerName) && Main.PlayerUUIDs.TryGetValue(ownerName, out var value3) && vehicleData.OwnerUuid == value3)
				{
					SetVehicleImpounded(vehicleData, impounded: true);
				}
			}
		}
		if (garage != null)
		{
			garage.CarSlots.Clear();
			garage.IsSave = true;
		}
	}

	private static List<NeptuneEvo.VehicleData.Models.VehicleData> CollectPersonalGroundCars(int ownerUuid)
	{
		List<NeptuneEvo.VehicleData.Models.VehicleData> list = new List<NeptuneEvo.VehicleData.Models.VehicleData>();
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return list;
		}
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && !IsAirCarModel(meta.Model))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(key);
				if (vehicleToNumber != null)
				{
					list.Add(vehicleToNumber);
				}
			}
		}
		return list;
	}

	private static void ClearGarageSlotsForReconcile(Garage garage)
	{
		foreach (KeyValuePair<int, int> item in garage.CarSlots.ToList())
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = GetVehicleToAutoId(item.Value);
			if (vehicleToAutoId != null && !string.IsNullOrEmpty(vehicleToAutoId.Number))
			{
				garage.DestroyCar(vehicleToAutoId.Number);
			}
		}
		garage.CarSlots.Clear();
		garage.IsSave = true;
	}

	private static int GetAssignedCount(GarageReconcileContext ctx, int houseId)
	{
		if (!ctx.AssignedPerHouse.TryGetValue(houseId, out var value))
		{
			return 0;
		}
		return value;
	}

	private static void TrackAssignment(GarageReconcileContext ctx, int houseId)
	{
		if (!ctx.AssignedPerHouse.ContainsKey(houseId))
		{
			ctx.AssignedPerHouse[houseId] = 0;
		}
		ctx.AssignedPerHouse[houseId]++;
	}

	private static bool TryAssignVehicleToHouse(GarageReconcileContext ctx, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, House house, Garage garage, int maxCars)
	{
		if (GetAssignedCount(ctx, house.ID) >= maxCars)
		{
			return false;
		}
		RemoveVehicleFromGarageSlots(vehicleData);
		SetVehicleHomeId(vehicleData, house.ID);
		SetVehicleImpounded(vehicleData, impounded: false);
		garage.UpdateCarSlot(vehicleData.SqlId);
		ctx.AssignedSqlIds.Add(vehicleData.SqlId);
		TrackAssignment(ctx, house.ID);
		return true;
	}

	private static void ImpoundVehicle(GarageReconcileContext ctx, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		RemoveVehicleFromGarageSlots(vehicleData);
		SetVehicleHomeId(vehicleData, 0);
		SetVehicleImpounded(vehicleData, impounded: true);
		ctx.AssignedSqlIds.Add(vehicleData.SqlId);
		ctx.TotalImpound++;
	}

	private static void AssignHomeIdCarsToHouse(GarageReconcileContext ctx, List<NeptuneEvo.VehicleData.Models.VehicleData> personalCars, House house, Garage garage, int maxCars)
	{
		foreach (NeptuneEvo.VehicleData.Models.VehicleData item in from v in personalCars
			where v.HomeId == house.ID && !ctx.AssignedSqlIds.Contains(v.SqlId)
			orderby v.Impounded ? 1 : 0, v.SqlId
			select v)
		{
			if (GetAssignedCount(ctx, house.ID) >= maxCars)
			{
				break;
			}
			TryAssignVehicleToHouse(ctx, item, house, garage, maxCars);
		}
	}

	private static void AssignEligibleUnassignedToHouse(GarageReconcileContext ctx, List<NeptuneEvo.VehicleData.Models.VehicleData> personalCars, House house, Garage garage, int maxCars)
	{
		foreach (NeptuneEvo.VehicleData.Models.VehicleData item in from v in personalCars
			where !ctx.AssignedSqlIds.Contains(v.SqlId)
			where v.HomeId <= 0 || !ctx.OwnedHouseIds.Contains(v.HomeId)
			orderby v.Impounded ? 1 : 0, (v.HomeId > 0 && !ctx.OwnedHouseIds.Contains(v.HomeId)) ? 1 : 0, v.SqlId
			select v)
		{
			if (GetAssignedCount(ctx, house.ID) >= maxCars)
			{
				break;
			}
			TryAssignVehicleToHouse(ctx, item, house, garage, maxCars);
		}
	}

	private static void TryTransferOrphansToOtherHouses(GarageReconcileContext ctx, List<NeptuneEvo.VehicleData.Models.VehicleData> personalCars, List<House> ownedHouses)
	{
		foreach (NeptuneEvo.VehicleData.Models.VehicleData item in (from v in personalCars
			where !ctx.AssignedSqlIds.Contains(v.SqlId)
			where v.HomeId > 0 && ctx.OwnedHouseIds.Contains(v.HomeId)
			orderby v.SqlId
			select v).ToList())
		{
			bool flag = false;
			foreach (House ownedHouse in ownedHouses)
			{
				Garage garageData = ownedHouse.GetGarageData();
				if (garageData != null && garageData.Type >= 0 && garageData.Type < GarageManager.GarageTypes.Count)
				{
					int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
					if (TryAssignVehicleToHouse(ctx, item, ownedHouse, garageData, maxCars))
					{
						flag = true;
						garageData.IsSave = true;
						break;
					}
				}
			}
			if (!flag)
			{
				ImpoundVehicle(ctx, item);
			}
		}
	}

	private static void ImpoundRemainingUnassigned(GarageReconcileContext ctx, List<NeptuneEvo.VehicleData.Models.VehicleData> personalCars)
	{
		foreach (NeptuneEvo.VehicleData.Models.VehicleData item in personalCars.Where((NeptuneEvo.VehicleData.Models.VehicleData v) => !ctx.AssignedSqlIds.Contains(v.SqlId)))
		{
			ImpoundVehicle(ctx, item);
		}
	}

	private static void FinishLoginReconcileSpawn(ExtPlayer player, List<House> ownedHouses)
	{
		CharacterData characterData = player.GetCharacterData();
		foreach (House ownedHouse in ownedHouses)
		{
			Garage garageData = ownedHouse.GetGarageData();
			if (garageData != null)
			{
				garageData.SpawnCars(ownedHouse.GetVehiclesCarNumber(), ownedHouse);
				if (characterData != null && characterData.InsideGarageID == garageData.Id)
				{
					GarageManager.RefreshParkingCarsUi(player, ownedHouse, garageData);
				}
			}
		}
	}

	private static void NotifyGarageImpoundIfNeeded(ExtPlayer player, int totalImpound)
	{
		if (totalImpound > 0)
		{
			string text = LangFunc.GetText(LangType.Ru, DataName.HouseBuyVehiclesImpounded, totalImpound);
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 6000);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, text, ServerTime.NowMsk);
		}
	}

	public static bool NeedsGarageReconcile(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			int uUID = characterData.UUID;
			List<NeptuneEvo.VehicleData.Models.VehicleData> source = CollectPersonalGroundCars(uUID);
			List<House> list = HouseManager.GetOwnedHouses(player).ToList();
			HashSet<int> ownedHouseIds = new HashSet<int>(list.Select((House h) => h.ID));
			if (source.Any((NeptuneEvo.VehicleData.Models.VehicleData v) => v.Impounded && v.HomeId == 0))
			{
				return true;
			}
			if (list.Count == 0)
			{
				return false;
			}
			if (source.Any((NeptuneEvo.VehicleData.Models.VehicleData v) => v.HomeId <= 0 || !ownedHouseIds.Contains(v.HomeId)))
			{
				return true;
			}
			foreach (House house in list)
			{
				Garage garage = house.GetGarageData();
				if (garage == null || garage.Type < 0 || garage.Type >= GarageManager.GarageTypes.Count)
				{
					continue;
				}
				int maxCars = GarageManager.GarageTypes[garage.Type].MaxCars;
				List<NeptuneEvo.VehicleData.Models.VehicleData> list2 = source.Where((NeptuneEvo.VehicleData.Models.VehicleData v) => v.HomeId == house.ID).ToList();
				if (Enumerable.Count(list2, (NeptuneEvo.VehicleData.Models.VehicleData vehicle) => !garage.IsOverflowStored(vehicle.SqlId)) > maxCars)
				{
					return true;
				}
				foreach (NeptuneEvo.VehicleData.Models.VehicleData item in list2)
				{
					if (!garage.CarSlots.Values.Contains(item.SqlId))
					{
						return true;
					}
				}
				foreach (KeyValuePair<int, int> carSlot in garage.CarSlots)
				{
					if (carSlot.Value != 0)
					{
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = GetVehicleToAutoId(carSlot.Value);
						if (vehicleToAutoId == null)
						{
							return true;
						}
						if (vehicleToAutoId.OwnerUuid != uUID)
						{
							return true;
						}
						if (vehicleToAutoId.HomeId != house.ID)
						{
							return true;
						}
					}
				}
			}
			return false;
		}
		catch (Exception arg)
		{
			Log.Write($"NeedsGarageReconcile Exception: {arg}");
			return false;
		}
	}

	public static int ReconcileBuyerGarageAfterHousePurchase(ExtPlayer buyer, House house)
	{
		try
		{
			if (buyer == null || house == null)
			{
				return 0;
			}
			if (buyer.GetSessionData() == null)
			{
				return 0;
			}
			CharacterData characterData = buyer.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			Garage garageData = house.GetGarageData();
			if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
			{
				return 0;
			}
			int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
			int uUID = characterData.UUID;
			HashSet<int> ownedHouseIds = (from h in HouseManager.GetOwnedHouses(buyer)
				select h.ID).ToHashSet();
			HashSet<int> otherOwnedHouseIds = ownedHouseIds.Where((int id) => id != house.ID).ToHashSet();
			ClearGarageSlotsForReconcile(garageData);
			List<NeptuneEvo.VehicleData.Models.VehicleData> list = (from v in CollectPersonalGroundCars(uUID)
				where v.HomeId <= 0 || !otherOwnedHouseIds.Contains(v.HomeId)
				orderby (v.HomeId != house.ID) ? 1 : 0, v.Impounded ? 1 : 0, (v.HomeId > 0 && !ownedHouseIds.Contains(v.HomeId)) ? 1 : 0, v.SqlId
				select v).ToList();
			int num = 0;
			List<string> list2 = new List<string>();
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = list[num2];
				if (num2 < maxCars)
				{
					RemoveVehicleFromGarageSlots(vehicleData);
					if (vehicleData.HomeId > 0 && vehicleData.HomeId != house.ID)
					{
						Garage garage = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId)?.GetGarageData();
						if (garage != null)
						{
							foreach (int item in (from cs in garage.CarSlots
								where cs.Value == vehicleData.SqlId
								select cs.Key).ToList())
							{
								garage.CarSlots.TryRemove(item, out var _);
							}
							if (!string.IsNullOrEmpty(vehicleData.Number))
							{
								garage.DestroyCar(vehicleData.Number);
							}
							garage.IsSave = true;
						}
					}
					SetVehicleHomeId(vehicleData, house.ID);
					SetVehicleImpounded(vehicleData, impounded: false);
					garageData.UpdateCarSlot(vehicleData.SqlId);
					if (!string.IsNullOrEmpty(vehicleData.Number))
					{
						list2.Add(vehicleData.Number);
					}
				}
				else
				{
					RemoveVehicleFromGarageSlots(vehicleData);
					SetVehicleHomeId(vehicleData, 0);
					SetVehicleImpounded(vehicleData, impounded: true);
					num++;
				}
			}
			garageData.IsSave = true;
			if (characterData.InsideGarageID == garageData.Id)
			{
				foreach (string item2 in list2)
				{
					if (!string.IsNullOrEmpty(item2))
					{
						garageData.SpawnCar(item2);
					}
				}
				GarageManager.RefreshParkingCarsUi(buyer, house, garageData);
			}
			if (num > 0)
			{
				NotifyGarageImpoundIfNeeded(buyer, num);
			}
			NeptuneEvo.Players.Phone.Cars.Repository.SyncAfterHouseOwnershipLost(buyer);
			return num;
		}
		catch (Exception arg)
		{
			Log.Write($"ReconcileBuyerGarageAfterHousePurchase Exception: {arg}");
			return 0;
		}
	}

	public static int ReconcilePlayerHousesOnLogin(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return 0;
			}
			if (player.GetSessionData() == null)
			{
				return 0;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			List<House> list = (from h in HouseManager.GetOwnedHouses(player)
				orderby h.ID
				select h).ToList();
			if (list.Count == 0)
			{
				return 0;
			}
			List<NeptuneEvo.VehicleData.Models.VehicleData> personalCars = CollectPersonalGroundCars(characterData.UUID);
			GarageReconcileContext garageReconcileContext = new GarageReconcileContext
			{
				OwnedHouseIds = new HashSet<int>(list.Select((House h) => h.ID))
			};
			foreach (House house in list)
			{
				Garage garage = house.GetGarageData();
				if (garage == null || !GarageManager.GarageTypes.ContainsKey(garage.Type))
				{
					continue;
				}
				List<KeyValuePair<int, int>> list2 = garage.CarSlots.Where((KeyValuePair<int, int> slot) => slot.Key >= GarageManager.GarageTypes[garage.Type].MaxCars && garage.IsOverflowStored(slot.Value)).Where((KeyValuePair<int, int> slot) =>
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = GetVehicleToAutoId(slot.Value);
					return vehicleToAutoId != null && vehicleToAutoId.OwnerUuid == characterData.UUID && vehicleToAutoId.HomeId == house.ID && !vehicleToAutoId.Impounded;
				}).ToList();
				ClearGarageSlotsForReconcile(garage);
				foreach (KeyValuePair<int, int> item in list2)
				{
					if (garageReconcileContext.AssignedSqlIds.Add(item.Value))
					{
						garage.CarSlots[item.Key] = item.Value;
					}
				}
			}
			foreach (House item2 in list)
			{
				Garage garageData = item2.GetGarageData();
				if (garageData != null && garageData.Type >= 0 && garageData.Type < GarageManager.GarageTypes.Count)
				{
					int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
					AssignHomeIdCarsToHouse(garageReconcileContext, personalCars, item2, garageData, maxCars);
					AssignEligibleUnassignedToHouse(garageReconcileContext, personalCars, item2, garageData, maxCars);
					garageData.IsSave = true;
				}
			}
			TryTransferOrphansToOtherHouses(garageReconcileContext, personalCars, list);
			ImpoundRemainingUnassigned(garageReconcileContext, personalCars);
			FinishLoginReconcileSpawn(player, list);
			NotifyGarageImpoundIfNeeded(player, garageReconcileContext.TotalImpound);
			NeptuneEvo.Players.Phone.Cars.Repository.SyncAfterHouseOwnershipLost(player);
			return garageReconcileContext.TotalImpound;
		}
		catch (Exception arg)
		{
			Log.Write($"ReconcilePlayerHousesOnLogin Exception: {arg}");
			return 0;
		}
	}

	private static void RemoveVehicleFromGarageSlots(NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData == null)
		{
			return;
		}
		foreach (Garage value2 in GarageManager.Garages.Values)
		{
			if (!value2.CarSlots.Values.Contains(vehicleData.SqlId))
			{
				continue;
			}
			foreach (int item in (from cs in value2.CarSlots
				where cs.Value == vehicleData.SqlId
				select cs.Key).ToList())
			{
				value2.CarSlots.TryRemove(item, out var _);
			}
			if (!string.IsNullOrEmpty(vehicleData.Number))
			{
				value2.DestroyCar(vehicleData.Number);
			}
			value2.IsSave = true;
		}
	}

	public static void SanitizeHouseVehicleBindings(House house)
	{
		if (house == null || house.ID <= 0)
		{
			return;
		}
		HashSet<int> hashSet = house.GetResidentUuids().ToHashSet();
		if (!VehiclesByHome.TryGetValue(house.ID, out ConcurrentDictionary<string, byte> value))
		{
			return;
		}
		foreach (string item in value.Keys.ToList())
		{
			if (Vehicles.TryGetValue(item, out NeptuneEvo.VehicleData.Models.VehicleData value2) && !hashSet.Contains(value2.OwnerUuid))
			{
				SetVehicleHomeId(value2, 0);
			}
		}
	}

	public static void TryUnimpoundForPlayer(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<House> list = (from h in HouseManager.GetOwnedHouses(player)
				orderby h.ID
				select h).ToList();
			List<NeptuneEvo.VehicleData.Models.VehicleData> list2 = (from v in (from v in GetVehiclesCarNumberToPlayer(characterData.UUID).Select(GetVehicleToNumber)
					where v?.Impounded ?? false
					select v).OfType<NeptuneEvo.VehicleData.Models.VehicleData>()
				orderby v.SqlId
				select v).ToList();
			if (list2.Count == 0 || list.Count == 0)
			{
				return;
			}
			foreach (NeptuneEvo.VehicleData.Models.VehicleData veh in list2)
			{
				if (IsArrestedHouseLossVehicle(veh, characterData.UUID))
				{
					continue;
				}
				House house = null;
				if (veh.HomeId > 0)
				{
					house = list.FirstOrDefault((House h) => h.ID == veh.HomeId);
				}
				if (house == null)
				{
					house = FindHouseWithFreeGarageSlot(list);
				}
				if (house == null)
				{
					continue;
				}
				Garage garageData = house.GetGarageData();
				if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
				{
					continue;
				}
				List<int> residentUuids = house.GetResidentUuids();
				if (GetVehicleCountForHouse(house.ID, residentUuids) >= GarageManager.GarageTypes[garageData.Type].MaxCars)
				{
					continue;
				}
				if (veh.HomeId != house.ID)
				{
					SetVehicleHomeId(veh, house.ID, save: false);
				}
				if (garageData.UpdateCarSlot(veh.SqlId) != -1)
				{
					SetVehicleImpounded(veh, impounded: false);
					if (garageData.Type != -1 && garageData.Type != 6 && !string.IsNullOrEmpty(veh.Number))
					{
						garageData.SpawnCar(veh.Number);
					}
					garageData.IsSave = true;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryUnimpoundForPlayer Exception: {arg}");
		}
	}

	public static void SaveOwner(string? number)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = GetVehicleToNumber(number);
				if (vehicleData != null)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.OwnerUuid, vehicleData.OwnerUuid).UpdateAsync();
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 2716) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Vehicle SetDefaultTask admit rejected");
		}
	}

	public static ExtVehicle? getNearestVehicle(ExtPlayer player, int radius, uint model = 0u)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return null;
			}
			uint playerDimension = UpdateData.GetPlayerDimension(player);
			Vector3 position = player.Position;
			float num = (float)radius * (float)radius;
			ExtVehicle result = null;
			float num2 = float.MaxValue;
			foreach (ExtVehicle item in VehicleWorldSnapshotCache.GetInDimension(playerDimension))
			{
				if (!(item == null) && item.Exists && (model == 0 || model == item.Model))
				{
					float num3 = position.X - item.Position.X;
					float num4 = position.Y - item.Position.Y;
					float num5 = position.Z - item.Position.Z;
					float num6 = num3 * num3 + num4 * num4 + num5 * num5;
					if (!(num6 > num) && num6 < num2)
					{
						num2 = num6;
						result = item;
					}
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"getNearestVehicle Exception: {arg}");
			return null;
		}
	}

	public static bool IsVehicleToNumber(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return false;
		}
		if (LazyVehicles)
		{
			if (!VehicleNumbers.Contains(number) && !VehiclesMeta.ContainsKey(number))
			{
				return Vehicles.ContainsKey(number);
			}
			return true;
		}
		return Vehicles.ContainsKey(number);
	}

	public static bool NeedsVehicleLoadBySqlId(int autoId)
	{
		if (LazyVehicles && autoId > 0)
		{
			return !VehiclesSqlIdToNumber.ContainsKey(autoId);
		}
		return false;
	}

	public static bool NeedsVehicleLoadByNumber(string? number)
	{
		if (LazyVehicles && !string.IsNullOrEmpty(number) && !Vehicles.ContainsKey(number))
		{
			if (!VehicleNumbers.Contains(number))
			{
				return VehiclesMeta.ContainsKey(number);
			}
			return true;
		}
		return false;
	}

	public static NeptuneEvo.VehicleData.Models.VehicleData? GetVehicleToAutoId(int autoId)
	{
		if (autoId <= 0)
		{
			return null;
		}
		if (VehiclesSqlIdToNumber.TryGetValue(autoId, out string value))
		{
			return GetVehicleToNumber(value);
		}
		if (LazyVehicles)
		{
			if (Trigger.IsOnMainThread)
			{
				EnsureVehicleLoadedBySqlIdAsync(autoId);
				if (VehiclesSqlIdToNumber.TryGetValue(autoId, out value))
				{
					return GetVehicleToNumberCached(value);
				}
				return null;
			}
			EnsureVehicleLoadedBySqlIdAsync(autoId).GetAwaiter().GetResult();
			if (VehiclesSqlIdToNumber.TryGetValue(autoId, out value))
			{
				return GetVehicleToNumberCached(value);
			}
		}
		return null;
	}

	public static bool TryGetVehicleOwnerUuidBySqlId(int autoId, out int ownerUuid)
	{
		ownerUuid = 0;
		if (autoId <= 0)
		{
			return false;
		}
		if (!VehiclesSqlIdToNumber.TryGetValue(autoId, out string value) || string.IsNullOrEmpty(value))
		{
			return false;
		}
		if (TryGetVehicleMeta(value, out VehicleMeta meta) && meta != null)
		{
			ownerUuid = meta.OwnerUuid;
			return true;
		}
		if (TryGetVehicleToNumber(value, out NeptuneEvo.VehicleData.Models.VehicleData data) && data != null)
		{
			ownerUuid = data.OwnerUuid;
			return true;
		}
		return false;
	}

	public static bool TryGetVehicleModelBySqlId(int autoId, out string? model, out string? number)
	{
		model = null;
		number = null;
		if (autoId <= 0)
		{
			return false;
		}
		if (!VehiclesSqlIdToNumber.TryGetValue(autoId, out number) || string.IsNullOrEmpty(number))
		{
			return false;
		}
		if (TryGetVehicleMeta(number, out VehicleMeta meta) && meta != null)
		{
			model = meta.Model;
			return true;
		}
		if (TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data) && data != null)
		{
			model = data.Model;
			number = data.Number;
			return true;
		}
		return false;
	}

	public static bool TryGetVehicleToNumber(string? number, [NotNullWhen(true)] out NeptuneEvo.VehicleData.Models.VehicleData? data)
	{
		data = null;
		if (string.IsNullOrEmpty(number))
		{
			return false;
		}
		if (!Vehicles.TryGetValue(number, out data) || data == null)
		{
			return false;
		}
		if (IsVehicleRemovalPending(number, data.SqlId))
		{
			data = null;
			return false;
		}
		TouchVehicleCache(number);
		return true;
	}

	public static NeptuneEvo.VehicleData.Models.VehicleData? GetVehicleToNumberCached(string? number)
	{
		if (!TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data))
		{
			return null;
		}
		return data;
	}

	public static NeptuneEvo.VehicleData.Models.VehicleData? GetVehicleToNumber(string? number)
	{
		if (TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data))
		{
			return data;
		}
		if (string.IsNullOrEmpty(number))
		{
			return null;
		}
		if (LazyVehicles && !VehicleNumbers.Contains(number) && !VehiclesMeta.ContainsKey(number))
		{
			return null;
		}
		Task task = EnsureVehicleLoadedAsync(number);
		if (Trigger.IsOnMainThread)
		{
			return null;
		}
		task.GetAwaiter().GetResult();
		if (!TryGetVehicleToNumber(number, out data))
		{
			return null;
		}
		return data;
	}

	public static bool TryGetVehicleMeta(string number, [NotNullWhen(true)] out VehicleMeta? meta)
	{
		meta = null;
		if (string.IsNullOrEmpty(number))
		{
			return false;
		}
		if (VehiclesMeta.TryGetValue(number, out meta))
		{
			return meta != null;
		}
		return false;
	}

	private static bool IsAirCarModel(string? model)
	{
		if (!string.IsNullOrEmpty(model))
		{
			return AirAutoRoom.isAirCar(model);
		}
		return false;
	}

	public static List<string> GetVehiclesCarNumberToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && !IsAirCarModel(meta.Model))
			{
				list.Add(key);
			}
		}
		return list;
	}

	public static List<string> GetVehiclesCarModelToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && !IsAirCarModel(meta.Model) && !string.IsNullOrEmpty(meta.Model))
			{
				list.Add(meta.Model);
			}
		}
		return list;
	}

	public static List<string> GetVehiclesCarNumberToPlayer(IEnumerable<int> ownerUuids)
	{
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		if (hashSet == null || hashSet.Count == 0)
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (int item in hashSet)
		{
			if (!VehiclesByOwner.TryGetValue(item, out ConcurrentDictionary<string, byte> value))
			{
				continue;
			}
			foreach (string key in value.Keys)
			{
				if (TryGetVehicleMeta(key, out VehicleMeta meta) && !IsAirCarModel(meta.Model))
				{
					list.Add(key);
				}
			}
		}
		return list;
	}

	public static int GetVehiclesCarCountToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return 0;
		}
		int num = 0;
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && !IsAirCarModel(meta.Model))
			{
				num++;
			}
		}
		return num;
	}

	public static List<string> GetVehiclesForHouse(int houseId, IEnumerable<int>? ownerUuids = null)
	{
		if (houseId <= 0 || !VehiclesByHome.TryGetValue(houseId, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		List<string> list = new List<string>();
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && (hashSet == null || hashSet.Contains(meta.OwnerUuid)) && !IsAirCarModel(meta.Model))
			{
				list.Add(key);
			}
		}
		return list;
	}

	public static List<string> GetVehiclesForHouseAndAir(int houseId, IEnumerable<int>? ownerUuids = null)
	{
		if (houseId <= 0 || !VehiclesByHome.TryGetValue(houseId, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		List<string> list = new List<string>();
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && (hashSet == null || hashSet.Contains(meta.OwnerUuid)))
			{
				list.Add(key);
			}
		}
		return list;
	}

	public static int GetVehicleCountForHouse(int houseId, IEnumerable<int>? ownerUuids = null)
	{
		if (houseId <= 0 || !VehiclesByHome.TryGetValue(houseId, out ConcurrentDictionary<string, byte> value))
		{
			return 0;
		}
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		int num = 0;
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && !meta.Impounded && !IsAirCarModel(meta.Model) && (hashSet == null || hashSet.Count <= 0 || hashSet.Contains(meta.OwnerUuid)))
			{
				num++;
			}
		}
		return num;
	}

	public static void SetVehicleHomeId(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, int houseId, bool save = true)
	{
		if (vehicleData == null)
		{
			return;
		}
		int homeId = vehicleData.HomeId;
		vehicleData.HomeId = houseId;
		UpdateHomeIndex(vehicleData, homeId, houseId);
		if (!string.IsNullOrEmpty(vehicleData.Number) && VehiclesMeta.TryGetValue(vehicleData.Number, out VehicleMeta value))
		{
			value.HomeId = houseId;
		}
		if (save)
		{
			_ = vehicleData.Number;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == vehicleData.SqlId).Set((global::Database.Vehicles v) => v.HomeId, houseId).UpdateAsync();
				}
				catch (Exception arg)
				{
					Log.Write($"SetVehicleHomeId Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetVehicleHomeId", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 3052) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Vehicle SetDefaultTask admit rejected");
			}
		}
	}

	public static void ClearHomeIdForOwnerInHouse(int ownerUuid, int houseId)
	{
		if (ownerUuid <= 0 || houseId <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return;
		}
		foreach (string item in value.Keys.ToList())
		{
			if (!TryGetVehicleMeta(item, out VehicleMeta meta) || meta.HomeId != houseId)
			{
				continue;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = GetVehicleToNumber(item);
			if (vehicleData == null)
			{
				continue;
			}
			Garage garage = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId)?.GetGarageData();
			if (garage != null)
			{
				foreach (int item2 in (from cs in garage.CarSlots
					where cs.Value == vehicleData.SqlId
					select cs.Key).ToList())
				{
					garage.CarSlots.TryRemove(item2, out var _);
				}
				if (!string.IsNullOrEmpty(vehicleData.Number))
				{
					garage.DestroyCar(vehicleData.Number);
				}
				garage.IsSave = true;
			}
			SetVehicleHomeId(vehicleData, 0);
		}
	}

	public static bool TryTransferVehicleHome(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, House targetHouse, ExtPlayer player)
	{
		try
		{
			if (vehicleData == null || targetHouse == null || player == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!targetHouse.IsOwner(player) && !targetHouse.Roommates.ContainsKey(characterData.UUID))
			{
				return false;
			}
			if (vehicleData.OwnerUuid != characterData.UUID && !targetHouse.Roommates.ContainsKey(vehicleData.OwnerUuid))
			{
				return false;
			}
			if (vehicleData.HomeId == targetHouse.ID)
			{
				return true;
			}
			Garage garageData = targetHouse.GetGarageData();
			if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
			{
				return false;
			}
			int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
			if (GetVehicleCountForHouse(targetHouse.ID, targetHouse.GetResidentUuids()) >= maxCars)
			{
				return false;
			}
			if (vehicleData.HomeId > 0)
			{
				Garage garage = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId)?.GetGarageData();
				if (garage != null)
				{
					foreach (int item in (from cs in garage.CarSlots
						where cs.Value == vehicleData.SqlId
						select cs.Key).ToList())
					{
						garage.CarSlots.TryRemove(item, out var _);
					}
					if (!string.IsNullOrEmpty(vehicleData.Number))
					{
						garage.DestroyCar(vehicleData.Number);
					}
					garage.IsSave = true;
				}
			}
			SetVehicleHomeId(vehicleData, targetHouse.ID);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryTransferVehicleHome Exception: {arg}");
			return false;
		}
	}

	public static bool IsArrestedHouseLossVehicle(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, int ownerUuid)
	{
		if (vehicleData == null || ownerUuid <= 0)
		{
			return false;
		}
		if (vehicleData.OwnerUuid == ownerUuid && vehicleData.Impounded && vehicleData.HomeId == 0 && !IsAirCarModel(vehicleData.Model))
		{
			return !Ticket.IsVehicleTickets(vehicleData.SqlId);
		}
		return false;
	}

	public static List<NeptuneEvo.VehicleData.Models.VehicleData> GetArrestedVehiclesForPlayer(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return new List<NeptuneEvo.VehicleData.Models.VehicleData>();
		}
		if (!VehiclesByOwner.TryGetValue(characterData.UUID, out ConcurrentDictionary<string, byte> value))
		{
			return new List<NeptuneEvo.VehicleData.Models.VehicleData>();
		}
		return (from v in (from v in value.Keys.Select(GetVehicleToNumber)
				where v != null && IsArrestedHouseLossVehicle(v, characterData.UUID)
				select v).OfType<NeptuneEvo.VehicleData.Models.VehicleData>()
			orderby v.SqlId
			select v).ToList();
	}

	public static bool TryRestoreArrestedToHouse(NeptuneEvo.VehicleData.Models.VehicleData vehicleData, House targetHouse, ExtPlayer player, bool refreshGarageUi = true)
	{
		try
		{
			if (vehicleData == null || targetHouse == null || player == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!IsArrestedHouseLossVehicle(vehicleData, characterData.UUID))
			{
				return false;
			}
			if (!targetHouse.IsOwner(player) && !targetHouse.Roommates.ContainsKey(characterData.UUID))
			{
				return false;
			}
			Garage garageData = targetHouse.GetGarageData();
			if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
			{
				return false;
			}
			int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
			if (GetVehicleCountForHouse(targetHouse.ID, targetHouse.GetResidentUuids()) >= maxCars)
			{
				return false;
			}
			SetVehicleHomeId(vehicleData, targetHouse.ID);
			SetVehicleImpounded(vehicleData, impounded: false);
			if (garageData.UpdateCarSlot(vehicleData.SqlId) == -1)
			{
				return false;
			}
			if (garageData.Type != -1 && garageData.Type != 6 && !string.IsNullOrEmpty(vehicleData.Number))
			{
				garageData.SpawnCar(vehicleData.Number);
			}
			if (refreshGarageUi && characterData.InsideGarageID == garageData.Id)
			{
				GarageManager.RefreshParkingCarsUi(player, targetHouse, garageData);
			}
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryRestoreArrestedToHouse Exception: {arg}");
			return false;
		}
	}

	public static int TryRestoreAllArrestedToHouse(ExtPlayer player, int targetHouseId)
	{
		try
		{
			if (player == null)
			{
				return 0;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			List<NeptuneEvo.VehicleData.Models.VehicleData> arrestedVehiclesForPlayer = GetArrestedVehiclesForPlayer(player);
			if (arrestedVehiclesForPlayer.Count == 0)
			{
				return 0;
			}
			House houseByIdForOwner = HouseManager.GetHouseByIdForOwner(targetHouseId, characterData.UUID);
			if (houseByIdForOwner == null)
			{
				return -1;
			}
			Garage garageData = houseByIdForOwner.GetGarageData();
			if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
			{
				return -1;
			}
			int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
			int vehicleCountForHouse = GetVehicleCountForHouse(houseByIdForOwner.ID, houseByIdForOwner.GetResidentUuids());
			if (Math.Max(0, maxCars - vehicleCountForHouse) < arrestedVehiclesForPlayer.Count)
			{
				return -1;
			}
			int num = 0;
			foreach (NeptuneEvo.VehicleData.Models.VehicleData item in arrestedVehiclesForPlayer)
			{
				if (!TryRestoreArrestedToHouse(item, houseByIdForOwner, player, refreshGarageUi: false))
				{
					return num;
				}
				num++;
			}
			if (characterData.InsideGarageID == garageData.Id)
			{
				GarageManager.RefreshParkingCarsUi(player, houseByIdForOwner, garageData);
			}
			return num;
		}
		catch (Exception arg)
		{
			Log.Write($"TryRestoreAllArrestedToHouse Exception: {arg}");
			return 0;
		}
	}

	public static DataName GetVehicleLockReason(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (player == null || vehicleData == null)
		{
			return DataName.VehicleLockBlocked;
		}
		if (IsPersonalVehicleDestroyed(vehicleData))
		{
			return DataName.CarDestroyed;
		}
		if (Ticket.IsVehicleTickets(vehicleData.SqlId))
		{
			return DataName.VehicleTicketParking;
		}
		if (vehicleData.Impounded)
		{
			return DataName.VehicleImpoundedReal;
		}
		if (IsAirCarModel(vehicleData.Model))
		{
			return DataName.VehicleAirSpawnAtHeliport;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || vehicleData.OwnerUuid != characterData.UUID)
		{
			return DataName.VehicleLockBlocked;
		}
		List<House> ownedHouses = HouseManager.GetOwnedHouses(player);
		if (ownedHouses.Count > 0)
		{
			if (vehicleData.HomeId <= 0 || !ownedHouses.Any((House h) => h.ID == vehicleData.HomeId))
			{
				return DataName.VehicleLockGarageAssign;
			}
			return DataName.VehicleLockBlocked;
		}
		int parkingCallLimit = GarageManager.GetParkingCallLimit(player);
		if (parkingCallLimit <= 0)
		{
			return DataName.VehicleImpoundedParking;
		}
		HashSet<int> hashSet = new HashSet<int>();
		if (VehiclesByOwner.TryGetValue(characterData.UUID, out ConcurrentDictionary<string, byte> value))
		{
			hashSet = (from m in (from m in value.Keys.Select((string n) => (!TryGetVehicleMeta(n, out VehicleMeta meta)) ? null : meta).OfType<VehicleMeta>()
					where !IsAirCarModel(m.Model)
					orderby m.SqlId
					select m).Take(parkingCallLimit)
				select m.SqlId).ToHashSet();
		}
		if (!hashSet.Contains(vehicleData.SqlId))
		{
			return DataName.VehicleLockPremiumLimit;
		}
		return DataName.VehicleLockBlocked;
	}

	public static string GetVehicleLockReasonCode(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		switch (GetVehicleLockReason(player, vehicleData))
		{
		case DataName.VehicleTicketParking:
			return "ticket";
		case DataName.VehicleImpoundedReal:
			return "arrested";
		case DataName.CarDestroyed:
			return "destroyed";
		case DataName.VehicleAirSpawnAtHeliport:
			return "air";
		case DataName.VehicleLockGarageAssign:
			return "garage";
		default:
			_ = 1168;
			break;
		case DataName.VehicleLockPremiumLimit:
			break;
		}
		return "blocked";
	}

	public static int GetVehiclesAirCountToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return 0;
		}
		int num = 0;
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && IsAirCarModel(meta.Model))
			{
				num++;
			}
		}
		return num;
	}

	public static List<string> GetVehiclesAirNumberToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (string key in value.Keys)
		{
			if (TryGetVehicleMeta(key, out VehicleMeta meta) && IsAirCarModel(meta.Model))
			{
				list.Add(key);
			}
		}
		return list;
	}

	public static List<string> GetVehiclesAirNumberToPlayer(IEnumerable<int> ownerUuids)
	{
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		if (hashSet == null || hashSet.Count == 0)
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (int item in hashSet)
		{
			if (!VehiclesByOwner.TryGetValue(item, out ConcurrentDictionary<string, byte> value))
			{
				continue;
			}
			foreach (string key in value.Keys)
			{
				if (TryGetVehicleMeta(key, out VehicleMeta meta) && IsAirCarModel(meta.Model))
				{
					list.Add(key);
				}
			}
		}
		return list;
	}

	public static List<string> GetVehiclesCarAndAirNumberToPlayer(int ownerUuid)
	{
		if (ownerUuid <= 0 || !VehiclesByOwner.TryGetValue(ownerUuid, out ConcurrentDictionary<string, byte> value))
		{
			return new List<string>();
		}
		return value.Keys.Where((string n) => VehiclesMeta.ContainsKey(n) || Vehicles.ContainsKey(n)).ToList();
	}

	public static List<string> GetVehiclesCarAndAirNumberToPlayer(IEnumerable<int> ownerUuids)
	{
		HashSet<int> hashSet = ownerUuids?.Where((int u) => u > 0).ToHashSet();
		if (hashSet == null || hashSet.Count == 0)
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (int item in hashSet)
		{
			if (!VehiclesByOwner.TryGetValue(item, out ConcurrentDictionary<string, byte> value))
			{
				continue;
			}
			foreach (string key in value.Keys)
			{
				if (VehiclesMeta.ContainsKey(key) || Vehicles.ContainsKey(key))
				{
					list.Add(key);
				}
			}
		}
		return list;
	}

	public static void sellCar(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && target.IsCharacterData())
			{
				SellItemData sellItemData = sessionData.SellItemData;
				if ((sellItemData.Buyer != null || sellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					sellItemData.Buyer = target;
					sellItemData.Seller = player;
					OpenSellCarMenu(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("sellCar Exception: " + ex.ToString());
		}
	}

	public static void OpenSellCarMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			List<string> vehiclesCarAndAirNumberToPlayer = GetVehiclesCarAndAirNumberToPlayer(player.GetCharacterData()?.UUID ?? 0);
			if (vehiclesCarAndAirNumberToPlayer.Count == 0)
			{
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCar), 3000);
				return;
			}
			FrameListData frameListData = new FrameListData();
			frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.sellcar);
			frameListData.Callback = callback_sellcar;
			foreach (string item in vehiclesCarAndAirNumberToPlayer)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(item);
				if (vehicleToNumber != null && !VehicleLombardRepository.IsAutoInLombard(vehicleToNumber.SqlId))
				{
					frameListData.List.Add(new ListData(vehicleToNumber.Model + " - " + item, item));
				}
			}
			if (!NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData))
			{
				sessionData.SellItemData = new SellItemData();
				PlayerOfferGate.NotifySelfBusy(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenSellCarMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_sellcar(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(listItem);
			if (vehicleToNumber == null || !vehicleToNumber.CanBuyProperty(player) || VehicleLombardRepository.IsAutoInLombard(vehicleToNumber.SqlId))
			{
				return;
			}
			if (Ticket.IsVehicleTickets(vehicleToNumber.SqlId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOnShtrafSell, vehicleToNumber.Model, vehicleToNumber.Number), 3000);
				return;
			}
			SellItemData sellItemData = sessionData.SellItemData;
			sellItemData.Seller = player;
			sellItemData.Number = listItem;
			if (!Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.ProdazhaVeh), LangFunc.GetText(LangType.Ru, DataName.VvediteCenu), 12, "sellcar"))
			{
				sessionData.SellItemData = new SellItemData();
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_sellcar Exception: " + ex.ToString());
		}
	}

	public static void FracApplyCustomization(ExtVehicle veh, int fractionId)
	{
		try
		{
			if (!(veh != null))
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
			if (fractionData != null && fractionData.Vehicles.ContainsKey(veh.NumberPlate))
			{
				FractionVehicleData fractionVehicleData = fractionData.Vehicles[veh.NumberPlate];
				if (fractionVehicleData.customization != null)
				{
					SetCustomization(veh, fractionVehicleData.customization);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("FracApplyCustomization Exception: " + ex.ToString());
		}
	}

	public static void OrgApplyCustomization(ExtVehicle veh, VehicleCustomization data)
	{
		try
		{
			if (veh != null)
			{
				SetCustomization(veh, data);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OrgApplyCustomization Exception: " + ex.ToString());
		}
	}

	public static void GetVehicleCustomization(ExtPlayer player, ExtVehicle vehicle, float range = 250f)
	{
		if (InboundArgs.server_GetVehicleCustomizationArgs.TryParse(new object[2] { vehicle, range }, out var dto, out var _))
		{
			vehicle = (ExtVehicle)dto.A0;
			range = dto.A1;
		}
	}

	public static void SetCustomization(ExtVehicle veh, VehicleCustomization data)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					SetCustomization(veh, data);
				}, "SetCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 3719);
			}
			else
			{
				if (!(veh != null))
				{
					return;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(veh.NumberPlate);
				if (!AirAutoRoom.isAirCar(veh.Model))
				{
					if (data.NeonColor.Alpha != 0 || data.NeonIndex >= 0)
					{
						if (data.NeonIndex == -1)
						{
							data.NeonIndex = 7;
						}
						if (data.NeonIndex > 0)
						{
							Trigger.SetSharedData(veh, "vNeon", $"{data.NeonIndex}|{data.NeonColor.Red}|{data.NeonColor.Green}|{data.NeonColor.Blue}");
						}
					}
					if (vehicleToNumber != null)
					{
						NeptuneEvo.VehicleModel.ChipTuning.Controller.ApplyVehicleData(veh, vehicleToNumber.SqlId);
					}
					Guard.Normalize(veh, data);
					veh.SetMod(0, data.Spoiler);
					veh.SetMod(1, data.FrontBumper);
					veh.SetMod(2, data.RearBumper);
					veh.SetMod(3, data.SideSkirt);
					veh.SetMod(4, data.Muffler);
					veh.SetMod(5, data.Frame);
					veh.SetMod(6, data.Lattice);
					veh.SetMod(7, data.Hood);
					veh.SetMod(8, data.Wings);
					if (vehicleToNumber != null && vehicleToNumber.Model != null && vehicleToNumber.Model.Equals("MazdaRX7"))
					{
						veh.SetMod(9, data.Wings);
					}
					if (!VehicleToWeapon.Contains(veh.Model))
					{
						veh.SetMod(10, data.Roof);
					}
					veh.SetMod(48, data.Vinyls);
					veh.SetMod(11, data.Engine);
					veh.SetMod(18, data.Turbo);
					veh.SetMod(13, data.Transmission);
					veh.SetMod(15, data.Suspension);
					veh.SetMod(12, data.Brakes);
					veh.SetMod(14, data.Horn);
					veh.WindowTint = data.WindowTint;
					veh.NumberPlateStyle = data.NumberPlate;
					Trigger.SetSharedData(veh, "vHeadlights", data.Headlights);
					veh.WheelType = data.WheelsType;
					veh.SetMod(23, data.Wheels);
					veh.SetMod(24, data.WheelsRear);
					Trigger.SetSharedData(veh, "vCover", data.Cover);
					Trigger.SetSharedData(veh, "vExtraColours", $"{data.ColorAdditional}|{data.WheelsColor}");
				}
				if (data.PrimModColor != -1)
				{
					veh.PrimaryColor = data.PrimModColor;
				}
				else
				{
					veh.CustomPrimaryColor = data.PrimColor;
				}
				if (data.SecModColor != -1)
				{
					veh.SecondaryColor = data.SecModColor;
				}
				else
				{
					veh.CustomSecondaryColor = data.SecColor;
				}
				if (vehicleToNumber != null)
				{
					VehicleStreaming.SetVehicleDirt(veh, vehicleToNumber.Dirt);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetCustomization Exception: " + ex.ToString());
		}
	}

	public static void ApplyCustomization(ExtVehicle veh)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyCustomization(veh);
				}, "ApplyCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 3798);
				return;
			}
			string number = veh.NumberPlate;
			if (TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data))
			{
				if (data.Components == null && !string.IsNullOrEmpty(data.ComponentsJson))
				{
					DeserializeComponentsInPlace(data);
				}
				if (data.Components != null)
				{
					SetCustomization(veh, data.Components);
					return;
				}
				if (data.SqlId <= 0)
				{
					return;
				}
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await EnsureVehicleLoadedAsync(number).ConfigureAwait(continueOnCapturedContext: false);
					if (TryGetVehicleToNumber(number, out NeptuneEvo.VehicleData.Models.VehicleData data2) && data2 != null)
					{
						await EnsureComponentsLoadedAsync(data2).ConfigureAwait(continueOnCapturedContext: false);
						if (data2.Components != null)
						{
							VehicleCustomization components = data2.Components;
							Trigger.SetMainTask(() =>
							{
								try
								{
									SetCustomization(veh, components);
								}
								catch (Exception arg2)
								{
									Log.Write($"ApplyCustomization main Exception: {arg2}");
								}
							}, "ApplyCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 3827);
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ApplyCustomization async Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 3816) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Vehicle SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyCustomization Exception: " + ex.ToString());
		}
	}

	public static void ChangeVehicleDoors(ExtPlayer player, ExtVehicle vehicle)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || vehicle == null || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.Hotel:
				if (vehicleLocalData.Owner != player && characterData.AdminLVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.Rent:
				if (vehicleLocalData.WorkDriver != characterData.UUID && characterData.AdminLVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.Work:
				if (vehicleLocalData.WorkDriver != characterData.UUID && characterData.AdminLVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.Organization:
			case VehicleAccess.OrganizationGarage:
				if (characterData.AdminLVL < 3)
				{
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationMemberData == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						break;
					}
					if (organizationMemberData.Id != vehicleLocalData.Fraction)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						break;
					}
					if (vehicleLocalData.MinRank > organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						break;
					}
				}
				if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.Garage:
			case VehicleAccess.Personal:
				if (!canAccessByNumber(player, vehicle.NumberPlate) && characterData.AdminLVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.Admin:
				if (characterData.AdminLVL == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			case VehicleAccess.VZH:
				if (characterData.AdminLVL < 3 && player.GetFractionMemberData() == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			default:
				if (characterData.AdminLVL <= 3)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoLock), 3000);
				}
				else if (VehicleStreaming.GetLockState(vehicle))
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehOpenDoor), 3000);
				}
				else
				{
					VehicleStreaming.SetLockStatus(vehicle, status: true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehCloseDoor), 3000);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeVehicleDoors Exception: " + ex.ToString());
		}
	}

	public static bool canAccessByNumber(ExtPlayer player, string number)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return false;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(number);
			if (vehicleToNumber == null)
			{
				return false;
			}
			string text = $"{vehicleToNumber.SqlId}_{vehicleToNumber.KeyNum}";
			if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.CarKey, text) != null)
			{
				return true;
			}
			return NeptuneEvo.Chars.Repository.HasCarKeyInAnyKeyRing(player, text);
		}
		catch (Exception ex)
		{
			Log.Write("canAccessByNumber Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool CanAccessVehicleByKeysOrOwner(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData)
	{
		if (vehicleData == null || !player.IsCharacterData())
		{
			return false;
		}
		if (!string.IsNullOrEmpty(vehicleData.Number) && canAccessByNumber(player, vehicleData.Number))
		{
			return true;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return vehicleData.OwnerUuid == characterData.UUID;
		}
		return false;
	}

	public static void onClientEvent(ExtPlayer sender, string eventName)
	{
		try
		{
			SessionData sessionData = sender.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = sender.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(sender))
			{
				return;
			}
			if (!(eventName == "engineCarPressed"))
			{
				if (!(eventName == "lockCarPressed"))
				{
					return;
				}
				if (NAPI.Player.IsPlayerInAnyVehicle(sender) && sender.VehicleSeat == 0)
				{
					ExtVehicle extVehicle = ((sender.Vehicle != null) ? ExtVehicle.FromVehicle(sender.Vehicle) : null);
					if (!(extVehicle == null) && extVehicle.Exists && !IsVehicleDeath(extVehicle))
					{
						ChangeVehicleDoors(sender, extVehicle);
					}
				}
				else
				{
					ExtVehicle nearestVehicle = getNearestVehicle(sender, 5);
					if (nearestVehicle != null && !IsVehicleDeath(nearestVehicle))
					{
						ChangeVehicleDoors(sender, nearestVehicle);
					}
				}
			}
			else
			{
				if (!NAPI.Player.IsPlayerInAnyVehicle(sender))
				{
					return;
				}
				if (sender.VehicleSeat != 0)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeDriver), 3000);
					return;
				}
				ExtVehicle extVehicle2 = ((sender.Vehicle != null) ? ExtVehicle.FromVehicle(sender.Vehicle) : null);
				if (extVehicle2 == null || !extVehicle2.Exists || IsVehicleDeath(extVehicle2))
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle2.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				if (vehicleLocalData.Petrol <= 0)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGasVeh), 3000);
					return;
				}
				switch (vehicleLocalData.Access)
				{
				case VehicleAccess.Hotel:
					if (vehicleLocalData.Owner != sender && characterData.AdminLVL < 3)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					break;
				case VehicleAccess.School:
					if (vehicleLocalData.WorkDriver != characterData.UUID && characterData.AdminLVL < 3)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					break;
				case VehicleAccess.Rent:
					if (vehicleLocalData.WorkDriver != characterData.UUID && characterData.AdminLVL < 3)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					break;
				case VehicleAccess.Work:
					if (vehicleLocalData.WorkDriver != characterData.UUID && characterData.AdminLVL < 3)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					break;
				case VehicleAccess.Fraction:
				{
					int fractionId = sender.GetFractionId();
					if (fractionId != vehicleLocalData.Fraction && characterData.AdminLVL < 5)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[fractionId] == FractionsType.Gov)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
						return;
					}
					break;
				}
				case VehicleAccess.Organization:
				case VehicleAccess.OrganizationGarage:
				{
					OrganizationMemberData organizationMemberData = sender.GetOrganizationMemberData();
					if (organizationMemberData == null)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					if (organizationMemberData.Id != vehicleLocalData.Fraction && characterData.AdminLVL < 5)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					if (vehicleLocalData.MinRank > organizationMemberData.Rank)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						return;
					}
					if (vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
					{
						NeptuneEvo.Organizations.Manager.GetVehicleFromGarage(sender, extVehicle2, organizationMemberData.Id);
					}
					break;
				}
				case VehicleAccess.Personal:
				{
					string numberPlate = extVehicle2.NumberPlate;
					if (!canAccessByNumber(sender, numberPlate) && characterData.AdminLVL < 3)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(numberPlate);
					if (vehicleToNumber == null || vehicleToNumber.Health == 0)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
						return;
					}
					break;
				}
				case VehicleAccess.Garage:
				{
					if (characterData.InsideGarageID == -1)
					{
						return;
					}
					string numberPlate = extVehicle2.NumberPlate;
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(numberPlate);
					if (vehicleToNumber == null || vehicleToNumber.Health == 0)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
						return;
					}
					Garage garage = GarageManager.Garages[characterData.InsideGarageID];
					characterData.InsideGarageID = -1;
					if (garage.Type != -1 && garage.Type != 6)
					{
						garage.UpdateCarSlot(vehicleToNumber.SqlId);
					}
					VehicleLocalData vehicleLocalData2 = extVehicle2.GetVehicleLocalData();
					if (vehicleLocalData2 != null)
					{
						vehicleLocalData2.Access = VehicleAccess.Personal;
					}
					TeleportDetectMonitor.ChangeDimensionArmed(sender);
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle2, garage.Position, garage.Rotation, 0u);
					ApplyCustomization(extVehicle2);
					break;
				}
				case VehicleAccess.Admin:
					if (characterData.AdminLVL == 0)
					{
						Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					break;
				}
				if (VehicleStreaming.GetEngineState(extVehicle2))
				{
					VehicleStreaming.SetEngineState(extVehicle2, status: false);
					Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehEngineON), 3000);
					Commands.RPChat("sme", sender, "заглушил" + (characterData.Gender ? "" : "а") + " транспортное средство");
				}
				else
				{
					VehicleStreaming.SetEngineState(extVehicle2, status: true);
					Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehEngineOFF), 3000);
					Commands.RPChat("sme", sender, "завел" + (characterData.Gender ? "" : "а") + " транспортное средство");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onClientEvent Exception: " + ex.ToString());
		}
	}

	private static bool HasReliableVehicleDeathSignal(ExtVehicle vehicle, VehicleLocalData vehicleLocalData)
	{
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (vehicleLocalData.Occupants != null)
		{
			foreach (ExtPlayer occupant in vehicleLocalData.Occupants)
			{
				if (occupant != null && occupant.Exists)
				{
					return true;
				}
			}
		}
		if (vehicleLocalData.AttachToPlayer != null)
		{
			return vehicleLocalData.AttachToPlayer.Exists;
		}
		return false;
	}

	[ServerEvent(Event.VehicleDeath)]
	public void OnRageVehicleDeath(Vehicle vehicle)
	{
		try
		{
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					vehicleLocalData.IsDeath = true;
				}
				Event_vehicleDeath(extVehicle);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnRageVehicleDeath Exception: {arg}");
		}
	}

	public static bool IsVehicleDeath(ExtVehicle vehicle)
	{
		if (vehicle == null || !vehicle.Exists)
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (vehicleLocalData.IsDeath)
		{
			Event_vehicleDeath(vehicle);
			return true;
		}
		if (vehicle.Health < 1f && HasReliableVehicleDeathSignal(vehicle, vehicleLocalData))
		{
			Event_vehicleDeath(vehicle);
			return true;
		}
		return false;
	}

	public static void Event_vehicleDeath(ExtVehicle vehicle, bool isTicket = false)
	{
		try
		{
			if (vehicle == null || VehicleStreaming.VehiclesDelele.Contains(vehicle))
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || (!(vehicle.Health < 1f) && !vehicleLocalData.IsDeath))
			{
				return;
			}
			GameLog.AddInfo("(Death) vehicle(" + vehicle.NumberPlate + ")");
			MaterialCargoStore.DestroyCargo(vehicle);
			if (vehicleLocalData.AttachToPlayer != null)
			{
				ExtPlayer attachToPlayer = vehicleLocalData.AttachToPlayer;
				Selecting.ForceDetachFromTrunk(attachToPlayer, vehicle, placeAtTrunk: false, clientIsDeath: false, "vehicleDeath");
				if (attachToPlayer != null && attachToPlayer.Exists && attachToPlayer.IsCharacterData())
				{
					AnticheatTac.SetPlayerArmor(attachToPlayer, 0);
					NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(attachToPlayer, persistSql: false, notifyClient: true);
					AnticheatTac.SetPlayerHealth(attachToPlayer, 0);
				}
			}
			switch (vehicleLocalData.Access)
			{
			case VehicleAccess.Fraction:
			{
				bool flag = NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle);
				NeptuneEvo.Fractions.SupplyCombat.Repository.ClearOnVehicleDeath(vehicle);
				if (!flag && !vehicleLocalData.CanMats && !vehicleLocalData.CanMedKits)
				{
					string fracInv = GetVehicleToInventory(vehicle.NumberPlate);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveAllAsync(fracInv).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_vehicleDeath", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4349) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Vehicle SetDefaultTask admit rejected");
					}
				}
				if (!isTicket && !flag)
				{
					Admin.RespawnFractionCar(vehicle, isEvacuation: true);
				}
				break;
			}
			case VehicleAccess.Admin:
			case VehicleAccess.Rent:
			case VehicleAccess.Work:
			case VehicleAccess.AutoRoom:
			case VehicleAccess.DeliveryGang:
			case VehicleAccess.DeliveryMafia:
			case VehicleAccess.DeliveryBike:
			case VehicleAccess.School:
			case VehicleAccess.Event:
			{
				string deathInv = GetVehicleToInventory(vehicle.NumberPlate);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveAllAsync(deathInv).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_vehicleDeath", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4373) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Vehicle SetDefaultTask admit rejected");
				}
				if (!isTicket)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
				break;
			}
			case VehicleAccess.Casino:
				LuckyWheel.SpawnPrizeVehicle();
				break;
			case VehicleAccess.Garage:
			case VehicleAccess.Personal:
			{
				if (isTicket)
				{
					break;
				}
				string numberPlate = vehicle.NumberPlate;
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(numberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.Position = null;
					SetPersonalVehicleHealth(vehicleToNumber, 0);
					if (!IsAirCarModel(vehicleToNumber.Model))
					{
						((vehicleToNumber.OwnerUuid > 0) ? HouseManager.GetOwnedHouses(vehicleToNumber.OwnerUuid).FirstOrDefault() : null)?.GetGarageData()?.DeleteCar(numberPlate);
						if (vehicle != null && vehicle.Exists)
						{
							WarpOccupantsOutAndDelete(vehicle);
						}
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleToNumber.OwnerUuid);
						if (playerByUUID != null)
						{
							Notify.Send(playerByUUID, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
						}
						break;
					}
					ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(vehicleToNumber.OwnerUuid);
					if (playerByUUID2 != null)
					{
						Notify.Send(playerByUUID2, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
					}
				}
				WarpOccupantsOutAndDelete(vehicle);
				break;
			}
			case VehicleAccess.Hotel:
			{
				CharacterData characterData = vehicleLocalData.Owner.GetCharacterData();
				SessionData sessionData = vehicleLocalData.Owner.GetSessionData();
				if (sessionData != null && characterData != null && sessionData.HotelData != null && sessionData.HotelData.Car == vehicle)
				{
					sessionData.HotelData.Car = null;
				}
				string hotelInv = GetVehicleToInventory(vehicle.NumberPlate);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveAllAsync(hotelInv).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Event_vehicleDeath", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4457) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Vehicle SetDefaultTask admit rejected");
				}
				if (!isTicket)
				{
					VehicleStreaming.DeleteVehicle(vehicle);
				}
				break;
			}
			case VehicleAccess.Organization:
			case VehicleAccess.OrganizationGarage:
			case VehicleAccess.Tank:
			case VehicleAccess.VZH:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_vehicleDeath Exception: " + ex.ToString());
		}
	}

	public static string GenerateNumber()
	{
		string text;
		do
		{
			text = "";
			text += (char)ThreadSafeRandom.Next(65, 90);
			for (int i = 0; i < 3; i++)
			{
				text += (char)ThreadSafeRandom.Next(48, 57);
			}
			text += (char)ThreadSafeRandom.Next(65, 90);
		}
		while (VehicleNumbers.Contains(text));
		return text;
	}

	public static string GenerateNumber(VehicleAccess vehicleAccess, string prifix)
	{
		string text;
		ConcurrentDictionary<string, ExtVehicle> value;
		do
		{
			text = prifix;
			for (int i = 0; i < 4; i++)
			{
				text += (char)ThreadSafeRandom.Next(48, 57);
			}
		}
		while (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(vehicleAccess, out value) && value.ContainsKey(text));
		return text;
	}

	public static void CleanupRentCarCooldowns(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				RentCarCooldowns.Remove(characterData.UUID);
			}
		}
	}

	public static void CleanupRentCarCooldownsForUuid(int uuid)
	{
		RentCarCooldowns.Remove(uuid);
	}

	[Command("opensellcarmenu")]
	public static void OpenSellCarMenu1(ExtPlayer player)
	{
		try
		{
			if (player.GetAccountData() == null || player.GetCharacterData() == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			List<string> vehiclesCarAndAirNumberToPlayer = GetVehiclesCarAndAirNumberToPlayer(player.GetCharacterData()?.UUID ?? 0);
			if (vehiclesCarAndAirNumberToPlayer.Count == 0)
			{
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCar), 3000);
				return;
			}
			List<object> list = new List<object>();
			foreach (string item3 in vehiclesCarAndAirNumberToPlayer)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(item3);
				if (vehicleToNumber != null)
				{
					BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleToNumber.Model ?? "");
					string name = vehInfoData?.name ?? vehicleToNumber.Model;
					string fuel = vehInfoData?.fuel ?? "Regular";
					bool flag = IsVehicleLockedForPlayer(player, vehicleToNumber);
					list.Add(new
					{
						Model = vehicleToNumber.Model,
						Name = name,
						Number = item3,
						Fuel = fuel,
						Type = "Personal",
						Time = "",
						HasTickets = Ticket.IsVehicleTickets(item3),
						IsImpounded = (flag && vehicleToNumber.Impounded),
						IsLocked = flag,
						LockReason = (flag ? GetVehicleLockReasonCode(player, vehicleToNumber) : null)
					});
				}
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
				if (organizationData != null)
				{
					foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in organizationData.Vehicles)
					{
						string model = vehicle.Value.model;
						ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, vehicle.Key);
						if (NeptuneEvo.Table.Repository.GetVehicles(organizationMemberData.Rank, model, vehicle.Key, vehicle.Value.rank, Ticket.IsVehicleTickets(vehicle.Key, VehicleTicketType.Organization), vehicleToNumber2 == null) != null)
						{
							BusinessManager.VehInfoData vehInfoData2 = BusinessManager.GetVehInfoData(model);
							string value = vehInfoData2?.name ?? model;
							string value2 = vehInfoData2?.fuel ?? "Regular";
							Dictionary<string, object> item = new Dictionary<string, object>
							{
								{ "Model", model },
								{ "Name", value },
								{ "Number", vehicle.Key },
								{
									"Rank",
									vehicle.Value.rank
								},
								{ "Fuel", value2 },
								{ "Type", "Family" },
								{ "Time", "" },
								{
									"HasTickets",
									Ticket.IsVehicleTickets(vehicle.Key, VehicleTicketType.Organization)
								}
							};
							list.Add(item);
						}
					}
				}
			}
			RentData rentData = sessionData.RentData;
			if (rentData != null)
			{
				BusinessManager.VehInfoData vehInfoData3 = BusinessManager.GetVehInfoData(rentData.Model ?? "");
				string name2 = vehInfoData3?.name ?? rentData.Model;
				string fuel2 = vehInfoData3?.fuel ?? "Regular";
				var item2 = new
				{
					Model = rentData.Model,
					Name = name2,
					Number = rentData.Number,
					Fuel = fuel2,
					Type = "Rent",
					Time = rentData.Date.ToString("HH:mm"),
					HasTickets = false
				};
				list.Add(item2);
			}
			int activePersonalVehiclesCount = GarageManager.GetActivePersonalVehiclesCount(player);
			int parkingCallLimit = GarageManager.GetParkingCallLimit(player);
			string a = JsonConvert.SerializeObject(new
			{
				vehicles = list,
				activeSlots = activePersonalVehiclesCount,
				maxSlots = parkingCallLimit
			});
			ClientEvents.client_open_parking(player, a);
		}
		catch (Exception ex)
		{
			Log.Write("OpenSellCarMenu1 Exception: " + ex.ToString());
		}
	}

	public static void WarpOccupantsOutAndDelete(ExtVehicle vehicle)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				WarpOccupantsOutAndDelete(vehicle);
			}, "WarpOccupantsOutAndDelete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4665);
			return;
		}
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			PruneDeadOccupants(vehicle);
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData?.Occupants != null)
			{
				foreach (ExtPlayer item in vehicleLocalData.Occupants.ToList())
				{
					try
					{
						if (item != null && item.Exists && item.IsInVehicle)
						{
							item.WarpOutOfVehicle();
						}
					}
					catch
					{
					}
				}
				vehicleLocalData.Occupants.Clear();
			}
			try
			{
				ExtPlayer extPlayer = ExtPlayer.FromEntity(NAPI.Vehicle.GetVehicleDriver(vehicle));
				if (extPlayer != null && extPlayer.Exists)
				{
					extPlayer.WarpOutOfVehicle();
				}
			}
			catch
			{
			}
			VehicleStreaming.DeleteVehicle(vehicle);
		}
		catch (Exception arg)
		{
			Log.Write($"WarpOccupantsOutAndDelete Exception: {arg}");
		}
	}

	public static void SafeSetIntoVehicle(ExtPlayer player, ExtVehicle vehicle, int serverSeat = 0)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData() && !(vehicle == null) && vehicle.Exists)
			{
				if (vehicle.Locked)
				{
					VehicleStreaming.SetLockStatus(vehicle, status: false);
				}
				TeleportDetectMonitor.ArmServerTeleport(player);
				if (UpdateData.GetPlayerDimension(player) != vehicle.Dimension)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(player, vehicle.Dimension);
				}
				ClientEvents.setIntoVehicle(player, vehicle, serverSeat - 1);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SafeSetIntoVehicle Exception: {arg}");
		}
	}

	private static void PutPlayerInSpawnedPersonalVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		if (player == null || vehicle == null || !vehicle.Exists)
		{
			return;
		}
		ushort vehicleId = vehicle.Id;
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		Timers.StartOnce(350, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && !(vehicle == null) && vehicle.Exists && vehicle.Id == vehicleId)
					{
						SafeSetIntoVehicle(player2, vehicle);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"PutPlayerInSpawnedPersonalVehicle Exception: {arg}");
				}
			}, "PutPlayerInSpawnedPersonalVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4742);
		}, isnapitask: true, "PutPlayerInSpawnedPersonalVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4740);
	}

	public static void SpawnCarPersonalMechanic(ExtPlayer player, string number, House house, Garage garage)
	{
		RentCarCooldown cooldown;
		Vector3 spawnPos;
		Vector3 spawnRot;
		int mechanicPlayerId;
		int mechanicGeneration;
		try
		{
			if (player == null || house == null || garage == null || player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны выйти из машины", 3000);
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(number);
			if (vehicleToNumber == null || IsAirCarModel(vehicleToNumber.Model))
			{
				return;
			}
			if (!house.PersonalMechanic || !house.CanUsePersonalMechanic(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicNotAvailable), 3000);
			}
			else
			{
				if (vehicleToNumber.OwnerUuid != characterData.UUID)
				{
					return;
				}
				if (vehicleToNumber.HomeId != house.ID || !garage.IsCarNumber(vehicleToNumber.SqlId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicNotInGarage), 3000);
					return;
				}
				if (Ticket.IsVehicleTickets(vehicleToNumber.SqlId) || vehicleToNumber.Impounded)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина " + vehicleToNumber.Model + " (" + number + ") была отогнана на штрафстоянку", 3000);
					return;
				}
				if (IsPersonalVehicleDestroyed(vehicleToNumber))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
					return;
				}
				if (!IsVehicleCallable(player, vehicleToNumber))
				{
					DataName vehicleLockReason = GetVehicleLockReason(player, vehicleToNumber);
					string msg = ((vehicleLockReason == DataName.VehicleLockPremiumLimit) ? LangFunc.GetText(LangType.Ru, vehicleLockReason, GarageManager.GetParkingCallLimit(player)) : LangFunc.GetText(LangType.Ru, vehicleLockReason));
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
					return;
				}
				if (!RentCarCooldowns.TryGetValue(characterData.UUID, out cooldown))
				{
					cooldown = new RentCarCooldown();
					RentCarCooldowns[characterData.UUID] = cooldown;
				}
				if (cooldown.LastCallTime != DateTime.MinValue && (DateTime.Now - cooldown.LastCallTime).TotalMinutes >= 3.0)
				{
					cooldown.CallCount = 0;
				}
				ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
				if (vehicleToNumber2 != null)
				{
					VehicleLocalData vehicleLocalData = vehicleToNumber2.GetVehicleLocalData();
					if (vehicleLocalData != null && vehicleLocalData.Occupants.Count > 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Невозможно вызвать машину. В ней уже кто-то находится."), 3000);
						return;
					}
					WarpOccupantsOutAndDelete(vehicleToNumber2);
				}
				int parkingCallLimit = GarageManager.GetParkingCallLimit(player);
				int activePersonalVehiclesCount = GarageManager.GetActivePersonalVehiclesCount(player);
				bool flag = vehicleToNumber2 != null;
				if (!flag && activePersonalVehiclesCount >= parkingCallLimit)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText($"Достигнут лимит вызова ({activePersonalVehiclesCount}/{parkingCallLimit}). Сначала уберите одну из машин."), 3000);
					return;
				}
				if (cooldown.CallCount >= 5)
				{
					double num = 3.0 - (DateTime.Now - cooldown.LastCallTime).TotalMinutes;
					if (num > 0.0)
					{
						int num2 = (int)num;
						int num3 = (int)((num - (double)num2) * 60.0);
						string text = ((num2 > 0) ? $"{num2} мин. {num3} сек." : $"{num3} сек.");
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Слишком частые вызовы. Подождите " + text + "."), 3000);
						return;
					}
				}
				spawnPos = player.Position.Add(new Vector3(0f, 1.5f, 0f));
				spawnRot = player.Rotation;
				int num4 = (flag ? 350 : 0);
				mechanicPlayerId = player.Value;
				mechanicGeneration = player.SessionData?.SessionGeneration ?? 0;
				if (num4 > 0)
				{
					Timers.StartOnce(num4, SpawnPersonalMechanic, isnapitask: true, "SpawnCarPersonalMechanic", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4905);
				}
				else
				{
					SpawnPersonalMechanic();
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SpawnCarPersonalMechanic Exception: {arg}");
		}
		void SpawnPersonalMechanic()
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(mechanicPlayerId, mechanicGeneration, out ExtPlayer player2))
					{
						garage.DeleteCar(number);
						garage.SpawnCarAtPosition(number, spawnPos, spawnRot);
						cooldown.CallCount++;
						cooldown.LastCallTime = DateTime.Now;
						Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicSpawnSuccess), 3000);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"SpawnCarPersonalMechanic settle Exception: {arg2}");
				}
			}, "SpawnCarPersonalMechanic", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 4883);
		}
	}

	public static void SpawnCarParkingPersonal(ExtPlayer player, string number)
	{
		RentCarCooldown cooldown;
		House house;
		Garage garage;
		NeptuneEvo.VehicleData.Models.VehicleData parkedVehicleData;
		Vector3 spawnPosition2;
		Vector3 spawnRotation;
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = GetVehicleToNumber(number);
			if (vehicleToNumber == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!IsVehicleCallable(player, vehicleToNumber))
			{
				DataName vehicleLockReason = GetVehicleLockReason(player, vehicleToNumber);
				string msg = ((vehicleLockReason == DataName.VehicleLockPremiumLimit) ? LangFunc.GetText(LangType.Ru, vehicleLockReason, GarageManager.GetParkingCallLimit(player)) : LangFunc.GetText(LangType.Ru, vehicleLockReason));
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
				return;
			}
			if (IsAirCarModel(vehicleToNumber.Model))
			{
				if (!AirAutoRoom.IsPlayerNearAirSpawn(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehicleAirSpawnAtHeliport), 5000);
					return;
				}
				ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
				if (vehicleToNumber2 != null)
				{
					VehicleLocalData vehicleLocalData = vehicleToNumber2.GetVehicleLocalData();
					if (vehicleLocalData != null && vehicleLocalData.Occupants.Count > 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Невозможно вызвать машину. В ней уже кто-то находится."), 3000);
						return;
					}
					WarpOccupantsOutAndDelete(vehicleToNumber2);
				}
				(Vector3, Vector3) spawnPosition = AirAutoRoom.GetSpawnPosition();
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber.Model), spawnPosition.Item1, spawnPosition.Item2.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleToNumber.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleToNumber.Dirt);
				if (extVehicle != null)
				{
					ApplyCustomization(extVehicle);
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Воздушный транспорт доставлен на площадку.", 3000);
				return;
			}
			player.GetSessionData();
			if (!RentCarCooldowns.TryGetValue(characterData.UUID, out cooldown))
			{
				cooldown = new RentCarCooldown();
				RentCarCooldowns[characterData.UUID] = cooldown;
			}
			if (cooldown.LastCallTime != DateTime.MinValue && (DateTime.Now - cooldown.LastCallTime).TotalMinutes >= 3.0)
			{
				cooldown.CallCount = 0;
			}
			house = HouseManager.ResolveHouseForVehicle(vehicleToNumber, player);
			garage = null;
			if (house != null && GarageManager.Garages.ContainsKey(house.GarageID))
			{
				garage = house.GetGarageData();
			}
			ExtVehicle vehicleToNumber3 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (vehicleToNumber3 != null)
			{
				VehicleLocalData vehicleLocalData2 = vehicleToNumber3.GetVehicleLocalData();
				if (vehicleLocalData2 != null && vehicleLocalData2.Occupants.Count > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Невозможно вызвать машину. В ней уже кто-то находится."), 3000);
					return;
				}
				WarpOccupantsOutAndDelete(vehicleToNumber3);
			}
			int parkingCallLimit = GarageManager.GetParkingCallLimit(player);
			int activePersonalVehiclesCount = GarageManager.GetActivePersonalVehiclesCount(player);
			bool flag = vehicleToNumber3 != null;
			if (!flag && activePersonalVehiclesCount >= parkingCallLimit)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText($"Достигнут лимит вызова ({activePersonalVehiclesCount}/{parkingCallLimit}). Сначала уберите одну из машин."), 3000);
				return;
			}
			float num = ((garage != null) ? Vector3.Distance(player.Position, garage.Position) : float.MaxValue);
			if (garage != null && num <= 10f)
			{
				foreach (string item in (house != null) ? GetVehiclesForHouse(house.ID, new int[1] { characterData.UUID }) : GetVehiclesCarNumberToPlayer(characterData.UUID))
				{
					ExtVehicle vehicleToNumber4 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, item);
					if (vehicleToNumber4 != null && vehicleToNumber4.Exists && Vector3.Distance(vehicleToNumber4.Position, garage.Position) <= 20f)
					{
						WarpOccupantsOutAndDelete(vehicleToNumber4);
					}
				}
				if (flag)
				{
					Timers.StartOnce(350, () =>
					{
						Trigger.SetMainTask(SpawnAtGarage, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5100);
					}, isnapitask: true, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5100);
				}
				else
				{
					SpawnAtGarage();
				}
				return;
			}
			if (cooldown.CallCount >= 5)
			{
				double num2 = 3.0 - (DateTime.Now - cooldown.LastCallTime).TotalMinutes;
				if (num2 > 0.0)
				{
					int num3 = (int)num2;
					int num4 = (int)((num2 - (double)num3) * 60.0);
					string text = ((num3 > 0) ? $"{num3} мин. {num4} сек." : $"{num4} сек.");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Слишком частые вызовы. Подождите " + text + "."), 3000);
					return;
				}
			}
			ParkingZoneData closestParkingBot = Rentcar.GetClosestParkingBot(player.Position);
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
			if (closestParkingBot == null || closestParkingBot.SpawnPositions == null || closestParkingBot.SpawnPositions.Length == 0)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("Нет доступных позиций для спавна"), ServerTime.NowMsk);
				return;
			}
			SpawnPositionData spawnPositionData = Rentcar.TakeNextSpawnPosition(closestParkingBot);
			if (spawnPositionData == null)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999995, LangFunc.GetText("Нет доступных позиций для спавна"), ServerTime.NowMsk);
				return;
			}
			parkedVehicleData = GetVehicleToNumber(number);
			if (parkedVehicleData == null || IsPersonalVehicleDestroyed(parkedVehicleData))
			{
				return;
			}
			spawnPosition2 = Rentcar.GetParkingSpawnPosition(spawnPositionData);
			spawnRotation = spawnPositionData.Rotation;
			int num5 = (flag ? 350 : 0);
			if (num5 > 0)
			{
				Timers.StartOnce(num5, () =>
				{
					Trigger.SetMainTask(SpawnAtParking, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5205);
				}, isnapitask: true, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5205);
			}
			else
			{
				SpawnAtParking();
			}
		}
		catch (Exception ex)
		{
			Log.Write("SpawnCarParkingPersonal Exception: " + ex.ToString());
		}
		void SpawnAtGarage()
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber5 = GetVehicleToNumber(number);
			if (vehicleToNumber5 != null && !IsPersonalVehicleDestroyed(vehicleToNumber5))
			{
				ExtVehicle vehicleSpawn = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber5.Model), garage.Position, garage.Rotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleToNumber5.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleToNumber5.Dirt);
				if (vehicleSpawn == null || !vehicleSpawn.Exists)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Не удалось пригнать машину к гаражу"), 3000);
				}
				else
				{
					ApplyCustomization(vehicleSpawn);
					PutPlayerInSpawnedPersonalVehicle(player, vehicleSpawn);
					cooldown.CallCount++;
					cooldown.LastCallTime = DateTime.Now;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали к гаражу"), 3000);
					Timers.StartOnce(60000, () =>
					{
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (vehicleSpawn != null && vehicleSpawn.Exists)
								{
									VehicleLocalData vehicleLocalData3 = vehicleSpawn.GetVehicleLocalData();
									if (vehicleLocalData3 != null && vehicleLocalData3.Occupants.Count == 0 && Vector3.Distance(vehicleSpawn.Position, garage.Position) <= 25f)
									{
										string numberPlate = vehicleLocalData3.NumberPlate;
										WarpOccupantsOutAndDelete(vehicleSpawn);
										NeptuneEvo.VehicleData.LocalData.Repository.Delete(VehicleAccess.Personal, numberPlate);
									}
								}
							}
							catch (Exception ex2)
							{
								Log.Write("Garage vehicle timeout Exception: " + ex2.ToString());
							}
						}, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5072);
					}, isnapitask: true, "SpawnCarParkingPersonal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.cs", 5070);
				}
			}
		}
		void SpawnAtParking()
		{
			ExtVehicle extVehicle2 = null;
			if (house == null)
			{
				extVehicle2 = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(parkedVehicleData.Model), spawnPosition2, spawnRotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, parkedVehicleData.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, parkedVehicleData.Dirt);
				if (extVehicle2 == null || !extVehicle2.Exists)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Не удалось пригнать машину на парковку"), 3000);
					return;
				}
				ApplyCustomization(extVehicle2);
			}
			else
			{
				if (garage != null)
				{
					garage.SpawnCarAtPosition(number, spawnPosition2, spawnRotation);
				}
				extVehicle2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
				if (extVehicle2 == null || !extVehicle2.Exists)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText("Не удалось пригнать машину на парковку"), 3000);
					return;
				}
			}
			Rentcar.MarkParkingSpawn(extVehicle2, spawnPosition2);
			PutPlayerInSpawnedPersonalVehicle(player, extVehicle2);
			cooldown.CallCount++;
			cooldown.LastCallTime = DateTime.Now;
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText("Машину успешно пригнали на парковку"), 3000);
		}
	}

	[CustomEvent("server.spawn.parking.car")]
	public static void CMD_TeleportCarByNumber(ExtPlayer player, string number, string Type)
	{
		if (!InboundArgs.server_spawn_parking_carArgs.TryParse(new object[2] { number, Type }, out var dto, out var _))
		{
			return;
		}
		number = dto.A0;
		Type = dto.A1;
		try
		{
			if (Type == "Family")
			{
				NeptuneEvo.Organizations.Table.Vehicle.Repository.RequestSpawnByNumber(player, number);
				return;
			}
			if (Type == "Personal")
			{
				SpawnCarParkingPersonal(player, number);
			}
			if (Type == "Rent")
			{
				Rentcar.TeleportRentCarToPlayer(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_TeleportCarByNumber Exception: " + ex.ToString());
		}
	}

	private static bool RegisterDeletion(VehicleDeleteRequest request, Guid ticket, out PendingDeletion work, bool armed = true)
	{
		work = new PendingDeletion
		{
			Request = request,
			Ticket = ticket,
			Armed = (armed ? 1 : 0)
		};
		lock (DeletionAdmission)
		{
			if (PendingDeletions.Count >= 256)
			{
				return false;
			}
			PendingDeletions[ticket] = work;
			return true;
		}
	}

	private static async Task RunPendingDeletionAsync(Guid ticket, CancellationToken ct)
	{
		if (!PendingDeletions.TryGetValue(ticket, out PendingDeletion work) || Volatile.Read(in work.Armed) == 0 || Interlocked.CompareExchange(ref work.Running, 1, 0) != 0)
		{
			return;
		}
		try
		{
			if (!work.IdentityConflict)
			{
				await ApplyVehicleDeletionAsync(work.Request, ticket, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await RetireConflictingDeletionAsync(work.Request, ticket, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			PendingDeletions.TryRemove(ticket, out PendingDeletion _);
		}
		catch (VehicleDeletionIdentityConflict)
		{
			work.IdentityConflict = true;
			work.NextAttempt = Environment.TickCount64;
			Log.Write("Vehicle deletion rejected after identity change id=" + work.Request.Id + "; retiring stale cache/fence", nLog.Type.Warn);
		}
		catch (Exception ex)
		{
			int num = Math.Min(1000, ++work.Failures);
			work.NextAttempt = Environment.TickCount64 + ((ex is InvalidOperationException) ? 60000 : RetryBackoff.DelayMs(num, work.Request.SqlId));
			if (num == 1 || num % 12 == 0)
			{
				Log.Write($"Vehicle deletion pending id={work.Request.Id} attempts={num}: {ex}");
			}
		}
		finally
		{
			Interlocked.Exchange(ref work.Running, 0);
		}
	}

	public static void StartVehicleDeletionRetries()
	{
		WorkerLifecycle.Start("VehicleDeletionRetry", async (CancellationToken ct) =>
		{
			while (!ct.IsCancellationRequested)
			{
				foreach (KeyValuePair<Guid, PendingDeletion> pendingDeletion in PendingDeletions)
				{
					ct.ThrowIfCancellationRequested();
					if (Environment.TickCount64 >= pendingDeletion.Value.NextAttempt)
					{
						await RunPendingDeletionAsync(pendingDeletion.Key, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		});
	}

	internal static async Task RemoveOwnedAsync(VehicleDeleteRequest request, CancellationToken ct)
	{
		Guid ticket = await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!Vehicles.TryGetValue(request.Number, out NeptuneEvo.VehicleData.Models.VehicleData value) || value.SqlId != request.SqlId || value.OwnerUuid != request.OwnerUuid || value.Model != request.Model)
			{
				return Guid.NewGuid();
			}
			if (IsVehicleRemovalPending(request.Number, request.SqlId))
			{
				throw new InvalidOperationException("Vehicle deletion is already pending");
			}
			return BeginVehicleRemoval(request.Number, request.SqlId, () =>
			{
			});
		}, ct, "RemoveOwnedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.Deletion.cs", 81).ConfigureAwait(continueOnCapturedContext: false);
		request.Id = ticket.ToString("N");
		if (!RegisterDeletion(request, ticket, out PendingDeletion work))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				CompleteVehicleRemoval(request.Number, request.SqlId, ticket);
			}, "RemoveOwnedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.Deletion.cs", 92).ConfigureAwait(continueOnCapturedContext: false);
			throw new InvalidOperationException("Vehicle deletion queue is full");
		}
		await RunPendingDeletionAsync(ticket, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (work.IdentityConflict)
		{
			throw new VehicleDeletionIdentityConflict();
		}
		if (PendingDeletions.ContainsKey(ticket))
		{
			throw new InvalidOperationException("Vehicle deletion is still pending");
		}
	}

	private static Task RetireConflictingDeletionAsync(VehicleDeleteRequest request, Guid ticket, CancellationToken ct)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Vehicles.TryGetValue(request.Number, out NeptuneEvo.VehicleData.Models.VehicleData data) && data.SqlId == request.SqlId && data.OwnerUuid == request.OwnerUuid && data.Model == request.Model)
			{
				RemoveVehicleWorld(data, request.Number);
				MutateVehicleCache(request.Number, request.SqlId, () =>
				{
					UnregisterVehicleIndexes(data);
					Vehicles.TryRemove(request.Number, out NeptuneEvo.VehicleData.Models.VehicleData _);
					UnregisterVehicleMeta(request.Number, request.SqlId, data.OwnerUuid, data.HomeId);
				});
			}
			CompleteVehicleRemoval(request.Number, request.SqlId, ticket);
		}, ct, "RetireConflictingDeletionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.Deletion.cs", 103);
	}

	private static async Task ApplyVehicleDeletionAsync(VehicleDeleteRequest request, Guid ticket, CancellationToken ct)
	{
		await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys("vehicle_" + request.SqlId, "vehicle_" + request.Number), async (CancellationToken token) =>
		{
			bool flag = await DeleteStore.DeleteAsync(request, token).ConfigureAwait(continueOnCapturedContext: false);
			NeptuneEvo.Chars.Repository.ClearDeletedBagProjection("vehicle_" + request.SqlId);
			if (flag)
			{
				NeptuneEvo.Chars.Repository.ClearDeletedBagProjection("vehicle_" + request.Number);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Vehicles.TryGetValue(request.Number, out NeptuneEvo.VehicleData.Models.VehicleData data) && data.SqlId == request.SqlId && data.OwnerUuid == request.OwnerUuid && data.Model == request.Model)
				{
					RemoveVehicleWorld(data, request.Number);
					MutateVehicleCache(request.Number, request.SqlId, () =>
					{
						UnregisterVehicleIndexes(data);
						Vehicles.TryRemove(request.Number, out NeptuneEvo.VehicleData.Models.VehicleData _);
						UnregisterVehicleMeta(request.Number, request.SqlId, data.OwnerUuid, data.HomeId);
					});
				}
				CompleteVehicleRemoval(request.Number, request.SqlId, ticket);
			}, "ApplyVehicleDeletionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Vehicle.Deletion.cs", 129).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, ct, request.Id).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void EnsureVehicleLoaded(string number)
	{
		if (!string.IsNullOrEmpty(number))
		{
			if (Vehicles.ContainsKey(number))
			{
				TouchVehicleCache(number);
			}
			else if (!LazyVehicles || VehicleNumbers.Contains(number) || VehiclesMeta.ContainsKey(number))
			{
				EnsureVehicleLoadedAsync(number);
			}
		}
	}

	public static Task EnsureVehicleLoadedAsync(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return Task.CompletedTask;
		}
		if (Vehicles.ContainsKey(number))
		{
			TouchVehicleCache(number);
			return Task.CompletedTask;
		}
		if (LazyVehicles && !VehicleNumbers.Contains(number) && !VehiclesMeta.ContainsKey(number))
		{
			return Task.CompletedTask;
		}
		return VehicleLoadFlights.RunAsync(number, () => StartVehicleLoadFlight(number));
	}

	private static Task<bool> StartVehicleLoadFlight(string number)
	{
		return LoadVehicleAsync(number, null);
	}

	public static void EnsureVehicleLoadedBySqlId(int autoId)
	{
		if (autoId > 0)
		{
			if (VehiclesSqlIdToNumber.TryGetValue(autoId, out string value))
			{
				EnsureVehicleLoaded(value);
			}
			else if (LazyVehicles)
			{
				EnsureVehicleLoadedBySqlIdAsync(autoId);
			}
		}
	}

	public static Task EnsureVehicleLoadedBySqlIdAsync(int autoId)
	{
		if (autoId <= 0)
		{
			return Task.CompletedTask;
		}
		if (VehiclesSqlIdToNumber.TryGetValue(autoId, out string value))
		{
			return EnsureVehicleLoadedAsync(value);
		}
		if (!LazyVehicles)
		{
			return Task.CompletedTask;
		}
		return VehicleSqlIdLoadFlights.RunAsync(autoId, () => LoadVehicleAsync(null, autoId));
	}

	private static Task<bool> LoadVehicleAsync(string? number, int? autoId)
	{
		PublicationFence<string>.Lease loadLease = VehicleLoadFence.Begin(VehicleLoadKeys(number, autoId.GetValueOrDefault()));
		return Task.Run(async () =>
		{
			using PublicationFence<string>.Lease publication = loadLease;
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(Admin.LifetimeToken);
			bool entered = false;
			try
			{
				if (IsVehicleRemovalPending(number, autoId.GetValueOrDefault()))
				{
					return false;
				}
				await VehicleLoadGate.WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				entered = true;
				string text = number;
				if (autoId.HasValue && VehiclesSqlIdToNumber.TryGetValue(autoId.Value, out string value))
				{
					text = value;
				}
				if (text != null && Vehicles.TryGetValue(text, out NeptuneEvo.VehicleData.Models.VehicleData value2) && (!autoId.HasValue || value2.SqlId == autoId.Value))
				{
					TouchVehicleCache(text);
					return true;
				}
				global::Database.Vehicles row;
				ResourceVehicleCargo cargo;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					row = await AsyncExtensions.FirstOrDefaultAsync(autoId.HasValue ? db.Vehicles.Where((global::Database.Vehicles v) => v.AutoId == ((int?)autoId).Value) : db.Vehicles.Where((global::Database.Vehicles v) => v.Number == number), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (row == null)
					{
						return false;
					}
					cargo = await AsyncExtensions.FirstOrDefaultAsync(db.ResourceVehicleCargo.Where((ResourceVehicleCargo c) => c.AutoId == row.AutoId), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				budget.Token.ThrowIfCancellationRequested();
				NeptuneEvo.VehicleData.Models.VehicleData data = BuildVehicleDataFromRow(row, cargo);
				if (string.IsNullOrEmpty(data.Number))
				{
					return false;
				}
				bool usable = false;
				if (!publication.TryPublish(() =>
				{
					if (!IsVehicleRemovalPending(data.Number, data.SqlId))
					{
						if (Vehicles.TryAdd(data.Number, data))
						{
							RegisterVehicleMeta(ToMeta(data));
						}
						usable = Vehicles.TryGetValue(data.Number, out NeptuneEvo.VehicleData.Models.VehicleData value3) && value3.SqlId == data.SqlId;
					}
				}) || !usable)
				{
					return false;
				}
				TouchVehicleCache(data.Number);
				ScheduleVehicleMainApply(data.Number);
				return true;
			}
			catch (Exception arg)
			{
				Log.Write($"LoadVehicleAsync Exception: {arg}");
				return false;
			}
			finally
			{
				if (entered)
				{
					VehicleLoadGate.Release();
				}
			}
		});
	}

	private static IEnumerable<string> VehicleLoadKeys(string? number, int sqlId, string? oldNumber = null)
	{
		if (!string.IsNullOrEmpty(number))
		{
			yield return "plate:" + number;
		}
		if (!string.IsNullOrEmpty(oldNumber))
		{
			yield return "plate:" + oldNumber;
		}
		if (sqlId > 0)
		{
			yield return "sql:" + sqlId.ToString(CultureInfo.InvariantCulture);
		}
	}

	private static bool IsVehicleRemovalPending(string? number, int sqlId)
	{
		foreach (string item in VehicleLoadKeys(number, sqlId))
		{
			if (PendingVehicleRemovals.ContainsKey(item))
			{
				return true;
			}
		}
		return false;
	}

	private static void MutateVehicleCache(string number, int sqlId, Action mutation, string? oldNumber = null)
	{
		VehicleLoadFence.Mutate(VehicleLoadKeys(number, sqlId, oldNumber), mutation);
	}

	private static Guid BeginVehicleRemoval(string number, int sqlId, Action mutation)
	{
		Guid ticket = Guid.NewGuid();
		MutateVehicleCache(number, sqlId, () =>
		{
			foreach (string item in VehicleLoadKeys(number, sqlId))
			{
				PendingVehicleRemovals[item] = ticket;
			}
			mutation();
		});
		return ticket;
	}

	private static void CompleteVehicleRemoval(string number, int sqlId, Guid ticket)
	{
		MutateVehicleCache(number, sqlId, () =>
		{
			foreach (string item in VehicleLoadKeys(number, sqlId))
			{
				((ICollection<KeyValuePair<string, Guid>>)PendingVehicleRemovals).Remove(new KeyValuePair<string, Guid>(item, ticket));
			}
		});
	}
}
