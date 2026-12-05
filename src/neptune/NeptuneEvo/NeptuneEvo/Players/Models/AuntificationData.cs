using System;
using NeptuneEvo.Accounts.Autorization.Models;

namespace NeptuneEvo.Players.Models;

public class AuntificationData
{
	public bool IsCreateAccount { get; set; }

	public string Login { get; set; } = string.Empty;

	public long IdentityId { get; set; }

	public string Email { get; set; } = string.Empty;

	public bool IsBlockAuth { get; set; }

	public string PendingTotpLogin { get; set; } = string.Empty;

	public string PendingTotpChallengeId { get; set; } = string.Empty;

	public long PendingIdentityAccountId { get; set; }

	public DateTime PendingTotpUntilUtc { get; set; } = DateTime.MinValue;

	public DateTime PendingTotpSpeedLoad { get; set; } = DateTime.MinValue;

	public bool PendingPostAuthActive { get; set; }

	public PostAuthGate PendingPostAuthGate { get; set; }

	public DateTime PendingPostAuthLoadMark { get; set; } = DateTime.MinValue;

	public string? AuthTraceId { get; set; }

	public bool RegistrationBusy { get; set; }

	public string RegistrationVerifyHash { get; set; } = string.Empty;

	public string RegistrationPromo { get; set; } = string.Empty;

	public DateTime RegistrationVerifyExpires { get; set; } = DateTime.MinValue;

	public bool RegistrationEmailConfirmed { get; set; }

	public string? LastAuthError { get; set; }
}
