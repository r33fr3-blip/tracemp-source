using LinqToDB.Mapping;

namespace Database;

[Table("businesses")]
public class Businesses
{
	[Column("id")]
	[PrimaryKey]
	[NotNull]
	public int Id { get; set; }

	[Column("owner_uuid")]
	[NotNull]
	public int OwnerUuid { get; set; }

	[Column("sellprice")]
	[NotNull]
	public long Sellprice { get; set; }

	[Column("type")]
	[NotNull]
	public int Type { get; set; }

	[Column("products")]
	[NotNull]
	public string Products { get; set; }

	[Column("enterpoint")]
	[NotNull]
	public string Enterpoint { get; set; }

	[Column("unloadpoint")]
	[NotNull]
	public string Unloadpoint { get; set; }

	[Column("money")]
	[NotNull]
	public int Money { get; set; }

	[Column("cash_bank_id")]
	[NotNull]
	public int CashBankId { get; set; }

	[Column("mafia")]
	[NotNull]
	public int Mafia { get; set; }

	[Column("orders")]
	[NotNull]
	public string Orders { get; set; }

	[Column("tax")]
	[Nullable]
	public double? Tax { get; set; }
}
