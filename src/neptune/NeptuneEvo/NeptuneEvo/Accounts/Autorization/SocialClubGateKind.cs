namespace NeptuneEvo.Accounts.Autorization;

public enum SocialClubGateKind
{
	Ok,
	Bound,
	Upgraded,
	InvalidLive,
	Taken,
	Mismatch,
	Unbound,
	Unavailable,
	MissingAccount,
	WriteFailed
}
