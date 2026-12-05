using LinqToDB.Mapping;

namespace Database;

[Table("ores")]
public class Ores
{
	[Column("index")]
	[PrimaryKey]
	[NotNull]
	public int Index { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("itemId")]
	[NotNull]
	public int ItemId { get; set; }
}
