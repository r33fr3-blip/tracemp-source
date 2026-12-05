using LinqToDB.Mapping;

namespace Database;

[Table("furniture")]
public class Furnitures
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("furniture")]
	[Nullable]
	public string Furniture { get; set; }

	[Column("data")]
	[Nullable]
	public string Data { get; set; }

	[Column("access")]
	[Nullable]
	public string Access { get; set; }
}
