using System.Runtime.InteropServices;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class Marker : Clean, IMarker
{
	public GTANetworkAPI.Marker CreateMarker(uint markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateMarker");
			return null;
		}
		ushort id = Rage.CreateMarker(markerType, pos.X, pos.Y, pos.Z, rot.X, rot.Y, rot.Z, dir.X, dir.Y, dir.Z, scale, color.ToInt32(), dimension);
		return Entities.Markers.GetAt(id);
	}

	public GTANetworkAPI.Marker CreateMarker(int markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		return CreateMarker((uint)markerType, pos, dir, rot, scale, color, bobUpAndDown, dimension);
	}

	public GTANetworkAPI.Marker CreateMarker(MarkerType markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		return CreateMarker((uint)markerType, pos, dir, rot, scale, color, bobUpAndDown, dimension);
	}

	public GTANetworkAPI.Marker CreateMarker(int markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, int red, int green, int blue, bool bobUpAndDown = false, uint dimension = uint.MaxValue)
	{
		return CreateMarker((uint)markerType, pos, dir, rot, scale, new Color(red, green, blue), bobUpAndDown, dimension);
	}

	public void SetMarkerType(NetHandle marker, int type)
	{
		NAPI.Entity.SetEntityModel(marker, type);
	}

	public void SetMarkerType(NetHandle marker, uint type)
	{
		NAPI.Entity.SetEntityModel(marker, type);
	}

	public uint GetMarkerType(NetHandle marker)
	{
		return NAPI.Entity.GetEntityModel(marker);
	}

	public void SetMarkerScale(NetHandle marker, float scale)
	{
		Rage.SetMarkerScale(marker.Value, scale);
	}

	public bool GetMarkerBobUpAndDown(NetHandle marker)
	{
		return Rage.GetMarkerBobUpAndDown(marker.Value);
	}

	public void SetMarkerBobUpAndDown(NetHandle marker, bool state)
	{
		Rage.SetMarkerBobUpAndDown(marker.Value, state);
	}

	public float GetMarkerScale(NetHandle marker)
	{
		return Rage.GetMarkerScale(marker.Value);
	}

	public void SetMarkerDirection(NetHandle marker, Vector3 dir)
	{
		Rage.SetMarkerDirection(marker.Value, dir.X, dir.Y, dir.Z);
	}

	public Vector3 GetMarkerDirection(NetHandle marker)
	{
		return Marshal.PtrToStructure<Vector3>(Rage.GetMarkerDirection(marker.Value));
	}

	public void SetMarkerColor(NetHandle marker, int alpha, int red, int green, int blue)
	{
		Rage.SetMarkerColor(marker.Value, (alpha << 24) + (blue << 16) + (green << 8) + red);
	}

	public Color GetMarkerColor(NetHandle marker)
	{
		return new Color(Rage.GetMarkerColor(marker.Value));
	}
}
