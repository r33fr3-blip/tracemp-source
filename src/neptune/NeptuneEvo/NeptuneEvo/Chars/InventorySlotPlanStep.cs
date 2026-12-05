namespace NeptuneEvo.Chars;

public sealed class InventorySlotPlanStep
{
	public bool IsNew;

	public int SlotId;

	public int SqlId;

	public int CountDelta;

	public int NewCount;

	public string? ItemData;
}
