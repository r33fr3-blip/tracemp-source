using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.World;

internal class TrashBin : Script
{
	public class TrashBinData
	{
		public int Id { get; set; }

		public Vector3? Position { get; set; }

		public Vector3? Rotation { get; set; }

		public ExtColShape? ColShape { get; set; }
	}

	public class TrashBinLootItem
	{
		public ItemId ItemId { get; set; }

		public string? ItemData { get; set; }

		public int MinCount { get; set; }

		public int MaxCount { get; set; }

		public TrashBinLootItem(ItemId itemId, string itemData = "", int minCount = 1, int maxCount = 1)
		{
			ItemId = itemId;
			ItemData = itemData;
			MinCount = minCount;
			MaxCount = maxCount;
		}
	}

	private static readonly nLog Log = new nLog("World.TrashBin");

	private static List<TrashBinData> TrashBins = new List<TrashBinData>();

	private const int MaxSlots = 20;

	private const int OtherId = 14;

	private const int ClearBatchSize = 10;

	private const int SpawnBatchSize = 2;

	private const int ChunkDelayMs = 75;

	private const int SpawnAfterClearMs = 300000;

	private static bool _clearInProgress;

	private static bool _spawnInProgress;

	private static List<TrashBinData>? _pendingClear;

	private static int _pendingClearIndex;

	private static int _clearedItemCount;

	private static List<TrashBinData>? _pendingSpawn;

	private static int _pendingSpawnIndex;

	private static int _spawnedBinCount;

	private static int _spawnedItemCount;

