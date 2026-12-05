using System;
using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class ParkingZoneData
{
	public int ZoneId { get; set; }

	public string Skin { get; set; } = "";

	public string Title { get; set; } = "";

	public Vector3 Position { get; set; } = new Vector3();

	public float Heading { get; set; }

	public SpawnPositionData[] SpawnPositions { get; set; } = Array.Empty<SpawnPositionData>();

	public int CurrentSpawnIndex { get; set; }

	public ParkingZoneData(int zoneId, string skin, string title, Vector3 position, float heading, SpawnPositionData[] spawnPositions)
	{
		ZoneId = zoneId;
		Skin = skin;
		Title = title;
		Position = position;
		Heading = heading;
		SpawnPositions = spawnPositions;
		CurrentSpawnIndex = 0;
	}
}
