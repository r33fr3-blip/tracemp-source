using System;
using LinqToDB.Mapping;

namespace Database;

[Table("gang_hitman_daily")]
public class GangHitmanDailies
{
	[Column("fraction_id")]
	[PrimaryKey(1)]
	[NotNull]
	public int FractionId { get; set; }

	[Column("stat_date")]
	[PrimaryKey(2)]
	[NotNull]
	public DateTime StatDate { get; set; }

	[Column("kill_count")]
	[NotNull]
	public int KillCount { get; set; }
}
