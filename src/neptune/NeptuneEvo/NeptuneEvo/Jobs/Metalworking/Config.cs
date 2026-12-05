using GTANetworkAPI;

namespace NeptuneEvo.Jobs.Metalworking;

public static class Config
{
	public const uint InteriorDimension = 91002u;

	public const int MinLevel = 5;

	public const int MinScoreToPass = 50;

	public const int ScoreExcellent = 76;

	public const int PayExcellent = 2100000;

	public const int PayAcceptable = 2100000;

	public const int CheckpointUid = 21;

	public const int MinigameCooldownMs = 2000;

	public const int MinSessionMs = 4000;

	public const float FinishMaxDist = 3.5f;

	public const string BoxProp = "bkr_prop_biker_gcase_s";

	public const int IronPerCraft = 1;

	public const int ChipsPerCraft = 2;

	public const int IronStockMax = 100000;

	public const int IronStockStart = 2500;

	public const int ChipStockMax = 100000;

	public const int ChipStockStart = 2500;

	public const int IronStockDbId = 5;

	public static readonly Vector3 EnterStreet = new Vector3(781.6653f, -1278.601f, 26.626842f);

	public const float EnterStreetHeading = 86.8207f;

	public static readonly Vector3 EnterInterior = new Vector3(894.38873f, -3245.8748f, -98.25945f);

	public const float EnterInteriorHeading = 92.6477f;

	public static readonly Vector3 NpcPos = new Vector3(875.872f, -3238.2485f, -98.0473f);

	public const float NpcHeading = -179.5187f;

	public static readonly Vector3 WorkPoint = new Vector3(835.4006f, -3244.6829f, -98.69921f);

	public const float WorkPointHeading = -177.89723f;

	public static readonly Vector3 Sklad = new Vector3(883.21906f, -3247.7573f, -98.287155f);

	public static readonly Vector3 IronStockPos = new Vector3(777.4857f, -1262.2351f, 26.390985f);

	public const float IronStockHeading = 150.26433f;

	public const int GreenZoneId = 163;

	public const float GreenZoneHeight = 25f;

	public static readonly Vector3[] GreenZoneCorners = new Vector3[9]
	{
		new Vector3(907.2751f, -3249.6497f, -97.27956f),
		new Vector3(824.5079f, -3248.2446f, -98.99126f),
		new Vector3(824.2137f, -3226.828f, -98.66706f),
		new Vector3(836.63983f, -3225.2673f, -97.83131f),
		new Vector3(841.91254f, -3230.2007f, -98.01058f),
		new Vector3(855.6246f, -3230.4375f, -98.45129f),
		new Vector3(887.3735f, -3235.1523f, -98.29323f),
		new Vector3(898.1399f, -3235.0269f, -98.29153f),
		new Vector3(900.4675f, -3243.523f, -98.156f)
	};
}
