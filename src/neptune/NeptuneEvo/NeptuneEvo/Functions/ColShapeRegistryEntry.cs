using GTANetworkAPI;

namespace NeptuneEvo.Functions;

public class ColShapeRegistryEntry
{
	public ColShapeEnums ColShapeEnum { get; set; }

	public Vector3 Center { get; set; } = new Vector3();

	public float Radius { get; set; }

	public float Height { get; set; }

	public uint Dimension { get; set; }
}
