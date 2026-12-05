using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Chars;

public sealed class InventorySlotSnapshot
{
	public int SqlId;

	public int SlotId;

	public ItemId ItemId;

	public int Count;

	public string? Data;

	public int Price;
}
