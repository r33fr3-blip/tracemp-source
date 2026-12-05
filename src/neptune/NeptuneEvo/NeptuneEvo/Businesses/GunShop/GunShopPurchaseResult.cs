using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Businesses.GunShop;

public sealed class GunShopPurchaseResult
{
	public bool Ok;

	public string? Error;

	public long BuyerBalance;

	public long BusinessBalance;

	public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();
}
