using System.Collections.Generic;
using System.Linq;

namespace RAGE;

internal class EntityPool<T>
{
	internal static readonly ushort InvalidId = ushort.MaxValue;

	internal byte EntityType;

	internal T[] Entities;

	internal List<T> AllEntities;

	internal int Count;

	internal EntityPool(byte type)
	{
		Entities = new T[65536];
		AllEntities = new List<T>();
		Count = 0;
		EntityType = type;
	}

	internal void Add(ushort id, T entity)
	{
		if (!AllEntities.Contains(entity))
		{
			AllEntities.Add(entity);
			Entities[id] = entity;
			Count++;
		}
	}

	internal void Destroy(ushort id)
	{
		if (Entities[id] != null)
		{
			AllEntities.Remove(Entities[id]);
			Entities[id] = default;
			Count--;
		}
	}

	internal T Create(T entity, ushort id)
	{
		if (!AllEntities.Contains(entity))
		{
			AllEntities.Add(entity);
			Entities[id] = entity;
			Count++;
		}
		return entity;
	}

	internal T AddToPool(T entity, ushort id)
	{
		if (!AllEntities.Contains(entity))
		{
			AllEntities.Add(entity);
			Entities[id] = entity;
			Count++;
		}
		return entity;
	}

	internal T GetAt(ushort id)
	{
		return Entities[id];
	}

	internal List<T> GetAll()
	{
		return new List<T>(AllEntities);
	}

	internal IEnumerable<T> AsEnumerable()
	{
		return AllEntities.AsEnumerable();
	}

	internal int GetCount()
	{
		return Count;
	}
}
