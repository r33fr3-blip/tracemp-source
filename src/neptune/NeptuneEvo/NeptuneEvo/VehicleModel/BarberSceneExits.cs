using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;

namespace NeptuneEvo.VehicleModel;

public static class BarberSceneExits
{
	public static bool TryTeleportFromBusinessEntry(ExtPlayer player, Vector3 businessEnterPoint)
	{
		ShopPositionsServer.BarberSceneExitRow[] barberSceneExitRows = ShopPositionsServer.BarberSceneExitRows;
		if (barberSceneExitRows == null || barberSceneExitRows.Length == 0)
		{
			return false;
		}
		int num = -1;
		float num2 = float.MaxValue;
		for (int i = 0; i < barberSceneExitRows.Length; i++)
		{
			ShopPositionsServer.BarberSceneExitRow barberSceneExitRow = barberSceneExitRows[i];
			Vector3 right = new Vector3(barberSceneExitRow.OriginX, barberSceneExitRow.OriginY, barberSceneExitRow.OriginZ);
			float num3 = businessEnterPoint.DistanceTo(right);
			if (num3 < num2)
			{
				num2 = num3;
				num = i;
			}
		}
		if (num < 0 || num2 > 95f)
		{
			return false;
		}
		ShopPositionsServer.BarberSceneExitRow barberSceneExitRow2 = barberSceneExitRows[num];
		Vector3 position = new Vector3(barberSceneExitRow2.ExitX, barberSceneExitRow2.ExitY, barberSceneExitRow2.ExitZ);
		TeleportDetectMonitor.SetEntityPositionWithReset(player, position, skipVoiceReset: false, barberSceneExitRow2.ExitHeading);
		return true;
	}
}
