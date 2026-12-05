using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.Containers.Classes;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Animations.Classes;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Players.Popup.Models;
using NeptuneEvo.Table.Tasks.Models;

namespace NeptuneEvo.Players.Models;

public class SessionData
{
	private int _connectInitializationStarted;

	private CancellationTokenSource? _lifecycleCts;

	private bool supplyPassive;

	public bool IsWarMarker;

	public TableTaskPlayerData[]? TasksData;

	public readonly object InventoryLock = new object();

	public int Value { get; set; } = -1;

	public uint Dimension { get; set; }

	public string Name { get; set; } = "";

	public bool IsSession { get; set; }

	public bool IsSessionOneTime { get; set; }

	public AuntificationData AuntificationData { get; set; } = new AuntificationData();

	public string? RecoveryCode { get; set; }

	public DateTime RecoveryCodeUntil { get; set; }

	public bool RecoveryAwaitingPassword { get; set; }

	public string? TotpRecoverChallengeId { get; set; }

	public DateTime TotpRecoverUntil { get; set; }

	public AuthEmailChallengeState? AuthChallenge { get; set; }

	public bool EmailOwnershipProvenThisLogin { get; set; }

	public bool PendingScBindAction { get; set; }

	public bool PendingDeviceTrustAction { get; set; }

	public bool PendingScRebindAction { get; set; }

	public bool AuthCodeAutoSentThisGate { get; set; }

	public bool DeviceHwidSoftWarnThisLogin { get; set; }

	public bool RecoveryPendingScRebind { get; set; }

	public long RecoveryRebindAccountId { get; set; }

	public EmailFixResumeKind EmailFixResume { get; set; }

	public string? EmailFixCode { get; set; }

	public DateTime EmailFixUntil { get; set; }

	public string? EmailFixPending { get; set; }

	public bool SkipEmailFixThisLogin { get; set; }

	public bool EmailFixDeferredThisLogin { get; set; }

	public bool EmailHealthNotifySent { get; set; }

	public bool TotpVerifiedThisLogin { get; set; }

	public bool IsConnect { get; set; } = true;

	public bool LoggedIn { get; set; }

	internal bool ConnectLoginUiReady { get; set; }

	internal ConnectFlow? ConnectFlow { get; set; }

	public int SessionGeneration { get; private set; }

	public CancellationToken LifecycleToken => _lifecycleCts?.Token ?? CancellationToken.None;

	public long EconomySessionId { get; set; }

	public long DisconnectSaveSessionId { get; internal set; }

	public long DisconnectSaveAccountId { get; internal set; }

	public int CashTransferTicket { get; set; }

	public string? CashTransferOpKey { get; set; }

	public long CashTransferAmount { get; set; }

	public int CashTransferToUuid { get; set; }

	public WorkData WorkData { get; set; } = new WorkData();

	public AdminData AdminData { get; set; } = new AdminData();

	public SellItemData SellItemData { get; set; } = new SellItemData();

	public string? PendingConfirmCallback { get; set; }

	public string? PendingInputCallback { get; set; }

	public DateTime LastCombatAt { get; set; } = DateTime.MinValue;

	public string? oldPlayerStats { get; set; }

	public string? oldForbesPanel { get; set; }

	public bool settingsInitSent { get; set; }

	public bool LookingStats { get; set; }

	public VoiceData VoiceData { get; set; } = new VoiceData();

	public TimingsData TimingsData { get; set; } = new TimingsData();

	public TicketsData TicketsData { get; set; } = new TicketsData();

	public SpankResistData SpankResistData { get; set; } = new SpankResistData();

	public AlkoResistData AlkoResistData { get; set; } = new AlkoResistData();

	public CocaineEffectData CocaineEffectData { get; set; } = new CocaineEffectData();

	public DamageResistBuffData DamageResistBuff { get; set; } = new DamageResistBuffData();

	public DrugWithdrawalData DrugWithdrawalData { get; set; } = new DrugWithdrawalData();

	public CuffedData CuffedData { get; set; } = new CuffedData();

	public TimersData TimersData { get; set; } = new TimersData();

	public RequestData RequestData { get; set; } = new RequestData();

	public DeliveryData DeliveryData { get; set; } = new DeliveryData();

	public HitmanData HitmanData { get; set; } = new HitmanData();

