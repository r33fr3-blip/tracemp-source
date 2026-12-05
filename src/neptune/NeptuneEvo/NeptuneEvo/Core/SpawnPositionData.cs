using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class SpawnPositionData
{
	public Vector3 Position { get; set; }

	public Vector3 Rotation { get; set; }

	public SpawnPositionData(Vector3 position, Vector3 rotation)
	{
		Position = position;
		Rotation = rotation;
	}
}
