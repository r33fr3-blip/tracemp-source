using LinqToDB.Mapping;

namespace Database;

[Table("containers")]
public class Containers
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("type")]
	[Nullable]
	public string Type { get; set; }

	[Column("position")]
	[Nullable]
	public string Position { get; set; }

	[Column("rotation")]
	[Nullable]
	public string Rotation { get; set; }

	[Column("price")]
	[Nullable]
	public long? Price { get; set; }

	[Column("max_bet")]
	[Nullable]
	public long? MaxBet { get; set; }

	[Column("step")]
	[Nullable]
	public long? Step { get; set; }

	[Column("non_ref_dep")]
	[Nullable]
	public int? NonRefDep { get; set; }
}
