using System;

namespace Redage.SDK;

public static class RuntimeOperationKeys
{
	private static readonly string ProcessId = Guid.NewGuid().ToString("N");

	public static string Qualify(string operationKey)
	{
		if (string.IsNullOrWhiteSpace(operationKey))
		{
			throw new ArgumentException("Operation key is required", "operationKey");
		}
		return "run:" + ProcessId + ":" + operationKey;
	}
}
