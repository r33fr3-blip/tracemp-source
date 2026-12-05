using System.Collections.Generic;

namespace NeptuneEvo.Chars;

public sealed class InventoryOperationResolveResult
{
	public InventoryOperationResolveStatus Status;

	public string? ResultJson;

	public List<ItemLedger.MutationSnap> Snaps = new List<ItemLedger.MutationSnap>();

	public bool Ok
	{
		get
		{
			if (Status != InventoryOperationResolveStatus.Committed)
			{
				return Status == InventoryOperationResolveStatus.Projected;
			}
			return true;
		}
	}
}
