using System.Threading.Tasks;

namespace NeptuneEvo.Core;

public static class TradeSideEffectGrants
{
	public const string Domain = "trade_side";

	public const int DealRewardId = 72;

	public static string GrantKey(long sessionId, string effectType, int rewardId, int index)
	{
		return $"trade_side_bp:{sessionId}:{effectType}:i{index}:{rewardId}";
	}

	public static string DealGrantKey(long sessionId, string effectType)
	{
		return $"trade_side_bp:{sessionId}:{effectType}:deal:{72}";
	}

	public static string LegacyGrantKey(long sessionId, string effectType, int rewardId)
	{
		return $"trade_side_bp:{sessionId}:{effectType}:{rewardId}";
	}

	public static Task<bool> ShouldSkipForLegacyAsync(long sessionId, string effectType, int rewardId)
	{
		return ExistsAsync(LegacyGrantKey(sessionId, effectType, rewardId));
	}

	public static async Task<bool> ExistsAsync(string tickKey)
	{
		if (string.IsNullOrWhiteSpace(tickKey))
		{
			return false;
		}
		return await EconomyLedger.ReadStatusByCreditKeyAsync(EconomyLedger.ClaimKey(tickKey)).ConfigureAwait(continueOnCapturedContext: false) != "missing";
	}

	public static Task<bool> TryClaimAsync(long sessionId, string effectType, int rewardId, int characterUuid, int index)
	{
		return TryClaimKeyAsync(GrantKey(sessionId, effectType, rewardId, index), sessionId, effectType, rewardId, characterUuid, index >= 0);
	}

	public static Task<bool> TryClaimDealAsync(long sessionId, string effectType, int characterUuid)
	{
		return TryClaimKeyAsync(DealGrantKey(sessionId, effectType), sessionId, effectType, 72, characterUuid, indexOk: true);
	}

	private static Task<bool> TryClaimKeyAsync(string tickKey, long sessionId, string effectType, int rewardId, int characterUuid, bool indexOk)
	{
		if (sessionId <= 0 || rewardId <= 0 || characterUuid <= 0 || !indexOk || string.IsNullOrWhiteSpace(effectType) || string.IsNullOrWhiteSpace(tickKey))
		{
			return Task.FromResult(result: false);
		}
		return EconomyLedger.TryClaimAppliedAsync(EconomyLedger.ClaimKey(tickKey), 0uL, "character", characterUuid, 0L, "cash", "trade_side", null);
	}
}
