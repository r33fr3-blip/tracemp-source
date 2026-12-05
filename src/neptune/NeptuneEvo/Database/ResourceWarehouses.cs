using LinqToDB.Mapping;

namespace Database;

[Table("resource_warehouses")]
public class ResourceWarehouses
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("iron")]
	[NotNull]
	public int Iron { get; set; }

	[Column("sand")]
	[NotNull]
	public int Sand { get; set; }

	[Column("wood")]
	[NotNull]
	public int Wood { get; set; }

	[Column("chips")]
	[NotNull]
	public int Chips { get; set; }
}