	public DeathData DeathData { get; set; } = new DeathData();

	public InviteData InviteData { get; set; } = new InviteData();

	public DiceData DiceData { get; set; } = new DiceData();

	public DSchoolData DSchoolData { get; set; } = new DSchoolData();

	public SelectData SelectData { get; set; } = new SelectData();

	public CreatorData CreatorData { get; set; } = new CreatorData();

	public HotelData HotelData { get; set; } = new HotelData();

	public HouseData HouseData { get; set; } = new HouseData();

	public ATMData ATMData { get; set; } = new ATMData();

	public int BankInteractionIndex { get; set; } = -1;

	public OrderData OrderData { get; set; } = new OrderData();

	public TaxiData TaxiData { get; set; } = new TaxiData();

	public List<uint> Attachments { get; set; } = new List<uint>();

	public WeaponData LastActive { get; set; } = new WeaponData();

	public AnimationPlayerData AnimationData { get; set; } = new AnimationPlayerData();

	public AntiKill KillData { get; set; } = new AntiKill();

	public string RealSocialClub { get; set; } = "NONE";

	public string? SocialClubName { get; set; }

	public string RealHWID { get; set; } = "NONE";

	public string DeviceUid { get; set; } = "";

	public string DeviceUidLegacy { get; set; } = "";

	public string DeviceUidAlt { get; set; } = "";

	public string DeviceNonce { get; set; } = "";

	public string DeviceIssuedUid { get; set; } = "";

	public string FpHash { get; set; } = "";

	public string FpEnvHash { get; set; } = "";

	public string FpRaw { get; set; } = "";

	public bool DeviceReceived { get; set; }

	public bool DeviceTrusted { get; set; }

	public DateTime LastSerialCheckAt { get; set; } = DateTime.MinValue;

	public DateTime LastDeviceRecheckAt { get; set; } = DateTime.MinValue;

	public DateTime DeviceRecheckPendingAt { get; set; } = DateTime.MinValue;

	public int DeviceRecheckMisses { get; set; }

	public int DeviceRequestAttempts { get; set; }

	public int SerialNoneCount { get; set; }

	public string? Address { get; set; }

	public int InsideSafeZone { get; set; } = -1;

	public bool IsSafeZone { get; set; }

	public bool IsSupplyParticipant { get; set; }

	public bool IsSupplyEventPassive => supplyPassive;

	public bool IsFortParticipant { get; set; }

	public bool IsFortPassive { get; set; }

	public bool IsSupplyPassive
	{
		get
		{
			if (!supplyPassive)
			{
				return IsFortPassive;
			}
			return true;
		}
		set
		{
			supplyPassive = value;
		}
	}

	public int InsideSniperSafeZone { get; set; } = -1;

	public int InsideRedZone { get; set; } = -1;

	public bool AccBanned { get; set; }

	public bool InCpMode { get; set; }

	public int InArrestArea { get; set; } = -1;

	public bool IsHicjacking { get; set; }

	public ExtVehicle? HijackingVehicle { get; set; }

	public CraftToolService.CargoLockAttempt? CargoLockAttempt { get; set; }

	public long CraftRadarUntilTick { get; set; }

	public int SitPos { get; set; } = -1;

	public int BizID { get; set; } = -1;

	public int TempBizID { get; set; } = -1;

	public bool CarroomSessionOpen { get; set; }

	public HashSet<string>? CarroomAllowedVehicles { get; set; }

	public int TempSafeID { get; set; } = -1;

	public int CurrentStage { get; set; } = -1;

	public int OnMafiaID { get; set; } = -1;

	public int OnBikerID { get; set; } = -1;

	public int OnFracStock { get; set; }

	public int GarageID { get; set; } = -1;

	public int HouseID { get; set; } = -1;

	public List<int> SyncedGarageMarkerHouseIds { get; set; } = new List<int>();

	public ExtPlayer? Following { get; set; }

	public ExtPlayer? Follower { get; set; }

	public bool AntiAnimDown { get; set; }

	public int TimedUseAnimGeneration { get; set; }

	public Action? TimedUseAnimCancel { get; set; }

	public Action<string, bool>? TimedUseAnimReady { get; set; }

	public DateTime TaserStunUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime AirHornStunnedUntilUtc { get; set; } = DateTime.MinValue;

