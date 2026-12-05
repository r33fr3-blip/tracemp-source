using LinqToDB.Mapping;

namespace Database;

[Table("barber_female_eyebrows")]
public class BarberFemaleEyebrows
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("variation")]
	[NotNull]
	public int Variation { get; set; }

	[Column("cvariation")]
	[NotNull]
	public int Cvariation { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("donate")]
	[NotNull]
	public int Donate { get; set; }
}
