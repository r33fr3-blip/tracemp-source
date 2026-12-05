using System;
using LinqToDB.Mapping;

namespace Database;

[Table("shop_supply_stock")]
public class ShopSupplyStocks
{
	[Column("shop_type")]
	[PrimaryKey(1)]
	[NotNull]
	public string ShopType { get; set; }

	[Column("item_key")]
	[PrimaryKey(2)]
	[NotNull]
	public string ItemKey { get; set; }

	[Column("remaining")]
	[NotNull]
	public uint Remaining { get; set; }

	[Column("delivery_period_id")]
	[NotNull]
	public long DeliveryPeriodId { get; set; }

	[Column("updated_at")]
	[NotNull]
	public DateTime UpdatedAt { get; set; }
}
