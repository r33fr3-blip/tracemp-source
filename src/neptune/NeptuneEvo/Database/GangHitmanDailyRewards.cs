using System;
using LinqToDB.Mapping;

namespace Database;

[Table("gang_hitman_daily_reward")]
public class GangHitmanDailyRewards
{
	[Column("stat_date")]
	[PrimaryKey]
	[NotNull]
	public DateTime StatDate { get; set; }

	[Column("rewarded_at")]
	[NotNull]
	public DateTime RewardedAt { get; set; }
}
