using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Organizations;

public static class FamilyWarehouseShelves
{
	private sealed class Shelf
	{
		public int Slot;

		public int Capacity;

		public int Target;

		public readonly List<GTANetworkAPI.Object> Objects = new List<GTANetworkAPI.Object>();
	}

	private static readonly Dictionary<int, Shelf> Shelves = new Dictionary<int, Shelf>();

	private static readonly HashSet<int> DirtyFamilies = new HashSet<int>();

	private static readonly nLog Log = new nLog("FamilyWarehouseShelves");

	private static int running;

	private static int pending;

	private static readonly Dictionary<int, (Vector3 Position, float Heading)[]> Positions = new Dictionary<int, (Vector3, float)[]>
	{
		[4000] = new (Vector3, float)[16]
		{
			(new Vector3(1088.7609, -3096.6815, -39.9959), 0f),
			(new Vector3(1091.2859, -3096.6815, -39.9959), 0f),
			(new Vector3(1088.7609, -3096.6815, -37.7889), 0f),
			(new Vector3(1091.2859, -3096.6815, -37.7889), 0f),
			(new Vector3(1095.0609, -3096.6815, -39.9959), 0f),
			(new Vector3(1097.5859, -3096.6815, -39.9959), 0f),
			(new Vector3(1095.0609, -3096.6815, -37.7889), 0f),
			(new Vector3(1097.5859, -3096.6815, -37.7889), 0f),
			(new Vector3(1101.2609, -3096.6815, -39.9959), 0f),
			(new Vector3(1103.7859, -3096.6815, -39.9959), 0f),
			(new Vector3(1101.2609, -3096.6815, -37.7889), 0f),
			(new Vector3(1103.7859, -3096.6815, -37.7889), 0f),
			(new Vector3(1090.0859, -3102.4065, -39.9959), 180f),
			(new Vector3(1092.1359, -3102.4065, -39.9959), 180f),
			(new Vector3(1094.4159, -3102.4065, -39.9959), 180f),
			(new Vector3(1096.4359, -3102.4065, -39.9959), 180f)
		},
		[8000] = new (Vector3, float)[42]
		{
			(new Vector3(1053.1006, -3095.4485, -39.9997), 0f),
			(new Vector3(1055.5256, -3095.4485, -39.9997), 0f),
			(new Vector3(1057.9506, -3095.4485, -39.9997), 0f),
			(new Vector3(1060.3756, -3095.4485, -39.9997), 0f),
			(new Vector3(1062.8006, -3095.4485, -39.9997), 0f),
			(new Vector3(1065.2256, -3095.4485, -39.9997), 0f),
			(new Vector3(1067.6506, -3095.4485, -39.9997), 0f),
			(new Vector3(1053.1006, -3095.4485, -37.7887), 0f),
			(new Vector3(1055.5256, -3095.4485, -37.7887), 0f),
			(new Vector3(1057.9506, -3095.4485, -37.7887), 0f),
			(new Vector3(1060.3756, -3095.4485, -37.7887), 0f),
			(new Vector3(1062.8006, -3095.4485, -37.7887), 0f),
			(new Vector3(1065.2256, -3095.4485, -37.7887), 0f),
			(new Vector3(1067.6506, -3095.4485, -37.7887), 0f),
			(new Vector3(1053.1006, -3102.6485, -39.9997), 180f),
			(new Vector3(1055.5256, -3102.6485, -39.9997), 0f),
			(new Vector3(1057.9506, -3102.6485, -39.9997), 180f),
			(new Vector3(1060.3756, -3102.6485, -39.9997), 180f),
			(new Vector3(1062.8006, -3102.6485, -39.9997), 0f),
			(new Vector3(1065.2256, -3102.6485, -39.9997), 0f),
			(new Vector3(1067.6506, -3102.6485, -39.9997), 0f),
			(new Vector3(1053.1006, -3102.6485, -37.7887), 0f),
			(new Vector3(1055.5256, -3102.6485, -37.7887), 180f),
			(new Vector3(1057.9506, -3102.6485, -37.7887), 180f),
			(new Vector3(1060.3756, -3102.6485, -37.7887), 0f),
			(new Vector3(1062.8006, -3102.6485, -37.7887), 180f),
			(new Vector3(1065.2256, -3102.6485, -37.7887), 0f),
			(new Vector3(1067.6506, -3102.6485, -37.7887), 180f),
			(new Vector3(1053.1006, -3109.8485, -39.9997), 180f),
			(new Vector3(1055.5256, -3109.8485, -39.9997), 180f),
			(new Vector3(1057.9506, -3109.8485, -39.9997), 180f),
			(new Vector3(1060.3756, -3109.8485, -39.9997), 180f),
			(new Vector3(1062.8006, -3109.8485, -39.9997), 180f),
			(new Vector3(1065.2256, -3109.8485, -39.9997), 180f),
			(new Vector3(1067.6506, -3109.8485, -39.9997), 180f),
			(new Vector3(1053.1006, -3109.8485, -37.7887), 180f),
			(new Vector3(1055.5256, -3109.8485, -37.7887), 180f),
			(new Vector3(1057.9506, -3109.8485, -37.7887), 180f),
			(new Vector3(1060.3756, -3109.8485, -37.7887), 180f),
			(new Vector3(1062.8006, -3109.8485, -37.7887), 180f),
			(new Vector3(1065.2256, -3109.8485, -37.7887), 180f),
			(new Vector3(1067.6506, -3109.8485, -37.7887), 180f)
		},
		[16000] = new (Vector3, float)[111]
		{
			(new Vector3(1003.6301, -3091.604, -39.9947), 0f),
			(new Vector3(1006.0551, -3091.604, -39.9947), 0f),
			(new Vector3(1008.4801, -3091.604, -39.9947), 0f),
			(new Vector3(1010.9051, -3091.604, -39.9947), 0f),
			(new Vector3(1013.3301, -3091.604, -39.9947), 0f),
			(new Vector3(1015.7551, -3091.604, -39.9947), 0f),
			(new Vector3(1018.1801, -3091.604, -39.9947), 0f),
			(new Vector3(1003.6301, -3091.604, -37.7857), 0f),
			(new Vector3(1006.0551, -3091.604, -37.7857), 0f),
			(new Vector3(1008.4801, -3091.604, -37.7857), 0f),
			(new Vector3(1010.9051, -3091.604, -37.7857), 0f),
			(new Vector3(1013.3301, -3091.604, -37.7857), 0f),
			(new Vector3(1015.7551, -3091.604, -37.7857), 0f),
			(new Vector3(1018.1801, -3091.604, -37.7857), 0f),
			(new Vector3(1003.6301, -3091.604, -35.7557), 0f),
			(new Vector3(1006.0551, -3091.604, -35.7557), 0f),
			(new Vector3(1008.4801, -3091.604, -35.7557), 0f),
			(new Vector3(1010.9051, -3091.604, -35.7557), 0f),
			(new Vector3(1013.3301, -3091.604, -35.7557), 0f),
			(new Vector3(1015.7551, -3091.604, -35.7557), 0f),
			(new Vector3(1018.1801, -3091.604, -35.7557), 0f),
			(new Vector3(1003.6301, -3096.954, -39.9947), 180f),
			(new Vector3(1006.0551, -3096.954, -39.9947), 180f),
			(new Vector3(1008.4801, -3096.954, -39.9947), 0f),
			(new Vector3(1010.9051, -3096.954, -39.9947), 180f),
			(new Vector3(1013.3301, -3096.954, -39.9947), 0f),
			(new Vector3(1015.7551, -3096.954, -39.9947), 0f),
			(new Vector3(1018.1801, -3096.954, -39.9947), 180f),
			(new Vector3(1003.6301, -3096.954, -37.7857), 180f),
			(new Vector3(1006.0551, -3096.954, -37.7857), 0f),
			(new Vector3(1008.4801, -3096.954, -37.7857), 180f),
			(new Vector3(1010.9051, -3096.954, -37.7857), 180f),
			(new Vector3(1013.3301, -3096.954, -37.7857), 180f),
			(new Vector3(1015.7551, -3096.954, -37.7857), 0f),
			(new Vector3(1018.1801, -3096.954, -37.7857), 0f),
			(new Vector3(1003.6301, -3096.954, -35.7557), 0f),
			(new Vector3(1006.0551, -3096.954, -35.7557), 180f),
			(new Vector3(1008.4801, -3096.954, -35.7557), 180f),
			(new Vector3(1010.9051, -3096.954, -35.7557), 0f),
			(new Vector3(1013.3301, -3096.954, -35.7557), 0f),
			(new Vector3(1015.7551, -3096.954, -35.7557), 180f),
			(new Vector3(1018.1801, -3096.954, -35.7557), 180f),
			(new Vector3(1003.6301, -3102.804, -39.9947), 180f),
			(new Vector3(1006.0551, -3102.804, -39.9947), 0f),
			(new Vector3(1008.4801, -3102.804, -39.9947), 0f),
			(new Vector3(1010.9051, -3102.804, -39.9947), 180f),
			(new Vector3(1013.3301, -3102.804, -39.9947), 180f),
			(new Vector3(1015.7551, -3102.804, -39.9947), 0f),
			(new Vector3(1018.1801, -3102.804, -39.9947), 0f),
			(new Vector3(1003.6301, -3102.804, -37.7857), 180f),
			(new Vector3(1006.0551, -3102.804, -37.7857), 0f),
			(new Vector3(1008.4801, -3102.804, -37.7857), 0f),
			(new Vector3(1010.9051, -3102.804, -37.7857), 0f),
			(new Vector3(1013.3301, -3102.804, -37.7857), 180f),
			(new Vector3(1015.7551, -3102.804, -37.7857), 180f),
			(new Vector3(1018.1801, -3102.804, -37.7857), 0f),
			(new Vector3(1003.6301, -3102.804, -35.7557), 180f),
			(new Vector3(1006.0551, -3102.804, -35.7557), 0f),
			(new Vector3(1008.4801, -3102.804, -35.7557), 0f),
			(new Vector3(1010.9051, -3102.804, -35.7557), 180f),
			(new Vector3(1013.3301, -3102.804, -35.7557), 180f),
			(new Vector3(1015.7551, -3102.804, -35.7557), 0f),
			(new Vector3(1018.1801, -3102.804, -35.7557), 180f),
			(new Vector3(1003.6301, -3108.504, -39.9947), 180f),
			(new Vector3(1006.0551, -3108.504, -39.9947), 180f),
			(new Vector3(1008.4801, -3108.504, -39.9947), 0f),
			(new Vector3(1010.9051, -3108.504, -39.9947), 180f),
			(new Vector3(1013.3301, -3108.504, -39.9947), 0f),
			(new Vector3(1015.7551, -3108.504, -39.9947), 0f),
			(new Vector3(1018.1801, -3108.504, -39.9947), 180f),
			(new Vector3(1003.6301, -3108.504, -37.7857), 180f),
			(new Vector3(1006.0551, -3108.504, -37.7857), 0f),
			(new Vector3(1008.4801, -3108.504, -37.7857), 0f),
			(new Vector3(1010.9051, -3108.504, -37.7857), 0f),
			(new Vector3(1013.3301, -3108.504, -37.7857), 180f),
			(new Vector3(1015.7551, -3108.504, -37.7857), 0f),
			(new Vector3(1018.1801, -3108.504, -37.7857), 180f),
			(new Vector3(1003.6301, -3108.504, -35.7557), 180f),
			(new Vector3(1006.0551, -3108.504, -35.7557), 0f),
			(new Vector3(1008.4801, -3108.504, -35.7557), 0f),
			(new Vector3(1010.9051, -3108.504, -35.7557), 180f),
			(new Vector3(1013.3301, -3108.504, -35.7557), 180f),
			(new Vector3(1015.7551, -3108.504, -35.7557), 0f),
			(new Vector3(1018.1801, -3108.504, -35.7557), 180f),
			(new Vector3(1026.7551, -3091.594, -39.9947), 270f),
			(new Vector3(1026.7551, -3094.014, -39.9947), 270f),
			(new Vector3(1026.7551, -3096.434, -39.9947), 270f),
			(new Vector3(1026.7551, -3091.594, -37.7857), 270f),
			(new Vector3(1026.7551, -3094.014, -37.7857), 270f),
			(new Vector3(1026.7551, -3096.434, -37.7857), 270f),
			(new Vector3(1026.7551, -3091.594, -35.7557), 270f),
			(new Vector3(1026.7551, -3094.014, -35.7557), 270f),
			(new Vector3(1026.7551, -3096.434, -35.7557), 270f),
			(new Vector3(1026.7551, -3106.529, -39.9947), 270f),
			(new Vector3(1026.7551, -3108.889, -39.9947), 270f),
			(new Vector3(1026.7551, -3111.384, -39.9947), 270f),
			(new Vector3(1026.7551, -3106.529, -37.7857), 270f),
			(new Vector3(1026.7551, -3108.889, -37.7857), 270f),
			(new Vector3(1026.7551, -3111.384, -37.7857), 270f),
			(new Vector3(1026.7551, -3106.529, -35.7557), 270f),
			(new Vector3(1026.7551, -3108.889, -35.7557), 270f),
			(new Vector3(1026.7551, -3111.384, -35.7557), 270f),
			(new Vector3(993.3551, -3111.304, -39.9947), 90f),
			(new Vector3(993.3551, -3108.954, -39.9947), 90f),
			(new Vector3(993.3551, -3106.604, -39.9947), 90f),
			(new Vector3(993.3551, -3111.304, -37.7857), 90f),
			(new Vector3(993.3551, -3108.954, -37.7857), 90f),
			(new Vector3(993.3551, -3106.604, -37.7857), 90f),
			(new Vector3(993.3551, -3111.304, -35.7557), 90f),
			(new Vector3(993.3551, -3108.954, -35.7557), 90f),
			(new Vector3(993.3551, -3106.604, -35.7557), 90f)
		}
	};

