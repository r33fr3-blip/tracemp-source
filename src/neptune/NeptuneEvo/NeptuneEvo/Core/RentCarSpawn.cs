using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class RentCarSpawn
{
	public int ZoneId { get; set; }

	public Vector3 Position { get; set; }

	public Vector3 Rotation { get; set; }

	public RentCarSpawn(int zoneId, Vector3 position, Vector3 rotation)
	{
		ZoneId = zoneId;
		Position = position;
		Rotation = rotation;
	}
}
