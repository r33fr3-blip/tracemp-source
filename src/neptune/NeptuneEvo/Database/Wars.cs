using System;
using LinqToDB.Mapping;

namespace Database;

[Table("wars")]
public class Wars
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public short Id { get; set; }

	[Column("objectId")]
	[Nullable]
	public short? ObjectId { get; set; }

	[Column("type")]
	[Nullable]
	public sbyte? Type { get; set; }

	[Column("attackingId")]
	[Nullable]
	public short? AttackingId { get; set; }

	[Column("protectingId")]
	[Nullable]
	public short? ProtectingId { get; set; }

	[Column("mapName")]
	[Nullable]
	public string MapName { get; set; }

	[Column("mapId")]
	[Nullable]
	public short? MapId { get; set; }

	[Column("position")]
	[Nullable]
	public string Position { get; set; }

	[Column("range")]
	[Nullable]
	public float? Range { get; set; }

	[Column("gripType")]
	[Nullable]
	public sbyte? GripType { get; set; }

	[Column("composition")]
	[Nullable]
	public sbyte? Composition { get; set; }

	[Column("weaponsCategory")]
	[Nullable]
	public sbyte? WeaponsCategory { get; set; }

	[Column("time")]
	[Nullable]
	public DateTime? Time { get; set; }
}
