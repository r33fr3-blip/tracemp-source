using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Config.Models;
using NeptuneEvo.Quests;
using Newtonsoft.Json;

namespace NeptuneEvo.Character.Models;

public class CharacterData
{
	public int UUID { get; set; } = -1;

	[JsonIgnore]
	public Vector3 SpawnPos { get; set; } = new Vector3(0f, 0f, 0f);

	public DateTime CreateDate { get; set; } = DateTime.Now;

	public string? FirstName { get; set; }

	public string? LastName { get; set; }

	public bool Gender { get; set; } = true;

	[JsonIgnore]
	public int Health { get; set; } = 100;

	[JsonIgnore]
	public int Armor { get; set; }

	public int LVL { get; set; }

	public int EXP { get; set; }

	public long Money { get; set; } = 2500L;

	public int Bank { get; set; }

	public long BankMoney { get; set; }

	public int CardType { get; set; }

	public int WorkID { get; set; }

	[JsonIgnore]
	public int ArrestTime { get; set; }

	[JsonIgnore]
	public sbyte ArrestType { get; set; }

	[JsonIgnore]
	public ArrestInfo ArrestInfo { get; set; } = new ArrestInfo();

	[JsonIgnore]
	public int DemorganTime { get; set; }

	[JsonIgnore]
	public WantedLevel? WantedLVL { get; set; }

	public int AdminLVL { get; set; }

	[JsonIgnore]
	public int AdminLVLStored { get; set; }

	[JsonIgnore]
	public string AloginPassword { get; set; } = string.Empty;

	[JsonIgnore]
	public string AdminNick { get; set; } = string.Empty;

	[JsonIgnore]
	public bool AloginPersist { get; set; }

	public int AbonimentTime { get; set; }

	public List<bool> Licenses { get; set; } = new List<bool>();

	public DateTime Unwarn { get; set; } = DateTime.Now;

	[JsonIgnore]
	public int Unmute { get; set; }

	public int Ungunban { get; set; }

	public int Warns { get; set; }

	[JsonIgnore]
	public string OnDutyName { get; set; } = string.Empty;

	[JsonIgnore]
	public int LastHourMin { get; set; }

	public int Sim { get; set; } = -1;

	[JsonIgnore]
	public List<bool> Achievements { get; set; } = new List<bool>();

	[JsonIgnore]
	public bool VoiceMuted { get; set; }

	[JsonIgnore]
	public int InsideHouseID { get; set; } = -1;

	[JsonIgnore]
	public bool InCasino { get; set; }

	[JsonIgnore]
	public int InsideGarageID { get; set; } = -1;

	[JsonIgnore]
	public int SelectGarageSlotId { get; set; } = -1;

	[JsonIgnore]
	public Vector3 ExteriorPos { get; set; } = new Vector3();

	[JsonIgnore]
	public int TuningShop { get; set; } = -1;

	[JsonIgnore]
	public bool IsAlive { get; set; }

	[JsonIgnore]
	public bool IsSpawned { get; set; }

	[JsonIgnore]
	public int InsideOrganizationID { get; set; } = -1;

	[JsonIgnore]
	public Vector3? CurPosition { get; set; }

	[JsonIgnore]
	public DemorganInfo DemorganInfo { get; set; } = new DemorganInfo();

	[JsonIgnore]
	public WarnInfo WarnInfo { get; set; } = new WarnInfo();

	public TimeInfo Time { get; set; } = new TimeInfo();

	public ulong Deaths { get; set; }

	public ulong Kills { get; set; }

	public ulong EarnedMoney { get; set; }

	public ulong EatTimes { get; set; }

	public int Hunger { get; set; } = 100;

	public int Thirst { get; set; } = 100;

	public ulong Revived { get; set; }

	public ulong Handshaked { get; set; }

	public string houseId { get; set; } = "-";

	public string houseType { get; set; } = "-";

	public string houseCash { get; set; } = "-";

	public string houseCopiesHour { get; set; } = "-";

	public string housePaid { get; set; } = "-";

	public int maxcars { get; set; }

	public string BizId { get; set; } = "-";

	public string BizCash { get; set; } = "-";

	public string BizCopiesHour { get; set; } = "-";

	public string BizPaid { get; set; } = "-";

	public string RankData { get; set; } = "";

	public string OrgRankData { get; set; } = "";

	[JsonIgnore]
	public Dictionary<int, int> JobSkills { get; set; } = new Dictionary<int, int>();

	[JsonIgnore]
	public string? RefCode { get; set; }

	[JsonIgnore]
	public bool IsInPostalStock { get; set; }

	[JsonIgnore]
	public Dictionary<string, bool> Friends { get; set; } = new Dictionary<string, bool>();

	[JsonIgnore]
	public List<QuestData> QuestsData { get; set; } = new List<QuestData>();

	[JsonIgnore]
	public ConfigData ConfigData { get; set; } = new ConfigData();

	[JsonIgnore]
	public CasesData CasesData { get; set; } = new CasesData();

	[JsonIgnore]
	public ChatData ChatData { get; set; } = new ChatData();

	[JsonIgnore]
	public int WeddingUUID { get; set; }

	public string WeddingName { get; set; } = "";

	public bool IsBannedMP { get; set; }

	public string BanMPReason { get; set; } = "";

	public bool IsBannedCrime { get; set; }

	public string BanCrimeReason { get; set; } = "";

	[JsonIgnore]
	public Dictionary<int, ComponentVariation> Clothes { get; set; } = new Dictionary<int, ComponentVariation>();

	[JsonIgnore]
	public Dictionary<int, ComponentVariation> UsedClothes { get; set; } = new Dictionary<int, ComponentVariation>();

	[JsonIgnore]
	public Dictionary<int, ComponentVariation> Accessory { get; set; } = new Dictionary<int, ComponentVariation>();

	[JsonIgnore]
	public string SelectedQuest { get; set; } = Zdobich.QuestName;

	[JsonIgnore]
	public bool IsForbesShow { get; set; }

	public bool IsLucky { get; set; }

	public int FreeLuckyWheelSpins { get; set; }

	public DateTime? LuckyWheelLastSpin { get; set; }

	public byte PremiumTier { get; set; }

	public DateTime? PremiumUntil { get; set; }

	public DateTime? PremiumPropertyGraceUntil { get; set; }

	public DateTime? PremiumLastTcHour { get; set; }

	public int PremiumDailyCaseDay { get; set; }

	public DateTime LastHairChangeTime { get; set; } = DateTime.MinValue;

	[JsonIgnore]
	public HashSet<int> ArmorSkinUnlockIds { get; set; } = new HashSet<int>();

	[JsonIgnore]
	public Dictionary<string, int> ArmorSkinEquippedByDrawableKey { get; set; } = new Dictionary<string, int>();

	public List<int> StarterPacksBought { get; set; } = new List<int>();

	public bool CamAccess { get; set; }

	public int LoginStreakDay { get; set; }

	public DateTime? LoginStreakLastDate { get; set; }

	public int DrugAddictionUses { get; set; }

	public bool DrugAddictionActive { get; set; }

	public long HitmanOrderCdUntil { get; set; }

	public long HitmanVictimProtectedUntil { get; set; }
}
