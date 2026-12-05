namespace NeptuneEvo.BattlePass;

public sealed class BattlePassSaveSnapshot
{
	public sbyte SeasonId { get; init; }

	public string TasksDay { get; init; } = "[]";

	public string TasksWeek { get; init; } = "[]";

	public int Lvl { get; init; }

	public int Exp { get; init; }

	public bool IsPremium { get; init; }

	public int PremiumUnlockedUpToLevel { get; init; }

	public string TookReward { get; init; } = "[]";

	public string TookRewardPremium { get; init; } = "[]";

	public bool KingStartBought { get; init; }

	public int TasksCompleted { get; init; }

	public long LastDayTaskReplaceUnix { get; init; }
}
