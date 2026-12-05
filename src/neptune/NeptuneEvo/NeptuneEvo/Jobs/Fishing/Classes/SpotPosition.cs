using GTANetworkAPI;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Jobs.Fishing.Classes;

public class SpotPosition
{
	public float X { get; set; }

	public float Y { get; set; }

	public float Z { get; set; }

	public float Heading { get; set; }

	public float Radius { get; set; } = 2f;

	private ExtColShape? _colShape { get; set; }

	public SpotPosition(float x, float y, float z, float heading, float radius = 2f)
	{
		X = x;
		Y = y;
		Z = z;
		Heading = heading;
		Radius = radius;
		GTAElements();
	}

	public void GTAElements()
	{
		_colShape = CustomColShape.CreateSphereColShape(Get(), Radius, 0u, ColShapeEnums.FishSpot);
	}

	public Vector3 Get()
	{
		return new Vector3(X, Y, Z);
	}
}
