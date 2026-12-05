using LinqToDB.Mapping;

namespace Database;

[Table("money")]
public class Moneys
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }

	[Column("balance")]
	[NotNull]
	public long Balance { get; set; }
}
