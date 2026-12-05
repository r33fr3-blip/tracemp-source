using System;

namespace NeptuneEvo.Core;

public readonly struct DurableWorkOptions
{
	public int MaxAttempts { get; init; }

	public int MaxLoginAttempts { get; init; }

	public int OwnerUuid { get; init; }

	public Action<string>? OnTerminal { get; init; }

	internal int ResolveMaxAttempts()
	{
		if (MaxAttempts <= 0)
		{
			return 20;
		}
		return MaxAttempts;
	}
}
