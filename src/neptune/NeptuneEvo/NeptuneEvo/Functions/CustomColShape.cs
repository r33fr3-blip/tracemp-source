using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Functions;

internal class CustomColShape : Script
{
	private static readonly nLog Log = new nLog("Functions.ColShape");

	private static ColShapeEnums[] ExceptionToNotifications = new ColShapeEnums[2]
	{
		ColShapeEnums.EnterGarage,
		ColShapeEnums.ResourceStone
	};

	private static ColShapeEnums[] KeyClampTypes = new ColShapeEnums[1] { ColShapeEnums.HeliCrash };

	private static readonly ConcurrentDictionary<ExtColShape, ColShapeRegistryEntry> ActiveColShapes = new ConcurrentDictionary<ExtColShape, ColShapeRegistryEntry>();

	private static readonly ConcurrentDictionary<int, ConcurrentDictionary<int, byte>> PlayerActiveShapes = new ConcurrentDictionary<int, ConcurrentDictionary<int, byte>>();

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Functions.CustomColShape.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			InteractionColShapeWatcher.Init();
		}
	}

	private static int GetShapeHandleKey(ExtColShape shape)
	{
		return shape.Value;
	}

	private static bool TryMarkPlayerShapeEnter(ExtPlayer player, ExtColShape shape)
	{
		if (player == null || shape == null)
		{
			return false;
		}
		int shapeHandleKey = GetShapeHandleKey(shape);
		return PlayerActiveShapes.GetOrAdd(player.Value, (int _) => new ConcurrentDictionary<int, byte>()).TryAdd(shapeHandleKey, 0);
	}

	private static bool TryMarkPlayerShapeExit(ExtPlayer player, ExtColShape shape)
	{
		if (player == null || shape == null)
		{
			return false;
		}
		if (!PlayerActiveShapes.TryGetValue(player.Value, out ConcurrentDictionary<int, byte> value))
		{
			return false;
		}
		byte value2;
		return value.TryRemove(GetShapeHandleKey(shape), out value2);
	}

	private static void ClearPlayerActiveShapes(ExtPlayer player)
	{
		if (!(player == null))
		{
			PlayerActiveShapes.TryRemove(player.Value, out ConcurrentDictionary<int, byte> _);
		}
	}

	private static void RegisterColShape(ExtColShape colShape, ColShapeRegistryEntry entry)
	{
		if (!(colShape == null) && entry != null)
		{
			ActiveColShapes[colShape] = entry;
			FractionNavigation.Invalidate(entry.ColShapeEnum);
			InteractionColShapeWatcher.Register(colShape);
		}
	}

	private static void UnregisterColShape(ExtColShape shape)
	{
		if (!(shape == null))
		{
			if (ActiveColShapes.TryRemove(shape, out ColShapeRegistryEntry value))
			{
				FractionNavigation.Invalidate(value.ColShapeEnum);
			}
			InteractionColShapeWatcher.Unregister(shape);
		}
	}

	public static IReadOnlyDictionary<ExtColShape, ColShapeRegistryEntry> GetActiveRegistrySnapshot()
	{
		return ActiveColShapes.ToDictionary((KeyValuePair<ExtColShape, ColShapeRegistryEntry> kvp) => kvp.Key, (KeyValuePair<ExtColShape, ColShapeRegistryEntry> kvp) => kvp.Value);
	}

	public static void CleanupStaleRegistryEntry(ExtColShape shape)
	{
		UnregisterColShape(shape);
	}

	private static void RunColShapeOnMain(Action action)
	{
		if (Trigger.IsOnMainThread)
		{
			action();
		}
		else
		{
			Trigger.RunOnMainThreadAsync(action, "RunColShapeOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CustomColShape.cs", 398).GetAwaiter().GetResult();
		}
	}

	private static T RunColShapeOnMain<T>(Func<T> func)
	{
		if (Trigger.IsOnMainThread)
		{
			return func();
		}
		return Trigger.RunOnMainThreadAsync(func, "RunColShapeOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CustomColShape.cs", 405).GetAwaiter().GetResult();
	}

	public static void CreatCircleColShape(float x, float y, float range, uint dimension = uint.MaxValue, ColShapeEnums colShapeEnums = ColShapeEnums.None, int Index = -99)
	{
		RunColShapeOnMain(() =>
		{
			CreatCircleColShapeCore(x, y, range, dimension, colShapeEnums, Index);
		});
	}

	private static void CreatCircleColShapeCore(float x, float y, float range, uint dimension, ColShapeEnums colShapeEnums, int Index)
	{
		ExtColShape extColShape = (ExtColShape)NAPI.ColShape.CreatCircleColShape(x, y, range, dimension);
		extColShape.SetColShapeData(new ExtColShapeData(colShapeEnums, Index, -99));
		RegisterColShape(extColShape, new ColShapeRegistryEntry
		{
			ColShapeEnum = colShapeEnums,
			Center = new Vector3(x, y, 0f),
			Radius = range,
			Height = 0f,
			Dimension = dimension
		});
	}

	public static void Create2DColShape(float x, float y, float width, float height, uint dimension = uint.MaxValue, ColShapeEnums colShapeEnums = ColShapeEnums.None, int Index = -99)
	{
		RunColShapeOnMain(() =>
		{
			Create2DColShapeCore(x, y, width, height, dimension, colShapeEnums, Index);
		});
	}

	private static void Create2DColShapeCore(float x, float y, float width, float height, uint dimension, ColShapeEnums colShapeEnums, int Index)
	{
		ExtColShape extColShape = (ExtColShape)NAPI.ColShape.Create2DColShape(x, y, width, height, dimension);
		extColShape.SetColShapeData(new ExtColShapeData(colShapeEnums, Index, -99));
		RegisterColShape(extColShape, new ColShapeRegistryEntry
		{
			ColShapeEnum = colShapeEnums,
			Center = new Vector3(x, y, 0f),
			Radius = Math.Max(width, height),
			Height = 0f,
			Dimension = dimension
		});
	}

	public static void Create3DColShape(Vector3 start, Vector3 end, uint dimension = uint.MaxValue, ColShapeEnums colShapeEnums = ColShapeEnums.None, int Index = -99)
	{
		RunColShapeOnMain(() =>
		{
			Create3DColShapeCore(start, end, dimension, colShapeEnums, Index);
		});
	}

	private static void Create3DColShapeCore(Vector3 start, Vector3 end, uint dimension, ColShapeEnums colShapeEnums, int Index)
	{
		ExtColShape extColShape = (ExtColShape)NAPI.ColShape.Create3DColShape(start, end, dimension);
		extColShape.SetColShapeData(new ExtColShapeData(colShapeEnums, Index, -99));
		RegisterColShape(extColShape, new ColShapeRegistryEntry
		{
			ColShapeEnum = colShapeEnums,
			Center = start,
			Radius = start.DistanceTo(end),
			Height = Math.Abs(end.Z - start.Z),
			Dimension = dimension
		});
	}

	public static ExtColShape CreateCylinderColShape(Vector3? position, float range, float height, uint dimension = uint.MaxValue, ColShapeEnums colShapeEnums = ColShapeEnums.None, int Index = -99, int ListId = -99)
	{
		if (position == null)
		{
			throw new ArgumentNullException("position");
		}
		return RunColShapeOnMain(() => CreateCylinderColShapeCore(position, range, height, dimension, colShapeEnums, Index, ListId));
	}

	private static ExtColShape CreateCylinderColShapeCore(Vector3 position, float range, float height, uint dimension, ColShapeEnums colShapeEnums, int Index, int ListId)
	{
		ColShape colShape = NAPI.ColShape.CreateCylinderColShape(position, range, height, dimension);
		if (colShape == null)
		{
			throw new InvalidOperationException("CreateCylinderColShape returned null");
		}
		ExtColShape extColShape = (ExtColShape)colShape;
		extColShape.SetColShapeData(new ExtColShapeData(colShapeEnums, Index, ListId));
		RegisterColShape(extColShape, new ColShapeRegistryEntry
		{
			ColShapeEnum = colShapeEnums,
			Center = position,
			Radius = range,
			Height = height,
			Dimension = dimension
		});
		return extColShape;
	}

	public static ExtColShape CreateSphereColShape(Vector3? position, float range, uint dimension = uint.MaxValue, ColShapeEnums colShapeEnums = ColShapeEnums.None, int Index = -99, int ListId = -99)
	{
		if (position == null)
		{
			throw new ArgumentNullException("position");
		}
		return RunColShapeOnMain(() => CreateSphereColShapeCore(position, range, dimension, colShapeEnums, Index, ListId));
	}

	private static ExtColShape CreateSphereColShapeCore(Vector3 position, float range, uint dimension, ColShapeEnums colShapeEnums, int Index, int ListId)
	{
		ColShape colShape = NAPI.ColShape.CreateSphereColShape(position, range, dimension);
		if (colShape == null)
		{
			throw new InvalidOperationException("CreateSphereColShape returned null");
		}
		ExtColShape extColShape = (ExtColShape)colShape;
		extColShape.SetColShapeData(new ExtColShapeData(colShapeEnums, Index, ListId));
		RegisterColShape(extColShape, new ColShapeRegistryEntry
		{
			ColShapeEnum = colShapeEnums,
			Center = position,
			Radius = range,
			Height = range * 2f,
			Dimension = dimension
		});
		return extColShape;
	}

	public static void DeleteColShape(ExtColShape? shape)
	{
		if (!(shape == null))
		{
			RunColShapeOnMain(() =>
			{
				DeleteColShapeCore(shape);
			});
		}
	}

	private static void DeleteColShapeCore(ExtColShape shape)
	{
		if (!shape.Exists)
		{
			ForceExitMembersOnDelete(shape);
			UnregisterColShape(shape);
			return;
		}
		ForceExitMembersOnDelete(shape);
		UnregisterColShape(shape);
		if (shape.Exists)
		{
			shape.Delete();
		}
	}

	private static void ForceExitMembersOnDelete(ExtColShape shape)
	{
		ExtColShapeData colShape = shape?.ColShapeData;
		if (colShape == null)
		{
			return;
		}
		InteractionColShapeWatcher.QueuePlayerCleanup((ExtPlayer foreachPlayer) =>
		{
			KeyClamp.ClearKeyClamp(foreachPlayer, colShape.ColShapeId, colShape.Index);
			ExtColShapeData extColShapeData = foreachPlayer.GetColShapesData()?.LastOrDefault((ExtColShapeData s) => s.ColShapeId == colShape.ColShapeId && s.Index == colShape.Index && s.ListId == colShape.ListId);
			if (extColShapeData != null)
			{
				if (InteractionCollection.isFunction(extColShapeData.ColShapeId.ToString()))
				{
					ClientEvents.hud_cEnter(foreachPlayer);
				}
				foreachPlayer.DeleteColShapeData(extColShapeData);
			}
		}, shape);
	}

	public static void ForcePlayerExitColShape(ExtPlayer player, ExtColShape shape)
	{
		try
		{
			ProcessPlayerExitColShape(player, shape, force: true);
		}
		catch (Exception ex)
		{
			Log.Write("ForcePlayerExitColShape Exception: " + ex.ToString());
		}
	}

	public static bool IsPointWithinColshape(ExtColShape shape, Vector3 point)
	{
		return NAPI.ColShape.IsPointWithinColshape(shape, point);
	}

	public static int GetStandingHouseId(ExtPlayer player)
	{
		List<ExtColShapeData> colShapesData = player.GetColShapesData();
		if (colShapesData == null || colShapesData.Count == 0)
		{
			return -1;
		}
		return colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == ColShapeEnums.EnterHouse)?.Index ?? (-1);
	}

	public static int GetDataToEnum(ExtPlayer player, ColShapeEnums colShapeEnums = ColShapeEnums.None)
	{
		List<ExtColShapeData> colShapesData = player.GetColShapesData();
		if (colShapesData == null)
		{
			return -99;
		}
		if (colShapesData.Count == 0)
		{
			return -99;
		}
		ExtColShapeData extColShapeData = null;
		return ((colShapeEnums == ColShapeEnums.None) ? colShapesData.LastOrDefault() : ((colShapeEnums != ColShapeEnums.EnterHouse && colShapeEnums != ColShapeEnums.ExitHouse) ? colShapesData.FirstOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums) : colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums)))?.Index ?? (-99);
	}

	public static ExtColShapeData? GetData(ExtPlayer player, ColShapeEnums colShapeEnums = ColShapeEnums.None)
	{
		List<ExtColShapeData> colShapesData = player.GetColShapesData();
		if (colShapesData == null)
		{
			return null;
		}
		if (colShapesData.Count == 0)
		{
			return null;
		}
		if (colShapeEnums == ColShapeEnums.None)
		{
			return colShapesData.LastOrDefault();
		}
		if (colShapeEnums == ColShapeEnums.EnterHouse || colShapeEnums == ColShapeEnums.ExitHouse)
		{
			return colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums);
		}
		return colShapesData.FirstOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums);
	}

	[ServerEvent(Event.PlayerEnterColshape)]
	public void OnPlayerEnterColshape(ExtColShape shape, ExtPlayer player)
	{
		long tickCount = Environment.TickCount64;
		long seq = MainThreadFlightTracker.Begin(MainThreadFlightTracker.Kind.CustomEvent, "SE:PlayerEnterColshape", 0L);
		try
		{
			ProcessPlayerEnterColShape(player, shape);
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerEnterColshape Exception: " + ex.ToString());
		}
		finally
		{
			MainThreadFlightTracker.End(seq, MainThreadFlightTracker.Kind.CustomEvent, "SE:PlayerEnterColshape", 0L);
			MainThreadLagTracker.ObserveCallback("SE:PlayerEnterColshape", 0L, Environment.TickCount64 - tickCount);
		}
	}

	public static void ProcessPlayerEnterColShape(ExtPlayer player, ExtColShape shape)
	{
		try
		{
			if (!(shape == null) && shape.Exists)
			{
				ExtColShapeData colShapeData = shape.GetColShapeData();
				if (colShapeData != null && player.IsCharacterData() && TryMarkPlayerShapeEnter(player, shape))
				{
					InteractionColShapeWatcher.RecordPlayerEnter(player, shape);
					OnEnterColShape(player, colShapeData.ColShapeId, colShapeData.Index, colShapeData.ListId);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ProcessPlayerEnterColShape Exception: " + ex.ToString());
		}
	}

	public static void ClearPlayerInteractionState(ExtPlayer player)
	{
		if (!(player == null))
		{
			InteractionColShapeWatcher.ForgetPlayer(player);
			ClearPlayerActiveShapes(player);
			if (player.IsCharacterData())
			{
				player.ColShapesData = null;
				ClientEvents.hud_cEnter(player);
			}
		}
	}

	public static void BindInteraction(ExtPlayer player, ColShapeEnums colShapeEnums, int index = -99, int listId = -99)
	{
		SetColShapesData(player, colShapeEnums, index, listId);
	}

	public static void SetColShapesData(ExtPlayer player, ColShapeEnums colShapeEnums, int index = -99, int listId = -99, bool isAddColShapeData = false)
	{
		if (!player.IsCharacterData() || (KeyClampTypes.Contains(colShapeEnums) && !isAddColShapeData))
		{
			return;
		}
		List<ExtColShapeData> colShapesData = player.GetColShapesData();
		if (colShapesData != null)
		{
			ExtColShapeData extColShapeData = colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums && s.Index == index && s.ListId == listId);
			if (extColShapeData != null)
			{
				if (!isAddColShapeData)
				{
					return;
				}
				player.DeleteColShapeData(extColShapeData);
			}
		}
		player.AddColShapeData(new ExtColShapeData(colShapeEnums, index, listId));
		if (InteractionCollection.isFunction(colShapeEnums.ToString()) && !ExceptionToNotifications.Contains(colShapeEnums))
		{
			ClientEvents.hud_oEnter(player, (colShapeEnums == ColShapeEnums.FractionStock && listId == 1) ? "погрузка / разгрузка материалов" : colShapeEnums.ToString());
		}
	}

	private static void OnEnterColShape(ExtPlayer player, ColShapeEnums colShapeEnums, int Index = -99, int ListId = -99)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
			if (extVehicle != null && extVehicle.Exists && extVehicle.Model == 4008920556u)
			{
				return;
			}
			SetColShapesData(player, colShapeEnums, Index, ListId);
			if (colShapeEnums == ColShapeEnums.FractionStock && ListId == 1)
			{
				MaterialCarryService.TryDeliver(player, Index);
			}
			int num = 1;
			if (Index != -99)
			{
				num++;
			}
			if (ListId != -99)
			{
				num++;
			}
			object[] array = new object[num];
			array[0] = player;
			if (Index != -99)
			{
				array[1] = Index;
				if (ListId != -99)
				{
					array[2] = ListId;
				}
			}
			InteractionCollection.Call("In_" + colShapeEnums, array);
		}
		catch (Exception ex)
		{
			Log.Write("OnEnterColShape Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitColshape)]
	public void OnPlayerExitColShape(ExtColShape shape, ExtPlayer player)
	{
		long tickCount = Environment.TickCount64;
		long seq = MainThreadFlightTracker.Begin(MainThreadFlightTracker.Kind.CustomEvent, "SE:PlayerExitColshape", 0L);
		try
		{
			ProcessPlayerExitColShape(player, shape);
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerExitColShape Exception: " + ex.ToString());
		}
		finally
		{
			MainThreadFlightTracker.End(seq, MainThreadFlightTracker.Kind.CustomEvent, "SE:PlayerExitColshape", 0L);
			MainThreadLagTracker.ObserveCallback("SE:PlayerExitColshape", 0L, Environment.TickCount64 - tickCount);
		}
	}

	public static void ProcessPlayerExitColShape(ExtPlayer player, ExtColShape shape, bool force = false)
	{
		try
		{
			if (!(shape == null))
			{
				ExtColShapeData colShapeData = shape.GetColShapeData();
				if (colShapeData != null && player.IsCharacterData() && (TryMarkPlayerShapeExit(player, shape) || force))
				{
					InteractionColShapeWatcher.RecordPlayerExit(player, shape);
					KeyClamp.ClearKeyClamp(player, colShapeData.ColShapeId, colShapeData.Index);
					OnExitColShape(player, colShapeData.ColShapeId, colShapeData.Index, colShapeData.ListId);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ProcessPlayerExitColShape Exception: " + ex.ToString());
		}
	}

	private static bool IsPlayerInsideColShapeData(ExtPlayer player, ExtColShapeData cData)
	{
		if (player == null || cData == null)
		{
			return false;
		}
		foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> activeColShape in ActiveColShapes)
		{
			ExtColShape key = activeColShape.Key;
			if (!(key == null) && key.Exists)
			{
				ExtColShapeData colShapeData = key.GetColShapeData();
				if (colShapeData != null && colShapeData.ColShapeId == cData.ColShapeId && colShapeData.Index == cData.Index && colShapeData.ListId == cData.ListId && (activeColShape.Value.Dimension == uint.MaxValue || activeColShape.Value.Dimension == player.Dimension) && IsPointWithinColshape(key, player.Position))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static ExtColShapeData? TryResolveInteractionByPosition(ExtPlayer player)
	{
		if (player == null)
		{
			return null;
		}
		uint dimension = player.Dimension;
		bool flag = false;
		foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> activeColShape in ActiveColShapes)
		{
			ExtColShape key = activeColShape.Key;
			if (key == null || !key.Exists || !InteractionCollection.isFunction(activeColShape.Value.ColShapeEnum.ToString()) || (activeColShape.Value.Dimension != uint.MaxValue && activeColShape.Value.Dimension != dimension) || !IsPointWithinColshape(key, player.Position))
			{
				continue;
			}
			ProcessPlayerEnterColShape(player, key);
			flag = true;
			if (KeyClampTypes.Contains(activeColShape.Value.ColShapeEnum))
			{
				if (player.GetKeyClampData() != null)
				{
					return null;
				}
				return player.GetLastColShapeData();
			}
		}
		if (!flag)
		{
			return null;
		}
		return player.GetLastColShapeData();
	}

	private static void OnExitColShape(ExtPlayer player, ColShapeEnums colShapeEnums, int Index = -99, int ListId = -99)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			List<ExtColShapeData> colShapesData = player.GetColShapesData();
			if (colShapesData != null)
			{
				ExtColShapeData extColShapeData = colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == colShapeEnums && s.Index == Index && s.ListId == ListId);
				if (extColShapeData != null)
				{
					player.DeleteColShapeData(extColShapeData);
					ExtColShapeData lastColShapeData = player.GetLastColShapeData();
					if (lastColShapeData != null && InteractionCollection.isFunction(lastColShapeData.ColShapeId.ToString()) && !ExceptionToNotifications.Contains(lastColShapeData.ColShapeId))
					{
						ClientEvents.hud_oEnter(player, lastColShapeData.ColShapeId.ToString());
					}
					else if (InteractionCollection.isFunction(colShapeEnums.ToString()))
					{
						ClientEvents.hud_cEnter(player);
					}
				}
			}
			int num = 1;
			if (Index != -99)
			{
				num++;
			}
			if (ListId != -99)
			{
				num++;
			}
			object[] array = new object[num];
			array[0] = player;
			if (Index != -99)
			{
				array[1] = Index;
				if (ListId != -99)
				{
					array[2] = ListId;
				}
			}
			InteractionCollection.Call("Out_" + colShapeEnums, array);
		}
		catch (Exception ex)
		{
			Log.Write("OnExitColShape Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.useEvent")]
	public void rEvent(ExtPlayer player)
	{
		if (player.GetKeyClampData() != null)
		{
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		if (player.HasData("RG_USE_EVENT_AT"))
		{
			DateTime data = player.GetData<DateTime>("RG_USE_EVENT_AT");
			if ((nowMsk - data).TotalMilliseconds < 500.0)
			{
				return;
			}
		}
		player.SetData("RG_USE_EVENT_AT", nowMsk);
		if (NeptuneEvo.Fractions.FortMaterials.Repository.TryInteract(player) || MaterialCarryService.InteractFamilyStock(player))
		{
			return;
		}
		ExtColShapeData extColShapeData = null;
		ExtColShape postavkaColShape = ContainerSpawn.GlobalVariables.postavkaColShape;
		if (ContainerSpawn.GlobalVariables.isPostavkaStarted && postavkaColShape != null && postavkaColShape.Exists && IsPointWithinColshape(postavkaColShape, player.Position))
		{
			List<ExtColShapeData> colShapesData = player.GetColShapesData();
			if (colShapesData != null)
			{
				extColShapeData = colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == ColShapeEnums.Postavka);
			}
			if (extColShapeData == null)
			{
				ProcessPlayerEnterColShape(player, postavkaColShape);
				colShapesData = player.GetColShapesData();
				if (colShapesData != null)
				{
					extColShapeData = colShapesData.LastOrDefault((ExtColShapeData s) => s.ColShapeId == ColShapeEnums.Postavka);
				}
			}
		}
		if (extColShapeData == null)
		{
			extColShapeData = player.GetLastColShapeData();
		}
		if (extColShapeData != null && !IsPlayerInsideColShapeData(player, extColShapeData))
		{
			extColShapeData = null;
		}
		if (extColShapeData == null)
		{
			extColShapeData = TryResolveInteractionByPosition(player);
			if (player.GetKeyClampData() != null)
			{
				return;
			}
		}
		if (extColShapeData == null)
		{
			return;
		}
		if (KeyClampTypes.Contains(extColShapeData.ColShapeId) && player.GetKeyClampData() == null)
		{
			foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> activeColShape in ActiveColShapes)
			{
				ExtColShape key = activeColShape.Key;
				if (!(key == null) && key.Exists)
				{
					ExtColShapeData colShapeData = key.GetColShapeData();
					if (colShapeData != null && colShapeData.ColShapeId == extColShapeData.ColShapeId && colShapeData.Index == extColShapeData.Index && colShapeData.ListId == extColShapeData.ListId && IsPointWithinColshape(key, player.Position))
					{
						ProcessPlayerEnterColShape(player, key);
						break;
					}
				}
			}
			if (player.GetKeyClampData() != null)
			{
				return;
			}
			extColShapeData = player.GetLastColShapeData();
			if (extColShapeData == null)
			{
				return;
			}
		}
		ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
		if (extVehicle != null && extVehicle.Exists && extVehicle.Model == 4008920556u)
		{
			return;
		}
		string name = extColShapeData.ColShapeId.ToString();
		int num = 1;
		if (extColShapeData.Index != -99)
		{
			num++;
		}
		if (extColShapeData.ListId != -99)
		{
			num++;
		}
		object[] array = new object[num];
		array[0] = player;
		if (extColShapeData.Index != -99)
		{
			array[1] = extColShapeData.Index;
			if (extColShapeData.ListId != -99)
			{
				array[2] = extColShapeData.ListId;
			}
		}
		InteractionCollection.Call(name, array);
	}
}
