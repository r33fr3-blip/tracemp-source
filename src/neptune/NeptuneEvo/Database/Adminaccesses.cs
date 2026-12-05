using LinqToDB.Mapping;

namespace Database;

[Table("adminaccess")]
public class Adminaccesses
{
	[Column("command")]
	[PrimaryKey]
	[NotNull]
	public string Command { get; set; }

	[Column("isadmin")]
	[Nullable]
	public bool? Isadmin { get; set; }

	[Column("minrank")]
	[Nullable]
	public sbyte? Minrank { get; set; }
}
