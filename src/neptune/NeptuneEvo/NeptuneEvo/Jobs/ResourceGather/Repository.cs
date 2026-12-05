using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Jobs.ResourceGather;

internal class Repository : Script
{
	private static readonly nLog Log = new nLog("Jobs.ResourceGather");

	private const string DataMineClicks = "RG_MINE_CLICKS";

	private const string DataMinePoint = "RG_MINE_POINT";

	private const string DataMineAnimGen = "RG_MINE_ANIM_GEN";

	private const int HitAnimStopMs = 1000;

	private static readonly ConcurrentDictionary<int, StoneSlot> ActiveStones = new ConcurrentDictionary<int, StoneSlot>();

	private static readonly ConcurrentDictionary<int, int> PlayerMineStone = new ConcurrentDictionary<int, int>();

	private static readonly ConcurrentDictionary<int, SellSession> SellSessions = new ConcurrentDictionary<int, SellSession>();

	private static readonly ConcurrentDictionary<int, DateTime> LastMineFinish = new ConcurrentDictionary<int, DateTime>();

	private static readonly WarehouseStock[] Warehouses = new WarehouseStock[3];

	private static readonly ExtTextLabel[] WarehouseLabels = new ExtTextLabel[3];

	private static bool _bootCompleted;

	private static string? RespawnTimerId;

	private static List<int>? _pendingStoneWave;

	private static int _pendingStoneWaveIndex;

	private static int _pendingStoneWaveSpawned;

	private static bool _stoneWaveRunning;

	private const int StoneWaveBatchSize = 16;

	private const int StoneWaveChunkDelayMs = 40;

	private const int StoneWaveBootBackoffMs = 1000;

	private static List<int>? _pendingStoneClear;

	private static int _pendingStoneClearIndex;

