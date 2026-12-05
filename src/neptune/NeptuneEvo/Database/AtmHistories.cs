using System;
using LinqToDB.Mapping;

namespace Database;

[Table("atm_history")]
public class AtmHistories
{
	[Column("autoid")]
	[PrimaryKey]
	[Identity]
	public int Autoid { get; set; }

	[Column("atm_id")]
	[NotNull]
	public uint AtmId { get; set; }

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
	public long Price { get; set; }

	[Column("count")]
	[NotNull]
	public int Count { get; set; }

	[Column("cost")]
	[NotNull]
	public long Cost { get; set; }

	[Column("tax")]
	[NotNull]
	public long Tax { get; set; }

	[Column("profit")]
	[NotNull]
	public long Profit { get; set; }
}
