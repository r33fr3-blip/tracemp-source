namespace NeptuneEvo.Fractions.Cctv;

public static class CctvConfig
{
	public const int MaxSlotCount = 43;

	public const int MaxActiveCameras = 20;

	public const int SetupDurationMinutes = 10;

	public const int OnSiteInstallSeconds = 120;

	public const int SabotagePartnerRadius = 15;

	public const float InstallMarkerRadius = 1.15f;

	public const float SabotageInteractRadius = 2.5f;

	public const int SabotageSectorCooldownMinutes = 30;

	public const int SabotageFailCooldownMinutes = 10;

	public const int GovInstallCooldownMinutes = 10;

	public const int WireCutRounds = 9;

	public const int WiresPerColor = 3;

	public const int WireGameSeconds = 240;

	public const int LightCycleSeconds = 3;

	public const int PowerCutSeconds = 120;

	public const int ShootWindowSeconds = 30;

	public const float AirCamHeightAboveSabotage = 4.5f;

	public const float PartnerSignalRadius = 10f;

	public const int WireCuttersDurabilityLoss = 20;

	public const int WireFailShockDamage = 15;

	public const int WireFailShockSeconds = 4;

	public const int DamagedDeathDropSeconds = 300;

	public const string WireClickSoundPath = "cloud/sound/minigames/radar/ckick.ogg";

	public const float WireClickSoundRange = 25f;

	public const int SabotageWindowStartHourMsk = 14;

	public const int SabotageWindowEndHourMsk = 1;
}
