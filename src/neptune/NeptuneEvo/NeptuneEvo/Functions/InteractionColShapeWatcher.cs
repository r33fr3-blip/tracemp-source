using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Functions;

public static class InteractionColShapeWatcher
{
	private sealed class RegistrySnapshot
	{
		public readonly long Version;

		public readonly Dictionary<ExtColShape, ColShapeRegistryEntry> Meta;

		public readonly List<ExtColShape> Shapes;

		public RegistrySnapshot(long version, Dictionary<ExtColShape, ColShapeRegistryEntry> meta, List<ExtColShape> shapes)
		{
			Version = version;
			Meta = meta;
			Shapes = shapes;
		}
	}

	private sealed class ShapeWork
	{
		public readonly List<(ExtPlayer Player, object? Character)> Players;

		private readonly float _x;

		private readonly float _y;

		private readonly float _z;

		private readonly float _radius;

		private readonly uint _dimension;

		public int Cursor;

		public ShapeWork(IEnumerable<ExtPlayer> players, ColShapeRegistryEntry meta)
		{
			Players = (from player in players
				where player != null
				select ((ExtPlayer player, object))(player: player, player.GetCharacterData())).ToList();
			_x = meta.Center.X;
			_y = meta.Center.Y;
			_z = meta.Center.Z;
			_radius = meta.Radius;
			_dimension = meta.Dimension;
		}

		public bool Matches(ColShapeRegistryEntry meta)
		{
			if (_x == meta.Center.X && _y == meta.Center.Y && _z == meta.Center.Z && _radius == meta.Radius)
			{
				return _dimension == meta.Dimension;
			}
			return false;
		}
	}

	private sealed class ExitBatch
	{
		public ExtColShape Shape;

		public IEnumerator<ExtPlayer> Players;

		public Dictionary<ExtPlayer, object?> Characters = new Dictionary<ExtPlayer, object>();
	}

	private sealed class PlayerCleanupBatch
	{
		public IEnumerator<(ExtPlayer Player, object? Character)> Players;

		public Action<ExtPlayer> Cleanup;

		public ExtColShape? Shape;
	}

	private const float PrefilterMargin = 2f;

	private const float CellSize = 50f;

	private const int MaxShapesPerTick = 48;

	private const int MaxChecksPerTick = 96;

	private const int MaxAppliesPerTick = 24;

	private const int MaxSpatialRadiusCells = 8;

	private const int StepInfoMs = 50;

	private static readonly nLog Log = new nLog("InteractionColShapeWatcher");

	private static List<ExtPlayer>? _cellPlayerSource;

	private static int _cellPlayerCursor;

	private static readonly Dictionary<(uint Dim, int Cx, int Cy), List<ExtPlayer>> CellPlayers = new Dictionary<(uint, int, int), List<ExtPlayer>>();

	private static readonly ConcurrentDictionary<ExtColShape, HashSet<ExtPlayer>> Membership = new ConcurrentDictionary<ExtColShape, HashSet<ExtPlayer>>();

	private static RegistrySnapshot _activeRegistry = new RegistrySnapshot(-1L, new Dictionary<ExtColShape, ColShapeRegistryEntry>(), new List<ExtColShape>());

	private static RegistrySnapshot? _preparedRegistry;

	private static long _registryVersion;

	private static int _rebuildPrepare;

	private static int _shapeCursor;

	private static bool _initialized;

	private static readonly Dictionary<ExtColShape, ShapeWork> Work = new Dictionary<ExtColShape, ShapeWork>();

	private static long _lastServiceTick;

	private static readonly Queue<ExitBatch> PendingExits = new Queue<ExitBatch>();

	private static readonly Dictionary<ExtColShape, Dictionary<ExtPlayer, object?>> MemberCharacters = new Dictionary<ExtColShape, Dictionary<ExtPlayer, object>>();

	private static readonly Queue<PlayerCleanupBatch> PlayerCleanups = new Queue<PlayerCleanupBatch>();

	private static int PendingCleanupPlayers;

	private static readonly HashSet<ExtColShape> CleanupShapes = new HashSet<ExtColShape>();

	public static int PendingExitBatches => PendingExits.Count;

