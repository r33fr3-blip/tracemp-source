using System;
using LinqToDB.Mapping;

namespace Database;

[Table("forbes_player_history")]
public class ForbesPlayerHistories
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public long Id { get; set; }

	[Column("period_start")]
	[NotNull]
	public DateTime PeriodStart { get; set; }

	[Column("character_uuid")]
	[NotNull]
	public int CharacterUuid { get; set; }

	[Column("total_wealth")]
	[NotNull]
	public long TotalWealth { get; set; }

	[Column("rank")]
	[NotNull]
	public ushort Rank { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
