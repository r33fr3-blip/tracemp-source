using LinqToDB.Mapping;

namespace Database;

[Table("safes")]
public class Safes
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("minamount")]
	[NotNull]
	public int Minamount { get; set; }

	[Column("maxamount")]
	[NotNull]
	public int Maxamount { get; set; }

	[Column("pos")]
	[NotNull]
	public string Pos { get; set; }

	[Column("rotation")]
	[NotNull]
	public float Rotation { get; set; }

	[Column("address")]
	[NotNull]
	public string Address { get; set; }
}
