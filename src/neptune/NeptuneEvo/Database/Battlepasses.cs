using LinqToDB.Mapping;

namespace Database;

[Table("battlepass")]
public class Battlepasses
{
	[Column("autoId")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("userId")]
	[NotNull]
	public int UserId { get; set; }

	[Column("seasonId")]
	[NotNull]
	public sbyte SeasonId { get; set; }

	[Column("tasksDay")]
	[NotNull]
	public string TasksDay { get; set; }

	[Column("tasksWeek")]
	[NotNull]
	public string TasksWeek { get; set; }

	[Column("lvl")]
	[NotNull]
	public int Lvl { get; set; }

	[Column("exp")]
	[NotNull]
	public int Exp { get; set; }

	[Column("isPremium")]
	[NotNull]
	public bool IsPremium { get; set; }

	[Column("tookReward")]
	[NotNull]
	public string TookReward { get; set; }

	[Column("tookRewardPremium")]
	[NotNull]
	public string TookRewardPremium { get; set; }

	[Column("kingStartBought")]
	[NotNull]
	public bool KingStartBought { get; set; }

	[Column("premiumUnlockedUpToLevel")]
	[NotNull]
	public int PremiumUnlockedUpToLevel { get; set; }

	[Column("tasksCompleted")]
	[NotNull]
	public int TasksCompleted { get; set; }

	[Column("lastDayTaskReplaceUnix")]
	[NotNull]
	public long LastDayTaskReplaceUnix { get; set; }
}
