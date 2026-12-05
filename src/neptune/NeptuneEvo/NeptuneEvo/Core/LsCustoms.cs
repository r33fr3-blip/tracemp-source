using GTANetworkAPI;

namespace NeptuneEvo.Core;

public class LsCustoms
{
	public Vector3 Position { get; set; }

	public Vector3 Rotation { get; set; }

	public LsCustoms(Vector3 Position, Vector3 Rotation)
	{
		this.Position = Position;
		this.Rotation = Rotation;
	}
}
