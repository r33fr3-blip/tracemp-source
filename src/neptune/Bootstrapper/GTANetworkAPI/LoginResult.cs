namespace GTANetworkAPI;

public enum LoginResult
{
	NoAccountFound,
	WrongPassword,
	LoginSuccessfulNoPassword,
	LoginSuccessful,
	AlreadyLoggedIn,
	ACLDisabled
}
