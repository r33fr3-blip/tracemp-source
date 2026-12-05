using System;
using LinqToDB.Mapping;

namespace Database;

[Table("reports")]
public class Reports
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("messanges")]
	[NotNull]
	public string Messanges { get; set; }

	[Column("admin_uuid")]
	[Nullable]
	public int? AdminUuid { get; set; }

	[Column("opened")]
	[NotNull]
	public DateTime Opened { get; set; }

	[Column("closed")]
	[Nullable]
	public DateTime? Closed { get; set; }
}
