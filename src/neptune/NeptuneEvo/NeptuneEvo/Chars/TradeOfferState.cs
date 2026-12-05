namespace NeptuneEvo.Chars;

public sealed class TradeOfferState
{
	public int OwnerUuid;

	public int OfferSlot;

	public int SqlId;

	public short ItemId;

	public int Count;

	public string SourceLocation = "inventory";

	public int SourceSlot;
}
