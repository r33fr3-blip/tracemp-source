using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class ItemsTrade
{
	public const int MaxOfferSlots = 8;

	public const int StatusCommitting = 3;

	public ExtPlayer? Target { get; set; }

	public long Money { get; set; }

	public int Status { get; set; }

	public long SessionId { get; set; }

	public string? ConfirmToken { get; set; }

	public TradeOfferSlot?[] Offers { get; set; } = new TradeOfferSlot[8];

	public int OfferCount
	{
		get
		{
			int num = 0;
			for (int i = 0; i < Offers.Length; i++)
			{
				if (Offers[i] != null)
				{
					num++;
				}
			}
			return num;
		}
	}

	public ItemsTrade(ExtPlayer Target)
	{
		this.Target = Target;
	}

	public TradeOfferSlot? GetOffer(int slot)
	{
		if (slot < 0 || slot >= Offers.Length)
		{
			return null;
		}
		return Offers[slot];
	}

	public bool IsSqlReserved(int sqlId)
	{
		if (sqlId <= 0)
		{
			return false;
		}
		for (int i = 0; i < Offers.Length; i++)
		{
			TradeOfferSlot tradeOfferSlot = Offers[i];
			if (tradeOfferSlot != null && tradeOfferSlot.SqlId == sqlId)
			{
				return true;
			}
		}
		return false;
	}

	public int FirstFreeOfferSlot()
	{
		for (int i = 0; i < Offers.Length; i++)
		{
			if (Offers[i] == null)
			{
				return i;
			}
		}
		return -1;
	}

	public void ClearOffers()
	{
		for (int i = 0; i < Offers.Length; i++)
		{
			Offers[i] = null;
		}
	}
}
