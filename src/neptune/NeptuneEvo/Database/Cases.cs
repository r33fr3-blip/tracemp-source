using LinqToDB.Mapping;

namespace Database;

[Table("cases")]
public class Cases
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("cases")]
	[NotNull]
	public string CasesColumn { get; set; }
}
