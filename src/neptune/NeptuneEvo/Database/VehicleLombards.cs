using System;
using LinqToDB.Mapping;

namespace Database;

[Table("vehicle_lombard")]
public class VehicleLombards
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public uint Id { get; set; }

	[Column("auto_id")]
	[NotNull]
	public int AutoId { get; set; }

	[Column("seller_uuid")]
	[NotNull]
	public int SellerUuid { get; set; }

	[Column("number")]
	[NotNull]
	public string Number { get; set; }

	[Column("model")]
	[NotNull]
	public string Model { get; set; }

	[Column("payout")]
	[NotNull]
	public long Payout { get; set; }

	[Column("sold_at")]
	[NotNull]
	public DateTime SoldAt { get; set; }

	[Column("expires_at")]
	[NotNull]
	public DateTime ExpiresAt { get; set; }

	[Column("warned_at")]
	[Nullable]
	public DateTime? WarnedAt { get; set; }

	[Column("status")]
	[NotNull]
	public string Status { get; set; }
}
