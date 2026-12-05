using LinqToDB.Mapping;

namespace Database;

[Table("notes")]
public class Notes
{
	[Column("Item_Id")]
	[PrimaryKey]
	[NotNull]
	public int ItemId { get; set; }

	[Column]
	[NotNull]
	public string Name { get; set; }

	[Column]
	[NotNull]
	public string Text { get; set; }

	[Column]
	[NotNull]
	public bool Type { get; set; }
}
