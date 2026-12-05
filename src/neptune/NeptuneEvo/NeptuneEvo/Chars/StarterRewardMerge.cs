using System;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Chars;

public static class StarterRewardMerge
{
	public static bool KeepExistingPremium(byte tier, DateTime? until, byte incomingTier, DateTime? incomingUntil)
	{
		if (tier > 0 && until.HasValue && until.Value > ServerTime.NowMsk)
		{
			if (tier <= incomingTier)
			{
				if (tier == incomingTier)
				{
					if (incomingUntil.HasValue)
					{
						return until.Value > incomingUntil.Value;
					}
					return true;
				}
				return false;
			}
			return true;
		}
		return false;
	}
}
