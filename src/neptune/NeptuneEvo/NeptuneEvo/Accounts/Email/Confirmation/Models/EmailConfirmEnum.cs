namespace NeptuneEvo.Accounts.Email.Confirmation.Models;

public enum EmailConfirmEnum
{
	Error,
	EmailReg,
	LoadingError,
	DataError,
	InvalidEmailFormat,
	InvalidEmailDomain,
	InvalidEmailCanonical,
	Success
}
