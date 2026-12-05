using System;
using LinqToDB.Mapping;

namespace Database;

[Table("banned")]
public class Banneds
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public int Id { get; set; }

	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("account_id")]
	[Nullable]
	public long? AccountId { get; set; }

	[Column("time")]
	[NotNull]
	public DateTime Time { get; set; }

	[Column("until")]
	[NotNull]
	public DateTime Until { get; set; }

	[Column("ishard")]
	[NotNull]
	public sbyte Ishard { get; set; }

	[Column("ip")]
	[Nullable]
	public string Ip { get; set; }

	[Column("socialclub")]
	[Nullable]
	public string Socialclub { get; set; }

	[Column("hwid")]
	[Nullable]
	public string Hwid { get; set; }

	[Column("reason")]
	[Nullable]
	public string Reason { get; set; }

	[Column("byadmin")]
	[Nullable]
	public string Byadmin { get; set; }

	[Column("device_uid")]
	[Nullable]
	public string DeviceUid { get; set; }

	[Column("fp_hash")]
	[Nullable]
	public string FpHash { get; set; }

	[Column("fp_env_hash")]
	[Nullable]
	public string FpEnvHash { get; set; }
}
