using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Houses;

namespace NeptuneEvo.Fractions;

internal static class FractionGarageInterior
{
	public const string Scene = "garageFraction96";

	public static readonly (Vector3 Position, Vector3 Rotation)[] VehicleEntrances = new (Vector3, Vector3)[2]
	{
		(new Vector3(471.7521f, 683.9382f, 135.14264f), new Vector3(-3.4491887f, -0.060158376f, 90.17684f)),
		(new Vector3(394.28915f, 676.8439f, 135.1569f), new Vector3(-3.4996061f, 0.0365678f, -89.53714f))
	};

	public static readonly (Vector3 Position, Vector3 Rotation)[] VehicleExits = new (Vector3, Vector3)[2]
	{
		(new Vector3(474.36804f, 676.92755f, 135.50325f), new Vector3(0f, 0f, -89.51277f)),
		(new Vector3(392.5018f, 683.8732f, 135.47064f), new Vector3(0f, 0f, -82.33935f))
	};

	public static readonly (Vector3 Position, Vector3 Rotation)[] PedestrianEntrances = new (Vector3, Vector3)[2]
	{
		(new Vector3(433.16324f, 749.24493f, 134.38554f), new Vector3(0f, 0f, -178.91138f)),
		(new Vector3(433.1285f, 611.5708f, 134.38559f), new Vector3(0f, 0f, -0.18292612f))
	};

