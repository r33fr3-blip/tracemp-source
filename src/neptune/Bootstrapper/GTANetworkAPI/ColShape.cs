using System;

namespace GTANetworkAPI;

public class ColShape : Entity
{
	public delegate void ColShapeEvent(ColShape colShape, Player client);

	internal ColShapeEvent EnterHandler;

	internal ColShapeEvent ExitHandler;

	public event ColShapeEvent OnEntityEnterColShape
	{
		add
		{
			EnterHandler = (ColShapeEvent)Delegate.Combine(EnterHandler, value);
		}
		remove
		{
			EnterHandler = (ColShapeEvent)Delegate.Remove(EnterHandler, value);
		}
	}

	public event ColShapeEvent OnEntityExitColShape
	{
		add
		{
			ExitHandler = (ColShapeEvent)Delegate.Combine(ExitHandler, value);
		}
		remove
		{
			ExitHandler = (ColShapeEvent)Delegate.Remove(ExitHandler, value);
		}
	}

	public ColShape(NetHandle handle)
		: base(handle)
	{
		EnterHandler = null;
		ExitHandler = null;
	}

	internal void InvokeEnterColshape(Player ent)
	{
		EnterHandler?.Invoke(this, ent);
	}

	internal void InvokeExitColshape(Player ent)
	{
		ExitHandler?.Invoke(this, ent);
	}

	public bool IsPointWithin(Vector3 point)
	{
		return NAPI.ColShape.IsPointWithinColshape(this, point);
	}
}
