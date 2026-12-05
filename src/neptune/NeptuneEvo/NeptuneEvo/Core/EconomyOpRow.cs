using System;

namespace NeptuneEvo.Core;

public sealed class EconomyOpRow
{
	public ulong Id;

	public string OpKey = "";

	public string Domain = "";

	public string OpType = "";

	public string PayloadHash = "";

	public string? PayloadJson;

	public string Status = "";

	public string? TerminalReason;

	public int ActorUuid;

	public string? ActionTokenHash;

	public DateTime? TokenExpiresAt;

	public DateTime? TokenConsumedAt;

	public string? ResultJson;

	public int ConfirmAttempts;
}
