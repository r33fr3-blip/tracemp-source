namespace NeptuneEvo.Identity;

public sealed class IdentityAccountSnapshot
{
	public long AccountId { get; set; }

	public string Login { get; set; } = "";

	public string Email { get; set; } = "";

	public bool TotpEnabled { get; set; }

	public bool Draft { get; set; }
}
