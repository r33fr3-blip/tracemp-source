using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.Containers.Classes;

public class BetData
{
	public string? Login { get; set; }

	public int Uuid { get; set; }

	public string? Name { get; set; }

	public long Price { get; set; }

	public long Commission { get; set; }

	public long NonRefDep { get; set; }

	public string PaymentType { get; set; } = "Wallet";

	public int UpTime { get; set; }

	public long RefundableAmount => Price + Commission + NonRefDep;

	public ExtPlayer? GetPlayer()
	{
		return Main.GetPlayerByUUID(Uuid);
	}

	public BetData(int uuid, string login, string name, long price, long commission = 0L, string paymentType = "Wallet", long nonRefDep = 0L)
	{
		Uuid = uuid;
		Login = login;
		Name = name;
		Price = price;
		Commission = commission;
		NonRefDep = nonRefDep;
		PaymentType = (string.IsNullOrEmpty(paymentType) ? "Wallet" : paymentType);
	}
}
