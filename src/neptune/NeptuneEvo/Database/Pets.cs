using System;
using LinqToDB.Mapping;

namespace Database;

[Table("pet")]
public class Pets
{
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column]
	[NotNull]
	public string Name { get; set; }

	[Column]
	[NotNull]
	public int OwnerUUID { get; set; }

	[Column]
	[NotNull]
	public long Model { get; set; }

	[Column]
	[NotNull]
	public int Health { get; set; }

	[Column]
	[NotNull]
	public DateTime Death { get; set; }

	[Column]
	[NotNull]
	public bool InGame { get; set; }

	[Column]
	[NotNull]
	public string Position { get; set; }

	[Column]
	[NotNull]
	public float Heading { get; set; }

	[Column]
	[NotNull]
	public string Rotation { get; set; }

	[Column]
	[NotNull]
	public int Dimension { get; set; }
}
