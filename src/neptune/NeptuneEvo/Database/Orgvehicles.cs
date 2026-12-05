using LinqToDB.Mapping;

namespace Database;

[Table("orgvehicles")]
public class Orgvehicles
{
	[Column("organization")]
	[PrimaryKey(1)]
	[NotNull]
	public int Organization { get; set; }

	[Column("number")]
	[NotNull]
	public string Number { get; set; }

	[Column("model")]
	[NotNull]
	public string Model { get; set; }

	[Column("position")]
	[PrimaryKey(2)]
	[NotNull]
	public sbyte Position { get; set; }

	[Column("rank")]
	[NotNull]
	public int Rank { get; set; }

	[Column("components")]
	[NotNull]
	public string Components { get; set; }

	[Column("dirt")]
	[Nullable]
	public float? Dirt { get; set; }

	[Column("petrol")]
	[NotNull]
	public int Petrol { get; set; }

	[Column("mileage")]
	[NotNull]
	public int Mileage { get; set; }

	[Column("income_percent")]
	[NotNull]
	public int IncomePercent { get; set; }

	[Column("owner_uuid")]
	[NotNull]
	public int OwnerUuid { get; set; }
}
