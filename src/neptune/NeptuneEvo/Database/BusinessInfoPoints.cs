using LinqToDB.Mapping;

namespace Database;

[Table("business_info_points")]
public class BusinessInfoPoints
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("position")]
	[Nullable]
	public string Position { get; set; }
}
