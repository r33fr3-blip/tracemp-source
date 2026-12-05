namespace NeptuneEvo.Identity;

public sealed class IdentityTotpRecoverBeginResult
{
	public bool Ok { get; set; }

	public string? ChallengeId { get; set; }

	public string? Code { get; set; }

	public string? Email { get; set; }

	public string? Login { get; set; }

	public string? Error { get; set; }
}
