namespace NeptuneEvo.Chars.Models;

public class RefferalData
{
	public string? Name { get; set; }

	public int Count { get; set; }

	public int VipId { get; set; }

	public int VipDays { get; set; }

	public bool FreeCoin { get; set; }

	public int Money { get; set; }

	public int TC { get; set; }

	public RefferalData(string Name, int Count, int VipId, int VipDays, bool FreeCoin, int Money, int TC)
	{
		this.Name = Name;
		this.Count = Count;
		this.VipId = VipId;
		this.VipDays = VipDays;
		this.FreeCoin = FreeCoin;
		this.Money = Money;
		this.TC = TC;
	}
}
