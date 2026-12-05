namespace NeptuneEvo.Players.Session;

public sealed class SessionSaveSnapshot
{
	public string CanonicalHash { get; init; } = "";

	public string CandidateHashesJson { get; init; } = "[]";

	public long AccountId { get; init; }

	public bool IsSpawned { get; init; }
}
