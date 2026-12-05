using System;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.Config;
using NeptuneEvo.Core;
using NeptuneEvo.Players.Phone;
using Newtonsoft.Json;

namespace NeptuneEvo.Character.Save;

public sealed class CharacterSaveSnapshot
{
	public int Uuid { get; init; }

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string? PendingPunishmentOperationId { get; init; }

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool PendingPunishmentOverride { get; init; }

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string? PendingCustodyWriteId { get; init; }

	public string? Firstname { get; init; }

	public string? Lastname { get; init; }

	public string Pos { get; init; } = "null";

	public sbyte Gender { get; init; }

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool SkipGender { get; init; }

	public int Health { get; init; }

	public int Armor { get; init; }

	public int Lvl { get; init; }

	public int Exp { get; init; }

	public int Work { get; init; }

	public int Arrest { get; init; }

	public string? Arrestinfo { get; init; }

	public string? Wanted { get; init; }

	public int AbonimentTime { get; init; }

	public string? Licenses { get; init; }

	public DateTime Unwarn { get; init; }

	public int Unmute { get; init; }

	public int Ungunban { get; init; }

	public int Warns { get; init; }

	public string? Onduty { get; init; }

	public int Lasthour { get; init; }

	public int Demorgan { get; init; }

	public string? Achiev { get; init; }

	public int Sim { get; init; }

	public string? Demorganinfo { get; init; }

	public string? Warninfo { get; init; }

	public string Time { get; init; } = "{}";

	public ulong Deaths { get; init; }

	public ulong Kills { get; init; }

	public ulong Earnedmoney { get; init; }

	public ulong Eattimes { get; init; }

	public byte Hunger { get; init; }

	public byte Thirst { get; init; }

	public ulong Revived { get; init; }

	public ulong Handshaked { get; init; }

	public string? Jobskills { get; init; }

	public string? Refcode { get; init; }

	public int WeddingUuid { get; init; }

	public string? WeddingName { get; init; }

	public bool IsBannedMp { get; init; }

	public string? BanMpReason { get; init; }

	public bool IsBannedCrime { get; init; }

	public string? BanCrimeReason { get; init; }

	public string? MissionTask { get; init; }

	public string SelectedQuest { get; init; } = "";

	public bool IsForbesShow { get; init; }

	public bool IsLucky { get; init; }

	public int FreeLuckyWheelSpins { get; init; }

	public DateTime? LuckyWheelLastSpin { get; init; }

	public sbyte PremiumTier { get; init; }

	public DateTime? PremiumUntil { get; init; }

	public DateTime? PremiumPropertyGraceUntil { get; init; }

	public DateTime? PremiumLastTcHour { get; init; }

	public int PremiumDailyCaseDay { get; init; }

	public string? FractionTasksData { get; init; }

	public string? Hair { get; init; }

	public int Cardtype { get; init; }

	public string? StarterPacks { get; init; }

	public sbyte CamAccess { get; init; }

	public int LoginStreakDay { get; init; }

	public DateTime? LoginStreakLastDate { get; init; }

	public int DrugAddictionUses { get; init; }

	public sbyte DrugAddictionActive { get; init; }

	public long HitmanOrderCdUntil { get; init; }

	public long HitmanVictimProtectedUntil { get; init; }

	public int Bank { get; init; }

	public CustomizationSaveSnapshot Customization { get; init; } = new CustomizationSaveSnapshot();

	public string QuestsJson { get; init; } = "[]";

	public BindConfigSaveSnapshot BindConfig { get; init; } = new BindConfigSaveSnapshot();

	public ChatConfigSaveSnapshot ChatConfig { get; init; } = new ChatConfigSaveSnapshot();

	public BattlePassSaveSnapshot? BattlePass { get; init; }

	public PhoneSettingsSaveSnapshot? PhoneSettings { get; init; }
}
