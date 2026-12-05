using NeptuneEvo.Handles;

namespace NeptuneEvo.Jobs.ResourceGather;

internal class StoneSlot
{
	public int PointIndex;

	public string? ModelName;

	public float Heading;

	public ExtColShape? Shape;

	public int LockedBy = -1;
}
