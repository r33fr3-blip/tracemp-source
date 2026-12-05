using System;
using LinqToDB.Mapping;

namespace Database;

[Table("account_devices")]
public class AccountDevices
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("account_id")]
	[NotNull]
	public long AccountId { get; set; }

	[Column("device_uid")]
	[NotNull]
	public string DeviceUid { get; set; }

	[Column("device_uid_legacy")]
	[Nullable]
	public string DeviceUidLegacy { get; set; }

	[Column("fp_hash")]
	[NotNull]
	public string FpHash { get; set; }

	[Column("fp_env_hash")]
	[NotNull]
	public string FpEnvHash { get; set; }

	[Column("hwid_last")]
	[NotNull]
	public string HwidLast { get; set; }

	[Column("ip_last")]
	[NotNull]
	public string IpLast { get; set; }

	[Column("sc_id_last")]
	[NotNull]
	public string ScIdLast { get; set; }

	[Column("sc_name_last")]
	[NotNull]
	public string ScNameLast { get; set; }

	[Column("first_seen")]
	[NotNull]
	public DateTime FirstSeen { get; set; }

	[Column("last_seen")]
	[NotNull]
	public DateTime LastSeen { get; set; }

	[Column("hwid_seen_count")]
	[NotNull]
	public int HwidSeenCount { get; set; }

	[Column("trusted")]
	[NotNull]
	public bool Trusted { get; set; }

	[Column("pending")]
	[NotNull]
	public bool Pending { get; set; }

	[Column("unlock_hash")]
	[Nullable]
	public string UnlockHash { get; set; }
}
