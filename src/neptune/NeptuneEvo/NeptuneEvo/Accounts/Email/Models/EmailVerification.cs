using System;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Accounts.Email.Models;

public class EmailVerification
{
	public ExtPlayer? Player;

	public DateTime ExpiresAt;

	public sbyte Type;

	public long IdentityAccountId;

	public string? DeviceUid;

	public bool EmailConfirmed;

	public string? Ga;

	public string Hash { get; set; } = "";

	public string Login { get; set; } = "";

	public string Email { get; set; } = "";

	public string Promo { get; set; } = "";

	public string Socialclub { get; set; } = "";
}
