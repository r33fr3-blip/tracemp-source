using LinqToDB.Mapping;

namespace Database;

[Table("fractionaccess")]
public class Fractionaccesses
{
	[Column("fraction")]
	[PrimaryKey]
	[NotNull]
	public int Fraction { get; set; }

	[Column("commands")]
	[NotNull]
	public string Commands { get; set; }

	[Column("weapons")]
	[NotNull]
	public string Weapons { get; set; }
}
