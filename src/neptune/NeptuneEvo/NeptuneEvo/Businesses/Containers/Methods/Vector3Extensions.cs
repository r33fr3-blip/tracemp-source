using System;
using GTANetworkAPI;

namespace NeptuneEvo.Businesses.Containers.Methods;

public static class Vector3Extensions
{
	public static Vector3 GetPositionOffset(this Vector3 pos, double angle, double dist)
	{
		angle *= 0.0174533;
		double y = (double)pos.Y + dist * Math.Sin(angle);
		return new Vector3((double)pos.X + dist * Math.Cos(angle), y, pos.Z);
	}
}
