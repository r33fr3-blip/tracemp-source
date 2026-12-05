namespace Redage.SDK.Models;

public class ServerSettings
{
	public string ServerName = "";

	public byte ServerId = 1;

	public int MoneyMultiplier = 1000;

	public int ExpMultiplier = 1;

	public bool IsBusinessTax = true;

	public bool IsHouseTax = true;

	public int MinAdminLvlReport = 1;

	public int MinVoteLvl = 5;

	public long EventRewardLimit = 10000000000L;

	public int CaptureNextTimeMinutes = 5;

	public int NumberWinners = 3;

	public int MaxGameSlots = 1350;

	public string SiteUrl = "https://mail.trace-rp.com/";

	public string TraceApiToken = "abcadc6c-4d4f-4a50-84ef-5a283a2fd975";

	public string DiscordAlertWebhookUrl = "";

	public bool IsEmailConfirmed;

	public int BonusCodeLvl;

	public bool IsJobTinder = true;

	public bool IsCheckOnlineLogin = true;

	public int DeviceLockMode = 1;

	public int DeviceUidRequireSigned;

	public int DeviceWaitAttempts = 5;

	public int DeviceWaitStepMs = 3000;

	public int DeviceRecheckMinutes = 5;

	public int DeviceSerialNoneHardCount = 3;

	public int TaskQueueMaxInFlight = 32;

	public int MainThreadWarningMs = 100;

	public int MainThreadCriticalMs = 250;

	public bool MainThreadLogEnabled = true;

	public bool MainThreadWatchdogEnabled = true;

	public int MainThreadWatchdogIntervalMs = 1000;

	public int MainThreadFreezeThresholdMs = 5000;

	public int MainThreadFreezeConfirmCount = 3;

	public int MainThreadWatchdogAlertCooldownMs = 60000;

	public int MainThreadBudgetMs = 8;

	public int MainThreadMaxCallbacks = 64;

	public int MainThreadCriticalSoftLimit = 2048;

	public int MainThreadCriticalHardLimit = 4096;

	public int MainThreadRecoveryBudgetMs = 32;

	public int MainThreadRecoveryMaxCallbacks = 256;

	public bool EventWireLogEnabled;

	public bool IsCheckCmdGov;

	public bool IsDeleteProp = true;

	public bool IsCreateProp = true;

	public int HitmanRewardAmount = 75000000;

	public int HitmanMissionMinutes = 15;

	public int HitmanOrderCooldownMinutes = 15;

	public int HitmanDailyMatsReward = 20000;

	public string EventPackKeyHex = "";

	public int SupplyParticipantLimit;

	public int SupplyGovParticipantLimit = 100;

	public int SupplyCrimeParticipantLimit = 85;

	public bool SupplyRkEnabled;

	public int SupplyRkLimit = 2;

	public int FortMinimumRaidParticipants = 10;

	public int AirDropParticipantLimit = 100;

	public int[] AirDropRejoinHours = new int[4] { 0, 4, 8, 12 };

	public int AirDropFallingSeconds = 300;

	public int AirDropAutoOpeningSeconds = 600;

	public int AirDropActivationSeconds = 300;

	public int AirDropOuterShrinkingSeconds = 300;

	public int AirDropShrinkingSeconds = 600;

	public int AirDropPersonalRewardChance = 10;

	public int AirDropRewardMinRolls = 6;

	public int AirDropRewardMaxRolls = 10;
}
