using LinqToDB.Mapping;

namespace Database;

[Table("doorscontrol")]
public class Doorscontrols
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public string Id { get; set; }

	[Column("toggled")]
	[NotNull]
	public bool Toggled { get; set; }
}