	public static readonly (Vector3 Position, Vector3 Rotation)[] Parking = new (Vector3, Vector3)[96]
	{
		(new Vector3(450.35474f, 733.91547f, 134.62564f), new Vector3(-0.055108894f, 0.04869322f, 90.62325f)),
		(new Vector3(450.21393f, 730.8655f, 134.62546f), new Vector3(0.10847809f, 0.00076689513f, 90.79171f)),
		(new Vector3(450.05084f, 725.757f, 134.62567f), new Vector3(0.04480607f, 0.005559504f, 91.687355f)),
		(new Vector3(450.11935f, 722.5453f, 134.62584f), new Vector3(0.09578219f, 0.0001398825f, 90.788635f)),
		(new Vector3(450.16492f, 717.7546f, 134.62537f), new Vector3(0.055916406f, 0.043456342f, 91.005585f)),
		(new Vector3(450.03024f, 714.4356f, 134.62532f), new Vector3(0.080680825f, 0.02048342f, 90.884796f)),
		(new Vector3(450.14005f, 709.54865f, 134.62596f), new Vector3(-0.09505666f, 0.07406327f, 90.96715f)),
		(new Vector3(450.13205f, 706.25336f, 134.62547f), new Vector3(0.044744685f, -0.0036664398f, 89.43101f)),
		(new Vector3(450.31277f, 701.4878f, 134.62529f), new Vector3(-0.0023311719f, 0.04865399f, 91.43777f)),
		(new Vector3(450.32153f, 698.2086f, 134.6254f), new Vector3(-0.029137852f, 0.021835193f, 91.070694f)),
		(new Vector3(450.19577f, 693.1228f, 134.62556f), new Vector3(0.120579325f, 0.0009973759f, 91.40492f)),
		(new Vector3(450.2569f, 689.92267f, 134.62555f), new Vector3(0.03287f, 0.06655442f, 92.12398f)),
		(new Vector3(435.74258f, 690.029f, 134.62514f), new Vector3(0.045289733f, 0.039677225f, -89.87191f)),
		(new Vector3(436.1043f, 693.2509f, 134.62584f), new Vector3(0.053623408f, 0.015597857f, -88.37344f)),
		(new Vector3(436.01077f, 698.29565f, 134.62558f), new Vector3(0.05980135f, -0.015232522f, -89.689926f)),
		(new Vector3(435.89844f, 701.3625f, 134.62535f), new Vector3(0.102364495f, 0.0077364426f, -89.46935f)),
		(new Vector3(435.73727f, 706.3264f, 134.62595f), new Vector3(0.11281859f, 0.00019610485f, -88.89762f)),
		(new Vector3(435.91965f, 709.4774f, 134.62578f), new Vector3(0.11358756f, 0.00020896124f, -88.64084f)),
		(new Vector3(435.70178f, 714.3949f, 134.62566f), new Vector3(0.11473368f, -0.0005926349f, -89.86879f)),
		(new Vector3(435.6922f, 717.69305f, 134.62518f), new Vector3(0.067749925f, -0.0062079006f, -91.06278f)),
		(new Vector3(435.90747f, 722.51196f, 134.62663f), new Vector3(0.11171906f, 0.08182493f, -87.54545f)),
		(new Vector3(435.72806f, 725.74426f, 134.62526f), new Vector3(0.043424614f, 0.03642562f, -88.83057f)),
		(new Vector3(435.8255f, 730.80994f, 134.62546f), new Vector3(0.11168223f, 0.0011270825f, -89.84818f)),
		(new Vector3(435.87244f, 733.92145f, 134.62543f), new Vector3(0.041211177f, 0.00020300035f, -89.45472f)),
		(new Vector3(430.30823f, 733.8377f, 134.6254f), new Vector3(0.11681195f, -0.014603544f, 90.72348f)),
		(new Vector3(430.44547f, 730.7034f, 134.62575f), new Vector3(0.08917726f, -0.087002f, 90.82237f)),
		(new Vector3(430.48712f, 725.7208f, 134.62543f), new Vector3(0.12568763f, -0.025308391f, 91.16619f)),
		(new Vector3(430.34036f, 722.65686f, 134.62613f), new Vector3(0.13922113f, 0.028222304f, 91.67061f)),
		(new Vector3(430.0181f, 717.7914f, 134.62563f), new Vector3(0.09529927f, 0.0011399679f, 91.64863f)),
		(new Vector3(430.25198f, 714.5f, 134.62558f), new Vector3(0.13129674f, -0.00025156245f, 89.94062f)),
		(new Vector3(430.54834f, 709.61646f, 134.62608f), new Vector3(0.118058264f, 6.512421E-05f, 91.36909f)),
		(new Vector3(430.38397f, 706.3885f, 134.62555f), new Vector3(0.10308814f, 0.0003672262f, 91.08439f)),
		(new Vector3(430.3848f, 701.38135f, 134.62576f), new Vector3(0.12562145f, 0.006927268f, 91.09319f)),
		(new Vector3(430.45163f, 698.1652f, 134.62537f), new Vector3(0.023973206f, 0.008766349f, 90.163704f)),
		(new Vector3(430.2476f, 693.2553f, 134.6259f), new Vector3(-0.00012192278f, 0.13080885f, 90.083405f)),
		(new Vector3(430.55707f, 689.9212f, 134.62593f), new Vector3(0.12871632f, 0.00026659446f, 91.70649f)),
		(new Vector3(416.05164f, 689.95276f, 134.62595f), new Vector3(0.10189144f, -0.07947647f, -88.55216f)),
		(new Vector3(416.11884f, 693.3585f, 134.62573f), new Vector3(0.12755841f, -0.00060942565f, -90.199295f)),
		(new Vector3(416.18387f, 697.9656f, 134.62561f), new Vector3(0.039460454f, -0.00093748164f, -88.12322f)),
		(new Vector3(416.21634f, 701.4556f, 134.62572f), new Vector3(0.041459557f, 0.00053408195f, -89.35713f)),
		(new Vector3(416.15088f, 706.3646f, 134.6258f), new Vector3(0.1285305f, 0.0113033345f, -88.61618f)),
		(new Vector3(416.0435f, 709.4787f, 134.62617f), new Vector3(-0.11392799f, -0.00071341416f, -89.56567f)),
		(new Vector3(416.04047f, 714.3463f, 134.62532f), new Vector3(-0.020911373f, 0.05221154f, -88.23621f)),
		(new Vector3(416.27045f, 717.74f, 134.62566f), new Vector3(0.04463395f, -0.033508107f, -90.39105f)),
		(new Vector3(416.03223f, 722.6788f, 134.62585f), new Vector3(-0.08497746f, 0.050688736f, -88.61081f)),
		(new Vector3(416.21362f, 725.8904f, 134.62598f), new Vector3(0.08769192f, -0.0020898464f, -88.68911f)),
		(new Vector3(416.2807f, 730.9032f, 134.62599f), new Vector3(0.06175343f, 0.032549124f, -88.39007f)),
		(new Vector3(416.2369f, 734.0298f, 134.6255f), new Vector3(-0.012530745f, 0.11334756f, -89.633606f)),
		(new Vector3(450.06943f, 670.67065f, 134.62607f), new Vector3(0.12447325f, 0.0003385652f, 91.313515f)),
		(new Vector3(450.00677f, 667.4698f, 134.62552f), new Vector3(0.0363923f, -0.014563928f, 90.51407f)),
		(new Vector3(450.24704f, 662.70337f, 134.6262f), new Vector3(-0.05972418f, 0.0020187385f, 90.969086f)),
		(new Vector3(450.2188f, 659.521f, 134.62563f), new Vector3(0.105289325f, 0.06847706f, 91.976036f)),
		(new Vector3(450.02148f, 654.46796f, 134.62564f), new Vector3(0.1159872f, 0.0001981557f, 91.09745f)),
		(new Vector3(450.08585f, 651.3595f, 134.62608f), new Vector3(0.1386594f, -9.633843E-05f, 91.61191f)),
		(new Vector3(450.09564f, 646.2649f, 134.62564f), new Vector3(0.08494081f, 0.044720214f, 91.43953f)),
		(new Vector3(450.0553f, 643.15564f, 134.6258f), new Vector3(-0.058927935f, 0.08716761f, 92.206985f)),
		(new Vector3(450.0979f, 638.2712f, 134.62593f), new Vector3(0.069024965f, 0.0024032444f, 92.45485f)),
		(new Vector3(450.1402f, 634.9608f, 134.62572f), new Vector3(0.05346197f, 0.025911681f, 91.640656f)),
		(new Vector3(450.11093f, 630.05853f, 134.6259f), new Vector3(0.025293777f, 0.027807118f, 91.68268f)),
		(new Vector3(450.26172f, 626.9456f, 134.62553f), new Vector3(0.12487096f, 0.017879173f, 90.10446f)),
		(new Vector3(435.98758f, 626.7155f, 134.62607f), new Vector3(-0.1327807f, 0.0013710876f, -88.44076f)),
		(new Vector3(435.91055f, 630.0124f, 134.62564f), new Vector3(0.11685831f, 0.015616732f, -88.78252f)),
		(new Vector3(435.65186f, 635.03174f, 134.62541f), new Vector3(-0.031362552f, 0.006822006f, -90.32268f)),
		(new Vector3(435.89508f, 638.2388f, 134.62599f), new Vector3(0.076318465f, -0.015202325f, -88.763985f)),
		(new Vector3(435.7836f, 643.14246f, 134.62595f), new Vector3(0.031764828f, -0.010810795f, -89.13026f)),
		(new Vector3(435.81006f, 646.4426f, 134.6258f), new Vector3(-0.00085138064f, 0.14976642f, -88.959465f)),
		(new Vector3(435.9223f, 651.25684f, 134.62566f), new Vector3(0.13245232f, -0.007881203f, -88.92849f)),
		(new Vector3(436.00198f, 654.4581f, 134.6257f), new Vector3(0.09697555f, 0.004266113f, -88.42047f)),
		(new Vector3(435.87164f, 659.3695f, 134.62572f), new Vector3(0.0741711f, -0.06130064f, -89.80636f)),
		(new Vector3(436.0176f, 662.52246f, 134.62605f), new Vector3(0.13748515f, 0.0063191913f, -89.20631f)),
		(new Vector3(435.8417f, 667.60034f, 134.62608f), new Vector3(0.13764401f, 0.014435409f, -89.34584f)),
		(new Vector3(435.91806f, 670.67035f, 134.62624f), new Vector3(0.08924859f, 0.090471365f, -87.263145f)),
		(new Vector3(430.43304f, 670.77014f, 134.6261f), new Vector3(0.12952375f, -0.021968463f, 90.25239f)),
		(new Vector3(430.39755f, 667.53503f, 134.62599f), new Vector3(0.060769584f, -0.015556258f, 90.59842f)),
		(new Vector3(430.43716f, 662.67224f, 134.62564f), new Vector3(-0.02677965f, 0.07783498f, 90.76072f)),
		(new Vector3(430.27267f, 659.4567f, 134.62604f), new Vector3(0.10773347f, 0.06136143f, 91.388695f)),
		(new Vector3(430.23126f, 654.5269f, 134.62573f), new Vector3(0.11757676f, -0.0006445869f, 91.743645f)),
		(new Vector3(430.39377f, 651.2217f, 134.62602f), new Vector3(0.06904221f, 0.0022161081f, 92.45933f)),
		(new Vector3(430.2746f, 646.3107f, 134.62578f), new Vector3(-0.0585303f, 0.08546523f, 90.111084f)),
		(new Vector3(430.33313f, 643.0934f, 134.62578f), new Vector3(0.0740395f, 0.0038785064f, 90.47922f)),
		(new Vector3(430.33154f, 638.1114f, 134.62589f), new Vector3(0.103907876f, -0.13748768f, 90.316216f)),
		(new Vector3(430.53696f, 634.9668f, 134.62564f), new Vector3(-0.0009230933f, 0.12245947f, 91.21824f)),
		(new Vector3(430.4573f, 630.0448f, 134.6257f), new Vector3(0.12924597f, -0.014172453f, 91.343544f)),
		(new Vector3(430.49792f, 626.6941f, 134.62602f), new Vector3(-0.10271883f, 0.026065364f, 90.85176f)),
		(new Vector3(415.96606f, 626.80054f, 134.6255f), new Vector3(0.1286839f, 0.0012536201f, -88.87623f)),
		(new Vector3(415.97162f, 630.00793f, 134.62567f), new Vector3(0.13061637f, -0.00088617153f, -88.47518f)),
		(new Vector3(416.18915f, 635.032f, 134.62585f), new Vector3(0.043778438f, 0.0020950753f, -87.98263f)),
		(new Vector3(415.97363f, 638.2945f, 134.62556f), new Vector3(0.13363533f, 0.0014796067f, -88.93808f)),
		(new Vector3(416.31732f, 643.02637f, 134.62518f), new Vector3(-0.021624478f, 0.016332299f, -88.54797f)),
		(new Vector3(415.92508f, 646.3705f, 134.6261f), new Vector3(0.13807088f, 0.00047811112f, -89.76385f)),
		(new Vector3(416.04428f, 651.1817f, 134.62593f), new Vector3(0.067617886f, -0.00038931635f, -89.91628f)),
		(new Vector3(415.964f, 654.55945f, 134.62614f), new Vector3(0.13383688f, -0.001059196f, -89.90154f)),
		(new Vector3(416.06067f, 659.5065f, 134.62563f), new Vector3(0.12273166f, 0.0014881546f, -88.32033f)),
		(new Vector3(416.08392f, 662.7407f, 134.62552f), new Vector3(0.039409935f, -0.023754008f, -90.309944f)),
		(new Vector3(415.88666f, 667.5267f, 134.626f), new Vector3(0.08233249f, 0.085914485f, -87.50208f)),
		(new Vector3(416.00665f, 670.88574f, 134.62585f), new Vector3(0.0034677805f, 0.107835405f, -89.63035f))
	};

