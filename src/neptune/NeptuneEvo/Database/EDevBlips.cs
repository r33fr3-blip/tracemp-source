using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_blips")]
public class EDevBlips
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("settings")]
	[Nullable]
	public string Settings { get; set; }
}