	public int AirHornStunnedUuid { get; set; }

	public int AirHornStunnedDeathEpoch { get; set; }

	public int AirHornStunnedGeneration { get; set; }

	public ExtPlayer? DicePlayingWith { get; set; }

	public int DiceMoney { get; set; }

	public int SMSNum { get; set; } = -1;

	public bool ToResetAnimPhone { get; set; }

	public DateTime? LastSelfReanimationTime { get; set; }

	public bool MedicalUsePending { get; set; }

	public bool ConsumableUsePending { get; set; }

	public int ConsumableUseRevision { get; set; }

	public DateTime SignoraPicUntilUtc { get; set; } = DateTime.MinValue;

	public DateTime StylingUntil { get; set; } = DateTime.MinValue;

	public DateTime IdentityCreamUntil { get; set; } = DateTime.MinValue;

	public int MedicalUseRevision { get; set; }

	public DateTime HealingStimulatorUntil { get; set; } = DateTime.MinValue;

	public DateTime RecoveryCapsulesUntil { get; set; } = DateTime.MinValue;

	public DateTime LastHairChangeTime { get; set; } = DateTime.MinValue;

	public ExtVehicle? VehicleMats { get; set; }

	public bool Phone { get; set; }

	public bool HeadPocket { get; set; }

	public bool HandsUp { get; set; }

	public int SuperSecretData { get; set; } = -1;

	public string? EventToken { get; set; }

	public DateTime LastEventTokenReissueMsk { get; set; } = DateTime.MinValue;

	public string? EventWireSalt { get; set; }

	public string? EventWireSaltPending { get; set; }

	public byte[]? EventPayloadKey { get; set; }

	public EventPayloadC2sNonceWindow EventPayloadC2sNonceWindow { get; set; } = new EventPayloadC2sNonceWindow();

	public bool EventPackUnwrapped { get; set; }

	public Dictionary<string, string>? EventSessionToBaseWire { get; set; }

	public bool PayloadSealRequired { get; set; }

	public bool EventWireOutboundBlocked { get; set; }

	public bool EventsRejected { get; set; }

	public object[]? PendingToslotsArgs { get; set; }

	public Vector3? SpawnTargetXy { get; set; }

	public float SpawnZHint { get; set; }

	public uint SpawnTargetDimension { get; set; }

	public string UserSelectedSpawnId { get; set; } = "last";

	public SpawnSourceKind SpawnSourceKind { get; set; }

	public SpawnOutcome SpawnOutcome { get; set; }

	public bool SpawnPersistAllowed { get; set; }

	public DateTime SpawnClientReadyAt { get; set; } = DateTime.MinValue;

	public string ClientSessionId { get; set; } = "";

	public DateTime LastClientHeartbeatAt { get; set; } = DateTime.MinValue;

	public DateTime LastClientStallAt { get; set; } = DateTime.MinValue;

	public Vector3? LastVerifiedWorldPosition { get; set; }

	public DateTime LastVerifiedWorldPositionAt { get; set; } = DateTime.MinValue;

	public int VerifiedWorldStableStreak { get; set; }

	public DateTime LastVoidRescueAt { get; set; } = DateTime.MinValue;

	public int MetroDestinationStationId { get; set; } = -1;

	public string? CarSellGov { get; set; }

	public CarSellGovKind CarSellGovKind { get; set; }

	public string? CarLombardSell { get; set; }

	public int LombardBuybackId { get; set; } = -1;

	public string? TempCar { get; set; }

	public bool AdminSkin { get; set; }

	public bool AdminDuty { get; set; }

	public int AdminDutyLogId { get; set; }

	public DateTime AdminDutyStarted { get; set; } = DateTime.MinValue;

	public int AdminDutyActiveMinutes { get; set; }

	public ItemStruct ActiveWeap { get; set; } = new ItemStruct("", -1, null);

	public DateTime LastChangeWeapAt { get; set; } = DateTime.MinValue;

	public int WeaponEquipGen { get; set; }

	public int LastActiveWeap { get; set; }

	public string? LastWeaponAttachmentsJson { get; set; }

	public Dictionary<int, int> SavedWeaponClipAmmo { get; set; } = new Dictionary<int, int>();

	public int CraftingFractionId { get; set; }

