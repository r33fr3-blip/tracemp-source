using GTANetworkAPI;

namespace NeptuneEvo.Core;

public sealed class SpawnPlacement
{
	public Vector3 Position { get; }

	public uint Dimension { get; }

	public SpawnSourceKind SourceKind { get; }

	public float? AnchorZ { get; }

	public string SpawnId { get; }

	public float ZHint => AnchorZ ?? Position.Z;

	public SpawnPlacement(Vector3 position, uint dimension, SpawnSourceKind sourceKind, string spawnId, float? anchorZ = null)
	{
		Position = position;
		Dimension = dimension;
		SourceKind = sourceKind;
		SpawnId = spawnId ?? "last";
		AnchorZ = anchorZ;
	}
}
