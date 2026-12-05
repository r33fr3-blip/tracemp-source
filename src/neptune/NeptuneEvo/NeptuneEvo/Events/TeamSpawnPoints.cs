using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.Events;

internal class TeamSpawnPoints
{
	public List<Vector3> Team1 { get; set; } = new List<Vector3>();

	public List<Vector3> Team2 { get; set; } = new List<Vector3>();
}
