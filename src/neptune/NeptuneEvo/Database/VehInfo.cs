using LinqToDB.Mapping;

namespace Database;

[Table("veh_info")]
public class VehInfo
{
	[Column("veh_id")]
	[PrimaryKey]
	[NotNull]
	public string VehId { get; set; }

	[Column("salon")]
	[NotNull]
	public int Salon { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("price")]
	[NotNull]
	public long Price { get; set; }

	[Column("description")]
	[NotNull]
	public string Description { get; set; }

	[Column("fuel")]
	[NotNull]
	public string Fuel { get; set; }

	[Column("kg")]
	[NotNull]
	public int Kg { get; set; }

	[Column("speed")]
	[NotNull]
	public int Speed { get; set; }

	[Column("supply")]
	[Nullable]
	public uint? Supply { get; set; }
}
