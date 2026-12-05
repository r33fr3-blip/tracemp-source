using System;
using LinqToDB.Mapping;

namespace Database;

[Table("refferals")]
public class Refferals
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("name")]
	[Nullable]
	public string Name { get; set; }

	[Column("uuidref")]
	[Nullable]
	public int? Uuidref { get; set; }

	[Column("success")]
	[Nullable]
	public bool? Success { get; set; }

	[Column("cost")]
	[Nullable]
	public short? Cost { get; set; }

	[Column("createdate")]
	[Nullable]
	public DateTime? Createdate { get; set; }

	[Column("successdate")]
	[Nullable]
	public DateTime? Successdate { get; set; }

	[Column("refcode")]
	[Nullable]
	public string Refcode { get; set; }
}