	public static readonly GarageType Layout = new GarageType(PedestrianArrival(0).Position, Parking.Select(((Vector3 Position, Vector3 Rotation) p) => p.Position).ToList(), Parking.Select(((Vector3 Position, Vector3 Rotation) p) => p.Rotation).ToList(), Parking.Length, -1, isDonate: false, PedestrianArrival(0).Position, "garageFraction96", PedestrianArrival(0).Rotation.Z);

	private static readonly object ParkingLock = new object();

	private static readonly Dictionary<int, Dictionary<string, int>> ParkingAssignments = new Dictionary<int, Dictionary<string, int>>();

	private static readonly HashSet<uint> OutdoorModels = new string[123]
	{
		"ah6", "akula", "alkonost", "alphaz1", "annihilator", "annihilator2", "avenger", "avenger2", "avenger3", "avenger4",
		"avisa", "bell429", "besra", "blimp", "blimp2", "blimp3", "bombushka", "buzzard", "buzzard2", "buzzard2c",
		"cargobob", "cargobob2", "cargobob3", "cargobob4", "cargobob5", "cargoplane", "cargoplane2", "conada", "conada2", "cuban800",
		"dinghy", "dinghy2", "dinghy3", "dinghy4", "dinghy5", "dodo", "duster", "duster2", "ec120", "ec135",
		"frogger", "frogger2", "froggerc", "havok", "howard", "hunter", "hydra", "jet", "jetmax", "kosatka",
		"lazer", "longfin", "luxor", "luxor2", "mammatus", "marquis", "maverick", "maverick2", "maverickc", "microlight",
		"miljet", "mogul", "molotok", "nimbus", "nokota", "patrolboat", "polbuz", "polbuz1", "polbuz2", "polbuz3",
		"polbuz4", "polbuz5", "polbuz6", "polmav", "predator", "pyro", "r66", "raiju", "rogue", "savage",
		"seabreeze", "seashark", "seashark2", "seashark3", "seasparrow", "seasparrow2", "seasparrow3", "shamal", "skylift", "sparrowc",
		"speeder", "speeder2", "squalo", "starling", "streamer216", "strikeforce", "stunt", "submersible", "submersible2", "suntrap",
		"supervolito", "supervolito2", "supervolito2c", "supervolitoc", "swift", "swift2", "swiftc", "titan", "titan2", "toro",
		"toro2", "tropic", "tropic2", "tug", "tula", "valkyrie", "valkyrie2", "velum", "velum2", "vestra",
		"volatol", "volatus", "volatusc"
	}.Select(NAPI.Util.GetHashKey).ToHashSet();

