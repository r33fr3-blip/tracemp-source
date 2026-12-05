using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.Events;

internal class MapSpawnData
{
	public TeamSpawnPoints TeamSpawns { get; set; } = new TeamSpawnPoints();

	public List<Vector3> FreeForAllSpawns { get; set; } = new List<Vector3>();
}
