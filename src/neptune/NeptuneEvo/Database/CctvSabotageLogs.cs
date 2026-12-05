using System;
using LinqToDB.Mapping;

namespace Database;

[Table("cctv_sabotage_log")]
public class CctvSabotageLogs
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public ulong Id { get; set; }

	[Column("sector_id")]
	[NotNull]
	public uint SectorId { get; set; }

	[Column("operator_uuid")]
	[NotNull]
	public int OperatorUuid { get; set; }

	[Column("partner_uuid")]
	[NotNull]
	public int PartnerUuid { get; set; }

	[Column("success")]
	[NotNull]
	public bool Success { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }
}
