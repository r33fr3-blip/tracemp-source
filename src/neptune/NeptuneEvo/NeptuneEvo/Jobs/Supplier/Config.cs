using GTANetworkAPI;
using NeptuneEvo.Jobs.ChipRepair;
using NeptuneEvo.Jobs.Metalworking;

namespace NeptuneEvo.Jobs.Supplier;

public static class Config
{
	public const int CyclePay = 25000000;

	public const int LoadAmount = 250;

	public const int MinLevel = 1;

	public const int CheckpointUid = 26;

	public static readonly Vector3 PostaVkaPos = new Vector3(120.78116f, -3092.7048f, 6.009814f);

	public const float PostaVkaHeading = -94.33708f;

	public static Vector3 LoadPoint => NeptuneEvo.Jobs.Metalworking.Config.IronStockPos;

	public static Vector3 UnloadPoint => NeptuneEvo.Jobs.ChipRepair.Config.ChipStockPos;
}
