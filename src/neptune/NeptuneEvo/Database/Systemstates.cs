using LinqToDB.Mapping;

namespace Database;

[Table("systemstate")]
public class Systemstates
{
	[Column("name")]
	[PrimaryKey]
	[NotNull]
	public string Name { get; set; }

	[Column("toggle")]
	[NotNull]
	public bool Toggle { get; set; }
}
