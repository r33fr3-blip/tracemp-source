namespace NeptuneEvo.Identity;

public sealed class IdentityAuthResult
{
	public bool Ok { get; set; }

	public bool NeedsTotp { get; set; }

	public string? ChallengeId { get; set; }

	public long AccountId { get; set; }

	public string? Login { get; set; }

	public IdentityAccountSnapshot? Account { get; set; }

	public string? Error { get; set; }
}
