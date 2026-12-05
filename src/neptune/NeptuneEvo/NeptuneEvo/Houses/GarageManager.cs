using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class GarageManager : Script
{
	public static readonly nLog Log = new nLog("Houses.GarageManager");

	public static Dictionary<int, Garage> Garages = new Dictionary<int, Garage>();

	public static readonly ConcurrentDictionary<int, Garage> DirtyGarages = new ConcurrentDictionary<int, Garage>();

	public static Dictionary<int, GarageType> GarageTypes = new Dictionary<int, GarageType>
	{
		{
			-1,
			new GarageType(new Vector3(), new List<Vector3>(), new List<Vector3>(), 1)
		},
		{
			0,
			new GarageType(new Vector3(178.9925, -1005.661, -99.5995), new List<Vector3>
			{
				new Vector3(171.0881, -1004.269, -99.41191),
				new Vector3(174.7538, -1004.269, -99.41191)
			}, new List<Vector3>
			{
				new Vector3(-0.1147747, 0.02747092, 183.3471),
				new Vector3(-0.1147747, 0.02747092, 183.3471)
			}, 2, Main.PricesSettings.GaragesPrice[0], isDonate: false, null, "garageLegacy2")
		},
		{
			1,
			new GarageType(new Vector3(206.9094, -999.0917, -100.0), new List<Vector3>
			{
				new Vector3(200.5315, -997.5886, -99.41107),
				new Vector3(196.7847, -997.5886, -99.41107),
				new Vector3(193.0101, -997.5886, -99.41107)
			}, new List<Vector3>
			{
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095)
			}, 3, Main.PricesSettings.GaragesPrice[1], isDonate: false, null, "garageLegacy6")
		},
		{
			2,
			new GarageType(new Vector3(206.9094, -999.0917, -100.0), new List<Vector3>
			{
				new Vector3(200.5315, -997.5886, -99.41107),
				new Vector3(196.7847, -997.5886, -99.41107),
				new Vector3(193.0101, -997.5886, -99.41107),
				new Vector3(193.0101, -1004.212, -99.42397)
			}, new List<Vector3>
			{
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095)
			}, 4, Main.PricesSettings.GaragesPrice[2], isDonate: false, null, "garageLegacy6")
		},
		{
			3,
			new GarageType(new Vector3(206.9094, -999.0917, -100.0), new List<Vector3>
			{
				new Vector3(200.5315, -997.5886, -99.41107),
				new Vector3(196.7847, -997.5886, -99.41107),
				new Vector3(193.0101, -997.5886, -99.41107),
				new Vector3(193.0101, -1004.212, -99.41107),
				new Vector3(196.7847, -1004.212, -99.41107)
			}, new List<Vector3>
			{
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095)
			}, 5, Main.PricesSettings.GaragesPrice[3], isDonate: false, null, "garageLegacy6")
		},
		{
			4,
			new GarageType(new Vector3(206.9094, -999.0917, -100.0), new List<Vector3>
			{
				new Vector3(200.5315, -997.5886, -99.41107),
				new Vector3(196.7847, -997.5886, -99.41107),
				new Vector3(193.0101, -997.5886, -99.41107),
				new Vector3(193.0101, -1004.212, -99.41107),
				new Vector3(196.7847, -1004.212, -99.41107),
				new Vector3(200.5315, -1004.212, -99.41107)
			}, new List<Vector3>
			{
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095),
				new Vector3(-0.1146501, -0.03047129, 165.095)
			}, 6, Main.PricesSettings.GaragesPrice[4], isDonate: false, null, "garageLegacy6")
		},
		{
			5,
			new GarageType(new Vector3(240.411, -1004.753, -100.0), new List<Vector3>
			{
				new Vector3(223.6285, -981.4785, -99.4215),
				new Vector3(223.6285, -985.4429, -99.4215),
				new Vector3(223.6285, -989.4567, -99.4215),
				new Vector3(223.6285, -993.5819, -99.4215),
				new Vector3(223.6285, -997.4755, -99.4215),
				new Vector3(233.3275, -997.4755, -99.4215),
				new Vector3(233.3275, -993.5819, -99.4215),
				new Vector3(233.3276, -989.4567, -99.4215),
				new Vector3(233.3275, -985.4429, -99.4215),
				new Vector3(233.3275, -981.4785, -99.4215)
			}, new List<Vector3>
			{
				new Vector3(0.0, 0.0, -87.35272),
				new Vector3(0.0, 0.0, -87.35272),
				new Vector3(0.0, 0.0, -87.35272),
				new Vector3(0.0, 0.0, -87.35272),
				new Vector3(0.0, 0.0, -87.35272),
				new Vector3(0.0, 0.0, 91.82264),
				new Vector3(0.0, 0.0, 91.82264),
				new Vector3(0.0, 0.0, 91.82264),
				new Vector3(0.0, 0.0, 91.82264),
				new Vector3(0.0, 0.0, 91.82264)
			}, 10, Main.PricesSettings.GaragesPrice[5], isDonate: false, null, "garageLegacy10")
		},
		{
			6,
			new GarageType(new Vector3(), new List<Vector3>(), new List<Vector3>(), 1)
		},
		{
			7,
			new GarageType(new Vector3(-1396.274, -480.7186, 57.1), new List<Vector3>
			{
				new Vector3(-1389.815, -477.88, 57.31421),
				new Vector3(-1385.699, -472.8283, 57.31421),
				new Vector3(-1377.489, -472.0624, 57.31421),
				new Vector3(-1371.994, -475.9771, 57.31421),
				new Vector3(-1370.637, -482.9035, 57.31421),
				new Vector3(-1389.815, -477.88, 62.65846),
				new Vector3(-1385.699, -472.8283, 62.65846),
				new Vector3(-1377.489, -472.0624, 62.65846),
				new Vector3(-1371.994, -475.9771, 62.65846),
				new Vector3(-1370.637, -482.9035, 62.65846),
				new Vector3(-1389.815, -477.88, 68.0045),
				new Vector3(-1385.699, -472.8283, 68.0045),
				new Vector3(-1377.489, -472.0624, 68.0045),
				new Vector3(-1371.994, -475.9771, 68.0045),
				new Vector3(-1370.637, -482.9035, 68.0045)
			}, new List<Vector3>
			{
				new Vector3(0.0, 0.0, 252.1797),
				new Vector3(0.0, 0.0, 223.5804),
				new Vector3(0.0, 0.0, 168.2739),
				new Vector3(0.0, 0.0, 122.8532),
				new Vector3(0.0, 0.0, 74.71387),
				new Vector3(0.0, 0.0, 252.1797),
				new Vector3(0.0, 0.0, 223.5804),
				new Vector3(0.0, 0.0, 168.2739),
				new Vector3(0.0, 0.0, 122.8532),
				new Vector3(0.0, 0.0, 74.71387),
				new Vector3(0.0, 0.0, 252.1797),
				new Vector3(0.0, 0.0, 223.5804),
				new Vector3(0.0, 0.0, 168.2739),
				new Vector3(0.0, 0.0, 122.8532),
				new Vector3(0.0, 0.0, 74.71387)
			}, 15, Main.PricesSettings.GaragesPrice[6], isDonate: true, null, "garageOffice")
		},
		{
			8,
			new GarageType(new Vector3(1295.379, 264.5836, -49.875), new List<Vector3>
			{
				new Vector3(1308.695, 259.915, -49.16245),
				new Vector3(1308.695, 256.3404, -49.16245),
				new Vector3(1308.695, 251.7303, -49.16245),
				new Vector3(1308.695, 248.1548, -49.16245),
				new Vector3(1308.695, 243.0133, -49.16245),
				new Vector3(1308.695, 239.4378, -49.16245),
				new Vector3(1308.695, 233.3687, -49.16245),
				new Vector3(1308.695, 229.7931, -49.16245),
				new Vector3(1295.229, 229.7931, -49.16245),
				new Vector3(1295.229, 233.3687, -49.16245),
				new Vector3(1295.264, 239.4377, -49.16245),
				new Vector3(1295.264, 243.0134, -49.16245),
				new Vector3(1295.191, 248.1548, -49.16245),
				new Vector3(1295.191, 251.7303, -49.16245),
				new Vector3(1280.856, 260.2309, -49.16245),
				new Vector3(1280.856, 256.6555, -49.16245),
				new Vector3(1280.856, 251.7303, -49.16245),
				new Vector3(1280.856, 248.1548, -49.16245),
				new Vector3(1280.856, 243.0134, -49.16245),
				new Vector3(1280.856, 239.4377, -49.16245),
				new Vector3(1279.068, 223.5146, -49.16245),
				new Vector3(1282.643, 223.5145, -49.16245),
				new Vector3(1286.972, 223.5145, -49.16245),
				new Vector3(1308.695, 223.2435, -49.16245)
			}, new List<Vector3>
			{
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, 90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, -90.8486),
				new Vector3(0.0, 0.0, 0.3728),
				new Vector3(0.0, 0.0, 0.3728),
				new Vector3(0.0, 0.0, 0.3728),
				new Vector3(0.0, 0.0, 90.8486)
			}, 23, Main.PricesSettings.GaragesPrice[7], isDonate: true, null, "garageCasino")
		},
		{
			9,
			new GarageType(new Vector3(1380.1096, 259.4516, -48.99376), new List<Vector3>
			{
				new Vector3(1395.148, 254.5341, -48.90687),
				new Vector3(1395.148, 250.4407, -48.90687),
				new Vector3(1395.148, 246.3205, -48.90687),
				new Vector3(1395.148, 242.2271, -48.90687),
				new Vector3(1395.148, 237.8307, -48.90687),
				new Vector3(1395.148, 233.7374, -48.90687),
				new Vector3(1395.148, 229.6171, -48.90687),
				new Vector3(1395.148, 225.5238, -48.90687),
				new Vector3(1395.148, 221.188, -48.90687),
				new Vector3(1395.148, 217.0946, -48.90687),
				new Vector3(1395.148, 212.9744, -48.90687),
				new Vector3(1395.148, 208.881, -48.90687),
				new Vector3(1395.148, 204.4276, -48.90687),
				new Vector3(1395.148, 200.3342, -48.90687),
				new Vector3(1380.183, 208.881, -48.90687),
				new Vector3(1380.183, 212.9744, -48.90687),
				new Vector3(1380.183, 217.0946, -48.90687),
				new Vector3(1380.183, 221.188, -48.90687),
				new Vector3(1380.183, 225.5238, -48.90687),
				new Vector3(1380.183, 229.6171, -48.90687),
				new Vector3(1380.183, 233.7374, -48.90687),
				new Vector3(1380.183, 237.8307, -48.90687),
				new Vector3(1380.183, 242.2271, -48.90687),
				new Vector3(1380.183, 246.3205, -48.90687),
				new Vector3(1366.289, 254.5341, -48.90687),
				new Vector3(1366.289, 250.4407, -48.90687),
				new Vector3(1366.289, 246.3205, -48.90687),
				new Vector3(1366.289, 242.2271, -48.90687),
				new Vector3(1366.289, 237.8307, -48.90687),
				new Vector3(1366.289, 233.7374, -48.90687),
				new Vector3(1366.289, 229.6171, -48.90687),
				new Vector3(1366.289, 225.5238, -48.90687),
				new Vector3(1366.289, 221.188, -48.90687),
				new Vector3(1366.289, 217.0946, -48.90687),
				new Vector3(1366.289, 212.9744, -48.90687),
				new Vector3(1366.289, 208.881, -48.90687),
				new Vector3(1366.289, 204.4276, -48.90687),
				new Vector3(1366.289, 200.3342, -48.90687),
				new Vector3(1366.289, 196.2408, -48.90687),
				new Vector3(1366.289, 192.1474, -48.90687)
			}, new List<Vector3>
			{
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, 88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513),
				new Vector3(0.0, 0.0, -88.9513)
			}, 38, Main.PricesSettings.GaragesPrice[8], isDonate: true, null, "garageCarpark")
		}
	};

	public static int DimensionId = 100000;

	public static readonly int MaxGarageCars = 38;

	private const int GarageBootBatchSize = 4;

	private const int GarageBootChunkDelayMs = 50;

	private static List<Garages>? _pendingGarageRows;

	private static int _pendingGarageIndex;

	private static Action? _onGaragesBootComplete;

	public static int GetMaxCarsWithoutHouse(ExtPlayer player)
	{
		if (NeptuneEvo.Premium.Repository.GetTier(player) == PremiumTier.None)
		{
			return 0;
		}
		return NeptuneEvo.Premium.Repository.GetMaxCarsWithoutHouse(player);
	}

	public static int GetGarageSlotsForHouse(House house)
	{
		if (house == null || !Garages.ContainsKey(house.GarageID))
		{
			return 0;
		}
		Garage garage = Garages[house.GarageID];
		if (!GarageTypes.ContainsKey(garage.Type))
		{
			return 0;
		}
		return GarageTypes[garage.Type].MaxCars;
	}

	public static int GetTotalGarageSlots(ExtPlayer player)
	{
		List<House> ownedHouses = HouseManager.GetOwnedHouses(player);
		if (ownedHouses.Count == 0)
		{
			return 0;
		}
		return ((IEnumerable<House>)ownedHouses).Sum((Func<House, int>)GetGarageSlotsForHouse);
	}

	public static int GetMaxOwnedVehicles(ExtPlayer player)
	{
		int totalGarageSlots = GetTotalGarageSlots(player);
		if (totalGarageSlots > 0)
		{
			return totalGarageSlots;
		}
		return GetMaxCarsWithoutHouse(player);
	}

	public static int GetParkingCallLimit(ExtPlayer player)
	{
		int totalGarageSlots = GetTotalGarageSlots(player);
		if (totalGarageSlots > 0)
		{
			return totalGarageSlots;
		}
		return GetMaxCarsWithoutHouse(player);
	}

	public static int GetActivePersonalVehiclesCount(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return 0;
		}
		int num = 0;
		foreach (string item in VehicleManager.GetVehiclesCarNumberToPlayer(characterData.UUID))
		{
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, item);
			if (vehicleToNumber != null && vehicleToNumber.Exists)
			{
				num++;
			}
		}
		return num;
	}

	public static List<Garages> PrefetchGarages()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		return serverBD.Garages.ToList();
	}

	public static void Init(List<Garages>? prefetched = null, Action? onComplete = null)
	{
		try
		{
			_onGaragesBootComplete = onComplete;
			_pendingGarageRows = prefetched ?? PrefetchGarages();
			_pendingGarageIndex = 0;
			if (_pendingGarageRows == null || _pendingGarageRows.Count == 0)
			{
				FinishGarageBoot();
			}
			else if (WorldBootGate.IsBlockingBoot)
			{
				while (_onGaragesBootComplete != null && _pendingGarageRows != null && _pendingGarageIndex < _pendingGarageRows.Count)
				{
					ProcessGarageBootChunk();
					MainThreadDispatcher.PumpFromMain(16, 64);
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
			}
			else
			{
				Timers.StartOnce(1, () =>
				{
					Trigger.SetMainTask(ProcessGarageBootChunk, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1211);
				}, isnapitask: true, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1211);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
			_onGaragesBootComplete?.Invoke();
			_onGaragesBootComplete = null;
		}
	}

	private static void ProcessGarageBootChunk()
	{
		try
		{
			List<Garages> pendingGarageRows = _pendingGarageRows;
			if (pendingGarageRows == null)
			{
				FinishGarageBoot();
				return;
			}
			int num = Math.Min(_pendingGarageIndex + 4, pendingGarageRows.Count);
			for (int i = _pendingGarageIndex; i < num; i++)
			{
				Garages garages = pendingGarageRows[i];
				Garage garage = new Garage(garages.Id, (garages.Upgraded != -1) ? garages.Upgraded : garages.Type, JsonConvert.DeserializeObject<Vector3>(garages.Position) ?? new Vector3(), JsonConvert.DeserializeObject<Vector3>(garages.Rotation) ?? new Vector3());
				garage.BDType = garages.Type;
				garage.Upgraded = garages.Upgraded != -1;
				garage.Dimension = DimensionId;
				garage.CarSlots = JsonConvert.DeserializeObject<ConcurrentDictionary<int, int>>(garages.CarSlots) ?? new ConcurrentDictionary<int, int>();
				if (garage.Type != -1 && garage.Type != 6)
				{
					garage.CreateInterior();
				}
				Garages.Add(garages.Id, garage);
				DimensionId++;
			}
			_pendingGarageIndex = num;
			if (_pendingGarageIndex < pendingGarageRows.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(50, () =>
					{
						Trigger.SetMainTask(ProcessGarageBootChunk, "ProcessGarageBootChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1259);
					}, isnapitask: true, "ProcessGarageBootChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1259);
				}
			}
			else
			{
				FinishGarageBoot();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessGarageBootChunk Exception: {arg}");
			FinishGarageBoot();
		}
	}

	private static void FinishGarageBoot()
	{
		_pendingGarageRows = null;
		_pendingGarageIndex = 0;
		Log.Write($"Loaded {Garages.Count} garages.", nLog.Type.Success);
		Action? onGaragesBootComplete = _onGaragesBootComplete;
		_onGaragesBootComplete = null;
		onGaragesBootComplete?.Invoke();
	}

	public static void CleanupCarSlotsAgainstHouses()
	{
		try
		{
			foreach (House house in HouseManager.Houses)
			{
				Garage garageData = house.GetGarageData();
				if (garageData?.CarSlots == null)
				{
					continue;
				}
				bool flag = false;
				foreach (KeyValuePair<int, int> item in garageData.CarSlots.ToList())
				{
					int value = item.Value;
					int value2;
					string value3;
					VehicleMeta meta;
					if (value <= 0)
					{
						garageData.CarSlots.TryRemove(item.Key, out value2);
						flag = true;
					}
					else if (!VehicleManager.VehiclesSqlIdToNumber.TryGetValue(value, out value3) || string.IsNullOrEmpty(value3) || !VehicleManager.TryGetVehicleMeta(value3, out meta) || meta.HomeId != house.ID)
					{
						garageData.CarSlots.TryRemove(item.Key, out value2);
						flag = true;
					}
				}
				if (flag)
				{
					garageData.IsSave = true;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CleanupCarSlotsAgainstHouses Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.EnterGarage, false, false)]
	public static void OnEnterGarage(ExtPlayer player, int index)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				OnEnterGarage(player, index);
			}, "OnEnterGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1328).GetAwaiter().GetResult();
		}
		else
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
			House house = HouseManager.Houses.Find((House x) => x.GarageID == index);
			if (house == null)
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			OrganizationData organizationDataByHouseId = Manager.GetOrganizationDataByHouseId(house.ID);
			bool flag = false;
			if (organizationDataByHouseId != null && organizationData?.Id == organizationDataByHouseId.Id)
			{
				flag = true;
			}
			if (!flag && (house.IsOwner(player) || house.Roommates.ContainsKey(characterData.UUID)))
			{
				flag = true;
			}
			if (!flag)
			{
				return;
			}
			Garage garageData = house.GetGarageData();
			if (garageData == null || house.GarageID != garageData.Id || house.GarageID != index)
			{
				return;
			}
			if (garageData.Type == -1 || garageData.Type == 6)
			{
				List<string> vehiclesCarNumber = house.GetVehiclesCarNumber();
				if (vehiclesCarNumber.Count == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCars), 3000);
					return;
				}
				string text = vehiclesCarNumber[0];
				if (VehicleManager.NeedsVehicleLoadByNumber(text) && Trigger.IsOnMainThread)
				{
					string hopNumber = text;
					int hopIndex = index;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
						Trigger.SetMainTask(() =>
						{
							OnEnterGarage(live, hopIndex);
						}, "OnEnterGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1379);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnEnterGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1376) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(text);
				if (vehicleToNumber == null || vehicleToNumber.Health < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
				}
				else if (!garageData.IsGarageToNumber(vehicleToNumber.SqlId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarInState), 3000);
				}
				else if (!player.IsInVehicle)
				{
					garageData.GetVehicleFromGarage(text);
				}
			}
			else if (!player.IsInVehicle)
			{
				player.SetData("_garage.id", index);
				FrameListData frameListData = new FrameListData();
				frameListData.Header = "Гараж";
				frameListData.Callback = CallbackGarage;
				if (house.IsOwner(player) || house.Roommates.ContainsKey(characterData.UUID))
				{
					frameListData.List.Add(new ListData("Личный гараж", "hGarage"));
				}
				if (organizationDataByHouseId != null && organizationData?.Id == organizationDataByHouseId.Id)
				{
					frameListData.List.Add(new ListData("Семейный гараж", "oGarage"));
				}
				if (frameListData.List.Count != 0)
				{
					NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
				}
			}
			else
			{
				if (!player.IsInVehicle || player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				string numberPlate = extVehicle.NumberPlate;
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				switch (vehicleLocalData.Access)
				{
				case VehicleAccess.Organization:
				{
					if (organizationDataByHouseId != null && organizationData != null && vehicleLocalData.Fraction == organizationDataByHouseId.Id && player.VehicleSeat == 0 && organizationData.Vehicles.TryGetValue(vehicleLocalData.NumberPlate, out OrganizationVehicleData value) && value.garageId >= 0 && value.garageId < Manager.GaragePositions.Length)
					{
						player.SetData("_garage.isHouse", value: true);
						Manager.SendPlayerToGarage(player);
						int petrol = vehicleLocalData.Petrol;
						float dirt = 0f;
						VehicleLocalStateData vehicleLocalStateData = extVehicle.GetVehicleLocalStateData();
						if (vehicleLocalStateData != null)
						{
							dirt = vehicleLocalStateData.Dirt;
						}
						VehicleStreaming.DeleteVehicle(extVehicle);
						uint hashKey = NAPI.Util.GetHashKey(value.model);
						Vector3 pos = Manager.GaragePositions[value.garageId];
						float rot = Manager.GarageRotations[value.garageId];
						string numberPlate2 = vehicleLocalData.NumberPlate;
						uint dimension = organizationData.GetDimension();
						int id = organizationData.Id;
						int rank = value.rank;
						ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(hashKey, pos, rot, 0, 0, numberPlate2, byte.MaxValue, locked: true, engine: false, dimension, petrol, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, id, -1, JobsId.None, dirt, rank);
						if (extVehicle2 != null && value.customization != null)
						{
							VehicleManager.OrgApplyCustomization(extVehicle2, value.customization);
						}
					}
					break;
				}
				case VehicleAccess.Personal:
				{
					if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
					{
						string hopNumber2 = numberPlate;
						int hopIndex2 = index;
						if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
						{
							await VehicleManager.EnsureVehicleLoadedAsync(hopNumber2).ConfigureAwait(continueOnCapturedContext: false);
							Trigger.SetMainTask(() =>
							{
								OnEnterGarage(live, hopIndex2);
							}, "OnEnterGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1467);
						}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnEnterGarage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1464) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
						break;
					}
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(numberPlate);
					if (vehicleToNumber2 == null)
					{
						break;
					}
					if (!garageData.IsCarNumber(vehicleToNumber2.SqlId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEnterGarageVeh), 3000);
						break;
					}
					if (vehicleToNumber2.Health < 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDestroyed), 3000);
						break;
					}
					VehicleManager.WarpPlayerOutOfVehicle(player, withtimer: false);
					vehicleToNumber2.Position = null;
					VehicleLocalStateData vehicleLocalStateData = extVehicle.GetVehicleLocalStateData();
					if (vehicleLocalStateData != null)
					{
						vehicleToNumber2.Dirt = vehicleLocalStateData.Dirt;
					}
					if (garageData.Type != -1 && garageData.Type != 6)
					{
						garageData.SendVehicleIntoGarage(numberPlate);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 46);
						garageData.SendPlayer(player);
					}
					else
					{
						garageData.DeleteCar(numberPlate);
						garageData.GetVehicleFromGarage(numberPlate);
					}
					break;
				}
				}
			}
		}
	}

	private static void CallbackGarage(ExtPlayer player, string listItem)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.HasData("_garage.id"))
			{
				return;
			}
			int garageId = player.GetData<int>("_garage.id");
			House house = HouseManager.Houses.Find((House x) => x.GarageID == garageId);
			if (house == null)
			{
				return;
			}
			Garage garageData = house.GetGarageData();
			if (garageData == null || house.GarageID != garageData.Id || house.GarageID != garageId || string.IsNullOrEmpty(listItem))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!(listItem == "hGarage"))
			{
				if (listItem == "oGarage")
				{
					OrganizationData organizationData = player.GetOrganizationData();
					if (organizationData != null && organizationData.HouseId == house.ID)
					{
						player.SetData("_garage.isHouse", value: true);
						Manager.SendPlayerToGarage(player);
					}
				}
			}
			else if (house.IsOwner(player) || house.Roommates.ContainsKey(characterData.UUID))
			{
				if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
				}
				else if (sessionData.Follower != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OtpustiteChela), 3000);
				}
				else
				{
					garageData.SendPlayer(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CallbackGarage: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ExitGarage, false, false)]
	private void OnExitGarage(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.InsideGarageID == -1)
		{
			if (characterData.InsideOrganizationID == -1)
			{
				return;
			}
			if (player.HasData("_garage.isHouse"))
			{
				Manager.RemovePlayerFromGarage(player);
				return;
			}
			Vector3 position = Manager.FamilyGarageLayout.Position;
			if (player.Position.DistanceTo(position) < 5f)
			{
				Manager.RemovePlayerFromGarage(player);
			}
		}
		else
		{
			Garages[characterData.InsideGarageID].RemovePlayer(player);
		}
	}

	[Command("setgarage")]
	public static void CMD_SetGarage(ExtPlayer player, int ID)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setgarage") || player.GetSessionData() == null)
			{
				return;
			}
			int standingHouseId = CustomColShape.GetStandingHouseId(player);
			if (standingHouseId == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны стоять на маркере недвижимости", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == standingHouseId);
			if (house != null && Garages.ContainsKey(ID))
			{
				house.GarageID = ID;
				house.UpdateLabel();
				house.UpdateGarage();
				house.IsSave = true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetGarage Exception: " + ex.ToString());
		}
	}

	[Command("creategarage")]
	public static void CMD_CreateGarage(ExtPlayer player, int type)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "creategarage") || !GarageTypes.ContainsKey(type) || type == 6)
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сидеть в машине", 3000);
			}
			else if (!(player.Vehicle == null))
			{
				int num = 0;
				do
				{
					num++;
				}
				while (Garages.ContainsKey(num));
				Garage garage = new Garage(num, type, player.Vehicle.Position, player.Vehicle.Rotation);
				garage.BDType = type;
				garage.Dimension = DimensionId;
				garage.Create();
				if (type != -1)
				{
					garage.CreateInterior();
				}
				Garages.Add(garage.Id, garage);
				NAPI.Chat.SendChatMessageToPlayer(player, garage.Id.ToString());
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CreateGarage Exception: " + ex.ToString());
		}
	}

	[Command("tphouse")]
	public static void CMD_TpHouse(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tphouse"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == id);
				if (house != null)
				{
					AdminWorldIsolation.RelocateKeepingWorldFly(player, house.Position + new Vector3(0.0, 0.0, 1.0), 0u);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался к дому {id}");
					GameLog.Admin(characterData.UUID, $"tpHouse({id})");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_TpHouse Exception: " + ex.ToString());
		}
	}

	[Command("tpbiz")]
	public static void CMD_tpBiz(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tpbiz"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && BusinessManager.BizList.ContainsKey(id))
			{
				Business business = BusinessManager.BizList[id];
				if (business != null)
				{
					AdminWorldIsolation.RelocateKeepingWorldFly(player, business.EnterPoint + new Vector3(0.0, 0.0, 1.0), 0u);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался к бизнесу {id}");
					GameLog.Admin(characterData.UUID, $"tpBiz({id})");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpBiz Exception: " + ex.ToString());
		}
	}

	[Command("removegarage")]
	public static void CMD_RemoveGarage(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "removegarage"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.GarageID == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны стоять на маркере гаража", 3000);
				}
				else if (Garages.ContainsKey(sessionData.GarageID))
				{
					Garage garage = Garages[sessionData.GarageID];
					garage.Destroy();
					garage.Delete();
					Garages.Remove(sessionData.GarageID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_RemoveGarage Exception: " + ex.ToString());
		}
	}

	public static void RefreshParkingCarsUi(ExtPlayer player, House house, Garage garage)
	{
		if (house != null && garage != null)
		{
			List<string> vehiclesCarNumber = house.GetVehiclesCarNumber();
			List<PhoneCarRow> carToHouse = NeptuneEvo.Players.Phone.Cars.Repository.GetCarToHouse(player, house.Owner, vehiclesCarNumber, garage);
			ClientEvents.client_phone_cars_init(player, EventJson.Of(carToHouse), true, house.IsOwner(player));
		}
	}

	[CustomEvent("server.garage.parking.open")]
	private void OpenParking(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.InsideGarageID == -1)
		{
			return;
		}
		House houseByGarageId = HouseManager.GetHouseByGarageId(characterData.InsideGarageID);
		if (houseByGarageId != null && (houseByGarageId.IsOwner(player) || houseByGarageId.Roommates.ContainsKey(characterData.UUID)))
		{
			Garage garageData = houseByGarageId.GetGarageData();
			if (garageData != null)
			{
				RefreshParkingCarsUi(player, houseByGarageId, garageData);
			}
		}
	}

	[CustomEvent("server.garage.parking")]
	private void UpdateCarSlots(ExtPlayer player, int autoId, int index)
	{
		if (!InboundArgs.server_garage_parkingArgs.TryParse(new object[2] { autoId, index }, out var dto, out var _))
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		autoId = dto.A0;
		index = dto.A1;
		if (!Trigger.IsOnMainThread)
		{
			int requestedAutoId = autoId;
			int requestedIndex = index;
			Trigger.RunOnMainThreadAsync(() =>
			{
				UpdateCarSlots(player, requestedAutoId, requestedIndex);
			}, "UpdateCarSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1780).GetAwaiter().GetResult();
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		House expectedHouse = ((characterData == null) ? null : HouseManager.GetHouseByGarageId(characterData.InsideGarageID));
		Garage expectedGarage = expectedHouse?.GetGarageData();
		if (sessionData == null || characterData == null || expectedHouse == null || expectedGarage == null || (!expectedHouse.IsOwner(player) && !expectedHouse.Roommates.ContainsKey(characterData.UUID)) || !GarageTypes.ContainsKey(expectedGarage.Type) || index < 0 || index >= GarageTypes[expectedGarage.Type].MaxCars)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		int requestedId = autoId;
		int requestedSlot = index;
		Dictionary<int, int> expectedSlots = expectedGarage.CarSlots.ToDictionary((KeyValuePair<int, int> slot) => slot.Key, (KeyValuePair<int, int> slot) => slot.Value);
		string[] numbers = expectedHouse.GetVehiclesCarNumber().ToArray();
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(requestedId).ConfigureAwait(continueOnCapturedContext: false);
				foreach (int id in expectedSlots.Values.Distinct())
				{
					ct.ThrowIfCancellationRequested();
					await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(id).ConfigureAwait(continueOnCapturedContext: false);
					await VehicleManager.EnsureComponentsLoadedAsync(VehicleManager.GetVehicleToAutoId(id)).ConfigureAwait(continueOnCapturedContext: false);
				}
				string[] array = numbers;
				foreach (string number in array)
				{
					ct.ThrowIfCancellationRequested();
					await VehicleManager.EnsureVehicleLoadedAsync(number).ConfigureAwait(continueOnCapturedContext: false);
					await VehicleManager.EnsureComponentsLoadedAsync(VehicleManager.GetVehicleToNumberCached(number)).ConfigureAwait(continueOnCapturedContext: false);
				}
				await VehicleManager.EnsureComponentsLoadedAsync(VehicleManager.GetVehicleToAutoId(requestedId)).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						CharacterData characterData2 = player2.GetCharacterData();
						if (characterData2 == null || characterData2.InsideGarageID != expectedHouse.GarageID || expectedHouse.GetGarageData() != expectedGarage || expectedGarage.CarSlots.Count != expectedSlots.Count || expectedSlots.Any((KeyValuePair<int, int> slot) => !expectedGarage.CarSlots.TryGetValue(slot.Key, out var value) || value != slot.Value))
						{
							ClientEvents.client_phone_cars_error(player2);
						}
						else
						{
							ApplyCarSlots(player2, requestedId, requestedSlot);
						}
					}
				}, ct, "UpdateCarSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1820).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
			}
			catch (Exception arg)
			{
				Log.Write($"UpdateCarSlots Exception: {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						ClientEvents.client_phone_cars_error(player2);
					}
				}, "UpdateCarSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1842).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, sessionData.LifecycleToken, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateCarSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 1802) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			ClientEvents.client_phone_cars_error(player);
		}
	}

	private void ApplyCarSlots(ExtPlayer player, int autoId, int index)
	{
		if (player.GetSessionData() == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		House houseByGarageId = HouseManager.GetHouseByGarageId(characterData.InsideGarageID);
		if (houseByGarageId == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (!Garages.ContainsKey(houseByGarageId.GarageID))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (houseByGarageId.GarageID != characterData.InsideGarageID)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		Garage garageData = houseByGarageId.GetGarageData();
		if (garageData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (!GarageTypes.ContainsKey(garageData.Type))
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (index < 0 || index >= GarageTypes[garageData.Type].MaxCars)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (!houseByGarageId.IsOwner(player) && !houseByGarageId.Roommates.ContainsKey(characterData.UUID))
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(autoId);
		if (vehicleToAutoId == null || (vehicleToAutoId.HomeId != houseByGarageId.ID && vehicleToAutoId.OwnerUuid != characterData.UUID && !houseByGarageId.Roommates.ContainsKey(vehicleToAutoId.OwnerUuid)))
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		int num = garageData.CarSlots.Where((KeyValuePair<int, int> cs) => cs.Value == autoId).Select((Func<KeyValuePair<int, int>, int?>)((KeyValuePair<int, int> cs) => cs.Key)).FirstOrDefault() ?? (-1);
		if (garageData.CarSlots.ContainsKey(index))
		{
			if (garageData.CarSlots[index] == autoId || num < 0)
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId2 = VehicleManager.GetVehicleToAutoId(autoId);
			if (vehicleToAutoId2 == null)
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId3 = VehicleManager.GetVehicleToAutoId(garageData.CarSlots[index]);
			if (vehicleToAutoId3 == null || vehicleToAutoId2.HomeId != houseByGarageId.ID || vehicleToAutoId3.HomeId != houseByGarageId.ID)
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleToAutoId2.Number ?? string.Empty);
			VehicleLocalData vehicleLocalData = (((object)vehicleToNumber != null) ? vehicleToNumber.GetVehicleLocalData() : null);
			ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleToAutoId3.Number ?? string.Empty);
			VehicleLocalData vehicleLocalData2 = (((object)vehicleToNumber2 != null) ? vehicleToNumber2.GetVehicleLocalData() : null);
			if ((vehicleToNumber != null && (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Garage || vehicleToNumber.Dimension != (uint)garageData.Dimension || vehicleLocalData.Occupants.Count > 0 || NAPI.Vehicle.GetVehicleDriver(vehicleToNumber) != null)) || (vehicleToNumber2 != null && (vehicleLocalData2 == null || vehicleLocalData2.Access != VehicleAccess.Garage || vehicleToNumber2.Dimension != (uint)garageData.Dimension || vehicleLocalData2.Occupants.Count > 0 || NAPI.Vehicle.GetVehicleDriver(vehicleToNumber2) != null)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TwoCarsInGarage), 3000);
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			if (garageData.CarSlots.ContainsKey(num) && garageData.CarSlots[num] == vehicleToAutoId2.SqlId)
			{
				garageData.CarSlots[num] = vehicleToAutoId3.SqlId;
			}
			garageData.CarSlots[index] = vehicleToAutoId2.SqlId;
			garageData.DestroyCar(vehicleToAutoId2.Number);
			garageData.DestroyCar(vehicleToAutoId3.Number);
			garageData.SpawnCar(vehicleToAutoId2.Number);
			garageData.SpawnCar(vehicleToAutoId3.Number);
		}
		else
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId4 = VehicleManager.GetVehicleToAutoId(autoId);
			if (vehicleToAutoId4 == null)
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			ExtVehicle vehicleToNumber3 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleToAutoId4.Number ?? string.Empty);
			VehicleLocalData vehicleLocalData3 = (((object)vehicleToNumber3 != null) ? vehicleToNumber3.GetVehicleLocalData() : null);
			if (vehicleToNumber3 != null && (vehicleLocalData3 == null || vehicleLocalData3.Access != VehicleAccess.Garage || vehicleToNumber3.Dimension != (uint)garageData.Dimension || vehicleLocalData3.Occupants.Count > 0 || NAPI.Vehicle.GetVehicleDriver(vehicleToNumber3) != null))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarMustInGarage), 3000);
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			if (vehicleToAutoId4.HomeId != houseByGarageId.ID && !VehicleManager.TryTransferVehicleHome(vehicleToAutoId4, houseByGarageId, player))
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			if (garageData.CarSlots.ContainsKey(num) && garageData.CarSlots[num] == vehicleToAutoId4.SqlId)
			{
				garageData.CarSlots.TryRemove(num, out var _);
			}
			garageData.CarSlots[index] = vehicleToAutoId4.SqlId;
			garageData.DestroyCar(vehicleToAutoId4.Number);
			garageData.SpawnCar(vehicleToAutoId4.Number);
		}
		garageData.IsSave = true;
		RefreshParkingCarsUi(player, houseByGarageId, garageData);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 83);
	}
}
