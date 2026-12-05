using System;

namespace NeptuneEvo.Core;

public sealed class EconomyEffectDeferredException : Exception
{
	public EconomyEffectDeferredException(string reason)
		: base(reason)
	{
	}
}