	public static void Initialize()
	{
		Timers.Start("familyWarehouseShelves", 10000, () =>
		{
			Refresh(changedOnly: false);
		}, isnapitask: true);
		Timers.Start("familyWarehouseShelfStep", 100, Step, isnapitask: true);
	}

	public static void RefreshBag(string bag)
	{
		if (bag.StartsWith("Organization_", StringComparison.Ordinal) && int.TryParse(bag.Substring(13), out var id))
		{
			Trigger.SetMainTaskCoalesced($"family-warehouse-shelves:{id}", () =>
			{
				DirtyFamilies.Add(id);
				Refresh(changedOnly: true);
			}, "RefreshBag", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseShelves.cs", 220);
		}
	}

	private static void Refresh(bool changedOnly)
	{
		HashSet<int> occupied = (from player in NeptuneEvo.Character.Repository.GetPlayers()
			select (int)(player.Dimension - 700000) into slot
			where FamilyWarehouseConfig.FromSlot(slot) != null
			select slot).Distinct().ToHashSet();
		foreach (Shelf value2 in Shelves.Values)
		{
			if (!occupied.Contains(value2.Slot))
			{
				value2.Target = 0;
			}
		}
		if (occupied.Count == 0)
		{
			DirtyFamilies.Clear();
			return;
		}
		if (Interlocked.CompareExchange(ref running, 1, 0) != 0)
		{
			Interlocked.Exchange(ref pending, 1);
			return;
		}
		Interlocked.Exchange(ref pending, 0);
		(int Id, int WarehouseSlot)[] families = (from family in Manager.EnumerateOrganizations()
			where occupied.Contains(family.WarehouseSlot) && (!changedOnly || DirtyFamilies.Contains(family.Id))
			select (Id: family.Id, WarehouseSlot: family.WarehouseSlot)).ToArray();
		DirtyFamilies.Clear();
		if (families.Length == 0)
		{
			Interlocked.Exchange(ref running, 0);
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 7;
			try
			{
				using (SqlExecutionScope.Enter(ct))
				{
					(int Id, int WarehouseSlot)[] array = families;
					for (int i = 0; i < array.Length; i++)
					{
						(int Id, int WarehouseSlot) family = array[i];
						string bag = $"Organization_{family.Id}";
						MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
						await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct).ConfigureAwait(continueOnCapturedContext: false);
						decimal weight = await FamilyWarehouses.WeightAsync(connection, tx, await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "Organization", includeInvalidSlots: true, includeRamOccupancy: false, forUpdate: false).ConfigureAwait(continueOnCapturedContext: false), forUpdate: false).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Manager.GetOrganizationData(family.Id)?.WarehouseSlot == family.WarehouseSlot && NeptuneEvo.Character.Repository.GetPlayers().Any((ExtPlayer player) => player.Dimension == FamilyWarehouseConfig.Dimension(family.WarehouseSlot)))
							{
								int capacity = FamilyWarehouseConfig.FromSlot(family.WarehouseSlot).Capacity;
								if (!Shelves.TryGetValue(family.WarehouseSlot, out Shelf value))
								{
									Dictionary<int, Shelf> shelves = Shelves;
									int item = family.WarehouseSlot;
									Shelf shelf = new Shelf
									{
										Slot = family.WarehouseSlot,
										Capacity = capacity
									};
									value = shelf;
									shelves[item] = shelf;
								}
								value.Target = Math.Clamp((int)Math.Ceiling(weight / (decimal)capacity * (decimal)Positions[capacity].Length), 0, Positions[capacity].Length);
							}
						}, ct, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseShelves.cs", 259).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Shelf refresh failed: {arg}");
			}
			finally
			{
				Interlocked.Exchange(ref running, 0);
				if (Interlocked.Exchange(ref pending, 0) != 0)
				{
					Trigger.SetMainTaskCoalesced("family-warehouse-shelves", () =>
					{
						Refresh(changedOnly: true);
					}, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseShelves.cs", 275);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseShelves.cs", 244) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref running, 0);
		}
	}

	private static void Step()
	{
		int num = 4;
		foreach (Shelf value in Shelves.Values)
		{
			while (value.Objects.Count != value.Target && num-- > 0)
			{
				if (value.Objects.Count > value.Target)
				{
					int index = value.Objects.Count - 1;
					if (value.Objects[index].Exists)
					{
						value.Objects[index].Delete();
					}
					value.Objects.RemoveAt(index);
				}
				else
				{
					(Vector3, float) tuple = Positions[value.Capacity][value.Objects.Count];
					value.Objects.Add(NAPI.Object.CreateObject(NAPI.Util.GetHashKey("ex_prop_crate_closed_sc"), tuple.Item1, new Vector3(0f, 0f, tuple.Item2), byte.MaxValue, FamilyWarehouseConfig.Dimension(value.Slot)));
				}
			}
			if (num <= 0)
			{
				break;
			}
		}
		int[] array = (from pair in Shelves
			where pair.Value.Target == 0 && pair.Value.Objects.Count == 0
			select pair.Key).ToArray();
		foreach (int key in array)
		{
			Shelves.Remove(key);
		}
	}
}
