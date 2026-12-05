using System;
using LinqToDB.Mapping;

namespace Database;

[Table("account_login_history")]
public class AccountLoginHistories
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("account_id")]
	[NotNull]
	public long AccountId { get; set; }

	[Column("ip")]
	[NotNull]
	public string Ip { get; set; }

	[Column("hwid")]
	[NotNull]
	public string Hwid { get; set; }

	[Column("socialclub")]
	[NotNull]
	public string Socialclub { get; set; }

	[Column("created_at")]
	[NotNull]
	public DateTime CreatedAt { get; set; }

	[Column("device_uid")]
	[Nullable]
	public string DeviceUid { get; set; }

	[Column("fp_hash")]
	[Nullable]
	public string FpHash { get; set; }

	[Column("fp_env_hash")]
	[Nullable]
	public string FpEnvHash { get; set; }

	[Column("sc_id_live")]
	[Nullable]
	public string ScIdLive { get; set; }

	[Column("sc_name_live")]
	[Nullable]
	public string ScNameLive { get; set; }

	[Column("serial_live")]
	[Nullable]
	public string SerialLive { get; set; }
}
