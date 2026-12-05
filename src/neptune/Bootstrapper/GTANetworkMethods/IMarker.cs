using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IMarker
{
	GTANetworkAPI.Marker CreateMarker(int markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue);

	GTANetworkAPI.Marker CreateMarker(uint markerType, Vector3 pos, Vector3 dir, Vector3 rot, float scale, Color color, bool bobUpAndDown = false, uint dimension = uint.MaxValue);

	bool GetMarkerBobUpAndDown(NetHandle marker);

	Color GetMarkerColor(NetHandle marker);

	Vector3 GetMarkerDirection(NetHandle marker);

	float GetMarkerScale(NetHandle marker);

	uint GetMarkerType(NetHandle marker);

	void SetMarkerBobUpAndDown(NetHandle marker, bool state);

	void SetMarkerColor(NetHandle marker, int alpha, int red, int green, int blue);

	void SetMarkerDirection(NetHandle marker, Vector3 dir);

	void SetMarkerScale(NetHandle marker, float scale);

	void SetMarkerType(NetHandle marker, int type);

	void SetMarkerType(NetHandle marker, uint type);
}
