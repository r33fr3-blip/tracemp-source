namespace NeptuneEvo.Identity;

public sealed class IdentityAbandonResult
{
	public bool Ok { get; set; }

	public bool Abandoned { get; set; }

	public string? Reason { get; set; }
}
