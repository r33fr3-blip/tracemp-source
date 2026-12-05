using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Jobs.Fishing;

public sealed class FishSaleResult
{
	public int Sold;

	public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();
}
