using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.Jobs.ResourceGather;

public static class Config
{
	public const int ActiveStoneCount = 200;

	public const int RespawnMs = 900000;

	public const int PlayerResourceCap = 100;

	public const int WarehouseMax = 100000;

	public const int WarehouseStart = 5000;

	public const int MineDurationMs = 8000;

	public const int MineClicks = 6;

	public const int MineCooldownMs = 4000;

	public const int PickaxeDurability = 500;

	public const float MineMaxDistance = 4f;

	public const float StoneShapeRadius = 2.75f;

	public const float StoneSpawnZBias = 0f;

	public const float StonesSyncRadius = 760f;

	public const string MineHitSound = "cloud/sound/jobs/shaxta/kirka2.ogg";

	public static readonly Vector3 StonesAreaBlip = new Vector3(-1520f, 4485f, 20f);

	public const string StonesAreaName = "Каменный карьер";

	public static readonly string[] StoneModels = new string[3] { "prop_coral_stone_04", "prop_rock_3_d", "prop_rock_3_h" };

	public const int IronPrice = 1000000;

	public const int SandPrice = 500000;

	public const int WoodPrice = 250000;

	public static readonly string[] WarehouseNames = new string[3] { "Склад Палето", "Склад Зерно", "Склад Ламеса" };

	public static readonly string[] PedKeys = new string[3] { "Stock_Paleto_Ped", "Stock_Zerno_Ped", "Stock_LAMESA_Ped" };

	public static readonly string[] AutoKeys = new string[3] { "Stock_Paleto_Auto", "Stock_Zerno_Auto", "Stock_LAMESA_Auto" };

	private static Dictionary<uint, int>? _capacityByHash;

	public static int GetVehicleCapacity(uint model)
	{
		EnsureCapacity();
		Dictionary<uint, int> capacityByHash = _capacityByHash;
		if (capacityByHash == null || !capacityByHash.TryGetValue(model, out var value))
		{
			return 0;
		}
		return value;
	}

	public static bool IsResourceVehicle(uint model)
	{
		return GetVehicleCapacity(model) > 0;
	}

	private static void EnsureCapacity()
	{
		Dictionary<uint, int> map;
		if (_capacityByHash == null)
		{
			map = new Dictionary<uint, int>();
			_capacityByHash = map;
			add(100, new string[8] { "hellion", "hellion2", "hellon", "hellon2", "bobcatxl", "bobcarxl", "ram", "urban" });
			add(400, new string[5] { "nspeedo", "burrito3", "dsprinter", "msprinter", "vclass" });
			add(1000, new string[2] { "mule", "benson" });
			add(2500, new string[2] { "pounder", "rallytruck" });
		}
		void add(int capacity, params string[] names)
		{
			foreach (string input in names)
			{
				map[NAPI.Util.GetHashKey(input)] = capacity;
			}
		}
	}
}
