namespace NeptuneEvo.Identity;

public sealed class IdentityRegisterResult
{
	public bool Ok { get; set; }

	public bool Resumed { get; set; }

	public bool Draft { get; set; }

	public IdentityAccountSnapshot? Account { get; set; }

	public string? Conflict { get; set; }

	public string? Error { get; set; }
}
