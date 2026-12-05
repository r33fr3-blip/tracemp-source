using GTANetworkAPI;

namespace NeptuneEvo.Core.Demorgan;

public static class DemorganConfig
{
	public const uint Dimension = 1337u;

	public const float KupolRadius = 65f;

	public const int WorkReduceSeconds = 15;

	public const int GreenZoneId = 170;

	public const float GreenZoneHeight = 40f;

	public static readonly Vector3 KupolMiddle = new Vector3(1779.1873f, 2584.3242f, 45.798565f);

	public const float KupolHeading = -172.07599f;

	public static readonly Vector3[] GreenZoneCorners = new Vector3[4]
	{
		new Vector3(1792.0806f, 2623.1982f, 45.56507f),
		new Vector3(1793.3787f, 2535.2312f, 45.563465f),
		new Vector3(1624.488f, 2565.2817f, 45.521515f),
		new Vector3(1629.9501f, 2626.6611f, 45.548943f)
	};

	public static readonly (Vector3 Pos, float Heading)[] WorkPoints = new (Vector3, float)[15]
	{
		(new Vector3(1790.4103f, 2578.1384f, 45.798584f), -88.93408f),
		(new Vector3(1790.4775f, 2582.038f, 45.798573f), -90.756096f),
		(new Vector3(1790.4202f, 2585.988f, 45.798573f), -100.81723f),
		(new Vector3(1768.3484f, 2585.8228f, 45.798588f), 88.94066f),
		(new Vector3(1768.3522f, 2581.7808f, 45.798588f), 88.1557f),
		(new Vector3(1768.3447f, 2577.8083f, 45.798588f), 92.321106f),
		(new Vector3(1768.3442f, 2573.7866f, 45.798584f), 89.3188f),
		(new Vector3(1786.0149f, 2568.1543f, 50.55013f), 174.9588f),
		(new Vector3(1782.082f, 2568.159f, 50.550182f), -179.75935f),
		(new Vector3(1778.2123f, 2568.1604f, 50.550133f), 178.34499f),
		(new Vector3(1774.2362f, 2568.1611f, 50.550144f), 174.07071f),
		(new Vector3(1768.8224f, 2573.7888f, 50.55017f), 90.3444f),
		(new Vector3(1768.8158f, 2577.7212f, 50.55017f), 89.1813f),
		(new Vector3(1768.8202f, 2581.6887f, 50.550175f), 83.824135f),
		(new Vector3(1768.8234f, 2585.6448f, 50.550167f), 137.98584f)
	};

	public static bool IsOutsideKupol(Vector3 pos)
	{
		float num = pos.X - KupolMiddle.X;
		float num2 = pos.Y - KupolMiddle.Y;
		return num * num + num2 * num2 > 4225f;
	}

	public static int ClampWorkReduce(int demorganTime)
	{
		if (demorganTime <= 15)
		{
			return 0;
		}
		return demorganTime - 15;
	}
}
