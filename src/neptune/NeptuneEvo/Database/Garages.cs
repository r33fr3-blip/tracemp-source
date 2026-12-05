using LinqToDB.Mapping;

namespace Database;

[Table("garages")]
public class Garages
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("type")]
	[NotNull]
	public int Type { get; set; }

	[Column("position")]
	[NotNull]
	public string Position { get; set; }

	[Column("rotation")]
	[NotNull]
	public string Rotation { get; set; }

	[Column("upgraded")]
	[NotNull]
	public int Upgraded { get; set; }

	[Column("carSlots")]
	[NotNull]
	public string CarSlots { get; set; }
}
