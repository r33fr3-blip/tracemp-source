using System.Collections.Generic;
using GTANetworkAPI;
using Newtonsoft.Json;

namespace NeptuneEvo.Houses;

internal class GarageType
{
	[JsonIgnore]
	public Vector3 Position { get; }

	[JsonIgnore]
	public Vector3 EntryPosition { get; }

	[JsonIgnore]
	public List<Vector3> VehiclesPositions { get; }

	[JsonIgnore]
	public List<Vector3> VehiclesRotations { get; }

	[JsonIgnore]
	public string Scene { get; }

	[JsonIgnore]
	public float EntryHeading { get; }

	public int MaxCars { get; }

	public int Price { get; }

	public bool IsDonate { get; }

	public GarageType(Vector3 position, List<Vector3> vehiclesPositions, List<Vector3> vehiclesRotations, int maxCars, int price = -1, bool isDonate = false, Vector3? entryPosition = null, string scene = "", float entryHeading = 0f)
	{
		Position = position;
		EntryPosition = entryPosition ?? position;
		Scene = scene;
		EntryHeading = entryHeading;
		VehiclesPositions = vehiclesPositions;
		VehiclesRotations = vehiclesRotations;
		MaxCars = maxCars;
		Price = price;
		IsDonate = isDonate;
	}
}
