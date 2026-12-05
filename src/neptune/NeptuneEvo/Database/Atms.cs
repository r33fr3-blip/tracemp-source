using System;
using LinqToDB.Mapping;

namespace Database;

[Table("atms")]
public class Atms
{
	[Column("id")]
	[PrimaryKey]
	[Identity]
	public uint Id { get; set; }

	[Column("atm_index")]
	[NotNull]
	public uint AtmIndex { get; set; }

	[Column("pos_x")]
	[NotNull]
	public float PosX { get; set; }

	[Column("pos_y")]
	[NotNull]
	public float PosY { get; set; }

	[Column("pos_z")]
	[NotNull]
	public float PosZ { get; set; }

	[Column("owner_uuid")]
	[NotNull]
	public uint OwnerUuid { get; set; }

	[Column("sell_price")]
	[NotNull]
	public long SellPrice { get; set; }

	[Column("is_premium")]
	[NotNull]
	public bool IsPremium { get; set; }

	[Column("bank_id")]
	[NotNull]
	public int BankId { get; set; }

	[Column("cash_bank_id")]
	[NotNull]
	public int CashBankId { get; set; }

	[Column("tax")]
	[NotNull]
	public double Tax { get; set; }

	[Column("checks_left")]
	[NotNull]
	public uint ChecksLeft { get; set; }

	[Column("checks_empty_since")]
	[Nullable]
	public DateTime? ChecksEmptySince { get; set; }

	[Column("checks_max")]
	[NotNull]
	public uint ChecksMax { get; set; }

	[Column("checks_pack_size")]
	[NotNull]
	public uint ChecksPackSize { get; set; }

	[Column("checks_pack_cost")]
	[NotNull]
	public long ChecksPackCost { get; set; }

	[Column("owner_markup")]
	[NotNull]
	public uint OwnerMarkup { get; set; }

	[Column("owner_markup_max")]
	[NotNull]
	public uint OwnerMarkupMax { get; set; }

	[Column("commission_threshold")]
	[NotNull]
	public long CommissionThreshold { get; set; }

	[Column("commission_in_low")]
	[NotNull]
	public double CommissionInLow { get; set; }

	[Column("commission_in_high")]
	[NotNull]
	public double CommissionInHigh { get; set; }

	[Column("commission_out_low")]
	[NotNull]
	public double CommissionOutLow { get; set; }

	[Column("commission_out_high")]
	[NotNull]
	public double CommissionOutHigh { get; set; }

	[Column("commission_transfer_low")]
	[NotNull]
	public double CommissionTransferLow { get; set; }

	[Column("commission_transfer_high")]
	[NotNull]
	public double CommissionTransferHigh { get; set; }

	[Column("pribil")]
	[NotNull]
	public long Pribil { get; set; }

	[Column("zatratq")]
	[NotNull]
	public long Zatratq { get; set; }
}
