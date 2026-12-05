using LinqToDB.Mapping;

namespace Database;

[Table("economy")]
public class Economies
{
	[Column("bizMin")]
	[Nullable]
	public float? BizMin { get; set; }

	[Column("bizMax")]
	[Nullable]
	public float? BizMax { get; set; }

	[Column("drugsPrice")]
	[Nullable]
	public uint? DrugsPrice { get; set; }

	[Column("busPrices")]
	[Nullable]
	public string BusPrices { get; set; }

	[Column("colPay")]
	[Nullable]
	public uint? ColPay { get; set; }

	[Column("elecPay")]
	[Nullable]
	public uint? ElecPay { get; set; }

	[Column("postPay")]
	[Nullable]
	public uint? PostPay { get; set; }

	[Column("lawnPay")]
	[Nullable]
	public uint? LawnPay { get; set; }

	[Column("gangCarDelivery")]
	[Nullable]
	public uint? GangCarDelivery { get; set; }

	[Column("mafCarDelivery")]
	[Nullable]
	public uint? MafCarDelivery { get; set; }

	[Column("policeAward")]
	[Nullable]
	public uint? PoliceAward { get; set; }

	[Column("minGunLic")]
	[Nullable]
	public uint? MinGunLic { get; set; }

	[Column("maxGunLic")]
	[Nullable]
	public uint? MaxGunLic { get; set; }

	[Column("minPMLic")]
	[Nullable]
	public uint? MinPMLic { get; set; }

	[Column("maxPMLic")]
	[Nullable]
	public uint? MaxPMLic { get; set; }

	[Column("maxTicket")]
	[Nullable]
	public uint? MaxTicket { get; set; }

	[Column("minHeal")]
	[Nullable]
	public uint? MinHeal { get; set; }

	[Column("maxHeal")]
	[Nullable]
	public uint? MaxHeal { get; set; }

	[Column("captureWin")]
	[Nullable]
	public uint? CaptureWin { get; set; }

	[Column("bizwarWin")]
	[Nullable]
	public uint? BizwarWin { get; set; }

	[Column("mafiaBizAward")]
	[Nullable]
	public uint? MafiaBizAward { get; set; }

	[Column("gangPointAward")]
	[Nullable]
	public uint? GangPointAward { get; set; }

	[Column("licPrices")]
	[Nullable]
	public string LicPrices { get; set; }

	[Column("smsCost")]
	[Nullable]
	public uint? SmsCost { get; set; }

	[Column("adCost")]
	[Nullable]
	public uint? AdCost { get; set; }

	[Column("evacCar")]
	[Nullable]
	public uint? EvacCar { get; set; }

	[Column("adEditCost")]
	[Nullable]
	public float? AdEditCost { get; set; }

	[Column("minDice")]
	[Nullable]
	public uint? MinDice { get; set; }

	[Column("maxDice")]
	[Nullable]
	public uint? MaxDice { get; set; }

	[Column]
	[Nullable]
	public uint? BMdrill { get; set; }

	[Column]
	[Nullable]
	public uint? BMlockpick { get; set; }

	[Column]
	[Nullable]
	public uint? BMalockpick { get; set; }

	[Column]
	[Nullable]
	public uint? BMcuffs { get; set; }

	[Column]
	[Nullable]
	public uint? BMpocket { get; set; }

	[Column]
	[Nullable]
	public uint? BMwanted { get; set; }

	[Column("busPay")]
	[Nullable]
	public uint? BusPay { get; set; }

	[Column]
	[Nullable]
	public uint? BMuncuff { get; set; }

	[Column]
	[PrimaryKey]
	[NotNull]
	public sbyte DONOTUSE { get; set; }

	[Column]
	[Nullable]
	public int? BlackMarketGunLic { get; set; }

	[Column]
	[Nullable]
	public int? BlackMarketMedCard { get; set; }

	[Column]
	[Nullable]
	public int? BlackQrFake { get; set; }
}
