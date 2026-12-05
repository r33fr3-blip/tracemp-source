using System.Collections.Generic;
using System.IO;
using GTANetworkAPI;
using Newtonsoft.Json;

namespace GTANetworkInternals;

internal static class ConstantVehicleDataOrganizer
{
	internal static Dictionary<uint, ConstantVehicleData> Data = new Dictionary<uint, ConstantVehicleData>();

	internal static readonly string[] VehicleClasses = new string[22]
	{
		"Compacts", "Sedans", "SUVs", "Coupes", "Muscle", "Sports Classics", "Sports", "Super", "Motorcycles", "Off-road",
		"Industrial", "Utility", "Vans", "Cycles", "Boats", "Helicopters", "Planes", "Service", "Emergency", "Military",
		"Commercial", "Trains"
	};

	internal static void Initialize(string location)
	{
		if (File.Exists(location + "vehicleData.custom.json"))
		{
			Data = JsonConvert.DeserializeObject<Dictionary<uint, ConstantVehicleData>>(File.ReadAllText(location + "vehicleData.custom.json"));
			Program.Output($"Loaded {Data.Count} entries from vehicleData.custom.json");
		}
		else if (!File.Exists(location + "vehicleData.json"))
		{
			Program.Output("-> Missing vehicleData.json, some API functions may not be functional.");
		}
		else
		{
			Data = JsonConvert.DeserializeObject<Dictionary<uint, ConstantVehicleData>>(File.ReadAllText(location + "vehicleData.json"));
			Program.Output($"Loaded {Data.Count} entries from vehicleData.json");
		}
	}

	internal static ConstantVehicleData Get(int model)
	{
		return Data.Get((uint)model);
	}

	internal static ConstantVehicleData Get(VehicleHash model)
	{
		return Data.Get((uint)model);
	}
}
