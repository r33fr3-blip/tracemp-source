using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;

namespace NeptuneEvo.VehicleModel;

public static class AutoshopShowroomPositions
{
	public static Vector3 Position { get; private set; }

	public static float HeadingDegrees { get; private set; }

	static AutoshopShowroomPositions()
	{
		Position = ShopPositionsServer.AutoshopShowroomPosition;
		HeadingDegrees = 60f;
	}

	public static void SyncPlayerToShowroom(ExtPlayer player)
	{
		if (!(player == null) && player.Exists)
		{
			TeleportDetectMonitor.SetEntityPositionWithReset(player, Position, skipVoiceReset: false, HeadingDegrees);
		}
	}
}
