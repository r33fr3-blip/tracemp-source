using System;
using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_marketplace-items")]
public class EDevMarketplaceItems
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("owner")]
	[Nullable]
	public int? Owner { get; set; }

	[Column("type")]
	[Nullable]
	public int? Type { get; set; }

	[Column("data")]
	[Nullable]
	public string Data { get; set; }

	[Column("cost")]
	[Nullable]
	public long? Cost { get; set; }

	[Column("views")]
	[Nullable]
	public string Views { get; set; }

	[Column("favourites")]
	[Nullable]
	public string Favourites { get; set; }

	[Column("photos")]
	[Nullable]
	public string Photos { get; set; }

	[Column("comment")]
	[Nullable]
	public string Comment { get; set; }

	[Column("createDate")]
	[Nullable]
	public DateTime? CreateDate { get; set; }

	[Column("endDate")]
	[Nullable]
	public DateTime? EndDate { get; set; }
}
