using GTANetworkAPI;

namespace NeptuneEvo.Jobs.ChipRepair;

public static class Config
{
	public const uint InteriorDimension = 91003u;

	public const int MinLevel = 10;

	public const int CheckpointUid = 22;

	public const int MinigameCooldownMs = 2000;

	public const int MinSessionMs = 8000;

	public const float FinishMaxDist = 3.5f;

	public const int Pay1Chip = 2800000;

	public const int Pay2Chip = 4200000;

	public const int Pay3Chip = 5600000;

	public const int ChipStockDbId = 7;

	public const int ChipStockMax = 100000;

	public const int ChipStockStart = 2500;

	public static readonly Vector3 ChipStockPos = new Vector3(-105.97874f, -2512.1958f, 5.345349f);

	public const float ChipStockHeading = 64.97382f;

	public static readonly Vector3 EnterStreet = new Vector3(-126.93316f, -2530.3252f, 6.095711f);

	public const float EnterStreetHeading = 49.5097f;

	public static readonly Vector3 EnterInterior = new Vector3(1138.223f, -3198.8616f, -39.66568f);

	public const float EnterInteriorHeading = 66.06245f;

	public static readonly Vector3 NpcPos = new Vector3(1132.4501f, -3199.027f, -39.665726f);

	public const float NpcHeading = -2.7784252f;

	public static readonly Vector3[] WorkPoints = new Vector3[4]
	{
		new Vector3(1120.7251f, -3197.7888f, -40.393444f),
		new Vector3(1118.3527f, -3196.6633f, -40.39761f),
		new Vector3(1129.9269f, -3194.2275f, -40.397022f),
		new Vector3(1134.7477f, -3194.223f, -40.39698f)
	};

	public static readonly float[] WorkHeadings = new float[4] { 150.79143f, 164.8461f, -21.806362f, 6.6524534f };

	public const int GreenZoneId = 164;

	public const float GreenZoneHeight = 25f;

	public static readonly Vector3[] GreenZoneCorners = new Vector3[4]
	{
		new Vector3(1113.5864f, -3199.4202f, -38.7802f),
		new Vector3(1113.7593f, -3192.661f, -40.39066f),
		new Vector3(1141.7384f, -3192.6804f, -40.38745f),
		new Vector3(1141.8312f, -3199.5356f, -40.38732f)
	};
}
