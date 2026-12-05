using GTANetworkAPI;

namespace NeptuneEvo.VehicleModel;

internal static class ShopPositionsServer
{
	internal readonly struct BarberSceneExitRow
	{
		internal readonly int InteriorId;

		internal readonly float OriginX;

		internal readonly float OriginY;

		internal readonly float OriginZ;

		internal readonly float ExitX;

		internal readonly float ExitY;

		internal readonly float ExitZ;

		internal readonly float ExitHeading;

		internal BarberSceneExitRow(int interiorId, float originX, float originY, float originZ, float exitX, float exitY, float exitZ, float exitHeading)
		{
			InteriorId = interiorId;
			OriginX = originX;
			OriginY = originY;
			OriginZ = originZ;
			ExitX = exitX;
			ExitY = exitY;
			ExitZ = exitZ;
			ExitHeading = exitHeading;
		}
	}

	internal static readonly Vector3 AutoshopShowroomPosition = new Vector3(-973.6858f, -3005.5195f, 14.035086f);

	internal const float AutoshopShowroomHeadingDegrees = 60f;

	internal static readonly BarberSceneExitRow[] BarberSceneExitRows = new BarberSceneExitRow[7]
	{
		new BarberSceneExitRow(165377, -817.9705f, -184.5802f, 36.56892f, -820.53f, -186.87f, 37.57f, 120f),
		new BarberSceneExitRow(198657, 139.6911f, -1706.982f, 28.29159f, 134.51f, -1710.22f, 29.29f, 135f),
		new BarberSceneExitRow(171009, -1280.183f, -1118.613f, 5.99159f, -1285.999f, -1116.741f, 6.990001f, 85.15266f),
		new BarberSceneExitRow(199937, 1931.628f, 3733.236f, 31.84159f, 1932.889f, 3727.257f, 32.84f, 204.9009f),
		new BarberSceneExitRow(155905, 1214.553f, -474.7919f, 65.20159f, 1209.414f, -471.4875f, 66.2f, 70.25578f),
		new BarberSceneExitRow(140545, -35.2074f, -154.372f, 56.07159f, -31.44301f, -149.5598f, 57.07f, 334.9623f),
		new BarberSceneExitRow(180225, -277.3488f, 6225.342f, 30.69159f, -280.1666f, 6230.764f, 31.69f, 40.46199f)
	};
}
