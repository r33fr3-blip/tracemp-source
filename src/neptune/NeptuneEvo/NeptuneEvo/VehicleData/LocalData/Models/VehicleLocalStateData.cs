using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.VehicleData.LocalData.Models;

public class VehicleLocalStateData
{
	public bool Locked { get; set; }

	public bool Engine { get; set; }

	public bool LeftIL { get; set; }

	public bool RightIL { get; set; }

	public float Dirt { get; set; }

	public bool BulletproofTyres { get; set; }

	public Color TyreSmokeColor { get; set; } = new Color(255, 255, 255);

	public float EnginePowerMultiplier { get; set; } = 1f;

	public float EngineTorqueMultiplier { get; set; } = 1f;

	public List<int> Door { get; set; } = new List<int>(6) { 0, 0, 0, 0, 0, 0 };
}