	private static readonly List<TrashBinLootItem> LootItems = new List<TrashBinLootItem>
	{
		new TrashBinLootItem(ItemId.HealthKit),
		new TrashBinLootItem(ItemId.Knife),
		new TrashBinLootItem(ItemId.Vape),
		new TrashBinLootItem(ItemId.Bong),
		new TrashBinLootItem(ItemId.Pizza),
		new TrashBinLootItem(ItemId.Glasses),
		new TrashBinLootItem(ItemId.Bracelets),
		new TrashBinLootItem(ItemId.Leg, "0_0_0"),
		new TrashBinLootItem(ItemId.Mask, "0_0_0"),
		new TrashBinLootItem(ItemId.Guitar),
		new TrashBinLootItem(ItemId.Ball),
		new TrashBinLootItem(ItemId.SimCard),
		new TrashBinLootItem(ItemId.Iron),
		new TrashBinLootItem(ItemId.Boombox),
		new TrashBinLootItem(ItemId.Alcofour)
	};

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.World.TrashBin.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Initialize();
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void Initialize()
	{
		try
		{
			int num = 1;
			(Vector3, Vector3)[] items = TrashBinCoordinates.Items;
			for (int i = 0; i < items.Length; i++)
			{
				(Vector3, Vector3) tuple = items[i];
				ExtColShape colShape = CustomColShape.CreateCylinderColShape(tuple.Item1, 2f, 2f, 0u, ColShapeEnums.TrashBin, num);
				TrashBins.Add(new TrashBinData
				{
					Id = num,
					Position = tuple.Item1,
					Rotation = tuple.Item2,
					ColShape = colShape
				});
				num++;
			}
			Log.Write($"Инициализировано мусорок: {TrashBins.Count}", nLog.Type.Success);
			Timers.Start("trash.clear", 3600000, () =>
			{
				ClearAllTrashBins();
			}, isnapitask: true);
		}
		catch (Exception ex)
		{
			Log.Write("Initialize Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.TrashBin, false, false)]
	public static void OnTrashBinInteraction(ExtPlayer player, int trashId)
	{
		try
		{
			if (player.IsCharacterData() && player.GetSessionData() != null && TrashBins.FirstOrDefault((TrashBinData t) => t.Id == trashId) != null)
			{
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "trash", trashId.ToString(), 14, 20);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnTrashBinInteraction Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void ClearAllTrashBins()
	{
		try
		{
			if (_clearInProgress)
			{
				Log.Write("TrashBin clear already in progress", nLog.Type.Warn);
			}
			else if (TrashBins.Count != 0)
			{
				_pendingClear = TrashBins.ToList();
				_pendingClearIndex = 0;
				_clearedItemCount = 0;
				_clearInProgress = true;
				ProcessClearChunk();
			}
		}
		catch (Exception ex)
		{
			_clearInProgress = false;
			_pendingClear = null;
			Log.Write("ClearAllTrashBins Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	private static void ProcessClearChunk()
	{
		Trigger.SetTask(() =>
		{
			try
			{
				List<TrashBinData> pendingClear = _pendingClear;
				if (pendingClear == null)
				{
					_clearInProgress = false;
				}
				else
				{
					int num = Math.Min(_pendingClearIndex + 10, pendingClear.Count);
					int num2 = 0;
					for (int i = _pendingClearIndex; i < num; i++)
					{
						TrashBinData trashBinData = pendingClear[i];
						string text = $"trash_{trashBinData.Id}";
						if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("trash", out var value2) && value2 != null)
						{
							num2 += Enumerable.Count(value2.Values, (InventoryItemData item) => item != null && item.ItemId != ItemId.Debug);
						}
						NeptuneEvo.Chars.Repository.RemoveAll(text);
					}
					_clearedItemCount += num2;
					_pendingClearIndex = num;
					bool hasMore = _pendingClearIndex < pendingClear.Count;
					int totalBins = pendingClear.Count;
					int totalCleared = _clearedItemCount;
					Trigger.SetMainTask(() =>
					{
						if (hasMore)
						{
							Timers.StartOnce(75, () =>
							{
								Trigger.SetMainTask(ProcessClearChunk, "ProcessClearChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 223);
							}, isnapitask: true, "ProcessClearChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 223);
						}
						else
						{
							Log.Write($"Очищено мусорок: {totalBins}, удалено предметов: {totalCleared}");
							_pendingClear = null;
							_pendingClearIndex = 0;
							_clearInProgress = false;
							Timers.StartOnce("trash.spawn", 300000, () =>
							{
								SpawnLootInTrashBins();
							}, isnapitask: true);
						}
					}, "ProcessClearChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 219);
				}
			}
			catch (Exception ex)
			{
				_pendingClear = null;
				_pendingClearIndex = 0;
				_clearInProgress = false;
				Log.Write("ProcessClearChunk Exception: " + ex.ToString(), nLog.Type.Error);
			}
		}, "ProcessClearChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 186);
	}

	public static int GetTrashBinId(ExtColShape colShape)
	{
		return TrashBins.FirstOrDefault((TrashBinData t) => t.ColShape == colShape)?.Id ?? (-1);
	}

	public static void SpawnLootInTrashBins()
	{
		try
		{
			if (_spawnInProgress)
			{
				Log.Write("TrashBin spawn already in progress", nLog.Type.Warn);
				return;
			}
			if (TrashBins.Count == 0 || LootItems.Count == 0)
			{
				Log.Write("Нет мусорок или предметов лута для спавна", nLog.Type.Warn);
				return;
			}
			int val = ThreadSafeRandom.Next(5, 16);
			_pendingSpawn = TrashBins.OrderBy((TrashBinData x) => ThreadSafeRandom.Next()).Take(Math.Min(val, TrashBins.Count)).ToList();
			_pendingSpawnIndex = 0;
			_spawnedBinCount = 0;
			_spawnedItemCount = 0;
			_spawnInProgress = true;
			ProcessSpawnChunk();
		}
		catch (Exception ex)
		{
			_spawnInProgress = false;
			_pendingSpawn = null;
			Log.Write("SpawnLootInTrashBins Exception: " + ex.ToString(), nLog.Type.Error);
		}
	}

	private static void ProcessSpawnChunk()
	{
		Trigger.SetTask(() =>
		{
			try
			{
				List<TrashBinData> pendingSpawn = _pendingSpawn;
				if (pendingSpawn == null)
				{
					_spawnInProgress = false;
				}
				else
				{
					int num = Math.Min(_pendingSpawnIndex + 2, pendingSpawn.Count);
					int num2 = 0;
					int num3 = 0;
					for (int i = _pendingSpawnIndex; i < num; i++)
					{
						TrashBinData trashBinData = pendingSpawn[i];
						string locationName = $"trash_{trashBinData.Id}";
						string location = "trash";
						int num4 = ThreadSafeRandom.Next(1, 4);
						int num5 = 0;
						for (int j = 0; j < num4; j++)
						{
							TrashBinLootItem trashBinLootItem = LootItems[ThreadSafeRandom.Next(0, LootItems.Count)];
							int count = ThreadSafeRandom.Next(trashBinLootItem.MinCount, trashBinLootItem.MaxCount + 1);
							if (NeptuneEvo.Chars.Repository.AddNewItem(null, locationName, location, trashBinLootItem.ItemId, count, trashBinLootItem.ItemData, stack: true, 20, isInfo: false) != -1)
							{
								num5++;
								num3++;
							}
						}
						if (num5 > 0)
						{
							num2++;
						}
					}
					_spawnedBinCount += num2;
					_spawnedItemCount += num3;
					_pendingSpawnIndex = num;
					bool hasMore = _pendingSpawnIndex < pendingSpawn.Count;
					int totalBins = _spawnedBinCount;
					int totalItems = _spawnedItemCount;
					Trigger.SetMainTask(() =>
					{
						if (hasMore)
						{
							Timers.StartOnce(75, () =>
							{
								Trigger.SetMainTask(ProcessSpawnChunk, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 333);
							}, isnapitask: true, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 333);
						}
						else
						{
							Log.Write($"Спавн лута завершен: обработано мусорок {totalBins}, создано предметов {totalItems}", nLog.Type.Success);
							_pendingSpawn = null;
							_pendingSpawnIndex = 0;
							_spawnInProgress = false;
						}
					}, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 329);
				}
			}
			catch (Exception ex)
			{
				_pendingSpawn = null;
				_pendingSpawnIndex = 0;
				_spawnInProgress = false;
				Log.Write("ProcessSpawnChunk Exception: " + ex.ToString(), nLog.Type.Error);
			}
		}, "ProcessSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\TrashBin.cs", 284);
	}
}
