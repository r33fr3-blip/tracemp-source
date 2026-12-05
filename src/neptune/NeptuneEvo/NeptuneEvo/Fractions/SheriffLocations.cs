using GTANetworkAPI;

namespace NeptuneEvo.Fractions;

internal static class SheriffLocations
{
	public static readonly (Vector3 Position, Vector3 Rotation) Gps = (Position: new Vector3(1854.9302f, 3685.306f, 34.08571f), Rotation: new Vector3(0f, 0f, 122.37847f));

	public static readonly (Vector3 Position, Vector3 Rotation) Reception = (Position: new Vector3(1854.3499f, 3690.5679f, 33.882557f), Rotation: new Vector3(0f, 0f, -149.59312f));

	public static readonly (Vector3 Position, Vector3 Rotation) Guns = (Position: new Vector3(1865.7792f, 3695.4014f, 29.37778f), Rotation: new Vector3(0f, 0f, 43.516552f));

	public static readonly (Vector3 Position, Vector3 Rotation) Duty = (Position: new Vector3(1861.4791f, 3701.156f, 29.377419f), Rotation: new Vector3(0f, 0f, -59.753345f));

	public static readonly (Vector3 Position, Vector3 Rotation) SpecialCloakroom = (Position: new Vector3(1863.7451f, 3701.7605f, 29.377436f), Rotation: new Vector3(0f, 0f, 31.117752f));

	public static readonly (Vector3 Position, Vector3 Rotation) Spawn = (Position: new Vector3(1858.954f, 3689.8953f, 29.399029f), Rotation: new Vector3(0f, 0f, -63.07077f));

	public static readonly (Vector3 Position, Vector3 Rotation) DutyNpc = (Position: new Vector3(1857.3088f, 3690.2373f, 33.882545f), Rotation: new Vector3(0f, 0f, -154.38306f));

	public static readonly (Vector3 Position, Vector3 Rotation) PrisonExit = (Position: new Vector3(1882.1919f, 3698.852f, 33.565395f), Rotation: new Vector3(0f, 0f, 129.29407f));

	public static readonly (Vector3 Position, Vector3 Rotation) Arrest = (Position: new Vector3(1888.0795f, 3686.708f, 28.935625f), Rotation: new Vector3(0f, 0f, 25.83508f));

	public static readonly (Vector3 Position, Vector3 Rotation) GarageEnter = (Position: new Vector3(1879.3116f, 3722.419f, 32.94582f), Rotation: new Vector3(0f, 0f, 22.431705f));

	public static readonly (Vector3 Position, Vector3 Rotation) MatsUnload = (Position: new Vector3(1881.2383f, 3730.2266f, 32.740112f), Rotation: new Vector3(0f, 0f, 36.108215f));

	public static readonly (Vector3 Position, Vector3 Rotation) VehicleRepair = (Position: new Vector3(1871.5522f, 3718.5168f, 33.081905f), Rotation: new Vector3(0f, 0f, -59.50698f));

	public static readonly (Vector3 Position, Vector3 Rotation) GaragePlayerExit = (Position: new Vector3(1894.3016f, 3700.843f, 33.5585f), Rotation: new Vector3(0f, 0f, -60.349224f));

	public static readonly (Vector3 Position, Vector3 Rotation) GarageVehicleExit = (Position: new Vector3(1878.9049f, 3723.8438f, 32.932587f), Rotation: new Vector3(0f, 0f, 28.178476f));

	public static readonly (Vector3 Position, Vector3 Rotation)[] Cells = new (Vector3, Vector3)[10]
	{
		(new Vector3(1878.5663f, 3693.5137f, 28.926884f), new Vector3(0f, 0f, -56.292683f)),
		(new Vector3(1876.4517f, 3697.698f, 28.926851f), new Vector3(0f, 0f, -64.084915f)),
		(new Vector3(1891.7339f, 3689.9478f, 28.926882f), new Vector3(0f, 0f, 120.32155f)),
		(new Vector3(1894.0481f, 3685.9802f, 28.926884f), new Vector3(0f, 0f, 125.816216f)),
		(new Vector3(1885.7172f, 3681.2493f, 28.920103f), new Vector3(0f, 0f, -58.017292f)),
		(new Vector3(1883.9117f, 3685.3972f, 28.933228f), new Vector3(0f, 0f, -58.372513f)),
		(new Vector3(1886.1074f, 3699.28f, 29.381765f), new Vector3(0f, 0f, -56.080685f)),
		(new Vector3(1883.5326f, 3703.2954f, 29.377502f), new Vector3(0f, 0f, -60.95083f)),
		(new Vector3(1891.5001f, 3707.6138f, 29.371796f), new Vector3(0f, 0f, 119.85745f)),
		(new Vector3(1893.7137f, 3703.5427f, 29.372446f), new Vector3(0f, 0f, 120.636665f))
	};
}
