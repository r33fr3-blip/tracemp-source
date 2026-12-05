using LinqToDB.Mapping;

namespace Database;

[Table("chatcfg")]
public class Chatcfgs
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("setting")]
	[Nullable]
	public string Setting { get; set; }
}
