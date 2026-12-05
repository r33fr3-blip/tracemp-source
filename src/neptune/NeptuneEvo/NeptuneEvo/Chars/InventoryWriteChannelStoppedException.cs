using System;

namespace NeptuneEvo.Chars;

public sealed class InventoryWriteChannelStoppedException : OperationCanceledException
{
	public InventoryWriteChannelStoppedException(string message)
		: base(message)
	{
	}
}
