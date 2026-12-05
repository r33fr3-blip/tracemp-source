namespace NeptuneEvo.Core;

internal enum OwnershipCommitReason
{
	Ok,
	NotFound,
	OwnerMismatch,
	DebitFailed,
	LedgerFailed,
	UpdateMissed,
	FundedAccount
}