	public static void QueuePlayerCleanup(Action<ExtPlayer> cleanup, ExtColShape? shape = null)
	{
		if (shape != null && CleanupShapes.Contains(shape))
		{
			return;
		}
		List<(ExtPlayer, object)> list = (from player in NeptuneEvo.Character.Repository.GetPlayers()
			where player != null
			select ((ExtPlayer player, object))(player: player, player.GetCharacterData())).ToList();
		if (list.Count > 65536 - PendingCleanupPlayers)
		{
			throw new InvalidOperationException("Zone player cleanup queue full; deletion was not accepted");
		}
		if (list.Count != 0)
		{
			PlayerCleanups.Enqueue(new PlayerCleanupBatch
			{
				Players = list.GetEnumerator(),
				Cleanup = cleanup,
				Shape = shape
			});
			if (shape != null)
			{
				CleanupShapes.Add(shape);
			}
			PendingCleanupPlayers += list.Count;
		}
	}

	private static void DrainPlayerCleanups()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < 24; i++)
		{
			if (PlayerCleanups.Count <= 0)
			{
				break;
			}
			if (stopwatch.ElapsedMilliseconds >= 2)
			{
				break;
			}
			PlayerCleanupBatch playerCleanupBatch = PlayerCleanups.Dequeue();
			if (!playerCleanupBatch.Players.MoveNext())
			{
				playerCleanupBatch.Players.Dispose();
				if (playerCleanupBatch.Shape != null)
				{
					CleanupShapes.Remove(playerCleanupBatch.Shape);
				}
				continue;
			}
			(ExtPlayer, object) current = playerCleanupBatch.Players.Current;
			PendingCleanupPlayers--;
			PlayerCleanups.Enqueue(playerCleanupBatch);
			if (current.Item1.Exists && current.Item2 != null && current.Item2 == current.Item1.GetCharacterData())
			{
				playerCleanupBatch.Cleanup(current.Item1);
			}
		}
	}

	private static void RetirementTick()
	{
		if (!MainThreadFreezeWatchdog.BusySuppress && WorldBootGate.IsReady)
		{
			DrainForcedExits();
			DrainPlayerCleanups();
		}
	}

	public static void Init()
	{
		if (!_initialized)
		{
			_initialized = true;
			Timers.Start("interactionColShapeWatcher", 750, Tick, isnapitask: true);
			Timers.Start("interactionZoneRetirement", 50, RetirementTick, isnapitask: true);
		}
	}

	public static void Register(ExtColShape shape)
	{
		if (!(shape == null))
		{
			Membership.TryAdd(shape, new HashSet<ExtPlayer>());
			if (!MemberCharacters.ContainsKey(shape))
			{
				MemberCharacters[shape] = new Dictionary<ExtPlayer, object>();
			}
			MarkCacheDirty();
		}
	}

	public static void Unregister(ExtColShape shape)
	{
		if (!(shape == null))
		{
			ForceExitMembers(shape);
			Membership.TryRemove(shape, out HashSet<ExtPlayer> _);
			MemberCharacters.Remove(shape);
			Work.Remove(shape);
			_activeRegistry.Meta.Remove(shape);
			MarkCacheDirty();
		}
	}

	public static void RecordPlayerEnter(ExtPlayer player, ExtColShape shape)
	{
		if (Membership.TryGetValue(shape, out HashSet<ExtPlayer> value))
		{
			value.Add(player);
			if (!MemberCharacters.TryGetValue(shape, out Dictionary<ExtPlayer, object> value2))
			{
				value2 = (MemberCharacters[shape] = new Dictionary<ExtPlayer, object>());
			}
			value2[player] = player.GetCharacterData();
		}
	}

	public static void RecordPlayerExit(ExtPlayer player, ExtColShape shape)
	{
		if (Membership.TryGetValue(shape, out HashSet<ExtPlayer> value))
		{
			value.Remove(player);
		}
		if (MemberCharacters.TryGetValue(shape, out Dictionary<ExtPlayer, object> value2))
		{
			value2.Remove(player);
		}
	}

	public static void ForgetPlayer(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		foreach (HashSet<ExtPlayer> value in Membership.Values)
		{
			value.Remove(player);
		}
		foreach (Dictionary<ExtPlayer, object> value2 in MemberCharacters.Values)
		{
			value2.Remove(player);
		}
	}

	private static void MarkCacheDirty()
	{
		Interlocked.Increment(ref _registryVersion);
	}

	private static void DrainRegistryRebuild()
	{
		RegistrySnapshot registrySnapshot = Interlocked.Exchange(ref _preparedRegistry, null);
		if (registrySnapshot != null && registrySnapshot.Version == Volatile.Read(in _registryVersion))
		{
			_activeRegistry = registrySnapshot;
			ExtColShape[] array = Work.Keys.ToArray();
			foreach (ExtColShape key in array)
			{
				if (!registrySnapshot.Meta.TryGetValue(key, out ColShapeRegistryEntry value) || !Work[key].Matches(value))
				{
					Work.Remove(key);
				}
			}
			if (_shapeCursor >= registrySnapshot.Shapes.Count)
			{
				_shapeCursor = 0;
			}
		}
		if (_activeRegistry.Version == Volatile.Read(in _registryVersion) || Interlocked.CompareExchange(ref _rebuildPrepare, 1, 0) != 0)
		{
			return;
		}
		TaskQueueAdmitResult taskQueueAdmitResult;
		try
		{
			taskQueueAdmitResult = Trigger.SetBulkTask((CancellationToken ct) =>
			{
				try
				{
					long version = Volatile.Read(in _registryVersion);
					IReadOnlyDictionary<ExtColShape, ColShapeRegistryEntry> activeRegistrySnapshot = CustomColShape.GetActiveRegistrySnapshot();
					Dictionary<ExtColShape, ColShapeRegistryEntry> dictionary = new Dictionary<ExtColShape, ColShapeRegistryEntry>(activeRegistrySnapshot.Count);
					List<ExtColShape> list = new List<ExtColShape>(activeRegistrySnapshot.Count);
					foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> item in activeRegistrySnapshot)
					{
						ct.ThrowIfCancellationRequested();
						if (!(item.Key == null) && ShouldWatch(item.Value.ColShapeEnum))
						{
							dictionary.Add(item.Key, item.Value);
							list.Add(item.Key);
						}
					}
					Volatile.Write(ref _preparedRegistry, new RegistrySnapshot(version, dictionary, list));
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				finally
				{
					Volatile.Write(ref _rebuildPrepare, 0);
				}
				return Task.CompletedTask;
			}, "interactionColShapeWatcher.rebuildPrepare", default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "DrainRegistryRebuild", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\InteractionColShapeWatcher.cs", 214);
		}
		catch
		{
			Volatile.Write(ref _rebuildPrepare, 0);
			throw;
		}
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			Volatile.Write(ref _rebuildPrepare, 0);
		}
	}

	private static bool ShouldWatch(ColShapeEnums colShapeEnums)
	{
		string text = colShapeEnums.ToString();
		if (InteractionCollection.isFunction(text))
		{
			return true;
		}
		if (colShapeEnums != ColShapeEnums.AdminMP)
		{
			return false;
		}
		if (!InteractionCollection.isFunction("In_" + text))
		{
			return InteractionCollection.isFunction("Out_" + text);
		}
		return true;
	}

	private static bool IsMainThreadUnderPressure()
	{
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

	private static void Tick()
	{
		try
		{
			if (MainThreadFreezeWatchdog.BusySuppress || !WorldBootGate.IsReady)
			{
				return;
			}
			DrainForcedExits();
			Stopwatch stopwatch = Stopwatch.StartNew();
			DrainRegistryRebuild();
			ObserveStep("interactionColShapeWatcher:rebuild", stopwatch.ElapsedMilliseconds);
			bool flag = IsMainThreadUnderPressure();
			if (flag && Environment.TickCount64 - _lastServiceTick < 1500)
			{
				ObserveStep("interactionColShapeWatcher:deferred", stopwatch.ElapsedMilliseconds);
				return;
			}
			_lastServiceTick = Environment.TickCount64;
			if (_activeRegistry.Shapes.Count == 0)
			{
				_cellPlayerSource = null;
				CellPlayers.Clear();
				return;
			}
			if (_cellPlayerSource == null)
			{
				_cellPlayerSource = Main.CapturePeriodicCharacters().Players;
				_cellPlayerCursor = 0;
				CellPlayers.Clear();
			}
			long tickCount = Environment.TickCount64;
			int num = 0;
			while (_cellPlayerCursor < _cellPlayerSource.Count && num++ < 16)
			{
				ExtPlayer extPlayer = _cellPlayerSource[_cellPlayerCursor++];
				if (extPlayer != null && extPlayer.Exists && extPlayer.IsCharacterData())
				{
					Vector3 position = extPlayer.Position;
					(uint, int, int) key = (extPlayer.Dimension, Cell(position.X), Cell(position.Y));
					if (!CellPlayers.TryGetValue(key, out List<ExtPlayer> value))
					{
						value = new List<ExtPlayer>();
						CellPlayers[key] = value;
					}
					value.Add(extPlayer);
				}
				if (Environment.TickCount64 - tickCount >= 3)
				{
					break;
				}
			}
			if (_cellPlayerCursor < _cellPlayerSource.Count)
			{
				MainThreadDispatcher.EnqueueBackground("interactionColShapeWatcher.grid", () =>
				{
					if (_cellPlayerSource != null)
					{
						Tick();
					}
				});
				ObserveStep("interactionColShapeWatcher:grid", stopwatch.ElapsedMilliseconds);
				return;
			}
			_cellPlayerSource = null;
			Dictionary<(uint, int, int), List<ExtPlayer>> cellPlayers = CellPlayers;
			int num2 = 0;
			int num3 = 0;
			int num4 = (flag ? 8 : 96);
			int num5 = (flag ? 2 : 24);
			int num6 = Math.Min(flag ? 2 : 48, _activeRegistry.Shapes.Count);
			Stopwatch stopwatch2 = Stopwatch.StartNew();
			for (int num7 = 0; num7 < num6; num7++)
			{
				if (num2 >= num4)
				{
					break;
				}
				if (num3 >= num5)
				{
					break;
				}
				if (stopwatch2.ElapsedMilliseconds >= 3)
				{
					break;
				}
				if (_activeRegistry.Shapes.Count == 0)
				{
					break;
				}
				if (_shapeCursor >= _activeRegistry.Shapes.Count)
				{
					_shapeCursor = 0;
				}
				ExtColShape extColShape = _activeRegistry.Shapes[_shapeCursor++];
				if (extColShape == null || !extColShape.Exists)
				{
					ForceExitMembers(extColShape);
					if (extColShape != null)
					{
						CustomColShape.CleanupStaleRegistryEntry(extColShape);
					}
					MarkCacheDirty();
					continue;
				}
				if (!_activeRegistry.Meta.TryGetValue(extColShape, out ColShapeRegistryEntry value2))
				{
					MarkCacheDirty();
					continue;
				}
				if (!Membership.TryGetValue(extColShape, out HashSet<ExtPlayer> value3))
				{
					value3 = new HashSet<ExtPlayer>();
					Membership[extColShape] = value3;
				}
				if (!Work.TryGetValue(extColShape, out ShapeWork value4) || !value4.Matches(value2))
				{
					HashSet<ExtPlayer> hashSet = CollectCandidates(value2, cellPlayers);
					hashSet.UnionWith(value3);
					value4 = new ShapeWork(hashSet, value2);
					Work[extColShape] = value4;
				}
				while (value4.Cursor < value4.Players.Count && num2 < num4 && num3 < num5 && stopwatch2.ElapsedMilliseconds < 3)
				{
					(ExtPlayer, object) tuple = value4.Players[value4.Cursor++];
					ExtPlayer item = tuple.Item1;
					num2++;
					CharacterData characterData = item.GetCharacterData();
					if (!item.Exists || characterData == null)
					{
						value3.Remove(item);
						if (MemberCharacters.TryGetValue(extColShape, out Dictionary<ExtPlayer, object> value5))
						{
							value5.Remove(item);
						}
					}
					else
					{
						if (tuple.Item2 == null || tuple.Item2 != characterData)
						{
							continue;
						}
						bool flag2 = IsPlayerInShapeDimension(item.Dimension, value2.Dimension) && CustomColShape.IsPointWithinColshape(extColShape, item.Position);
						if (flag2 && value3.Add(item))
						{
							num3++;
							if (!MemberCharacters.TryGetValue(extColShape, out Dictionary<ExtPlayer, object> value6))
							{
								value6 = (MemberCharacters[extColShape] = new Dictionary<ExtPlayer, object>());
							}
							value6[item] = characterData;
							CustomColShape.ProcessPlayerEnterColShape(item, extColShape);
						}
						else if (!flag2 && value3.Remove(item))
						{
							num3++;
							if (MemberCharacters.TryGetValue(extColShape, out Dictionary<ExtPlayer, object> value7))
							{
								value7.Remove(item);
							}
							CustomColShape.ProcessPlayerExitColShape(item, extColShape);
						}
						if (!Membership.TryGetValue(extColShape, out HashSet<ExtPlayer> value8) || value8 != value3)
						{
							break;
						}
					}
				}
				if (value4.Cursor >= value4.Players.Count)
				{
					Work.Remove(extColShape);
				}
			}
			ObserveStep("interactionColShapeWatcher:tick", stopwatch.ElapsedMilliseconds);
		}
		catch (Exception e)
		{
			_cellPlayerSource = null;
			CellPlayers.Clear();
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void ObserveStep(string step, long ms)
	{
		MainThreadLagTracker.ObserveCallback(step, 0L, ms);
		if (ms >= 50)
		{
			nLog.Type logType = ((ms >= MainThreadLagTracker.WarningMs) ? nLog.Type.Warn : nLog.Type.Info);
			Log.Write($"step={step} ms={ms}", logType);
		}
	}

	private static HashSet<ExtPlayer> CollectCandidates(ColShapeRegistryEntry meta, Dictionary<(uint Dim, int Cx, int Cy), List<ExtPlayer>> cellPlayers)
	{
		HashSet<ExtPlayer> hashSet = new HashSet<ExtPlayer>();
		int num = SpatialRadiusCells(meta.Radius);
		int num2 = Cell(meta.Center.X);
		int num3 = Cell(meta.Center.Y);
		foreach (uint item in (meta.Dimension == uint.MaxValue) ? cellPlayers.Keys.Select(((uint Dim, int Cx, int Cy) k) => k.Dim).Distinct().ToList() : new List<uint> { meta.Dimension })
		{
			for (int num4 = num2 - num; num4 <= num2 + num; num4++)
			{
				for (int num5 = num3 - num; num5 <= num3 + num; num5++)
				{
					if (!cellPlayers.TryGetValue((item, num4, num5), out List<ExtPlayer> value))
					{
						continue;
					}
					foreach (ExtPlayer item2 in value)
					{
						hashSet.Add(item2);
					}
				}
			}
		}
		return hashSet;
	}

	private static int SpatialRadiusCells(float radius)
	{
		int num = Math.Max(1, (int)Math.Ceiling((radius + 2f) / 50f));
		if (num <= 8)
		{
			return num;
		}
		return 8;
	}

	private static int Cell(float coord)
	{
		return (int)Math.Floor(coord / 50f);
	}

	private static void ForceExitMembers(ExtColShape? shape)
	{
		if (!(shape == null) && Membership.TryGetValue(shape, out HashSet<ExtPlayer> value) && value.Count != 0)
		{
			if (PendingExits.Count >= 4096)
			{
				throw new InvalidOperationException("Zone retirement queue full");
			}
			MemberCharacters.TryGetValue(shape, out Dictionary<ExtPlayer, object> value2);
			PendingExits.Enqueue(new ExitBatch
			{
				Shape = shape,
				Players = value.GetEnumerator(),
				Characters = (value2 ?? new Dictionary<ExtPlayer, object>())
			});
			Membership[shape] = new HashSet<ExtPlayer>();
			MemberCharacters[shape] = new Dictionary<ExtPlayer, object>();
		}
	}

	private static void DrainForcedExits()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < 24; i++)
		{
			if (PendingExits.Count <= 0)
			{
				break;
			}
			if (stopwatch.ElapsedMilliseconds >= 3)
			{
				break;
			}
			ExitBatch exitBatch = PendingExits.Dequeue();
			if (!exitBatch.Players.MoveNext())
			{
				exitBatch.Players.Dispose();
				continue;
			}
			ExtPlayer current = exitBatch.Players.Current;
			PendingExits.Enqueue(exitBatch);
			if (!(current == null) && current.Exists && current.IsCharacterData() && exitBatch.Characters.TryGetValue(current, out object value) && value == current.GetCharacterData())
			{
				CustomColShape.ForcePlayerExitColShape(current, exitBatch.Shape);
			}
		}
	}

	private static bool IsPlayerInShapeDimension(uint playerDimension, uint shapeDimension)
	{
		if (shapeDimension == uint.MaxValue)
		{
			return true;
		}
		return playerDimension == shapeDimension;
	}
}
