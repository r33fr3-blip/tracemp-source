using System;
using LinqToDB.Mapping;

namespace Database;

[Table("cctv_fines_log")]
public class CctvFinesLogs
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public ulong Id { get; set; }

	[Column("plate")]
	[NotNull]
	public string Plate { get; set; }

	[Column("holder_uuid")]
	[NotNull]
	public int HolderUuid { get; set; }

	[Column("speed")]
	[NotNull]
	public int Speed { get; set; }

	[Column("amount")]
	[NotNull]
	public int Amount { get; set; }

	[Column("mode")]
	[NotNull]
	public string Mode { get; set; }

	[Column("officer_uuid")]
	[NotNull]
	public int OfficerUuid { get; set; }

	[Column("fraction_id")]
	[NotNull]
	public int FractionId { get; set; }

	[Column("sector_id")]
	[NotNull]
	public uint SectorId { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
