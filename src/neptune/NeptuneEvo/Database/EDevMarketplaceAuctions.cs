using System;
using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_marketplace-auction")]
public class EDevMarketplaceAuctions
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("type")]
	[NotNull]
	public int Type { get; set; }

	[Column("cost")]
	[Nullable]
	public long? Cost { get; set; }

	[Column("data")]
	[Nullable]
	public string Data { get; set; }

	[Column("betStep")]
	[Nullable]
	public long? BetStep { get; set; }

	[Column("bets")]
	[Nullable]
	public string Bets { get; set; }

	[Column("endDate")]
	[Nullable]
	public DateTime? EndDate { get; set; }

	[Column("views")]
	[Nullable]
	public string Views { get; set; }

	[Column("favourites")]
	[Nullable]
	public string Favourites { get; set; }
}
