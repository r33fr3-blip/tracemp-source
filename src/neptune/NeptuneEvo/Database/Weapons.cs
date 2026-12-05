using LinqToDB.Mapping;

namespace Database;

[Table("weapons")]
public class Weapons
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("name")]
	[Nullable]
	public string Name { get; set; }

	[Column("weapons")]
	[Nullable]
	public string WeaponsColumn { get; set; }

	[Column("lastserial")]
	[NotNull]
	public int Lastserial { get; set; }
}
