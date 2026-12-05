using LinqToDB.Mapping;

namespace Database;

[Table("e_points")]
public class EPoints
{
	[PrimaryKey]
	[Identity]
	public int ID { get; set; }

	[Column]
	[NotNull]
	public uint Election { get; set; }

	[Column]
	[NotNull]
	public float X { get; set; }

	[Column]
	[NotNull]
	public float Y { get; set; }

	[Column]
	[NotNull]
	public float Z { get; set; }

	[Column]
	[NotNull]
	public uint Dimension { get; set; }

	[Column]
	[NotNull]
	public sbyte Opened { get; set; }
}
