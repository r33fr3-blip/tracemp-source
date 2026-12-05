using LinqToDB.Mapping;

namespace Database;

[Table("fraction_clothing_sets")]
public class FractionClothingSets
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("fraction")]
	[Nullable]
	public int? Fraction { get; set; }

	[Column("rank")]
	[Nullable]
	public int? Rank { get; set; }

	[Column("gender")]
	[Nullable]
	public sbyte? Gender { get; set; }

	[Column("name")]
	[Nullable]
	public string Name { get; set; }

	[Column("clothing_index")]
	[Nullable]
	public int? ClothingIndex { get; set; }
}
