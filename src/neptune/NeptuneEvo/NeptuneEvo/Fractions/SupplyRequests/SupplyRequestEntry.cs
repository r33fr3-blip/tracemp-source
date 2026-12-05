using System;

namespace NeptuneEvo.Fractions.SupplyRequests;

public sealed class SupplyRequestEntry
{
	public int Id { get; set; }

	public int RequesterFractionId { get; set; }

	public int RequesterUuid { get; set; }

	public string? RequesterName { get; set; }

	public int MaterialAmount { get; set; }

	public string MaterialType { get; set; } = "weapon";

	public long PaymentAmount { get; set; }

	public int IssuedBoxes { get; set; }

	public int DeliveredAmount { get; set; }

	public int SeizedAmount { get; set; }

	public int LostAmount { get; set; }

	public DateTime? SourceCalledAt { get; set; }

	public string? Status { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime? ScheduledAt { get; set; }

	public int? ApprovedByFractionId { get; set; }

	public int? ApprovedByUuid { get; set; }

	public string? ApprovedByName { get; set; }

	public DateTime? ApprovedAt { get; set; }

	public string? RejectReason { get; set; }
}
