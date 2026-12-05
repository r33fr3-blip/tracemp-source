using System;

namespace NeptuneEvo.Players.Models;

public class AuthEmailChallengeState
{
	public string? Code { get; set; }

	public DateTime Until { get; set; }

	public string Purpose { get; set; } = "";
}
