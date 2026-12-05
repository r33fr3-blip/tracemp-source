using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IColShape
{
	GTANetworkAPI.ColShape CreatCircleColShape(float x, float y, float range, uint dimension = uint.MaxValue);

	GTANetworkAPI.ColShape Create2DColShape(float x, float y, float width, float height, uint dimension = uint.MaxValue);

	GTANetworkAPI.ColShape Create3DColShape(Vector3 start, Vector3 end, uint dimension = uint.MaxValue);

	GTANetworkAPI.ColShape CreateCylinderColShape(Vector3 position, float range, float height, uint dimension = uint.MaxValue);

	GTANetworkAPI.ColShape CreateSphereColShape(Vector3 position, float range, uint dimension = uint.MaxValue);

	void DeleteColShape(GTANetworkAPI.ColShape shape);

	bool IsPointWithinColshape(GTANetworkAPI.ColShape shape, Vector3 point);
}
