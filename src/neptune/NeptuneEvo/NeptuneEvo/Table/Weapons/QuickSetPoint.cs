using GTANetworkAPI;

namespace NeptuneEvo.Table.Weapons;

public sealed class QuickSetPoint
{
	public int Fraction { get; set; }

	public float X { get; set; }

	public float Y { get; set; }

	public float Z { get; set; }

	public uint Dimension { get; set; }

	public Vector3 Position => new Vector3(X, Y, Z);
}
