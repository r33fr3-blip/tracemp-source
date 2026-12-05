using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.Organizations;

public static class FamilyWarehouseConfig
{
	public sealed class Building
	{
		public int Id;

		public long Price;

		public int Capacity;

		public Vector3 Entrance;

		public Vector3 EntranceRotation;

		public Vector3 Unload;

		public Vector3 UnloadRotation;

		public Vector3 QuickSets
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return new Vector3(1088.5167, -3103.0513, -38.9999);
					}
					return new Vector3(1048.1571, -3102.6416, -38.99992);
				}
				return new Vector3(996.7626, -3099.4146, -38.999886);
			}
		}

		public float StockHeading
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return 137.1837f;
					}
					return -23.416374f;
				}
				return 144.10503f;
			}
		}

		public float QuickSetsHeading
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return -44.627266f;
					}
					return -94.42302f;
				}
				return -93.56358f;
			}
		}

		public Vector3 ArrivalRotation
		{
			get
			{
				float z;
				if (Capacity == 16000)
				{
					z = -150.98543f;
				}
				else
				{
					z = ((Capacity == 8000) ? (-111.623215f) : (-89.31224f));
				}
				return new Vector3(0f, 0f, z);
			}
		}

		public string Size
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return "Малый";
					}
					return "Средний";
				}
				return "Большой";
			}
		}

		public string Scene
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return "familyWarehouseSmall";
					}
					return "familyWarehouseMedium";
				}
				return "familyWarehouseLarge";
			}
		}

		public Vector3 Arrival
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return new Vector3(1088.6162, -3099.4358, -38.9999);
					}
					return new Vector3(1049.5438, -3097.6685, -38.99992);
				}
				return new Vector3(993.09796, -3099.2222, -38.995884);
			}
		}

		public Vector3 Exit
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return new Vector3(1087.5585, -3099.4268, -38.99989);
					}
					return new Vector3(1048.3402, -3097.1943, -38.99992);
				}
				return new Vector3(992.517, -3097.8645, -38.995888);
			}
		}

		public Vector3 Stock
		{
			get
			{
				if (Capacity != 16000)
				{
					if (Capacity != 8000)
					{
						return new Vector3(1093.1871, -3098.0469, -38.9999);
					}
					return new Vector3(1050.4232, -3108.4485, -38.99992);
				}
				return new Vector3(1001.8331, -3093.2695, -38.999886);
			}
		}

		public Building(int id, long price, int capacity, Vector3 entrance, Vector3 entranceRotation, Vector3 unload, Vector3 unloadRotation)
		{
			Id = id;
			Price = price;
			Capacity = capacity;
			Entrance = entrance;
			EntranceRotation = entranceRotation;
			Unload = unload;
			UnloadRotation = unloadRotation;
		}
	}

	public static IReadOnlyList<Building> Buildings { get; } = new Building[9]
	{
		new Building(1, 15200000L, 16000, new Vector3(-1161.3167, -2163.6082, 13.380745), new Vector3(0.0, 0.0, 136.31279), new Vector3(-1154.6188, -2173.2092, 13.243403), new Vector3(0.0, 0.0, 80.798904)),
		new Building(2, 13600000L, 16000, new Vector3(-863.21234, -2717.7346, 13.936759), new Vector3(0.0, 0.0, 58.402008), new Vector3(-875.19525, -2734.0205, 13.862985), new Vector3(0.0, 0.0, 63.69614)),
		new Building(3, 12000000L, 16000, new Vector3(-1801.0166, -2813.5815, 13.944261), new Vector3(0.0, 0.0, 148.1272), new Vector3(-1819.8663, -2807.5813, 13.944282), new Vector3(0.0, 0.0, 144.15085)),
		new Building(4, 7600000L, 8000, new Vector3(1183.2266, -3322.0645, 6.02876), new Vector3(0.0, 0.0, 85.88106), new Vector3(1190.4501, -3327.9565, 5.5287457), new Vector3(0.0, 0.0, -174.39075)),
		new Building(5, 6800000L, 8000, new Vector3(-658.88995, -2369.392, 13.944525), new Vector3(0.0, 0.0, 59.570843), new Vector3(-665.6895, -2379.1072, 13.905099), new Vector3(0.0, 0.0, 74.416176)),
		new Building(6, 6000000L, 8000, new Vector3(-1295.3553, -2377.157, 14.093902), new Vector3(0.0, 0.0, 156.09131), new Vector3(-1279.3741, -2387.2283, 13.945152), new Vector3(0.0, 0.0, 154.90527)),
		new Building(7, 3800000L, 4000, new Vector3(822.163, -3187.9526, 5.9888096), new Vector3(0.0, 0.0, 106.1523), new Vector3(820.9408, -3193.9185, 5.9008217), new Vector3(0.0, 0.0, 89.14693)),
		new Building(8, 3400000L, 4000, new Vector3(-253.02997, -2591.0554, 6.000637), new Vector3(0.0, 0.0, 89.060974), new Vector3(-253.43436, -2586.164, 6.0006332), new Vector3(0.0, 0.0, 93.3467)),
		new Building(9, 3000000L, 4000, new Vector3(257.16476, -3062.3933, 5.8629913), new Vector3(0.0, 0.0, 54.557457), new Vector3(255.89426, -3056.5283, 5.8252745), new Vector3(0.0, 0.0, 135.54503))
	};

	public static Building? Get(int building)
	{
		if (building < 1 || building > Buildings.Count)
		{
			return null;
		}
		return Buildings[building - 1];
	}

	public static Building? FromSlot(int slot)
	{
		if (slot < 1 || slot > 180)
		{
			return null;
		}
		return Get((slot - 1) / 20 + 1);
	}

	public static uint Dimension(int slot)
	{
		return checked((uint)(700000 + slot));
	}
}
