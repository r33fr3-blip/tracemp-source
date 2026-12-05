using GTANetworkAPI;

namespace NeptuneEvo.Jobs.Sawmill;

public static class Config
{
	public const uint InteriorDimension = 91005u;

	public const int MinLevel = 1;

	public const int MinScoreToPass = 50;

	public const int ScoreExcellent = 76;

	public const int PayExcellent = 1200000;

	public const int PayAcceptable = 1200000;

	public const int CheckpointUid = 25;

	public const int MinigameCooldownMs = 2000;

	public const int MinSessionMs = 8000;

	public const float FinishMaxDist = 3.5f;

	public const string BoxProp = "prop_box_ammo03a";

	public const int WoodPerCraft = 1;

	public const int WoodStockMax = 100000;

	public const int WoodStockStart = 2500;

	public const int WoodStockDbId = 6;

	public static readonly Vector3 EnterStreet = new Vector3(-565.795f, 5325.811f, 73.59285f);

	public const float EnterStreetHeading = -114.03537f;

	public static readonly Vector3 EnterInterior = new Vector3(-563.1786f, 5322.4277f, 73.59959f);

	public const float EnterInteriorHeading = -121.80467f;

	public static readonly Vector3 NpcPos = new Vector3(-555.2481f, 5329.5117f, 73.5997f);

	public const float NpcHeading = 160.4515f;

	public static readonly Vector3 WorkPoint = new Vector3(-550.5834f, 5327.419f, 73.599594f);

	public const float WorkPointHeading = -21.771978f;

	public static readonly Vector3 GrabWood = new Vector3(-549.5241f, 5359.6426f, 72.17341f);

	public static readonly Vector3 WoodStockPos = new Vector3(-511.78445f, 5243.364f, 80.30409f);

	public const float WoodStockHeading = -143.78906f;

	public const int GreenZoneId = 165;

	public const float GreenZoneHeight = 25f;

	public static readonly Vector3[] GreenZoneCorners = new Vector3[4]
	{
		new Vector3(-551.37665f, 5376.3003f, 70.43908f),
		new Vector3(-586.8413f, 5280.2314f, 70.26746f),
		new Vector3(-521.61847f, 5250.3975f, 79.60289f),
		new Vector3(-499.11423f, 5327.3257f, 80.23418f)
	};
}
