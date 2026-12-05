using System;
using LinqToDB.Mapping;

namespace Database;

[Table("vehicleticket")]
public class Vehicletickets
{
	[Column("autoId")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("vehAutoId")]
	[NotNull]
	public int VehAutoId { get; set; }

	[Column("vehNumber")]
	[NotNull]
	public string VehNumber { get; set; }

	[Column("model")]
	[NotNull]
	public string Model { get; set; }

	[Column("holderAutoId")]
	[NotNull]
	public int HolderAutoId { get; set; }

	[Column("holderName")]
	[NotNull]
	public string HolderName { get; set; }

	[Column("policAutoId")]
	[NotNull]
	public int PolicAutoId { get; set; }

	[Column("policName")]
	[NotNull]
	public string PolicName { get; set; }

	[Column("text")]
	[NotNull]
	public string Text { get; set; }

	[Column("link")]
	[NotNull]
	public string Link { get; set; }

	[Column("time")]
	[NotNull]
	public DateTime Time { get; set; }

	[Column("price")]
	[NotNull]
	public int Price { get; set; }

	[Column("isEvac")]
	[NotNull]
	public bool IsEvac { get; set; }

	[Column("toggled")]
	[NotNull]
	public bool Toggled { get; set; }

	[Column("type")]
	[NotNull]
	public sbyte Type { get; set; }
}
