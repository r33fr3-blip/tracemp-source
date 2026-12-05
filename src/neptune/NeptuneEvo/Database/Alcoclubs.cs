using LinqToDB.Mapping;

namespace Database;

[Table("alcoclubs")]
public class Alcoclubs
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public uint Id { get; set; }

	[Column("alco1")]
	[Nullable]
	public int? Alco1 { get; set; }

	[Column("alco2")]
	[Nullable]
	public int? Alco2 { get; set; }

	[Column("alco3")]
	[Nullable]
	public int? Alco3 { get; set; }

	[Column("pricemod")]
	[Nullable]
	public int? Pricemod { get; set; }

	[Column("mats")]
	[Nullable]
	public int? Mats { get; set; }
}
