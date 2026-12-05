using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class DummyEntity : Clean, IDummyEntity
{
	public unsafe GTANetworkAPI.DummyEntity CreateDummyEntity(int dummyType, Dictionary<string, object> sharedData, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateDummyEntity");
			return null;
		}
		if (sharedData == null)
		{
			fixed (ulong* key = new ulong[1])
			{
				NetHandle netHandle = new NetHandle(Rage.CreateDummyEntity(dummyType, 0, key, dimension), EntityType.DummyEntity);
				return Entities.DummyEntities.GetAt(netHandle.Value);
			}
		}
		int count = sharedData.Count;
		EventPusher.Push(sharedData.Values.ToArray());
		string[] key2 = sharedData.Keys.ToArray();
		ushort id = Rage._CreateDummyEntity(dummyType, count, key2, dimension);
		return Entities.DummyEntities.GetAt(id);
	}

	public int GetDummyEntityType(NetHandle entity)
	{
		return Rage.GetDummyEntityType(entity.Value);
	}

	public void SetDummyEntityType(NetHandle entity, int type)
	{
		Rage.SetDummyEntityType(entity.Value, type);
	}
}
