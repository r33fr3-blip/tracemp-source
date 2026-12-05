namespace Redage.SDK;

public readonly struct TaskQueueWorkSnapshot(TaskQueueLane lane, string id, long enqueueAgeMs, long runAgeMs, int playerId, string? stableKey = null)
{
	public readonly TaskQueueLane Lane = lane;

	public readonly string Id = id ?? "?";

	public readonly long EnqueueAgeMs = enqueueAgeMs;

	public readonly long RunAgeMs = runAgeMs;

	public readonly int PlayerId = playerId;

	public readonly string? StableKey = stableKey;
}
