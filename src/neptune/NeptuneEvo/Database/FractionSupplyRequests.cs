using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fraction_supply_requests")]
public class FractionSupplyRequests
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public uint Id { get; set; }

	[Column("requester_fraction_id")]
	[NotNull]
	public int RequesterFractionId { get; set; }

	[Column("requester_uuid")]
	[NotNull]
	public int RequesterUuid { get; set; }

	[Column("requester_name")]
	[NotNull]
	public string RequesterName { get; set; }

	[Column("material_amount")]
	[NotNull]
	public int MaterialAmount { get; set; }

	[Column("status")]
	[NotNull]
	public string Status { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }

	[Column("scheduled_at")]
	[Nullable]
	public DateTime? ScheduledAt { get; set; }

	[Column("approved_by_fraction_id")]
	[Nullable]
	public int? ApprovedByFractionId { get; set; }

	[Column("approved_by_uuid")]
	[Nullable]
	public int? ApprovedByUuid { get; set; }

	[Column("approved_by_name")]
	[Nullable]
	public string ApprovedByName { get; set; }

	[Column("approved_at")]
	[Nullable]
	public DateTime? ApprovedAt { get; set; }

	[Column("reject_reason")]
	[Nullable]
	public string RejectReason { get; set; }
}
