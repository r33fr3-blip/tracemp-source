using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IDummyEntity
{
	GTANetworkAPI.DummyEntity CreateDummyEntity(int dummyType, Dictionary<string, object> sharedData, uint dimension = uint.MaxValue);

	int GetDummyEntityType(NetHandle entity);

	void SetDummyEntityType(NetHandle entity, int type);
}
