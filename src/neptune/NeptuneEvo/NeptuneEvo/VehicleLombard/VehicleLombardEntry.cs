using System;

namespace NeptuneEvo.VehicleLombard;

public class VehicleLombardEntry
{
	public uint Id { get; set; }

	public int AutoId { get; set; }

	public int SellerUuid { get; set; }

	public string? Number { get; set; }

	public string? Model { get; set; }

	public long Payout { get; set; }

	public DateTime SoldAt { get; set; }

	public DateTime ExpiresAt { get; set; }

	public string? Status { get; set; }
}
