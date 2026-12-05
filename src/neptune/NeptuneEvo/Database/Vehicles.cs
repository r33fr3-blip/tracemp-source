using LinqToDB.Mapping;

namespace Database;

[Table("vehicles")]
public class Vehicles
{
	[Column("auto_id")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("number")]
	[NotNull]
	public string Number { get; set; }

	[Column("owner_uuid")]
	[NotNull]
	public int OwnerUuid { get; set; }

	[Column("model")]
	[NotNull]
	public string Model { get; set; }

	[Column("health")]
	[NotNull]
	public int Health { get; set; }

	[Column("fuel")]
	[NotNull]
	public int Fuel { get; set; }

	[Column("components")]
	[NotNull]
	public string Components { get; set; }

	[Column("position")]
	[Nullable]
	public string Position { get; set; }

	[Column("rotation")]
	[Nullable]
	public string Rotation { get; set; }

	[Column("keynum")]
	[NotNull]
	public int Keynum { get; set; }

	[Column("dirt")]
	[NotNull]
	public float Dirt { get; set; }

	[Column("mileage")]
	[NotNull]
	public int Mileage { get; set; }

	[Column("impounded")]
	[NotNull]
	public sbyte Impounded { get; set; }

	[Column("home_id")]
	[NotNull]
	public int HomeId { get; set; }
}
