using LinqToDB.Mapping;

namespace Database;

[Table("promocodes_new")]
public class PromocodesNews
{
	[Column("promo")]
	[PrimaryKey]
	[NotNull]
	public string Promo { get; set; }

	[Column("createdby")]
	[Nullable]
	public uint? Createdby { get; set; }

	[Column("used")]
	[Nullable]
	public ulong? Used { get; set; }

	[Column("rewardreceived")]
	[Nullable]
	public ulong? Rewardreceived { get; set; }

	[Column("rewardlimit")]
	[Nullable]
	public ulong? Rewardlimit { get; set; }

	[Column("msg_r")]
	[Nullable]
	public string MsgR { get; set; }

	[Column("money_r")]
	[Nullable]
	public uint? MoneyR { get; set; }

	[Column("vip_r")]
	[Nullable]
	public byte? VipR { get; set; }

	[Column("vipdays_r")]
	[Nullable]
	public ushort? VipdaysR { get; set; }

	[Column("don_r")]
	[Nullable]
	public double? DonR { get; set; }

	[Column("don_tc_r")]
	[Nullable]
	public double? DonTcR { get; set; }

	[Column("don_rubles_r")]
	[Nullable]
	public double? DonRublesR { get; set; }

	[Column("donor_account_id")]
	[Nullable]
	public long? DonorAccountId { get; set; }

	[Column("donated")]
	[Nullable]
	public long? Donated { get; set; }

	[Column("donreceived")]
	[Nullable]
	public long? Donreceived { get; set; }
}
