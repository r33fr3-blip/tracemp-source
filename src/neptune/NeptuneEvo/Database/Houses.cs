using System;
using LinqToDB.Mapping;

namespace Database;

[Table("houses")]
public class Houses
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("owner_uuid")]
	[NotNull]
	public int OwnerUuid { get; set; }

	[Column("type")]
	[NotNull]
	public int Type { get; set; }

	[Column("position")]
	[NotNull]
	public string Position { get; set; }

	[Column("price")]
	[NotNull]
	public long Price { get; set; }

	[Column("locked")]
	[NotNull]
	public sbyte Locked { get; set; }

	[Column("garage")]
	[NotNull]
	public int Garage { get; set; }

	[Column("bank")]
	[NotNull]
	public int Bank { get; set; }

	[Column("healkit")]
	[Nullable]
	public sbyte? Healkit { get; set; }

	[Column("roommates")]
	[NotNull]
	public string Roommates { get; set; }

	[Column("alarm")]
	[NotNull]
	public sbyte Alarm { get; set; }

	[Column("personal_mechanic")]
	[NotNull]
	public bool PersonalMechanic { get; set; }

	[Column("personal_mechanic_last_pay")]
	[Nullable]
	public DateTime? PersonalMechanicLastPay { get; set; }
}
