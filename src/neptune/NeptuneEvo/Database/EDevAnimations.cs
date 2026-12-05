using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_animations")]
public class EDevAnimations
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("purchased")]
	[Nullable]
	public string Purchased { get; set; }

	[Column("favourites")]
	[Nullable]
	public string Favourites { get; set; }
}
