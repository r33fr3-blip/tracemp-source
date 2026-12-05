using System;
using LinqToDB.Mapping;

namespace Database;

[Table("organizations")]
public class Organizations
{
	[Column]
	[PrimaryKey]
	[Identity]
	public int Organization { get; set; }

	[Column]
	[NotNull]
	public int OwnerUUID { get; set; }

	[Column]
	[Nullable]
	public string Name { get; set; }

	[Column]
	[Nullable]
	public sbyte? OfficeUP { get; set; }

	[Column]
	[Nullable]
	public sbyte? Customs { get; set; }

	[Column]
	[Nullable]
	public sbyte? Stock { get; set; }

	[Column]
	[Nullable]
	public sbyte? CrimeOptions { get; set; }

	[Column]
	[Nullable]
	public sbyte? PistolScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? PistolMk2Scheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? Pistol50Scheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? HeavyPistolScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? PumpShotgunScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? DoubleBarrelShotgunScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? SawnOffShotgunScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? MiniSMGScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? SMGMk2Scheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? MachinePistolScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? MicroSMGScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? CombatPDWScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? CompactRifleScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? AssaultRifleScheme { get; set; }

	[Column]
	[Nullable]
	public sbyte? ArmorScheme { get; set; }

	[Column]
	[Nullable]
	public int? Drugs { get; set; }

	[Column]
	[Nullable]
	public int? Mats { get; set; }

	[Column]
	[Nullable]
	public int? MedKits { get; set; }

	[Column]
	[Nullable]
	public long? Money { get; set; }

	[Column]
	[Nullable]
	public string Weapons { get; set; }

	[Column]
	[Nullable]
	public sbyte? IsOpen { get; set; }

	[Column]
	[NotNull]
	public sbyte IsCraftEnabled { get; set; }

	[Column("craft_access")]
	[Nullable]
	public string CraftAccess { get; set; }

	[Column("gun_stock_access")]
	[Nullable]
	public string GunStockAccess { get; set; }

	[Column]
	[Nullable]
	public sbyte? Status { get; set; }

	[Column]
	[Nullable]
	public string Ranks { get; set; }

	[Column("discord")]
	[Nullable]
	public string Discord { get; set; }

	[Column("salary")]
	[Nullable]
	public sbyte? Salary { get; set; }

	[Column("color")]
	[Nullable]
	public string Color { get; set; }

	[Column("date")]
	[Nullable]
	public DateTime? Date { get; set; }

	[Column("slogan")]
	[Nullable]
	public string Slogan { get; set; }

	[Column("attackingCount")]
	[Nullable]
	public string AttackingCount { get; set; }

	[Column("protectingCount")]
	[Nullable]
	public string ProtectingCount { get; set; }

	[Column]
	[NotNull]
	public int HouseId { get; set; }

	[Column("warehouse_min_rank")]
	[NotNull]
	public int WarehouseMinRank { get; set; }

	[Column("garage_min_rank")]
	[NotNull]
	public int GarageMinRank { get; set; }

	[Column]
	[NotNull]
	public string BoardsList { get; set; }

	[Column]
	[Nullable]
	public string LogoUrl { get; set; }

	[Column("ipad_contracts")]
	[Nullable]
	public string IpadContracts { get; set; }

	[Column("tag")]
	[Nullable]
	public string Tag { get; set; }

	[Column("ipad_theme")]
	[NotNull]
	public string IpadTheme { get; set; }

	[Column("color_schema")]
	[Nullable]
	public string ColorSchema { get; set; }

	[Column("office_slot_id")]
	[NotNull]
	public int OfficeSlotId { get; set; }

	[Column("royalty_paid_until")]
	[Nullable]
	public DateTime? RoyaltyPaidUntil { get; set; }

	[Column("org_level")]
	[NotNull]
	public int OrgLevel { get; set; }

	[Column("org_exp")]
	[NotNull]
	public int OrgExp { get; set; }

	[Column("reputation")]
	[NotNull]
	public int Reputation { get; set; }

	[Column("member_slots_level")]
	[NotNull]
	public int MemberSlotsLevel { get; set; }

	[Column("max_members")]
	[NotNull]
	public int MaxMembers { get; set; }

	[Column("departments")]
	[Nullable]
	public string Departments { get; set; }
}
