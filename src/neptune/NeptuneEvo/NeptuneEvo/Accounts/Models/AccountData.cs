using System.Collections.Generic;

namespace NeptuneEvo.Accounts.Models;

public class AccountData
{
	public string? Login { get; set; }

	public long IdentityId { get; set; }

	public long AccountId { get; set; }

	public string? Email { get; set; }

	public bool EmailHealthOk { get; set; } = true;

	public string? HWID { get; set; }

	public string? IP { get; set; }

	public string? SocialClub { get; set; }

	public string SocialClubName { get; set; } = "";

	public int TraceCoins { get; set; }

	public int RubleCoins { get; set; }

	public List<string>? PromoCodes { get; set; }

	public List<string>? BonusCodes { get; set; }

	public int RefferalId { get; set; }

	public List<int> Chars { get; set; } = new List<int>();

	public bool PresentGet { get; set; }

	public bool RefPresentGet { get; set; }

	public List<int> CollectionGifts { get; set; } = new List<int>();

	public int LastSelectCharUUID { get; set; }

	public string? Ga { get; set; }

	public bool TotpEnabled { get; set; }

	public bool StarterTcClaimed { get; set; }
}
