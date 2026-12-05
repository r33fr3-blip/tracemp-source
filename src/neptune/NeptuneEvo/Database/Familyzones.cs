using LinqToDB.Mapping;

namespace Database;

[Table("familyzones")]
public class Familyzones
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("orgid")]
	[NotNull]
	public short Orgid { get; set; }
}
