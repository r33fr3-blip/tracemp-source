using System;
using LinqToDB.Mapping;

namespace Database;

[Table("accounts")]
public class Accounts
{
	[Column("id")]
	[PrimaryKey]
	public long Id { get; set; }

	[Column("trace_id")]
	[NotNull]
	public long TraceId { get; set; }

	[Column("hwid")]
	[NotNull]
	public string Hwid { get; set; }

	[Column("ip")]
	[NotNull]
	public string Ip { get; set; }

	[Column("socialclub")]
	[Nullable]
	public string Socialclub { get; set; }

	[Column("socialclub_name")]
	[Nullable]
	public string SocialclubName { get; set; }

	[Column]
	[NotNull]
	public int TraceCoins { get; set; }

	[Column]
	[NotNull]
	public int RubleCoins { get; set; }

	[Column("promocodes")]
	[Nullable]
	public string Promocodes { get; set; }

	[Column("bonuscodes")]
	[Nullable]
	public string Bonuscodes { get; set; }

	[Column("character1")]
	[NotNull]
	public int Character1 { get; set; }

	[Column("character2")]
	[NotNull]
	public int Character2 { get; set; }

	[Column("character3")]
	[NotNull]
	public int Character3 { get; set; }

	[Column("present")]
	[NotNull]
	public sbyte Present { get; set; }

	[Column("refpresent")]
	[NotNull]
	public sbyte Refpresent { get; set; }

	[Column]
	[NotNull]
	public int RefferalId { get; set; }

	[Column]
	[Nullable]
	public string CollectionGifts { get; set; }

	[Column]
	[NotNull]
	public int LastSelectCharUUID { get; set; }

	[Column]
	[NotNull]
	public DateTime ExitDate { get; set; }

	[Column("ga")]
	[Nullable]
	public string Ga { get; set; }

	[Column("starter_tc_claimed")]
	[NotNull]
	public bool StarterTcClaimed { get; set; }

	[Column("device_lock")]
	[NotNull]
	public bool DeviceLock { get; set; }

	[Column("device_lock_at")]
	[Nullable]
	public DateTime? DeviceLockAt { get; set; }

	[Column("device_lock_reason")]
	[Nullable]
	public string DeviceLockReason { get; set; }
}
