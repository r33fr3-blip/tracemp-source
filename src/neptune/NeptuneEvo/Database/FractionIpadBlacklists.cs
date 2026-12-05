using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_ipad_blacklist")]
public class FractionIpadBlacklists
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("fraction_id")]
	[NotNull]
	public int FractionId { get; set; }

	[Column("uid")]
	[NotNull]
	public string Uid { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("rank")]
	[NotNull]
	public string Rank { get; set; }

	[Column("reason")]
	[NotNull]
	public string Reason { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
