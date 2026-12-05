using LinqToDB.Mapping;

namespace Database;

[Table("phoneinfo")]
public class Phoneinfoes
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("contacts")]
	public string Contacts { get; set; }

	[Column("blackList")]
	public string BlackList { get; set; }

	[Column("settings")]
	public string Settings { get; set; }

	[Column("gallery")]
	public string Gallery { get; set; }

	[Column("recents")]
	public string Recents { get; set; }
}
