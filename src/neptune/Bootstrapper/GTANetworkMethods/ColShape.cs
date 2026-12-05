using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class ColShape : Clean, IColShape
{
	public bool IsPointWithinColshape(GTANetworkAPI.ColShape shape, Vector3 point)
	{
		return Rage.IsPointWithinColshape(shape.Handle.Value, point.X, point.Y, point.Z);
	}

	public GTANetworkAPI.ColShape CreatCircleColShape(float x, float y, float range, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreatCircleColShape");
			return null;
		}
		ushort id = Rage.CreateCircleColShape(x, y, range, dimension);
		return Entities.Colshapes.GetAt(id);
	}

	public GTANetworkAPI.ColShape CreateSphereColShape(Vector3 position, float range, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateSphereColShape");
			return null;
		}
		ushort id = Rage.CreateSphereColShape(position.X, position.Y, position.Z, range, dimension);
		return Entities.Colshapes.GetAt(id);
	}

	public GTANetworkAPI.ColShape CreateCylinderColShape(Vector3 position, float range, float height, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateCylinderColShape");
			return null;
		}
		ushort id = Rage.CreateCylinderColShape(position.X, position.Y, position.Z, range, height, dimension);
		return Entities.Colshapes.GetAt(id);
	}

	public GTANetworkAPI.ColShape Create2DColShape(float x, float y, float width, float height, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("Create2DColShape");
			return null;
		}
		ushort id = Rage.Create2DColShape(x, y, width, height, dimension);
		return Entities.Colshapes.GetAt(id);
	}

	public GTANetworkAPI.ColShape Create3DColShape(Vector3 start, Vector3 end, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("Create3DColShape");
			return null;
		}
		ushort id = Rage.Create3DColShape(start.X, start.Y, start.Z, end.X, end.Y, end.Z, dimension);
		return Entities.Colshapes.GetAt(id);
	}

	public void DeleteColShape(GTANetworkAPI.ColShape shape)
	{
		NAPI.Entity.DeleteEntity(shape.Handle);
	}
}
