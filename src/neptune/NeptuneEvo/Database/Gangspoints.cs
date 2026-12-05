using LinqToDB.Mapping;

namespace Database;

[Table("gangspoints")]
public class Gangspoints
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("gangid")]
	[NotNull]
	public sbyte Gangid { get; set; }
}
