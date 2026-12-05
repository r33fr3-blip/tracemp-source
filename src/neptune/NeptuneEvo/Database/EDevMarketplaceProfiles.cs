using System;
using LinqToDB.Mapping;

namespace Database;

[Table("e-dev_marketplace-profiles")]
public class EDevMarketplaceProfiles
{
	[Column("uuid")]
	[PrimaryKey]
	[NotNull]
	public int Uuid { get; set; }

	[Column("storage")]
	[Nullable]
	public string Storage { get; set; }

	[Column("next_storage_expiry_at")]
	[Nullable]
	public DateTime? NextStorageExpiryAt { get; set; }

	[Column("storage_version")]
	[NotNull]
	public int StorageVersion { get; set; }
}
