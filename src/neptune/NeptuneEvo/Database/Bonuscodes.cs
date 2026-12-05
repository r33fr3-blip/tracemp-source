using LinqToDB.Mapping;

namespace Database;

[Table("bonuscodes")]
public class Bonuscodes
{
	[Column("code")]
	[PrimaryKey]
	[NotNull]
	public string Code { get; set; }

	[Column("used")]
	[Nullable]
	public ulong? Used { get; set; }

	[Column("limit")]
	[Nullable]
	public ulong? Limit { get; set; }

	[Column("msg_r")]
	[Nullable]
	public string MsgR { get; set; }

	[Column("exp_r")]
	[Nullable]
	public byte? ExpR { get; set; }

	[Column("money_r")]
	[Nullable]
	public uint? MoneyR { get; set; }

	[Column("vip_r")]
	[Nullable]
	public byte? VipR { get; set; }

	[Column("vipdays_r")]
	[Nullable]
	public ushort? VipdaysR { get; set; }
}