	public DateTime LastWeaponReloadAt { get; set; } = DateTime.MinValue;

	public DateTime WeaponReloadUntil { get; set; } = DateTime.MinValue;

	public ExtVehicle? TestDriveVehicle { get; set; }

	public byte CaseWin { get; set; } = byte.MaxValue;

	public byte CaseItemWin { get; set; } = byte.MaxValue;

	public bool LastCoverState { get; set; }

	public ExtVehicle? AttachToVehicle { get; set; }

	public List<string> Muted { get; set; } = new List<string>();

	public bool TrunkTakeAllowed { get; set; }

	public DateTime TrunkTakeAllowedTime { get; set; } = DateTime.MinValue;

	public string? IsCasinoGame { get; set; }

	public bool HorseSeatActive { get; set; }

	public bool isDeaf { get; set; }

	public bool Punishments { get; set; }

	public DateTime StreetRaceTime { get; set; } = DateTime.Now;

	public int ArmorHealth { get; set; } = -1;

	public int ArmorItemSqlId { get; set; }

	public TradePropertyData? TradePropertyData { get; set; }

	public List<RouletteData> RouletteData { get; set; } = new List<RouletteData>();

	public ChangeAutoNumber? ChangeAutoNumber { get; set; }

	public int SappeData { get; set; } = -1;

	public string? AnimationUse { get; set; }

	public KilledData KilledData { get; set; } = new KilledData();

	public ItemsTrade? ItemsTrade { get; set; }

	public RentData? RentData { get; set; }

	public int WalkieTalkieFrequency { get; set; } = -99;

	public bool IsRadioOn { get; set; }

	public bool IsInLabelActionShape { get; set; }

	public bool IsPressedDangerButton { get; set; }

	public int AcceptedDangerCall { get; set; } = -1;

	public AfkData AfkData { get; set; } = new AfkData();

	public string? TempNewRefCode { get; set; }

	public bool IsAirDropHacking { get; set; }

	public DateTime AirDropHackStartedAt { get; set; } = DateTime.MinValue;

	public DateTime AirDropDimensionCdUntil { get; set; } = DateTime.MinValue;

	public Vector3? PositionCaptureOrBizwar { get; set; }

	public byte UsedTPOnCaptureOrBizwar { get; set; }

	public bool IsInAirDropZone { get; set; }

	public uint AirDropLeftEventId { get; set; }

	public int CurrentBankTransferSumAccBankInfo { get; set; }

	public int CurrentBankTransferBankInfo { get; set; }

	public long CurrentBankTransferSum { get; set; }

	public long PendingTransferCommission { get; set; }

	public int PendingTransferChannel { get; set; }

	public int PendingTransferAtmIndex { get; set; } = -1;

	public byte IsCalledGovMember { get; set; }

	public bool WasOnStartCapture { get; set; }

	public int IsInBoomboxShape { get; set; } = -1;

	public string? InventoryOtherLocationName { get; set; }

	public int InventoryOtherMaxSlots { get; set; }

	public DateTime TaynikiInventoryGraceUntil { get; set; } = DateTime.MinValue;

	public InventoryTentData? InventoryTentData { get; set; }

	public int TentIndex { get; set; } = -1;

	public ExtPed? MyPed { get; set; }

	public ExtPlayer? CarryPlayer { get; set; }

	public DateTime CarryPlayerTime { get; set; } = DateTime.Now;

	public WeddingData? WeddingData { get; set; }

	public int InAirsoftLobby { get; set; } = -1;

	public bool AirsoftEntryPending { get; set; }

	public bool MafiaEntryPending { get; set; }

	public int InMafiaLobby { get; set; } = -1;

	public int InTanksLobby { get; set; } = -1;

	public DateTime LastPointTime { get; set; } = DateTime.Now;

	public int ActiveIndex { get; set; } = -1;

	public bool IsOrgTableActive { get; set; }

	public bool IsOrgStockActive { get; set; }

	public SapperGameState? SapperGameState { get; set; }

	public bool SapperBetPending { get; set; }

	public ExtPed? SelectPed { get; set; }

	public string? DelObjects { get; set; }

	public int SelectUUID { get; set; }

	public CharacterData? ArmorSkinSelectPreview { get; set; }

