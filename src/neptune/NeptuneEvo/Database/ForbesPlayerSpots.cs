using System;
using LinqToDB.Mapping;

namespace Database;

[Table("forbes_player_spot")]
public class ForbesPlayerSpots
{
	[Column("character_uuid")]
	[PrimaryKey]
	[NotNull]
	public int CharacterUuid { get; set; }

	[Column("total_wealth")]
	[NotNull]
	public long TotalWealth { get; set; }

	[Column("rank")]
	[NotNull]
	public ushort Rank { get; set; }

	[Column("prev_rank")]
	[Nullable]
	public ushort? PrevRank { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
