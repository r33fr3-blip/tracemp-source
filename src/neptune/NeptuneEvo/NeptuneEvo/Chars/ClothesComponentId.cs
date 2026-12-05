using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Chars;

internal class ClothesComponentId
{
	public int SlotId;

	public ItemId ItemId;

	public int AccessoriesSlotId;

	public ClothesComponentId(int slotId, ItemId itemId, int accessoriesSlotId)
	{
		SlotId = slotId;
		ItemId = itemId;
		AccessoriesSlotId = accessoriesSlotId;
	}
}
