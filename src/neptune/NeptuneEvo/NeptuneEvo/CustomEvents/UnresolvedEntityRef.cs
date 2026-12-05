namespace NeptuneEvo.CustomEvents;

public sealed class UnresolvedEntityRef
{
	public string Kind { get; }

	public int Id { get; }

	public UnresolvedEntityRef(string kind, int id)
	{
		Kind = kind ?? string.Empty;
		Id = id;
	}
}
