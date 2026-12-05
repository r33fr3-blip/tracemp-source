using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Events.HummerWars;

public class HummerData
{
	public int Id { get; set; }

	public ExtVehicle? Vehicle { get; set; }

	public string? Type { get; set; }

	public string? NumbPlate { get; set; }

	public Vector3 Position { get; set; } = new Vector3();
}
