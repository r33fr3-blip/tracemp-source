using LinqToDB.Mapping;

namespace Database;

[Table("fractionranks")]
public class Fractionranks
{
	[Column("fraction")]
	[PrimaryKey(1)]
	[NotNull]
	public int Fraction { get; set; }

	[Column("rank")]
	[PrimaryKey(2)]
	[NotNull]
	public int Rank { get; set; }

	[Column("payday")]
	[NotNull]
	public int Payday { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("clothesm")]
	[NotNull]
	public string Clothesm { get; set; }

	[Column("clothesf")]
	[NotNull]
	public string Clothesf { get; set; }

	[Column("access")]
	[NotNull]
	public string Access { get; set; }
}
