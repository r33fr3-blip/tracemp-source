using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_chiptuning")]
public class EDevChiptunings
{
	[Column("vehicleId")]
	[PrimaryKey]
	[NotNull]
	public int VehicleId { get; set; }

	[Column("handlings")]
	[Nullable]
	public string Handlings { get; set; }

	[Column("controllers")]
	[Nullable]
	public string Controllers { get; set; }
}
