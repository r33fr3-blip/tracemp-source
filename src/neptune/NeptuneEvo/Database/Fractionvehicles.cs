using LinqToDB.Mapping;

namespace Database;

[Table("fractionvehicles")]
public class Fractionvehicles
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("fraction")]
	[NotNull]
	public int Fraction { get; set; }

	[Column("number")]
	[NotNull]
	public string Number { get; set; }

	[Column("model")]
	[NotNull]
	public string Model { get; set; }

	[Column("position")]
	[NotNull]
	public string Position { get; set; }

	[Column("rotation")]
	[NotNull]
	public string Rotation { get; set; }

	[Column("rank")]
	[NotNull]
	public int Rank { get; set; }

	[Column("defaultrank")]
	[NotNull]
	public int Defaultrank { get; set; }

	[Column("colorprim")]
	[NotNull]
	public int Colorprim { get; set; }

	[Column("colorsec")]
	[NotNull]
	public int Colorsec { get; set; }

	[Column("components")]
	[NotNull]
	public string Components { get; set; }

	[Column("mileage")]
	[NotNull]
	public int Mileage { get; set; }

	[Column("isDimension")]
	[NotNull]
	public sbyte IsDimension { get; set; }
}
