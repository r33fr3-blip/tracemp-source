using System;
using LinqToDB.Mapping;

namespace Database;

[Table("businesshistory")]
public class Businesshistories
{
	[Column("autoid")]
	[PrimaryKey]
	[Identity]
	public int Autoid { get; set; }

	[Column("bizid")]
	[NotNull]
	public int Bizid { get; set; }

	[Column("date")]
	[NotNull]
	public DateTime Date { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("item")]
	[NotNull]
	public string Item { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("count")]
	[NotNull]
	public int Count { get; set; }

	[Column("cost")]
	[NotNull]
	public int Cost { get; set; }

	[Column("tax")]
	[NotNull]
	public int Tax { get; set; }

	[Column("profit")]
	[NotNull]
	public int Profit { get; set; }
}
