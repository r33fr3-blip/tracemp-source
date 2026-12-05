using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleModel.ChipTuning.Classes;
using NeptuneEvo.VehicleModel.ChipTuning.Configs;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning;

public class Controller : Script
{
	public static readonly ChipTunConfig Config = new ChipTunConfig();

	public static bool LazyChipTuning = true;

	public static ConcurrentDictionary<int, ChipVehicleData> ChipVehicles = new ConcurrentDictionary<int, ChipVehicleData>();

	public static ConcurrentDictionary<int, ChipPlace> ChipPlaces = new ConcurrentDictionary<int, ChipPlace>();

	private static readonly ConcurrentDictionary<int, long> _knownEmpty = new ConcurrentDictionary<int, long>();

	private static readonly ConcurrentDictionary<int, byte> _applyLoadInFlight = new ConcurrentDictionary<int, byte>();

	private static readonly long KnownEmptyTtlTicks = Stopwatch.Frequency * 300;

	private static readonly AsyncSingleFlight<int, ChipVehicleData?> ChipLoads = new AsyncSingleFlight<int, ChipVehicleData>();

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.VehicleModel.ChipTuning.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			return;
		}
		MemoryProbe.Checkpoint("ChipTuning.OnStart.begin");
		if (!LazyChipTuning)
		{
			DataTable dataTable = MySQL.QueryRead("SELECT * FROM `e-dev_chiptuning`");
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Console.WriteLine("ChipTuning database is empty");
			}
			else
			{
				foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
				{
					try
					{
						ChipVehicleData chipVehicleData = RowToChipData(item);
						if (chipVehicleData != null)
						{
							ChipVehicles.TryAdd(chipVehicleData.VehicleId, chipVehicleData);
						}
					}
					catch (Exception ex)
					{
						Console.WriteLine("Error loading chip tuning data: " + ex.Message);
					}
				}
			}
			Console.WriteLine(string.Format("ChipTuning successfully loaded ({0}) [{1}]", ChipVehicles.Count, "Controller"));
		}
		else
		{
			Console.WriteLine("ChipTuning lazy mode [Controller]");
		}
		for (int num = 0; num < Config.Positions.Length; num++)
		{
			try
			{
				ChipPlace chipPlace = new ChipPlace(num, Config.Positions[num]);
				chipPlace.GTAElements();
				ChipPlaces.TryAdd(num, chipPlace);
			}
			catch (Exception ex2)
			{
				Console.WriteLine($"Error creating chip place {num}: {ex2.Message}");
			}
		}
		MemoryProbe.Checkpoint("ChipTuning.OnStart.end");
	}

	[Interaction(ColShapeEnums.ChipTuning, false, false)]
	public void OnInteraction(ExtPlayer player, int id)
	{
		try
		{
			if (ChipPlaces.TryGetValue(id, out ChipPlace value))
			{
				value.Interaction(player);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in chip tuning interaction: " + ex.Message);
		}
	}

	public static void ResyncUi(ExtPlayer player, ChipVehicleData? chipData)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				if (chipData == null)
				{
					chipData = new ChipVehicleData();
				}
				ClientEvents.e_dev_chipTuning_resync(player, EventJson.Of(chipData.Handlings), EventJson.Of(chipData.Controllers));
			}
		}
		catch (Exception)
		{
		}
	}

	public static bool NeedsChipLoad(int vehicleId)
	{
		if (!LazyChipTuning || vehicleId <= 0)
		{
			return false;
		}
		if (ChipVehicles.ContainsKey(vehicleId))
		{
			return false;
		}
		if (_knownEmpty.TryGetValue(vehicleId, out var value) && Stopwatch.GetTimestamp() - value < KnownEmptyTtlTicks)
		{
			return false;
		}
		return true;
	}

	public static void SaveOrCreate(ChipVehicleData chipVehicleData)
	{
		if (chipVehicleData == null || chipVehicleData.VehicleId <= 0)
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				SaveOrCreate(chipVehicleData);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveOrCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 137);
			return;
		}
		try
		{
			using (MySqlCommand mySqlCommand = new MySqlCommand())
			{
				if (!ChipVehicles.ContainsKey(chipVehicleData.VehicleId))
				{
					mySqlCommand.CommandText = "INSERT INTO `e-dev_chiptuning` (`vehicleId`, `handlings`, `controllers`) VALUES(@vehicleId, @handlings, @controllers)";
					ChipVehicles.TryAdd(chipVehicleData.VehicleId, chipVehicleData);
				}
				else
				{
					mySqlCommand.CommandText = "UPDATE `e-dev_chiptuning` SET `handlings`=@handlings, `controllers`=@controllers WHERE `vehicleId`=@vehicleId";
					ChipVehicles[chipVehicleData.VehicleId] = chipVehicleData;
				}
				mySqlCommand.Parameters.AddWithValue("@vehicleId", chipVehicleData.VehicleId);
				mySqlCommand.Parameters.AddWithValue("@handlings", JsonConvert.SerializeObject(chipVehicleData.Handlings));
				mySqlCommand.Parameters.AddWithValue("@controllers", JsonConvert.SerializeObject(chipVehicleData.Controllers));
				MySQL.Query(mySqlCommand);
			}
			_knownEmpty.TryRemove(chipVehicleData.VehicleId, out var _);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error saving chip tuning data: " + ex.Message);
		}
	}

	public static ChipVehicleData? GetChipVehicleData(int vehicleId)
	{
		if (vehicleId <= 0)
		{
			return null;
		}
		if (ChipVehicles.TryGetValue(vehicleId, out ChipVehicleData value))
		{
			return value;
		}
		if (!LazyChipTuning)
		{
			return null;
		}
		if (_knownEmpty.TryGetValue(vehicleId, out var value2) && Stopwatch.GetTimestamp() - value2 < KnownEmptyTtlTicks)
		{
			return null;
		}
		if (Trigger.IsOnMainThread)
		{
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await GetChipVehicleDataAsync(vehicleId).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetChipVehicleData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 195);
			return null;
		}
		return GetChipVehicleDataAsync(vehicleId).GetAwaiter().GetResult();
	}

	public static Task<ChipVehicleData?> GetChipVehicleDataAsync(int vehicleId)
	{
		ChipVehicleData value;
		if (vehicleId <= 0 || !LazyChipTuning)
		{
			return Task.FromResult(ChipVehicles.TryGetValue(vehicleId, out value) ? value : null);
		}
		return ChipLoads.RunAsync(vehicleId, async () =>
		{
			if (ChipVehicles.TryGetValue(vehicleId, out ChipVehicleData value2))
			{
				return value2;
			}
			if (_knownEmpty.TryGetValue(vehicleId, out var value3) && Stopwatch.GetTimestamp() - value3 < KnownEmptyTtlTicks)
			{
				return (ChipVehicleData?)null;
			}
			try
			{
				using MySqlCommand cmd = new MySqlCommand
				{
					CommandText = "SELECT `vehicleId`, `handlings`, `controllers` FROM `e-dev_chiptuning` WHERE `vehicleId`=@vehicleId LIMIT 1"
				};
				cmd.Parameters.AddWithValue("@vehicleId", vehicleId);
				using DataTable dataTable = await MySQL.ReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable.Rows.Count == 0)
				{
					_knownEmpty[vehicleId] = Stopwatch.GetTimestamp();
					return (ChipVehicleData?)null;
				}
				ChipVehicleData chipVehicleData = RowToChipData(dataTable.Rows[0]);
				if (chipVehicleData == null)
				{
					_knownEmpty[vehicleId] = Stopwatch.GetTimestamp();
					return (ChipVehicleData?)null;
				}
				ChipVehicleData orAdd = ChipVehicles.GetOrAdd(chipVehicleData.VehicleId, chipVehicleData);
				_knownEmpty.TryRemove(vehicleId, out var _);
				return orAdd;
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error loading chip tuning data: " + ex.Message);
				return (ChipVehicleData?)null;
			}
		});
	}

	public static void RemoveByVehicleId(int vehicleId)
	{
		try
		{
			ChipVehicles.TryRemove(vehicleId, out ChipVehicleData _);
			_knownEmpty.TryRemove(vehicleId, out var _);
			_applyLoadInFlight.TryRemove(vehicleId, out var _);
			if (Trigger.IsOnMainThread)
			{
				int vid = vehicleId;
				Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					RemoveByVehicleId(vid);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoveByVehicleId", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 257);
				return;
			}
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "DELETE FROM `e-dev_chiptuning` WHERE `vehicleId`=@vehicleId"
			};
			mySqlCommand.Parameters.AddWithValue("@vehicleId", vehicleId);
			MySQL.Query(mySqlCommand);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error removing chip tuning data: " + ex.Message);
		}
	}

	public static void ApplyVehicleData(ExtVehicle vehicle, int vehicleId)
	{
		try
		{
			if (vehicleId <= 0 || vehicle == null || (Trigger.IsOnMainThread && !vehicle.Exists))
			{
				return;
			}
			if (ChipVehicles.TryGetValue(vehicleId, out ChipVehicleData value))
			{
				if (!Trigger.IsOnMainThread)
				{
					ExtVehicle cachedVeh = vehicle;
					ChipVehicleData cachedData = value;
					Trigger.SetMainTask(() =>
					{
						if (!(cachedVeh == null) && cachedVeh.Exists)
						{
							ApplyShared(cachedVeh, cachedData);
						}
					}, "ApplyVehicleData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 292);
				}
				else
				{
					ApplyShared(vehicle, value);
				}
			}
			else
			{
				if (!NeedsChipLoad(vehicleId))
				{
					return;
				}
				if (Trigger.IsOnMainThread)
				{
					ScheduleLazyApply(vehicle, vehicleId);
					return;
				}
				ChipVehicleData chipVehicleData = GetChipVehicleData(vehicleId);
				if (chipVehicleData == null)
				{
					return;
				}
				ExtVehicle applyVeh = vehicle;
				string handlings = JsonConvert.SerializeObject(chipVehicleData.Handlings);
				string controllers = JsonConvert.SerializeObject(chipVehicleData.Controllers);
				Trigger.SetMainTask(() =>
				{
					if (!(applyVeh == null) && applyVeh.Exists)
					{
						applyVeh.SetSharedData("1695009407", handlings);
						applyVeh.SetSharedData("3187124828", controllers);
					}
				}, "ApplyVehicleData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 318);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error applying vehicle data: " + ex.Message);
		}
	}

	private static void ScheduleLazyApply(ExtVehicle vehicle, int vehicleId)
	{
		if (!_applyLoadInFlight.TryAdd(vehicleId, 0))
		{
			return;
		}
		ExtVehicle veh = vehicle;
		int vid = vehicleId;
		Trigger.SetDefaultTask((CancellationToken ct) =>
		{
			try
			{
				ChipVehicleData chipVehicleData = GetChipVehicleData(vid);
				if (chipVehicleData == null || veh == null)
				{
					return Task.CompletedTask;
				}
				string handlings = JsonConvert.SerializeObject(chipVehicleData.Handlings);
				string controllers = JsonConvert.SerializeObject(chipVehicleData.Controllers);
				Trigger.SetMainTask(() =>
				{
					if (!(veh == null) && veh.Exists)
					{
						veh.SetSharedData("1695009407", handlings);
						veh.SetSharedData("3187124828", controllers);
					}
				}, "ScheduleLazyApply", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 348);
			}
			finally
			{
				_applyLoadInFlight.TryRemove(vid, out var _);
			}
			return Task.CompletedTask;
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ScheduleLazyApply", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Controller.cs", 338);
	}

	private static void ApplyShared(ExtVehicle vehicle, ChipVehicleData data)
	{
		vehicle.SetSharedData("1695009407", JsonConvert.SerializeObject(data.Handlings));
		vehicle.SetSharedData("3187124828", JsonConvert.SerializeObject(data.Controllers));
	}

	private static ChipVehicleData? RowToChipData(DataRow? row)
	{
		if (row == null)
		{
			return null;
		}
		return new ChipVehicleData
		{
			VehicleId = Convert.ToInt32(row["vehicleId"]),
			Handlings = (JsonConvert.DeserializeObject<Dictionary<string, decimal>>(row["handlings"]?.ToString() ?? "{}") ?? new Dictionary<string, decimal>()),
			Controllers = (JsonConvert.DeserializeObject<Dictionary<string, bool>>(row["controllers"]?.ToString() ?? "{}") ?? new Dictionary<string, bool>())
		};
	}
}
