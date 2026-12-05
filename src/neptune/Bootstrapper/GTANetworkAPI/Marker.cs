namespace GTANetworkAPI;

public class Marker : Entity
{
	public uint MarkerType
	{
		get
		{
			return NAPI.Marker.GetMarkerType(this);
		}
		set
		{
			NAPI.Marker.SetMarkerType(this, value);
		}
	}

	public float Scale
	{
		get
		{
			return NAPI.Marker.GetMarkerScale(this);
		}
		set
		{
			NAPI.Marker.SetMarkerScale(this, value);
		}
	}

	public Vector3 Direction
	{
		get
		{
			return NAPI.Marker.GetMarkerDirection(this);
		}
		set
		{
			NAPI.Marker.SetMarkerDirection(this, value);
		}
	}

	public Color Color
	{
		get
		{
			return NAPI.Marker.GetMarkerColor(this);
		}
		set
		{
			NAPI.Marker.SetMarkerColor(this, value.Alpha, value.Red, value.Green, value.Blue);
		}
	}

	public Marker(NetHandle handle)
		: base(handle)
	{
	}
}
