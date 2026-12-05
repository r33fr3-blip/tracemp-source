using LinqToDB.Mapping;

namespace Database;

[Table("friends")]
public class Friends
{
	[Column("first")]
	[PrimaryKey(1)]
	[NotNull]
	public string First { get; set; }

	[Column("second")]
	[PrimaryKey(2)]
	[NotNull]
	public string Second { get; set; }

	[Column("fullname")]
	[NotNull]
	public bool Fullname { get; set; }
}
