using GTANetworkAPI;

namespace NeptuneEvo.Jobs.Glassblower;

public static class Config
{
	public const uint InteriorDimension = 91001u;

	public const int MinLevel = 3;

	public const int MinScoreToPass = 50;

	public const int ScoreExcellent = 76;

	public const int PayExcellent = 2500000;

	public const int PayAcceptable = 2500000;

	public const float FillTimeMinSec = 9f;

	public const float FillTimeMaxSec = 16f;

	public const int CheckpointUid = 20;

	public const int MinigameCooldownMs = 2000;

	public const float FinishMaxDist = 3.5f;

	public const string BoxProp = "bkr_prop_biker_gcase_s";

	public const int SandPerCraft = 1;

	public const int SandStockMax = 100000;

	public const int SandStockStart = 2500;

	public const int SandStockDbId = 4;

	public static readonly Vector3 EnterStreet = new Vector3(67.761444f, 179.37067f, 106.61251f);

	public const float EnterStreetHeading = 165.41333f;

	public static readonly Vector3 EnterInterior = new Vector3(1077.192f, -1974.4548f, 31.471735f);

	public const float EnterInteriorHeading = 125.00834f;

	public static readonly Vector3 NpcPos = new Vector3(1074.9923f, -1976.433f, 31.471062f);

	public const float NpcHeading = -132.78827f;

	public static readonly Vector3 WorkPoint = new Vector3(1078.977f, -1981.3934f, 31.470343f);

	public const float WorkPointHeading = 147.72612f;

	public static readonly Vector3 Sklad = new Vector3(1073.666f, -2009.2793f, 32.084866f);

	public static readonly Vector3 SandStockPos = new Vector3(74.80202f, 170.83073f, 104.588554f);

	public const float SandStockHeading = 73.45932f;

	public const int GreenZoneId = 162;

	public const float GreenZoneHeight = 25f;

	public static readonly Vector3[] GreenZoneCorners = new Vector3[4]
	{
		new Vector3(1075.723f, -1969.4679f, 31.014639f),
		new Vector3(1130.0718f, -2007.897f, 31.023355f),
		new Vector3(1108.142f, -2037.997f, 31.129076f),
		new Vector3(1054.9297f, -2000.7101f, 31.037363f)
	};
}
