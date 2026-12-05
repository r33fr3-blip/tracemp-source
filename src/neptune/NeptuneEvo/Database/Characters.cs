using System;
using LinqToDB.Mapping;

namespace Database;

[Table("characters")]
public class Characters
{
	[Column("uuid")]
	[PrimaryKey]
	[Identity]
	public int Uuid { get; set; }

	[Column]
	[NotNull]
	public bool IsDelete { get; set; }

	[Column]
	[Nullable]
	public DateTime? DeleteData { get; set; }

	[Column("firstname")]
	[Nullable]
	public string Firstname { get; set; }

	[Column("lastname")]
	[Nullable]
	public string Lastname { get; set; }

	[Column("gender")]
	[Nullable]
	public sbyte? Gender { get; set; }

	[Column("health")]
	[Nullable]
	public int? Health { get; set; }

	[Column("armor")]
	[Nullable]
	public int? Armor { get; set; }

	[Column("lvl")]
	[Nullable]
	public int? Lvl { get; set; }

	[Column("exp")]
	[Nullable]
	public int? Exp { get; set; }

	[Column("money")]
	[Nullable]
	public long? Money { get; set; }

	[Column("bank")]
	[Nullable]
	public int? Bank { get; set; }

	[Column("cardtype")]
	[Nullable]
	public int? Cardtype { get; set; }

	[Column("work")]
	[Nullable]
	public int? Work { get; set; }

	[Column("demorgan")]
	[Nullable]
	public int? Demorgan { get; set; }

	[Column("adminlvl")]
	[Nullable]
	public int? Adminlvl { get; set; }

	[Column("alogin_password")]
	[Nullable]
	public string AloginPassword { get; set; }

	[Column("admin_nick")]
	[Nullable]
	public string AdminNick { get; set; }

	[Column("alogin_persist")]
	[NotNull]
	public bool AloginPersist { get; set; }

	[Column("arrest")]
	[Nullable]
	public int? Arrest { get; set; }

	[Column("wanted")]
	[Nullable]
	public string Wanted { get; set; }

	[Column("licenses")]
	[Nullable]
	public string Licenses { get; set; }

	[Column("unwarn")]
	[Nullable]
	public DateTime? Unwarn { get; set; }

	[Column("unmute")]
	[Nullable]
	public int? Unmute { get; set; }

	[Column("ungunban")]
	[Nullable]
	public int? Ungunban { get; set; }

	[Column("warns")]
	[Nullable]
	public int? Warns { get; set; }

	[Column("onduty")]
	[Nullable]
	public string Onduty { get; set; }

	[Column("lasthour")]
	[Nullable]
	public int? Lasthour { get; set; }

	[Column("achiev")]
	[Nullable]
	public string Achiev { get; set; }

	[Column("sim")]
	[Nullable]
	public int? Sim { get; set; }

	[Column("pos")]
	[Nullable]
	public string Pos { get; set; }

	[Column("createdate")]
	[Nullable]
	public DateTime? Createdate { get; set; }

	[Column("demorganinfo")]
	[Nullable]
	public string Demorganinfo { get; set; }

	[Column("warninfo")]
	[Nullable]
	public string Warninfo { get; set; }

	[Column("time")]
	[Nullable]
	public string Time { get; set; }

	[Column("deaths")]
	[Nullable]
	public ulong? Deaths { get; set; }

	[Column("kills")]
	[Nullable]
	public ulong? Kills { get; set; }

	[Column("earnedmoney")]
	[Nullable]
	public ulong? Earnedmoney { get; set; }

	[Column("eattimes")]
	[Nullable]
	public ulong? Eattimes { get; set; }

	[Column("hunger")]
	[NotNull]
	public byte Hunger { get; set; }

	[Column("thirst")]
	[NotNull]
	public byte Thirst { get; set; }

	[Column("revived")]
	[Nullable]
	public ulong? Revived { get; set; }

	[Column("handshaked")]
	[Nullable]
	public ulong? Handshaked { get; set; }

	[Column("jobskills")]
	[Nullable]
	public string Jobskills { get; set; }

	[Column("refcode")]
	[Nullable]
	public string Refcode { get; set; }

	[Column]
	[NotNull]
	public int WeddingUUID { get; set; }

	[Column]
	[Nullable]
	public string WeddingName { get; set; }

	[Column]
	[Nullable]
	public string MissionTask { get; set; }

	[Column]
	[NotNull]
	public bool IsBannedMP { get; set; }

	[Column]
	[Nullable]
	public string BanMPReason { get; set; }

	[Column]
	[NotNull]
	public bool IsBannedCrime { get; set; }

	[Column]
	[Nullable]
	public string BanCrimeReason { get; set; }

	[Column]
	[NotNull]
	public string SelectedQuest { get; set; }

	[Column("isForbesShow")]
	[NotNull]
	public bool IsForbesShow { get; set; }

	[Column]
	[Nullable]
	public string FractionTasksData { get; set; }

	[Column("isLucky")]
	[NotNull]
	public bool IsLucky { get; set; }

	[Column]
	[NotNull]
	public int AbonimentTime { get; set; }

	[Column("hair")]
	[Nullable]
	public string Hair { get; set; }

	[Column("arrestinfo")]
	[Nullable]
	public string Arrestinfo { get; set; }

	[Column("free_lucky_wheel_spins")]
	[Nullable]
	public int? FreeLuckyWheelSpins { get; set; }

	[Column("starter_packs")]
	[Nullable]
	public string StarterPacks { get; set; }

	[Column("premium_tier")]
	[NotNull]
	public sbyte PremiumTier { get; set; }

	[Column("premium_until")]
	[Nullable]
	public DateTime? PremiumUntil { get; set; }

	[Column("premium_property_grace_until")]
	[Nullable]
	public DateTime? PremiumPropertyGraceUntil { get; set; }

	[Column("premium_last_tc_hour")]
	[Nullable]
	public DateTime? PremiumLastTcHour { get; set; }

	[Column("premium_daily_case_day")]
	[NotNull]
	public int PremiumDailyCaseDay { get; set; }

	[Column("lucky_wheel_last_spin")]
	[Nullable]
	public DateTime? LuckyWheelLastSpin { get; set; }

	[Column("cam_access")]
	[NotNull]
	public sbyte CamAccess { get; set; }

	[Column("login_streak_day")]
	[NotNull]
	public int LoginStreakDay { get; set; }

	[Column("login_streak_last_date")]
	[Nullable]
	public DateTime? LoginStreakLastDate { get; set; }

	[Column("personal_mechanic_removed_house")]
	[Nullable]
	public int? PersonalMechanicRemovedHouse { get; set; }

	[Column("drug_addiction_uses")]
	[NotNull]
	public int DrugAddictionUses { get; set; }

	[Column("drug_addiction_active")]
	[NotNull]
	public sbyte DrugAddictionActive { get; set; }

	[Column("hitman_order_cd_until")]
	[NotNull]
	public long HitmanOrderCdUntil { get; set; }

	[Column("hitman_victim_protected_until")]
	[NotNull]
	public long HitmanVictimProtectedUntil { get; set; }
}
