using System;

namespace NeptuneEvo.Chars;

public sealed class InventoryPlanFailedException : InvalidOperationException
{
	public string Reason { get; }

	public InventoryPlanFailedException(string reason, string message)
		: base(message)
	{
		Reason = reason ?? "";
	}
}
