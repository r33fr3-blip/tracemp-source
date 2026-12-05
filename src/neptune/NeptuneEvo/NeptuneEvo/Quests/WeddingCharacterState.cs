namespace NeptuneEvo.Quests;

public sealed class WeddingCharacterState
{
	public int Uuid { get; init; }

	public string Name { get; init; } = "";

	public long Money { get; init; }

	public int WeddingUuid { get; init; }

	public string WeddingName { get; init; } = "";
}
