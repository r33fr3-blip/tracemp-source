using System;

namespace NeptuneEvo.Chars;

public sealed class InventoryWriteChannelTimeoutException : TimeoutException
{
	public string? OperationKey { get; }

	public bool WorkMayHaveCommitted { get; }

	public InventoryWriteChannelTimeoutException(string message, string? operationKey = null, bool workMayHaveCommitted = false)
		: base(message)
	{
		OperationKey = operationKey;
		WorkMayHaveCommitted = workMayHaveCommitted;
	}
}
