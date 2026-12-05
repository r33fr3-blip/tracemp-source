using LinqToDB.Mapping;

namespace Database;

[Table("bus_products")]
public class BusProducts
{
	[Column("name")]
	[PrimaryKey]
	[NotNull]
	public string Name { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("otherPrice")]
	[NotNull]
	public int OtherPrice { get; set; }

	[Column("percent")]
	[NotNull]
	public int Percent { get; set; }

	[Column("maxCount")]
	[NotNull]
	public int MaxCount { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }

	[Column("itemId")]
	[NotNull]
	public int ItemId { get; set; }

	[Column("toggled")]
	[NotNull]
	public bool Toggled { get; set; }
}
