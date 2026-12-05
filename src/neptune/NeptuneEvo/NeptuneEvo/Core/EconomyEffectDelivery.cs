using System.Threading.Tasks;

namespace NeptuneEvo.Core;

public static class EconomyEffectDelivery
{
	public const string Reason = "effect_delivery";

	public static Task<bool> TryClaimAsync(string deliveryKey, int characterUuid)
	{
		if (string.IsNullOrWhiteSpace(deliveryKey) || characterUuid <= 0)
		{
			return Task.FromResult(result: false);
		}
		return EconomyLedger.TryClaimAppliedAsync(EconomyLedger.ClaimKey(deliveryKey), 0uL, "character", characterUuid, 0L, "cash", "effect_delivery", null);
	}
}
