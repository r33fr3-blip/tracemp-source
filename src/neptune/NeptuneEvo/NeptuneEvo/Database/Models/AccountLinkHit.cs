using System.Collections.Generic;

namespace NeptuneEvo.Database.Models;

public class AccountLinkHit
{
	public long AccountId { get; set; }

	public string? Login { get; set; }

	public int Score { get; set; }

	public List<string> Reasons { get; set; } = new List<string>();

	public bool HardBanned { get; set; }
}