	public Dictionary<int, Dictionary<int, ComponentVariation>> Clothes { get; set; } = new Dictionary<int, Dictionary<int, ComponentVariation>>();

	public Dictionary<int, Dictionary<int, ComponentVariation>> Accessory { get; set; } = new Dictionary<int, Dictionary<int, ComponentVariation>>();

	public TempEditableClothingData TempClothingData { get; set; } = new TempEditableClothingData();

	public long LastCashOperationSum { get; set; }

	public long LastBankOperationSum { get; set; }

	public long LastSellOperationSum { get; set; }

	public ExtVehicle? TicketVehicle { get; set; }

	public int TicketCost { get; set; }

	public DateTime TicketAntiFlood { get; set; } = DateTime.Now;

	public bool IsTicketRender { get; set; }

	public bool IsInitMission { get; set; }

	public PopupData PopupData { get; set; } = new PopupData();

	public bool HitPoint { get; set; }

	public bool HitmarkerSound { get; set; } = true;

	public int Pledge { get; set; }

	public WarData WarData { get; set; } = new WarData();

	public TableTaskData TableTaskData { get; set; } = new TableTaskData();

	public Container? CurrentContainer { get; set; }

	public CrewSessionData CrewSession { get; set; } = new CrewSessionData();

	public string? LastCacheItemData { get; set; }

	public Dictionary<string, DateTime> OperationLocks { get; set; } = new Dictionary<string, DateTime>();

	public DateTime LastEventCoinOperation { get; set; } = DateTime.MinValue;

	public DateTime LastShootTime { get; set; } = DateTime.MinValue;

	public int LastShotWeaponHash { get; set; }

	public bool IsLoadCharacterInProgress { get; set; }

	public DateTime LoadCharacterStartedAt { get; set; }

	public DateTime? PendingIpBanUntil { get; set; }

	public int? PendingIpBanSourceBannedId { get; set; }

	public Vector3? TeleportWatchLastPos { get; set; }

	public DateTime TeleportWatchLastMsk { get; set; }

	public uint TeleportWatchLastDimension { get; set; }

	public bool TeleportWatchHasSample { get; set; }

	public int TeleportWatchGraceTicks { get; set; } = 40;

	public bool TeleportWatchWasUnderVoid { get; set; }

	public DateTime TeleportWatchSpawnGraceUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime TeleportDetectSilenceUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime TeleportDetectUiSilenceUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime TeleportLegitUntilMsk { get; set; } = DateTime.MinValue;

	public bool TeleportWatchWasInVehicle { get; set; }

	public long LastProcessedMinuteBucket { get; set; } = -1L;

	public int MetroBoardingStationId { get; set; } = -1;

	public int VehicleWatchGraceTicks { get; set; }

	public List<DateTime> VehicleSlapperStrikeTimes { get; set; } = new List<DateTime>();

	public DateTime VehicleSlapperKickCooldownUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime VehicleSlapperDetectSilenceUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime VehicleSlapperServerClusterSuspectUntilMsk { get; set; } = DateTime.MinValue;

	public int VehicleSlapperLastAttributedVictimId { get; set; } = -1;

	public int VehicleSlapperRepeatAttributionStreak { get; set; }

	public DateTime VehicleSlapperLastAttributionMsk { get; set; } = DateTime.MinValue;

	public DateTime VoiceReloadCooldownUntilMsk { get; set; } = DateTime.MinValue;

	public DateTime VoiceProximityTpGraceUntilMsk { get; set; } = DateTime.MinValue;

	public string? TotpEnrollSecret { get; set; }

	public DateTime TotpEnrollUntilUtc { get; set; } = DateTime.MinValue;

	internal bool TryBeginConnectInitialization()
	{
		return Interlocked.CompareExchange(ref _connectInitializationStarted, 1, 0) == 0;
	}

	public void BeginLifecycleGeneration()
	{
		CancellationTokenSource value = new CancellationTokenSource();
		CancellationTokenSource cancellationTokenSource = Interlocked.Exchange(ref _lifecycleCts, value);
		SessionGeneration++;
		try
		{
			cancellationTokenSource?.Cancel();
		}
		catch
		{
		}
	}

	public void CancelLifecycle()
	{
		try
		{
			_lifecycleCts?.Cancel();
		}
		catch
		{
		}
	}
}
