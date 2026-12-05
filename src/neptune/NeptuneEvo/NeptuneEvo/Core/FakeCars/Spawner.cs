using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using GTANetworkAPI;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core.FakeCars;

public class Spawner : Script
{
	private static Spawner? _instance;

	private List<FakeCarInfo> _fakeCarsRecords = new List<FakeCarInfo>();

	private Dictionary<FakeCarInfo, Vehicle> _vehicles = new Dictionary<FakeCarInfo, Vehicle>();

	private string? _timer;

	private IEnumerator<KeyValuePair<FakeCarInfo, Vehicle>>? _sweep;

	private long _nextSweepAt;

	private bool _stopped;

	private int _spawnIndex;

	private bool _spawnComplete;

	private bool _loaded;

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.FakeCars.Spawner.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			_instance = this;
			if (!_loaded)
			{
				_loaded = true;
				LoadListFromFile();
				SpawnBatch();
			}
		}
	}

	public static bool BootBatch()
	{
		if (_instance != null)
		{
			return _instance.SpawnBatch();
		}
		return true;
	}

	private void LoadListFromFile()
	{
		using FileStream stream = new FileStream("fakecars.txt", FileMode.OpenOrCreate);
		using StreamReader streamReader = new StreamReader(stream);
		string[] array = streamReader.ReadToEnd().Split(Environment.NewLine);
		foreach (string text in array)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				continue;
			}
			try
			{
				FakeCarInfo fakeCarInfo = NAPI.Util.FromJson<FakeCarInfo>(text);
				if (fakeCarInfo != null)
				{
					_fakeCarsRecords.Add(fakeCarInfo);
				}
			}
			catch (Exception ex)
			{
				NAPI.Util.ConsoleOutput("FakeCarSpawner | Invalid record: " + ex.Message);
			}
		}
	}

	private bool SpawnBatch()
	{
		if (_stopped)
		{
			throw new InvalidOperationException("FakeCars stopped during boot");
		}
		if (_spawnComplete)
		{
			return true;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < 8 && (i == 0 || stopwatch.ElapsedMilliseconds < 2); i++)
		{
			if (_spawnIndex >= _fakeCarsRecords.Count)
			{
				break;
			}
			FakeCarInfo fakeCarInfo = _fakeCarsRecords[_spawnIndex++];
			if (!(fakeCarInfo.Position == null))
			{
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(fakeCarInfo.Model, fakeCarInfo.Position, fakeCarInfo.Rotation, fakeCarInfo.Color1, fakeCarInfo.Color2, fakeCarInfo.PlateNumber ?? "", byte.MaxValue, locked: true);
				if (extVehicle != null)
				{
					_vehicles.Add(fakeCarInfo, extVehicle);
				}
			}
		}
		if (_spawnIndex < _fakeCarsRecords.Count)
		{
			return false;
		}
		_spawnComplete = true;
		_fakeCarsRecords.Clear();
		NAPI.Util.ConsoleOutput($"FakeCarSpawner | {_vehicles.Count} fake cars spawned successfully!");
		if (_timer == null)
		{
			_nextSweepAt = Environment.TickCount64 + 10000;
			_timer = Timers.Start("fakecars.sweep", 50, SweepBatch, isnapitask: true);
		}
		return true;
	}

	private void SweepBatch()
	{
		if (_stopped)
		{
			return;
		}
		if (_sweep == null)
		{
			if (Environment.TickCount64 < _nextSweepAt)
			{
				return;
			}
			_sweep = _vehicles.GetEnumerator();
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < 32; i++)
		{
			if (stopwatch.ElapsedMilliseconds >= 2)
			{
				break;
			}
			if (!_sweep.MoveNext())
			{
				_sweep.Dispose();
				_sweep = null;
				_nextSweepAt = Environment.TickCount64 + 10000;
				break;
			}
			KeyValuePair<FakeCarInfo, Vehicle> current = _sweep.Current;
			try
			{
				FakeCarInfo key = current.Key;
				Vehicle value = current.Value;
				if (value == null || !value.Exists || key.Position == null)
				{
					continue;
				}
				Vector3 position = key.Position;
				Vector3 position2 = value.Position;
				float rotation = key.Rotation;
				float heading = value.Heading;
				if (!(Vector3.Distance(position, position2) > 2f) && !(Math.Abs(heading - rotation) > 2f))
				{
					continue;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(value);
				if (extVehicle != null && extVehicle.Exists)
				{
					VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(extVehicle);
				}
				else
				{
					try
					{
						List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(value);
						if (vehicleOccupants != null)
						{
							foreach (Entity item in vehicleOccupants)
							{
								ExtPlayer extPlayer = ExtPlayer.FromEntity(item);
								if (!(extPlayer == null) && extPlayer.Exists)
								{
									TeleportDetectMonitor.ArmServerTeleport(extPlayer);
								}
							}
						}
					}
					catch
					{
					}
				}
				value.Position = position;
				value.Rotation = new Vector3(0f, 0f, rotation);
				value.Repair();
				if (extVehicle != null && extVehicle.Exists)
				{
					extVehicle.SetSharedData("tyreBurstMask", 0);
					VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle);
				}
			}
			catch (Exception ex)
			{
				NAPI.Util.ConsoleOutput("FakeCarSpawner | Sweep: " + ex.Message);
			}
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void OnResourceStop()
	{
		_stopped = true;
		if (_timer != null)
		{
			Timers.Stop(_timer);
		}
		_timer = null;
		_sweep?.Dispose();
		_sweep = null;
	}

	[Command("dimakrut", Hide = true)]
	private void SavePositionForFakeCars(ExtPlayer player)
	{
		if (!CommandsAccess.CanUseCmd(player, "dimakrut"))
		{
			return;
		}
		if (!NAPI.Player.IsPlayerInAnyVehicle(player))
		{
			player.SendChatMessage("Дима, сядь блять в машину!");
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null)
		{
			return;
		}
		FakeCarInfo value = new FakeCarInfo(extVehicle.Model, extVehicle.Position, extVehicle.Heading, extVehicle.PrimaryColor, extVehicle.SecondaryColor, "WORK");
		using StreamWriter streamWriter = new StreamWriter("fakecars.txt", append: true, Encoding.UTF8);
		streamWriter.WriteLine(JsonConvert.SerializeObject(value));
		streamWriter.Close();
	}
}
