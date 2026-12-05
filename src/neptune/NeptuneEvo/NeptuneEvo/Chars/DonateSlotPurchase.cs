using System;

namespace NeptuneEvo.Chars;

public sealed class DonateSlotPurchase
{
	public string Id = Guid.NewGuid().ToString("N");

	public int AccountId;

	public int ActorUuid;

	public int Slot;

	public int Price = 1000;

	public int[] Recipients = Array.Empty<int>();

	public string Key => "donate:slot:" + Id;

	public string ProjectionKey => "donate:slot-projection:" + Id;
}