	public static (Vector3 Position, Vector3 Rotation) PedestrianArrival(int entrance)
	{
		return PedestrianEntrances[entrance];
	}

	public static bool StaysOutside(string model)
	{
		return StaysOutside(NAPI.Util.GetHashKey(model));
	}

	public static bool StaysOutside(uint model)
	{
		if (OutdoorModels.Contains(model))
		{
			return true;
		}
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => IsOutdoorModel(model), "StaysOutside", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionGarageInterior.cs", 170).GetAwaiter().GetResult();
		}
		return IsOutdoorModel(model);
	}

	private static bool IsOutdoorModel(uint model)
	{
		if (!OutdoorModels.Contains(model))
		{
			return IsOutdoorClass(NAPI.Vehicle.GetVehicleClass((VehicleHash)model));
		}
		return true;
	}

	public static bool IsOutdoorClass(int vehicleClass)
	{
		if (vehicleClass != 14 && vehicleClass != 15)
		{
			return vehicleClass == 16;
		}
		return true;
	}

	public static bool ApplyParking(int fractionId, string number, FractionVehicleData data)
	{
		if (StaysOutside(data.model))
		{
			data.Dimension = 0u;
			return true;
		}
		if (Manager.GetFractionGarageLayout(fractionId) == null)
		{
			Manager.Log.Write($"Missing faction garage: fraction={fractionId}, number={number}");
			return false;
		}
		int value2;
		lock (ParkingLock)
		{
			if (!ParkingAssignments.TryGetValue(fractionId, out Dictionary<string, int> value))
			{
				value = (ParkingAssignments[fractionId] = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
			}
			if (!value.TryGetValue(number, out value2))
			{
				Dictionary<string, FractionVehicleData> fleet = Manager.GetFractionData(fractionId)?.Vehicles;
				if (fleet != null)
				{
					string[] array = value.Keys.Where((string key2) => !fleet.ContainsKey(key2)).ToArray();
					foreach (string key in array)
					{
						value.Remove(key);
					}
				}
				HashSet<int> used = new HashSet<int>(value.Values);
				value2 = (from i in Enumerable.Range(0, Parking.Length)
					where !used.Contains(i)
					select i).DefaultIfEmpty(-1).First();
				if (value2 < 0)
				{
					Manager.Log.Write($"Fraction garage capacity exceeded: fraction={fractionId}, number={number}, capacity={Parking.Length}");
					return false;
				}
				value[number] = value2;
			}
		}
		(Vector3, Vector3) tuple = Parking[value2];
		data.position = new Vector3(tuple.Item1.X, tuple.Item1.Y, tuple.Item1.Z);
		data.rotation = new Vector3(tuple.Item2.X, tuple.Item2.Y, tuple.Item2.Z);
		data.Dimension = Manager.GetFractionGarageDimension(fractionId);
		return true;
	}
}
