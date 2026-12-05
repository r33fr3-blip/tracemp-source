using System.Runtime.InteropServices;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class Entity : Clean, IEntity
{
	public EntityType GetEntityType(NetHandle handle)
	{
		return handle.Type;
	}

	public T GetEntityFromHandle<T>(NetHandle handle)
	{
		return (T)(object)EntityManager.GetAt(handle.Type, handle.Value);
	}

	public bool DoesEntityExistForPlayer(GTANetworkAPI.Player player, NetHandle entity)
	{
		return Rage.DoesEntityExistForPlayer(player.Handle.Value, entity.Value, (byte)entity.Type);
	}

	public void SetEntityTransparency(NetHandle entity, int newAlpha)
	{
		Rage.SetEntityTransparency(entity.Value, (byte)entity.Type, (byte)newAlpha);
	}

	public byte GetEntityTransparency(NetHandle entity)
	{
		return Rage.GetEntityTransparency(entity.Value, (byte)entity.Type);
	}

	public void SetEntityDimension(NetHandle entity, uint dimension)
	{
		Rage.SetEntityDimension(entity.Value, (byte)entity.Type, dimension);
	}

	public uint GetEntityDimension(NetHandle entity)
	{
		return Rage.GetEntityDimension(entity.Value, (byte)entity.Type);
	}

	public void DeleteEntity(NetHandle netHandle)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("DeleteEntity");
		}
		else if (netHandle.Type != EntityType.Player)
		{
			Rage.DeleteEntity(netHandle.Value, (byte)netHandle.Type);
		}
	}

	public bool DoesEntityExist(NetHandle entity)
	{
		return Rage.DoesEntityExist(entity.Value, (byte)entity.Type);
	}

	public void SetEntityRotation(NetHandle netHandle, Vector3 newRotation)
	{
		if (netHandle.Type == EntityType.Player)
		{
			Rage.SetPlayerHeading(netHandle.Value, newRotation.Z);
		}
		else
		{
			Rage.SetEntityRotation(netHandle.Value, (byte)netHandle.Type, newRotation.X, newRotation.Y, newRotation.Z);
		}
	}

	public Vector3 GetEntityPosition(NetHandle entity)
	{
		return Rage.GetEntityPosition(entity.Value, (byte)entity.Type);
	}

	public Vector3 GetEntityRotation(NetHandle entity)
	{
		if (entity.Type != EntityType.Player)
		{
			return Rage.GetEntityRotation(entity.Value, (byte)entity.Type);
		}
		return new Vector3(0f, 0f, Rage.GetPlayerHeading(entity.Value));
	}

	public Vector3 GetEntityVelocity(NetHandle entity)
	{
		return Marshal.PtrToStructure<Vector3>(Rage.GetEntityVelocity(entity.Value, (byte)entity.Type));
	}

	public void SetEntityVelocity(NetHandle netHandle, Vector3 newVelocity)
	{
		Rage.SetEntityVelocity(netHandle.Value, (byte)netHandle.Type, newVelocity.X, newVelocity.Y, newVelocity.Z);
	}

	public void SetEntityPosition(NetHandle netHandle, Vector3 newPosition)
	{
		Rage.SetEntityPosition(netHandle.Value, (byte)netHandle.Type, newPosition.X, newPosition.Y, newPosition.Z);
	}

	public uint GetEntityModel(NetHandle ent)
	{
		return Rage.GetEntityModel(ent.Value, (byte)ent.Type);
	}

	public void SetEntityModel(NetHandle handle, uint modelHash)
	{
		Rage.SetEntityModel(handle.Value, (byte)handle.Type, modelHash);
	}

	public void SetEntityModel(NetHandle handle, int modelHash)
	{
		Rage.SetEntityModel(handle.Value, (byte)handle.Type, (uint)modelHash);
	}
}
