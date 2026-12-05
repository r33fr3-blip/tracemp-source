using System;
using LinqToDB.Mapping;

namespace Database;

[Table("orglogs")]
public class Orglogs
{
	[Column("bal_kind")]
	[Nullable]
	public string? BalKind { get; set; }

	[Column("auto_id")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("organization")]
	[NotNull]
	public short Organization { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("rank")]
	[NotNull]
	public sbyte Rank { get; set; }

	[Column("text")]
	[NotNull]
	public string Text { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }

	[Column("time")]
	[NotNull]
	public DateTime Time { get; set; }
}