	private static readonly ItemId[] WoodItems = new ItemId[3]
	{
		ItemId.WoodOak,
		ItemId.WoodMaple,
		ItemId.WoodPine
	};

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId >= 0)
		{
			LastMineFinish.TryRemove(playerId, out var _);
			PlayerMineStone.TryRemove(playerId, out var _);
			SellSessions.TryRemove(playerId, out SellSession _);
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.ResourceGather.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	public static void BootBlocking()
	{
		if (_bootCompleted)
		{
			return;
		}
		try
		{
			LoadWarehouses();
			Main.CreateBlip(new Main.BlipData(618, "Каменный карьер", Config.StonesAreaBlip, 21, shortRange1: true, 0.9f));
			for (int i = 0; i < 3; i++)
			{
				(Vector3, float) tuple = Points.Stocks[Config.PedKeys[i]];
				CustomColShape.CreateSphereColShape(tuple.Item1, 2f, 0u, ColShapeEnums.ResourceStockPed, i);
				Main.CreateBlip(new Main.BlipData(478, Config.WarehouseNames[i], tuple.Item1, 46, shortRange1: true, 0.7f));
				WarehouseLabels[i] = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(FormatWarehouseLabel(i)), tuple.Item1 + new Vector3(0f, 0f, 1.1f), 8f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
				CustomColShape.CreateSphereColShape(Points.Stocks[Config.AutoKeys[i]].Pos, 4f, 0u, ColShapeEnums.ResourceStockAuto, i);
			}
			SpawnWave();
			RespawnTimerId = Timers.Start("resourceGather.stoneWave", 900000, SpawnWave, isnapitask: true);
			CapacityCheck.Run();
			_bootCompleted = true;
			Log.Write($"ResourceGather started, stones={Points.Stones.Length}");
		}
		catch (Exception arg)
		{
			Log.Write($"BootBlocking Exception: {arg}");
		}
	}

	private static Vector3 StoneSpawnPos(Vector3 pos)
	{
		return new Vector3(pos.X, pos.Y, pos.Z + 0f);
	}

	private static void BroadcastStoneSync(ExtPlayer? onlyPlayer = null)
	{
		try
		{
			List<object[]> list = new List<object[]>(ActiveStones.Count);
			foreach (KeyValuePair<int, StoneSlot> item2 in ActiveStones.OrderBy((KeyValuePair<int, StoneSlot> x) => x.Key))
			{
				int key = item2.Key;
				StoneSlot value = item2.Value;
				if (value != null && key >= 0 && key < Points.Stones.Length)
				{
					Vector3 item = Points.Stones[key].Pos;
					list.Add(new object[6]
					{
						key,
						item.X,
						item.Y,
						item.Z,
						value.ModelName ?? string.Empty,
						value.Heading
					});
				}
			}
			string a = JsonConvert.SerializeObject(list);
			if (onlyPlayer != null)
			{
				ClientEvents.resourceStone_sync(onlyPlayer, a);
			}
			else
			{
				ClientEvents.resourceStone_syncInRange(Config.StonesAreaBlip, 760f, a);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BroadcastStoneSync Exception: {arg}");
		}
	}

	[CustomEvent("resourceStone.requestSync")]
	public static void OnStoneRequestSync(ExtPlayer player)
	{
		try
		{
			BroadcastStoneSync(player);
		}
		catch (Exception arg)
		{
			Log.Write($"OnStoneRequestSync Exception: {arg}");
		}
	}

	public static bool CanFitWarehouse(int current, int amount)
	{
		return current + amount <= 100000;
	}

	public static string FormatWarehouseLabel(int index)
	{
		if (index < 0 || index > 2 || Warehouses[index] == null)
		{
			return "";
		}
		WarehouseStock warehouseStock = Warehouses[index];
		return $"~y~{Config.WarehouseNames[index]}\n~w~Железо: {warehouseStock.Iron}\nПесок: {warehouseStock.Sand}\nДерево: {warehouseStock.Wood}";
	}

	public static void RefreshWarehouseLabel(int index)
	{
		if (index < 0 || index > 2)
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				RefreshWarehouseLabel(index);
			}, "RefreshWarehouseLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 183);
			return;
		}
		ExtTextLabel extTextLabel = WarehouseLabels[index];
		if (!(extTextLabel == null) && Main.SafeEntityExists(extTextLabel))
		{
			extTextLabel.Text = Main.StringToU16(FormatWarehouseLabel(index));
		}
	}

	public static (int Iron, int Sand, int Wood) GetWarehouseStock(int index)
	{
		if (index < 0 || index > 2 || Warehouses[index] == null)
		{
			return (Iron: 0, Sand: 0, Wood: 0);
		}
		WarehouseStock warehouseStock = Warehouses[index];
		return (Iron: warehouseStock.Iron, Sand: warehouseStock.Sand, Wood: warehouseStock.Wood);
	}

	public static bool TryTakeFromWarehouse(int index, ResourceKind kind, int amount, bool persist = true)
	{
		if (index < 0 || index > 2 || amount < 1)
		{
			return false;
		}
		WarehouseStock warehouseStock = Warehouses[index];
		if (warehouseStock == null)
		{
			return false;
		}
		if (kind switch
		{
			ResourceKind.Iron => warehouseStock.Iron, 
			ResourceKind.Sand => warehouseStock.Sand, 
			ResourceKind.Wood => warehouseStock.Wood, 
			_ => 0, 
		} < amount)
		{
			return false;
		}
		switch (kind)
		{
		case ResourceKind.Iron:
			warehouseStock.Iron -= amount;
			break;
		case ResourceKind.Sand:
			warehouseStock.Sand -= amount;
			break;
		case ResourceKind.Wood:
			warehouseStock.Wood -= amount;
			break;
		default:
			return false;
		}
		if (persist)
		{
			SaveWarehouse(index);
			RefreshWarehouseLabel(index);
		}
		return true;
	}

	public static int TakeUpTo(int index, ResourceKind kind, int max, bool persist = true)
	{
		if (index < 0 || index > 2 || max < 1)
		{
			return 0;
		}
		WarehouseStock warehouseStock = Warehouses[index];
		if (warehouseStock == null)
		{
			return 0;
		}
		int num = Math.Min(max, kind switch
		{
			ResourceKind.Iron => warehouseStock.Iron, 
			ResourceKind.Sand => warehouseStock.Sand, 
			ResourceKind.Wood => warehouseStock.Wood, 
			_ => 0, 
		});
		if (num <= 0)
		{
			return 0;
		}
		if (!TryTakeFromWarehouse(index, kind, num, persist))
		{
			return 0;
		}
		return num;
	}

	public static bool SetWarehouseAmount(int index, ResourceKind kind, int amount, bool persist = true)
	{
		if (index < 0 || index > 2)
		{
			return false;
		}
		WarehouseStock warehouseStock = Warehouses[index];
		if (warehouseStock == null)
		{
			return false;
		}
		amount = Math.Clamp(amount, 0, 100000);
		switch (kind)
		{
		case ResourceKind.Iron:
			warehouseStock.Iron = amount;
			break;
		case ResourceKind.Sand:
			warehouseStock.Sand = amount;
			break;
		case ResourceKind.Wood:
			warehouseStock.Wood = amount;
			break;
		default:
			return false;
		}
		if (persist)
		{
			SaveWarehouse(index);
			RefreshWarehouseLabel(index);
		}
		return true;
	}

	public static int AddWarehouseAmount(int index, ResourceKind kind, int amount, bool persist = true)
	{
		if (index < 0 || index > 2 || amount <= 0)
		{
			return 0;
		}
		if (Warehouses[index] == null)
		{
			return 0;
		}
		(int Iron, int Sand, int Wood) warehouseStock = GetWarehouseStock(index);
		int item = warehouseStock.Iron;
		int item2 = warehouseStock.Sand;
		int item3 = warehouseStock.Wood;
		int num = kind switch
		{
			ResourceKind.Iron => item, 
			ResourceKind.Sand => item2, 
			ResourceKind.Wood => item3, 
			_ => 0, 
		};
		int num2 = Math.Min(100000, num + amount);
		int num3 = num2 - num;
		if (num3 <= 0)
		{
			return 0;
		}
		if (!SetWarehouseAmount(index, kind, num2, persist))
		{
			return 0;
		}
		return num3;
	}

	public static string FormatAllWarehousesReport()
	{
		List<string> list = new List<string>();
		for (int i = 0; i < 3; i++)
		{
			WarehouseStock warehouseStock = Warehouses[i];
			if (warehouseStock != null)
			{
				list.Add($"[{i + 1}] {Config.WarehouseNames[i]} — железо {warehouseStock.Iron}, песок {warehouseStock.Sand}, дерево {warehouseStock.Wood}");
			}
		}
		return string.Join("\n", list);
	}

	public static bool EnsureWarehousesLoaded()
	{
		if (Warehouses[0] != null)
		{
			return true;
		}
		try
		{
			LoadWarehouses();
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureWarehousesLoaded Exception: {arg}");
			return false;
		}
		return Warehouses[0] != null;
	}

	private static void LoadWarehouses()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		for (int i = 0; i < 3; i++)
		{
			int id = i + 1;
			ResourceWarehouses resourceWarehouses = serverBD.ResourceWarehouses.Find(id);
			if (resourceWarehouses == null)
			{
				serverBD.Insert(new ResourceWarehouses
				{
					Id = id,
					Iron = 5000,
					Sand = 5000,
					Wood = 5000,
					Chips = 0
				});
				Warehouses[i] = new WarehouseStock
				{
					Iron = 5000,
					Sand = 5000,
					Wood = 5000
				};
			}
			else
			{
				Warehouses[i] = new WarehouseStock
				{
					Iron = resourceWarehouses.Iron,
					Sand = resourceWarehouses.Sand,
					Wood = resourceWarehouses.Wood
				};
			}
		}
	}

	public static void SaveWarehouse(int warehouseIndex)
	{
		if (warehouseIndex < 0 || warehouseIndex > 2)
		{
			return;
		}
		WarehouseStock warehouseStock = Warehouses[warehouseIndex];
		if (warehouseStock != null)
		{
			int dbId = warehouseIndex + 1;
			int iron = warehouseStock.Iron;
			int sand = warehouseStock.Sand;
			int wood = warehouseStock.Wood;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					ServerBD db = ServerDb.OpenMain();
					try
					{
						if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.ResourceWarehouses, (ResourceWarehouses v) => v.Id == dbId)))
						{
							await MySqlDuplicateKey.InsertOrUpdate(() => db.InsertAsync(new ResourceWarehouses
							{
								Id = dbId,
								Iron = iron,
								Sand = sand,
								Wood = wood,
								Chips = 0
							}), () => db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == dbId).Set((ResourceWarehouses v) => v.Iron, iron).Set((ResourceWarehouses v) => v.Sand, sand)
								.Set((ResourceWarehouses v) => v.Wood, wood)
								.UpdateAsync());
						}
						else
						{
							await db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == dbId).Set((ResourceWarehouses v) => v.Iron, iron).Set((ResourceWarehouses v) => v.Sand, sand)
								.Set((ResourceWarehouses v) => v.Wood, wood)
								.UpdateAsync();
						}
					}
					finally
					{
						if (db != null)
						{
							await db.DisposeAsync();
						}
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveWarehouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 355) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
	}

	private static bool ShouldBackoffStoneWave()
	{
		if (WorldBootGate.ShouldPauseBackgroundWorkers)
		{
			return true;
		}
		if (MainThreadDispatcher.Health != MainThreadHealthState.Healthy)
		{
			return true;
		}
		if (MainThreadDispatcher.CriticalDepth > 8)
		{
			return true;
		}
		return MainThreadDispatcher.OldestCriticalAgeMs() > 100;
	}

	private static int StoneWaveBackoffMs()
	{
		if (!WorldBootGate.ShouldPauseBackgroundWorkers)
		{
			return 80;
		}
		return 1000;
	}

	private static void ScheduleStoneWaveStep(Action step, int delayMs)
	{
		Timers.StartOnce(delayMs, step, isnapitask: true, "ScheduleStoneWaveStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 425);
	}

	private static void SpawnWave()
	{
		try
		{
			if (ShouldBackoffStoneWave())
			{
				ScheduleStoneWaveStep(SpawnWave, StoneWaveBackoffMs());
			}
			else if (!_stoneWaveRunning)
			{
				_stoneWaveRunning = true;
				if (Trigger.IsOnMainThread)
				{
					ClearActiveStonesChunked();
				}
				else
				{
					Trigger.QueueMainTask(ClearActiveStonesChunked, "SpawnWave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 444);
				}
			}
		}
		catch (Exception arg)
		{
			_stoneWaveRunning = false;
			Log.Write($"SpawnWave Exception: {arg}");
		}
	}

	private static void ClearActiveStonesChunked()
	{
		try
		{
			if (ShouldBackoffStoneWave())
			{
				ScheduleStoneWaveStep(ClearActiveStonesChunked, StoneWaveBackoffMs());
				return;
			}
			if (_pendingStoneClear == null)
			{
				_pendingStoneClear = ActiveStones.Keys.ToList();
				_pendingStoneClearIndex = 0;
			}
			List<int> pendingStoneClear = _pendingStoneClear;
			int num = Math.Min(_pendingStoneClearIndex + 16, pendingStoneClear.Count);
			for (int i = _pendingStoneClearIndex; i < num; i++)
			{
				DestroyStone(pendingStoneClear[i], notify: false);
			}
			_pendingStoneClearIndex = num;
			MainThreadFlightTracker.TouchMainHeartbeat();
			if (_pendingStoneClearIndex < pendingStoneClear.Count)
			{
				ScheduleStoneWaveStep(ClearActiveStonesChunked, 40);
				return;
			}
			_pendingStoneClear = null;
			_pendingStoneClearIndex = 0;
			ActiveStones.Clear();
			PlayerMineStone.Clear();
			_pendingStoneWave = (from _ in Enumerable.Range(0, Points.Stones.Length)
				orderby ThreadSafeRandom.Next()
				select _).Take(200).ToList();
			_pendingStoneWaveIndex = 0;
			_pendingStoneWaveSpawned = 0;
			ScheduleStoneWaveStep(ProcessStoneWaveChunk, 1);
		}
		catch (Exception arg)
		{
			_pendingStoneClear = null;
			_pendingStoneClearIndex = 0;
			_stoneWaveRunning = false;
			Log.Write($"ClearActiveStonesChunked Exception: {arg}");
		}
	}

	private static void ProcessStoneWaveChunk()
	{
		try
		{
			if (ShouldBackoffStoneWave())
			{
				ScheduleStoneWaveStep(ProcessStoneWaveChunk, StoneWaveBackoffMs());
				return;
			}
			List<int> pendingStoneWave = _pendingStoneWave;
			if (pendingStoneWave == null)
			{
				FinishStoneWave();
				return;
			}
			int num = Math.Min(_pendingStoneWaveIndex + 16, pendingStoneWave.Count);
			for (int i = _pendingStoneWaveIndex; i < num; i++)
			{
				int num2 = pendingStoneWave[i];
				Vector3 vector = StoneSpawnPos(Points.Stones[num2].Pos);
				string modelName = Config.StoneModels[ThreadSafeRandom.Next(0, Config.StoneModels.Length)];
				float heading = ThreadSafeRandom.Next(0, 360);
				StoneSlot value = new StoneSlot
				{
					PointIndex = num2,
					ModelName = modelName,
					Heading = heading,
					Shape = CustomColShape.CreateSphereColShape(vector + new Vector3(0f, 0f, 0.5f), 2.75f, 0u, ColShapeEnums.ResourceStone, num2)
				};
				ActiveStones[num2] = value;
				_pendingStoneWaveSpawned++;
			}
			_pendingStoneWaveIndex = num;
			MainThreadFlightTracker.TouchMainHeartbeat();
			if (_pendingStoneWaveIndex < pendingStoneWave.Count)
			{
				ScheduleStoneWaveStep(ProcessStoneWaveChunk, 40);
			}
			else
			{
				FinishStoneWave();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessStoneWaveChunk Exception: {arg}");
			FinishStoneWave();
		}
	}

	private static void FinishStoneWave()
	{
		int pendingStoneWaveSpawned = _pendingStoneWaveSpawned;
		_pendingStoneWave = null;
		_pendingStoneWaveIndex = 0;
		_pendingStoneWaveSpawned = 0;
		_stoneWaveRunning = false;
		Log.Write($"SpawnWave done spawned={pendingStoneWaveSpawned}");
		BroadcastStoneSync();
	}

	private static void ClearActiveStones()
	{
		KeyValuePair<int, StoneSlot>[] array = ActiveStones.ToArray();
		foreach (KeyValuePair<int, StoneSlot> keyValuePair in array)
		{
			DestroyStone(keyValuePair.Key, notify: false);
		}
		ActiveStones.Clear();
		PlayerMineStone.Clear();
	}

	private static void DestroyStone(int pointIndex, bool notify = true)
	{
		if (!ActiveStones.TryRemove(pointIndex, out StoneSlot value) || value == null)
		{
			return;
		}
		try
		{
			if (value.Shape != null)
			{
				CustomColShape.DeleteColShape(value.Shape);
			}
		}
		catch
		{
		}
		foreach (KeyValuePair<int, int> item in PlayerMineStone.Where((KeyValuePair<int, int> x) => x.Value == pointIndex).ToList())
		{
			PlayerMineStone.TryRemove(item.Key, out var _);
		}
		if (notify && pointIndex >= 0 && pointIndex < Points.Stones.Length)
		{
			ClientEvents.resourceStone_goneInRange(Config.StonesAreaBlip, 760f, pointIndex);
		}
	}

	[Interaction(ColShapeEnums.ResourceStone, true, false)]
	public static void OnEnterStoneShape(ExtPlayer player, int pointIndex)
	{
		try
		{
			if (player.IsCharacterData() && ActiveStones.TryGetValue(pointIndex, out StoneSlot value) && value != null)
			{
				Vector3 item = Points.Stones[pointIndex].Pos;
				ClientEvents.resourceStone_setInfo(player, pointIndex, item.X, item.Y, item.Z);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnEnterStoneShape Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.ResourceStone, false, true)]
	public static void OnExitStoneShape(ExtPlayer player, int pointIndex)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (PlayerMineStone.ContainsKey(player.Value))
				{
					OnStoneCancel(player);
				}
				ClientEvents.resourceStone_clearInfo(player, pointIndex);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnExitStoneShape Exception: {arg}");
		}
	}

	[CustomEvent("resourceStone.start")]
	public static void OnStoneInteract(ExtPlayer player, int pointIndex)
	{
		if (!InboundArgs.resourceStone_startArgs.TryParse(new object[1] { pointIndex }, out var dto, out var _))
		{
			return;
		}
		pointIndex = dto.A0;
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.IsInVehicle || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || sessionData.AntiAnimDown || WorkManager.BlockCivilianWorkIfOnDuty(player) || !ActiveStones.TryGetValue(pointIndex, out StoneSlot value) || value == null)
			{
				return;
			}
			if (value.LockedBy != -1 && value.LockedBy != player.Value)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот камень уже добывают.", 3000);
			}
			else
			{
				if (PlayerMineStone.ContainsKey(player.Value))
				{
					return;
				}
				if (LastMineFinish.TryGetValue(player.Value, out var value2) && (ServerTime.NowMsk - value2).TotalMilliseconds < 4000.0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком быстро.", 2000);
					return;
				}
				Vector3 right = StoneSpawnPos(Points.Stones[pointIndex].Pos);
				if (!(player.Position.DistanceTo(right) > 4f))
				{
					if (GetHeldPickaxe(player) == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
						return;
					}
					value.LockedBy = player.Value;
					PlayerMineStone[player.Value] = pointIndex;
					player.SetData("RG_MINE_CLICKS", 0);
					player.SetData("RG_MINE_POINT", pointIndex);
					Main.OnAntiAnim(player);
					ClientEvents.resourceStone_startMine(player, pointIndex, 6);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnStoneInteract Exception: {arg}");
		}
	}

	[CustomEvent("resourceStone.hit")]
	public static void OnStoneHit(ExtPlayer player, int pointIndex)
	{
		if (!InboundArgs.resourceStone_hitArgs.TryParse(new object[1] { pointIndex }, out var dto, out var _))
		{
			return;
		}
		pointIndex = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || Main.IHaveDemorgan(player, withsmg: true) || !PlayerMineStone.TryGetValue(player.Value, out var value) || value != pointIndex || !player.HasData("RG_MINE_POINT") || player.GetData<int>("RG_MINE_POINT") != pointIndex || !ActiveStones.TryGetValue(pointIndex, out StoneSlot value2) || value2 == null || value2.LockedBy != player.Value)
			{
				return;
			}
			Vector3 vector = StoneSpawnPos(Points.Stones[pointIndex].Pos);
			if (player.Position.DistanceTo(vector) > 4f)
			{
				OnStoneCancel(player);
				return;
			}
			if (GetHeldPickaxe(player) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
				OnStoneCancel(player);
				return;
			}
			int value3 = (player.HasData("RG_MINE_CLICKS") ? player.GetData<int>("RG_MINE_CLICKS") : 0) + 1;
			player.SetData("RG_MINE_CLICKS", value3);
			int animGen = (player.HasData("RG_MINE_ANIM_GEN") ? player.GetData<int>("RG_MINE_ANIM_GEN") : 0) + 1;
			player.SetData("RG_MINE_ANIM_GEN", animGen);
			Trigger.PlayAnimation(player, "melee@large_wpn@streamed_core", "car_side_attack_a", 0, share: true, null, forceReplay: true);
			Vector3 hitSoundPos = vector;
			Timers.StartOnce(600, () =>
			{
				Sounds.Play3d(hitSoundPos, 60f, $"resource_stone_hit_{pointIndex}", "cloud/sound/jobs/shaxta/kirka2.ogg", new SoundData
				{
					volume = 0.5,
					maxDistance = 35,
					fade = 0
				});
			}, isnapitask: true, "OnStoneHit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 726);
			int minePlayerId = player.Value;
			int mineGeneration = sessionData.SessionGeneration;
			int minePointIndex = pointIndex;
			Timers.StartOnce(1000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(minePlayerId, mineGeneration, out ExtPlayer player2) && player2.IsCharacterData() && player2.HasData("RG_MINE_ANIM_GEN") && player2.GetData<int>("RG_MINE_ANIM_GEN") == animGen && player2.HasData("RG_MINE_POINT") && player2.GetData<int>("RG_MINE_POINT") == minePointIndex)
					{
						Trigger.StopAnimation(player2);
						Main.OffAntiAnim(player2);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"OnStoneHit stop Exception: {arg2}");
				}
			}, isnapitask: true, "OnStoneHit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 743);
		}
		catch (Exception arg)
		{
			Log.Write($"OnStoneHit Exception: {arg}");
		}
	}

	[CustomEvent("resourceStone.finish")]
	public static void OnStoneFinish(ExtPlayer player, int pointIndex)
	{
		if (InboundArgs.resourceStone_finishArgs.TryParse(new object[1] { pointIndex }, out var dto, out var _))
		{
			pointIndex = dto.A0;
			int idx = pointIndex;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => FinishStoneAsync(live, idx), default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnStoneFinish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 776) != TaskQueueAdmitResult.Accepted)
			{
				FinishMineAnim(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static async Task FinishStoneAsync(ExtPlayer player, int pointIndex)
	{
		try
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				FinishMineAnim(player);
			}, "FinishStoneAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 788).ConfigureAwait(continueOnCapturedContext: false);
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int num = (player.HasData("RG_MINE_CLICKS") ? player.GetData<int>("RG_MINE_CLICKS") : 0);
			if (!PlayerMineStone.TryGetValue(player.Value, out var value) || value != pointIndex)
			{
				return;
			}
			PlayerMineStone.TryRemove(player.Value, out var _);
			player.ResetData("RG_MINE_CLICKS");
			player.ResetData("RG_MINE_POINT");
			player.ResetData("RG_MINE_ANIM_GEN");
			if (num < 6 || !ActiveStones.TryGetValue(pointIndex, out StoneSlot slot) || slot == null || slot.LockedBy != player.Value)
			{
				return;
			}
			if (LastMineFinish.TryGetValue(player.Value, out var value3) && (ServerTime.NowMsk - value3).TotalMilliseconds < 4000.0)
			{
				slot.LockedBy = -1;
				return;
			}
			Vector3 stonePos = StoneSpawnPos(Points.Stones[pointIndex].Pos);
			if (await Trigger.RunOnMainThreadAsync(() => player.Position.DistanceTo(stonePos) > 4f, "FinishStoneAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 815).ConfigureAwait(continueOnCapturedContext: false))
			{
				slot.LockedBy = -1;
				return;
			}
			ItemStruct pickaxe = await Trigger.RunOnMainThreadAsync(() => GetHeldPickaxe(player), "FinishStoneAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 823).ConfigureAwait(continueOnCapturedContext: false);
			if (pickaxe == null)
			{
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
				return;
			}
			LastMineFinish[player.Value] = ServerTime.NowMsk;
			int iron = ThreadSafeRandom.Next(1, 4);
			int sand = ThreadSafeRandom.Next(1, 4);
			string loc = $"char_{characterData.UUID}";
			int countItem = NeptuneEvo.Chars.Repository.getCountItem(loc, ItemId.Iron);
			int countItem2 = NeptuneEvo.Chars.Repository.getCountItem(loc, ItemId.Sand);
			if (countItem + iron > 100)
			{
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHaveItemStack, "Железо", 100), 3000);
				return;
			}
			if (countItem2 + sand > 100)
			{
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHaveItemStack, "Песок", 100), 3000);
				return;
			}
			if (!NeptuneEvo.Chars.Repository.CanFitNewItemsTogether(player, "inventory", (ItemId.Iron, iron), (ItemId.Sand, sand)))
			{
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, loc, "inventory", ItemId.Iron, iron).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item1 < 0 || tuple.Item2 > 0)
			{
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			(int, int) tuple2 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, loc, "inventory", ItemId.Sand, sand).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple2.Item1 < 0 || tuple2.Item2 > 0)
			{
				NeptuneEvo.Chars.Repository.Remove(player, loc, "inventory", ItemId.Iron, iron);
				slot.LockedBy = -1;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			ItemStruct pickaxeCopy = pickaxe;
			int ironReward = iron;
			int sandReward = sand;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				WearPickaxe(player, pickaxeCopy);
				DestroyStone(pointIndex);
				ClientEvents.resourceStone_clearInfo(player, pointIndex);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы добыли железо x{ironReward} и песок x{sandReward}", 3000);
				Zdobich.OnGatherProgress(player, zdobich_quests.MineStones);
			}, "FinishStoneAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 886).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"OnStoneFinish Exception: {arg}");
		}
	}

	[CustomEvent("resourceStone.cancel")]
	public static void OnStoneCancel(ExtPlayer player)
	{
		try
		{
			FinishMineAnim(player);
			player.ResetData("RG_MINE_CLICKS");
			player.ResetData("RG_MINE_POINT");
			player.ResetData("RG_MINE_ANIM_GEN");
			if (PlayerMineStone.TryRemove(player.Value, out var value) && ActiveStones.TryGetValue(value, out StoneSlot value2) && value2 != null && value2.LockedBy == player.Value)
			{
				value2.LockedBy = -1;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnStoneCancel Exception: {arg}");
		}
	}

	private static void FinishMineAnim(ExtPlayer player)
	{
		bool num = player.HasData("RG_MINE_POINT") || PlayerMineStone.ContainsKey(player.Value);
		player.ResetData("RG_MINE_ANIM_GEN");
		Trigger.StopAnimation(player);
		Main.OffAntiAnim(player);
		if (num)
		{
			ClientEvents.resourceStone_stopMine(player);
		}
	}

	private static ItemStruct? GetHeldPickaxe(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index < 0)
		{
			return null;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
		if (itemData == null)
		{
			return null;
		}
		if (itemData.ItemId != ItemId.Pickaxe1 && itemData.ItemId != ItemId.Pickaxe2 && itemData.ItemId != ItemId.Pickaxe3)
		{
			return null;
		}
		return new ItemStruct("fastSlots", sessionData.ActiveWeap.Index, itemData);
	}

	private static void WearPickaxe(ExtPlayer player, ItemStruct pickaxe)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || pickaxe?.Item == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(pickaxe.Item.Data) || !int.TryParse(pickaxe.Item.Data, out var result))
		{
			result = 500;
		}
		result--;
		if (result <= 0)
		{
			WeaponRepository.RemoveHands(player);
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", pickaxe.Location ?? "inventory", pickaxe.Item.ItemId);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PickaxeBroken), 3000);
			return;
		}
		pickaxe.Item.Data = result.ToString();
		NeptuneEvo.Chars.Repository.SetItemData(player, pickaxe.Location ?? "inventory", pickaxe.Index, pickaxe.Item, send: true, check: false, isSqlUpdate: true, isInfo: false, isWeaponShot: true);
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap != null && sessionData.ActiveWeap.Index == pickaxe.Index)
		{
			sessionData.ActiveWeap = new ItemStruct("fastSlots", pickaxe.Index, pickaxe.Item);
		}
	}

	[CustomEvent("server.vehicle.load.resources")]
	public static void LoadResourcesToVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!InboundArgs.server_vehicle_load_resourcesArgs.TryParse(new object[1] { vehicle }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		if (Trigger.IsOnMainThread)
		{
			ExtVehicle veh = vehicle;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
			{
				LoadResourcesToVehicleCore(live, veh);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadResourcesToVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 976) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			LoadResourcesToVehicleCore(player, vehicle);
		}
	}

	private static void LoadResourcesToVehicleCore(ExtPlayer player, ExtVehicle vehicle)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || vehicle == null)
			{
				return;
			}
			(bool, bool, int) result = Trigger.RunOnMainThreadAsync(() => (!vehicle.Exists) ? (ok: false, tooFar: false, capacity: 0) : (ok: true, tooFar: player.Position.DistanceTo(vehicle.Position) > 7f, capacity: Truckers.GetEffectiveCapacity(player, vehicle)), "LoadResourcesToVehicleCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 995).GetAwaiter().GetResult();
			if (!result.Item1)
			{
				return;
			}
			if (result.Item2)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			if (result.Item3 <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт не перевозит ресурсы.", 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			string locationName = $"char_{characterData.UUID}";
			int countItem = NeptuneEvo.Chars.Repository.getCountItem(locationName, ItemId.Iron);
			int countItem2 = NeptuneEvo.Chars.Repository.getCountItem(locationName, ItemId.Sand);
			int playerWoodCount = GetPlayerWoodCount(player);
			int num = vehicleLocalData.ResourceIron + vehicleLocalData.ResourceSand + vehicleLocalData.ResourceWood + vehicleLocalData.ResourceChips;
			int num2 = Math.Max(0, result.Item3 - num);
			int num3 = Math.Min(countItem, num2);
			num2 -= num3;
			int num4 = Math.Min(countItem2, num2);
			num2 -= num4;
			int num5 = Math.Min(playerWoodCount, num2);
			if (num3 <= 0 && num4 <= 0 && num5 <= 0)
			{
				if (countItem <= 0 && countItem2 <= 0 && playerWoodCount <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughRes), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Багаж ресурсов заполнен.", 3000);
				}
				return;
			}
			if (num3 > 0 && RemovePlayerResources(player, ItemId.Iron, num3))
			{
				vehicleLocalData.ResourceIron += num3;
			}
			if (num4 > 0 && RemovePlayerResources(player, ItemId.Sand, num4))
			{
				vehicleLocalData.ResourceSand += num4;
			}
			if (num5 > 0 && TakePlayerWood(player, num5))
			{
				vehicleLocalData.ResourceWood += num5;
			}
			VehicleManager.PersistResourceCargo(vehicle);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{LangFunc.GetText(LangType.Ru, DataName.SucLoadResToVeh)} Железо: {vehicleLocalData.ResourceIron}, Песок: {vehicleLocalData.ResourceSand}, Дерево: {vehicleLocalData.ResourceWood} (лимит {result.Item3})", 4000);
		}
		catch (Exception arg)
		{
			Log.Write($"LoadResourcesToVehicle Exception: {arg}");
		}
	}

	[CustomEvent("server.vehicle.unload.resources")]
	public static void UnloadResourcesFromVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!InboundArgs.server_vehicle_unload_resourcesArgs.TryParse(new object[1] { vehicle }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		if (Trigger.IsOnMainThread)
		{
			ExtVehicle veh = vehicle;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) => UnloadResourcesFromVehicleAsync(live, veh), default, 0, TaskQueueWorkPolicy.ExecuteAll, "UnloadResourcesFromVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 1070) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			UnloadResourcesFromVehicleAsync(player, vehicle).GetAwaiter().GetResult();
		}
	}

	private static async Task UnloadResourcesFromVehicleAsync(ExtPlayer player, ExtVehicle vehicle)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || vehicle == null)
			{
				return;
			}
			(bool exists, bool tooFar, uint model) gate = await Trigger.RunOnMainThreadAsync(() => (!vehicle.Exists) ? (exists: false, tooFar: false, model: 0u) : (exists: true, tooFar: player.Position.DistanceTo(vehicle.Position) > 7f, model: vehicle.Model), "UnloadResourcesFromVehicleAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 1084).ConfigureAwait(continueOnCapturedContext: false);
			if (!gate.exists)
			{
				return;
			}
			if (gate.tooFar)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			if (!Config.IsResourceVehicle(gate.model))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт не перевозит ресурсы.", 3000);
				return;
			}
			VehicleLocalData local = vehicle.GetVehicleLocalData();
			if (local == null)
			{
				return;
			}
			if (local.ResourceIron <= 0 && local.ResourceSand <= 0 && local.ResourceWood <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В багаже ресурсов пусто.", 3000);
				return;
			}
			string loc = $"char_{characterData.UUID}";
			int countItem = NeptuneEvo.Chars.Repository.getCountItem(loc, ItemId.Iron);
			int countItem2 = NeptuneEvo.Chars.Repository.getCountItem(loc, ItemId.Sand);
			int playerWoodCount = GetPlayerWoodCount(player);
			int takeIron = Math.Min(local.ResourceIron, Math.Max(0, 100 - countItem));
			int takeSand = Math.Min(local.ResourceSand, Math.Max(0, 100 - countItem2));
			int takeWood = Math.Min(local.ResourceWood, Math.Max(0, 100 - playerWoodCount));
			if (takeIron <= 0 && takeSand <= 0 && takeWood <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHaveItemStack, "ресурсов", 100), 3000);
				return;
			}
			List<(ItemId, int)> list = new List<(ItemId, int)>(3);
			if (takeIron > 0)
			{
				list.Add((ItemId.Iron, takeIron));
			}
			if (takeSand > 0)
			{
				list.Add((ItemId.Sand, takeSand));
			}
			if (takeWood > 0)
			{
				list.Add((ItemId.WoodOak, takeWood));
			}
			if (!NeptuneEvo.Chars.Repository.CanFitNewItemsTogether(player, "inventory", list.ToArray()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			if (takeIron > 0)
			{
				(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, loc, "inventory", ItemId.Iron, takeIron).ConfigureAwait(continueOnCapturedContext: false);
				if (tuple.Item1 < 0 || tuple.Item2 > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					return;
				}
				local.ResourceIron -= takeIron;
			}
			if (takeSand > 0)
			{
				(int, int) tuple2 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, loc, "inventory", ItemId.Sand, takeSand).ConfigureAwait(continueOnCapturedContext: false);
				if (tuple2.Item1 < 0 || tuple2.Item2 > 0)
				{
					if (takeIron > 0)
					{
						NeptuneEvo.Chars.Repository.Remove(player, loc, "inventory", ItemId.Iron, takeIron);
						local.ResourceIron += takeIron;
					}
					VehicleManager.PersistResourceCargo(vehicle);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					return;
				}
				local.ResourceSand -= takeSand;
			}
			if (takeWood > 0)
			{
				(int, int) tuple3 = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, loc, "inventory", ItemId.WoodOak, takeWood).ConfigureAwait(continueOnCapturedContext: false);
				if (tuple3.Item1 < 0 || tuple3.Item2 > 0)
				{
					if (takeSand > 0)
					{
						NeptuneEvo.Chars.Repository.Remove(player, loc, "inventory", ItemId.Sand, takeSand);
						local.ResourceSand += takeSand;
					}
					if (takeIron > 0)
					{
						NeptuneEvo.Chars.Repository.Remove(player, loc, "inventory", ItemId.Iron, takeIron);
						local.ResourceIron += takeIron;
					}
					VehicleManager.PersistResourceCargo(vehicle);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					return;
				}
				local.ResourceWood -= takeWood;
			}
			VehicleManager.PersistResourceCargo(vehicle);
			int vehicleCapacity = Config.GetVehicleCapacity(gate.model);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выгружено: железо x{takeIron}, песок x{takeSand}, дерево x{takeWood}. В ТС: {local.ResourceIron}/{vehicleCapacity} железо, {local.ResourceSand}/{vehicleCapacity} песок, {local.ResourceWood}/{vehicleCapacity} дерево.", 4500);
		}
		catch (Exception arg)
		{
			Log.Write($"UnloadResourcesFromVehicle Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.ResourceStockPed, false, false)]
	public static void OnStockPed(ExtPlayer player, int warehouseId)
	{
		OpenStockSell(player, warehouseId, isAuto: false);
	}

	[Interaction(ColShapeEnums.ResourceStockAuto, false, false)]
	public static void OnStockAuto(ExtPlayer player, int warehouseId)
	{
		if (!Truckers.TryLoadAtWarehouse(player, warehouseId))
		{
			OpenStockSell(player, warehouseId, isAuto: true);
		}
	}

	private static void OpenStockSell(ExtPlayer player, int warehouseId, bool isAuto)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || warehouseId < 0 || warehouseId > 2)
			{
				return;
			}
			ExtVehicle extVehicle = null;
			if (isAuto)
			{
				extVehicle = player.Vehicle as ExtVehicle;
				if (extVehicle == null || !extVehicle.Exists || !Config.IsResourceVehicle(extVehicle.Model))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для сдачи с авто нужен спецтранспорт с ресурсами.", 3000);
					return;
				}
			}
			else if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сдавайте пешком на этой точке.", 3000);
				return;
			}
			string locationName = $"char_{characterData.UUID}";
			int num = NeptuneEvo.Chars.Repository.getCountItem(locationName, ItemId.Iron);
			int num2 = NeptuneEvo.Chars.Repository.getCountItem(locationName, ItemId.Sand);
			int num3 = GetPlayerWoodCount(player);
			VehicleLocalData vehicleLocalData = extVehicle?.GetVehicleLocalData();
			if (isAuto && vehicleLocalData != null)
			{
				num += vehicleLocalData.ResourceIron;
				num2 += vehicleLocalData.ResourceSand;
				num3 += vehicleLocalData.ResourceWood;
			}
			SellSessions[player.Value] = new SellSession
			{
				WarehouseId = warehouseId,
				IsAuto = isAuto,
				VehicleValue = (extVehicle?.Value ?? (-1))
			};
			WarehouseStock warehouseStock = Warehouses[warehouseId];
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"{Config.WarehouseNames[warehouseId]}: свободно железо {100000 - warehouseStock.Iron}, песок {100000 - warehouseStock.Sand}, дерево {100000 - warehouseStock.Wood}", 4000);
			Dictionary<int, SellItemDto> value = new Dictionary<int, SellItemDto>
			{
				[0] = new SellItemDto
				{
					Price = 1000000,
					ItemId = 238,
					Count = num
				},
				[1] = new SellItemDto
				{
					Price = 500000,
					ItemId = 616,
					Count = num2
				},
				[2] = new SellItemDto
				{
					Price = 250000,
					ItemId = 245,
					Count = num3
				}
			};
			ClientEvents.resourceSell_openMenu(player, 3, EventJson.Of(value));
		}
		catch (Exception arg)
		{
			Log.Write($"OpenStockSell Exception: {arg}");
		}
	}

	[CustomEvent("PlayerSellStockResources")]
	public static void PlayerSellStockResources(ExtPlayer player, int itemIndex, int amount)
	{
		if (!InboundArgs.PlayerSellStockResourcesArgs.TryParse(new object[2] { itemIndex, amount }, out var dto, out var _))
		{
			return;
		}
		itemIndex = dto.A0;
		amount = dto.A1;
		ExtVehicle extVehicle = null;
		if (SellSessions.TryGetValue(player.Value, out SellSession value) && value != null && value.IsAuto)
		{
			extVehicle = FindSellVehicle(player, value);
		}
		if (Trigger.IsOnMainThread)
		{
			int idx = itemIndex;
			int amt = amount;
			ExtVehicle veh = extVehicle;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
			{
				PlayerSellStockResourcesCore(live, idx, amt, veh);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PlayerSellStockResources", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 1298) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			PlayerSellStockResourcesCore(player, itemIndex, amount, extVehicle);
		}
	}

	private static void PlayerSellStockResourcesCore(ExtPlayer player, int itemIndex, int amount, ExtVehicle? boundVeh)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || amount < 1 || amount > 2500 || !SellSessions.TryGetValue(player.Value, out SellSession value) || value == null || value.WarehouseId < 0 || value.WarehouseId > 2)
			{
				return;
			}
			ItemId itemId;
			int num;
			bool flag;
			switch (itemIndex)
			{
			default:
				return;
			case 0:
				itemId = ItemId.Iron;
				num = 1000000;
				flag = false;
				break;
			case 1:
				itemId = ItemId.Sand;
				num = 500000;
				flag = false;
				break;
			case 2:
				itemId = ItemId.WoodOak;
				num = 250000;
				flag = true;
				break;
			}
			WarehouseStock warehouseStock = Warehouses[value.WarehouseId];
			int current;
			if (flag)
			{
				current = warehouseStock.Wood;
			}
			else
			{
				current = ((itemId == ItemId.Iron) ? warehouseStock.Iron : warehouseStock.Sand);
			}
			if (!CanFitWarehouse(current, amount))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseFilled), 3000);
				return;
			}
			if ((flag ? GetWoodSellAvailable(player, value, boundVeh) : GetSellAvailable(player, value, itemId, boundVeh)) < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughRes), 3000);
				return;
			}
			if (flag)
			{
				if (!TakeWoodForSell(player, value, amount, boundVeh))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughRes), 3000);
					return;
				}
			}
			else if (!TakeForSell(player, value, itemId, amount, boundVeh))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotEnoughRes), 3000);
				return;
			}
			if (flag)
			{
				warehouseStock.Wood += amount;
			}
			else if (itemId == ItemId.Iron)
			{
				warehouseStock.Iron += amount;
			}
			else
			{
				warehouseStock.Sand += amount;
			}
			SaveWarehouse(value.WarehouseId);
			RefreshWarehouseLabel(value.WarehouseId);
			if (value.IsAuto)
			{
				ExtVehicle extVehicle = ResolveSellVehicle(player, value, boundVeh);
				if (extVehicle != null)
				{
					VehicleManager.PersistResourceCargo(extVehicle);
				}
			}
			long num2 = (long)Math.Round((float)(num * amount) * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
			EconomyRewardTicks.CreditJobCash(player, "resourcegather", num2, "resourcegather_pay");
			Zdobich.MarkAndTryComplete(player, zdobich_quests.SellStock);
			Zdobich.AddWorkQuestEarnings(player, num2);
			GameLog.Money("server", $"player({characterData.UUID})", num2, $"sellStockRes({value.WarehouseId},{itemId},{amount})");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellResources, Wallet.Format(num2)), 3000);
			int wid = value.WarehouseId;
			bool auto = value.IsAuto;
			if (Trigger.IsOnMainThread)
			{
				OpenStockSell(player, wid, auto);
				return;
			}
			Trigger.SetMainTask(() =>
			{
				OpenStockSell(player, wid, auto);
			}, "PlayerSellStockResourcesCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\ResourceGather\\Repository.cs", 1383);
		}
		catch (Exception arg)
		{
			Log.Write($"PlayerSellStockResources Exception: {arg}");
		}
	}

	private static int GetSellAvailable(ExtPlayer player, SellSession ctx, ItemId itemId, ExtVehicle? boundVeh = null)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return 0;
		}
		int countItem = NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", itemId);
		if (!ctx.IsAuto || (itemId != ItemId.Iron && itemId != ItemId.Sand))
		{
			return countItem;
		}
		VehicleLocalData vehicleLocalData = ResolveSellVehicle(player, ctx, boundVeh)?.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return countItem;
		}
		return countItem + ((itemId == ItemId.Iron) ? vehicleLocalData.ResourceIron : vehicleLocalData.ResourceSand);
	}

	private static int GetWoodSellAvailable(ExtPlayer player, SellSession ctx, ExtVehicle? boundVeh = null)
	{
		int playerWoodCount = GetPlayerWoodCount(player);
		if (!ctx.IsAuto)
		{
			return playerWoodCount;
		}
		VehicleLocalData vehicleLocalData = ResolveSellVehicle(player, ctx, boundVeh)?.GetVehicleLocalData();
		if (vehicleLocalData != null)
		{
			return playerWoodCount + vehicleLocalData.ResourceWood;
		}
		return playerWoodCount;
	}

	private static bool TakeWoodForSell(ExtPlayer player, SellSession ctx, int amount, ExtVehicle? boundVeh = null)
	{
		int num = Math.Min(amount, GetPlayerWoodCount(player));
		if (num > 0 && !TakePlayerWood(player, num))
		{
			return false;
		}
		int num2 = amount - num;
		if (num2 <= 0)
		{
			return true;
		}
		if (!ctx.IsAuto)
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = ResolveSellVehicle(player, ctx, boundVeh)?.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.ResourceWood < num2)
		{
			return false;
		}
		vehicleLocalData.ResourceWood -= num2;
		return true;
	}

	private static bool TakeForSell(ExtPlayer player, SellSession ctx, ItemId itemId, int amount, ExtVehicle? boundVeh = null)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		string locationName = $"char_{characterData.UUID}";
		int num = Math.Min(amount, NeptuneEvo.Chars.Repository.getCountItem(locationName, itemId));
		if (num > 0 && !RemovePlayerResources(player, itemId, num))
		{
			return false;
		}
		int num2 = amount - num;
		if (num2 <= 0)
		{
			return true;
		}
		if (!ctx.IsAuto || (itemId != ItemId.Iron && itemId != ItemId.Sand))
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = ResolveSellVehicle(player, ctx, boundVeh)?.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (itemId == ItemId.Iron)
		{
			if (vehicleLocalData.ResourceIron < num2)
			{
				return false;
			}
			vehicleLocalData.ResourceIron -= num2;
		}
		else
		{
			if (vehicleLocalData.ResourceSand < num2)
			{
				return false;
			}
			vehicleLocalData.ResourceSand -= num2;
		}
		return true;
	}

	private static ExtVehicle? ResolveSellVehicle(ExtPlayer player, SellSession ctx, ExtVehicle? boundVeh)
	{
		if (boundVeh != null && boundVeh.Value == ctx.VehicleValue)
		{
			return boundVeh;
		}
		return FindSellVehicle(player, ctx);
	}

	private static ExtVehicle? FindSellVehicle(ExtPlayer player, SellSession ctx)
	{
		if (player.Vehicle is ExtVehicle { Exists: not false } extVehicle && extVehicle.Value == ctx.VehicleValue)
		{
			return extVehicle;
		}
		return null;
	}

	private static int GetPlayerWoodCount(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return 0;
		}
		string locationName = $"char_{characterData.UUID}";
		int num = 0;
		ItemId[] woodItems = WoodItems;
		foreach (ItemId itemId in woodItems)
		{
			num += NeptuneEvo.Chars.Repository.getCountItem(locationName, itemId);
		}
		return num;
	}

	private static bool TakePlayerWood(ExtPlayer player, int amount)
	{
		if (amount < 1 || GetPlayerWoodCount(player) < amount)
		{
			return false;
		}
		int num = amount;
		ItemId[] woodItems = WoodItems;
		foreach (ItemId itemId in woodItems)
		{
			if (num <= 0)
			{
				break;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				break;
			}
			int num2 = Math.Min(NeptuneEvo.Chars.Repository.getCountItem($"char_{characterData.UUID}", itemId), num);
			if (num2 > 0)
			{
				if (!RemovePlayerResources(player, itemId, num2))
				{
					return false;
				}
				num -= num2;
			}
		}
		return num <= 0;
	}

	private static bool RemovePlayerResources(ExtPlayer player, ItemId itemId, int amount)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || amount <= 0)
		{
			return false;
		}
		string locationName = $"char_{characterData.UUID}";
		if (NeptuneEvo.Chars.Repository.getCountItem(locationName, itemId) < amount)
		{
			return false;
		}
		int num = amount;
		string[] array = new string[2] { "inventory", "fastSlots" };
		foreach (string location in array)
		{
			if (num <= 0)
			{
				break;
			}
			int num2 = Math.Min(NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName, location, itemId), num);
			if (num2 > 0)
			{
				if (!NeptuneEvo.Chars.Repository.Remove(player, locationName, location, itemId, num2))
				{
					return false;
				}
				num -= num2;
			}
		}
		if (num > 0)
		{
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Bag);
			if (itemStruct?.Item == null)
			{
				return false;
			}
			string locationName2 = $"backpack_{itemStruct.Item.SqlId}";
			if (NeptuneEvo.Chars.Repository.getCountToLacationItem(locationName2, "backpack", itemId) < num)
			{
				return false;
			}
			if (!NeptuneEvo.Chars.Repository.Remove(player, locationName2, "backpack", itemId, num))
			{
				return false;
			}
		}
		return true;
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnDisconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		OnStoneCancel(player);
		SellSessions.TryRemove(player.Value, out SellSession _);
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (!(player == null))
			{
				bool num = player.HasData("RG_MINE_POINT") || PlayerMineStone.ContainsKey(player.Value);
				player.ResetData("RG_MINE_CLICKS");
				player.ResetData("RG_MINE_POINT");
				player.ResetData("RG_MINE_ANIM_GEN");
				if (PlayerMineStone.TryRemove(player.Value, out var value) && ActiveStones.TryGetValue(value, out StoneSlot value2) && value2 != null && value2.LockedBy == player.Value)
				{
					value2.LockedBy = -1;
				}
				if (num)
				{
					ClientEvents.resourceStone_stopMine(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void ForceStop(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				OnStoneCancel(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceStop Exception: {arg}");
		}
	}
}
