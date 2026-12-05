using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Players.Models;

public class TradeOfferSlot
{
	public int SqlId { get; set; }

	public string SourceLocation { get; set; } = "inventory";

	public int SourceSlot { get; set; }

	public int Count { get; set; }

	public InventoryItemData Snapshot { get; set; } = new InventoryItemData();
}
